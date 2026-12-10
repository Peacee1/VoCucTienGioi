"""Yêu Thú Bạo Động state, driven under expedition_world's lock."""
import math
import json
import logging
import random
import sqlite3
import threading
import time
import uuid
from pathlib import Path
from collections import defaultdict, deque


class ExpeditionEvent:
    BO_INTERVAL = 300
    BO_RADII = (250, 160, 95, 50, 20, 7)
    MAX_RESPAWNS = 5
    QUARRY_POINTS = (30, 90, 270, 810)

    def __init__(self):
        self.phase = ""
        self.roster = {}
        self.points = {}
        self.kills = {}
        self.deaths = {}
        self.human = {}
        self.contributions = defaultdict(lambda: defaultdict(float))
        self.started = 0
        self.finished = 0
        self.winner = ""
        self.reward_mail = deque()

    def prepare(self, entries):
        if self.phase in ("prepare", "running"):
            raise ValueError("An event is already active")
        roster = {}
        for sect in ("linhkhe", "huyetkhe", "dankhe"):
            group = sorted((entry for entry in entries if entry["sect"] == sect),
                           key=lambda entry: (-entry["rankPower"], entry["account"]))
            roster.update((entry["account"], entry) for entry in group[:16])
        if len({entry["sect"] for entry in roster.values()}) < 2:
            raise ValueError("Two sects are required")
        pending_mail = self.reward_mail
        self.__init__()
        self.reward_mail = pending_mail
        self.phase = "prepare"
        self.roster = roster
        self.points = dict.fromkeys(roster, 0)
        self.kills = dict.fromkeys(roster, 0)
        self.deaths = dict.fromkeys(roster, 0)

    def can_fight(self, account):
        return self.phase not in ("prepare", "running") or (
            self.phase == "running" and account in self.roster and self.deaths[account] <= self.MAX_RESPAWNS)

    def beast_hit(self, account, index, generation, amount, killed, realm, king):
        if self.phase != "running" or account not in self.roster:
            return
        key = index, generation
        shares = self.contributions[key]
        shares[account] += amount
        if not killed:
            return
        total = sum(shares.values())
        pool = self.QUARRY_POINTS[max(0, min(3, realm - 5))] * (5 if king else 1)
        exact = {player: pool * value / total for player, value in shares.items()}
        assigned = {player: math.floor(value) for player, value in exact.items()}
        order = sorted(exact, key=lambda player: (-(exact[player] - assigned[player]), player))
        for player in order[:pool - sum(assigned.values())]:
            assigned[player] += 1
        for player, value in assigned.items():
            self.points[player] += value
        self.kills[account] += 1
        del self.contributions[key]
        attachments = {}
        if random.randrange(100) < 20:
            roll = random.randrange(100)
            offset = 0 if roll < 60 else 1 if roll < 85 else 2 if roll < 97 else 3
            tier = min(10, max(1, min(7, (realm - 5) * 2 + 1)) + offset)
            attachments[f"gear-{random.randrange(6)}-{tier}"] = 1
        if random.randrange(100) < max(40, min(70, 40 + (realm - 5) * 10)):
            attachments[f"equipment{random.randint(1, 3)}"] = 1
        if attachments:
            self.reward_mail.append((account, attachments,
                                     f"expedition:{self.started}:{index}:{generation}"))

    def defeated(self, victim, attacker):
        if self.phase != "running" or victim not in self.roster:
            return False
        self.deaths[victim] += 1
        if attacker in self.roster and self.roster[attacker]["sect"] != self.roster[victim]["sect"]:
            stolen = (self.points[victim] + 4) // 5
            self.points[victim] -= stolen
            self.points[attacker] += stolen
            self.kills[attacker] += 1
        return self.deaths[victim] > self.MAX_RESPAWNS

    def circle(self, now):
        step = max(0, int((now - self.started) // self.BO_INTERVAL))
        radius = self.BO_RADII[min(step, len(self.BO_RADII) - 1)]
        next_at = self.started + (step + 1) * self.BO_INTERVAL if step < len(self.BO_RADII) - 1 else 0
        return radius, next_at

    def snapshot(self, now, account):
        if not self.phase or self.phase == "finished" and now >= self.finished + 30:
            return None
        ranked = sorted(self.roster, key=lambda key: (-self.points[key], -self.kills[key], key))
        radius, next_at = self.circle(now) if self.phase == "running" else (0, 0)
        return dict(phase=self.phase, winner=self.winner, radius=radius, nextBoAt=next_at,
                    centerX=180, centerY=255, spectator=account not in self.roster or self.deaths[account] > self.MAX_RESPAWNS,
                    respawns=max(0, self.MAX_RESPAWNS - self.deaths.get(account, 0)),
                    rank=ranked.index(account) + 1 if account in self.roster else 0,
                    points=self.points.get(account, 0),
                    leaders=[dict(account=key, name=self.roster[key]["name"], sect=self.roster[key]["sect"],
                                  points=self.points[key], kills=self.kills[key],
                                  eliminated=self.deaths[key] > self.MAX_RESPAWNS) for key in ranked[:10]])


def start_controller(world, roster_loader, command_file):
    """Use a file owned by the server operator to prepare, start, or cancel."""
    event = world.hunt_event
    command_file = Path(command_file)
    saved_vitals = {}
    next_bot_attack = {}
    bot_quarry = {}
    last_bo_damage = 0
    normals = (world._damage, world._beast_motion)
    accounts_db = command_file.with_name("accounts.sqlite3")

    def deliver_rewards():
        from mail_store import validate_items
        with world._lock:
            pending = list(event.reward_mail)[:32]
        with sqlite3.connect(accounts_db, timeout=.1) as db:
            for account, attachments, identity in pending:
                recipient = db.execute(
                    "SELECT username FROM character_accounts WHERE character = ? COLLATE NOCASE",
                    (account,)).fetchone()
                if recipient:
                    db.execute(
                        """INSERT INTO mail_messages
                           (id, recipient, title, body, sender, created, attachments, published, dedupe_key)
                           VALUES (?, ?, ?, ?, ?, ?, ?, 1, ?)
                           ON CONFLICT(dedupe_key) DO NOTHING""",
                        (uuid.uuid4().hex, recipient[0], "Chiến lợi phẩm Yêu Thú Bạo Động",
                         "Phần thưởng kết liễu yêu thú trong sự kiện.", "Hệ thống", time.time(),
                         json.dumps(validate_items(attachments)), identity))
                db.commit()
                event.reward_mail.popleft()

    def finish(now, winner=""):
        world._players.clear()
        world._players.update(saved_vitals)
        world._presence.clear()
        world._cooldowns.clear()
        world._pending_impacts.clear()
        world._peer_pushes.clear()
        world._wind_pushes.clear()
        world._burns.clear()
        world._damage, world._beast_motion = normals
        event.phase = "finished"
        event.finished, event.winner = now, winner
        result = event.snapshot(now, None)
        result["scores"] = [dict(account=key, points=points, kills=event.kills[key],
                                 deaths=event.deaths[key], sect=event.roster[key]["sect"])
                            for key, points in event.points.items()]
        archive = command_file.with_name("expedition-event-last-result.json")
        pending = archive.with_suffix(".tmp")
        pending.write_text(json.dumps(result, ensure_ascii=False), encoding="utf-8")
        pending.replace(archive)

    def apply(action, now, entries):
        if action == "prepare":
            event.prepare(entries)
            next_bot_attack.clear()
            bot_quarry.clear()
            saved_vitals.clear()
            saved_vitals.update(world._players)
            world._players.clear()
            world._presence.clear()
            world._pending_impacts.clear()
            world._peer_pushes.clear()
            world._wind_pushes.clear()
            world._burns.clear()
            world._cooldowns.clear()
            world._damage, world._beast_motion = {}, {}
            for index, (key, profile) in enumerate(event.roster.items()):
                angle = index * math.tau / len(event.roster)
                presence = {name: value for name, value in profile["presence"].items() if name != "maxHp"}
                world._presence[key] = dict(presence, id=world.uuid4().hex, seen=now, spawnAt=now,
                                            x=180 + 15 * math.cos(angle), y=255 + 15 * math.sin(angle))
                base = profile["presence"]["maxHp"]
                world._players[key] = dict(hp=base, maxHp=base, baseHp=base, shield=0, buff="")
        elif action == "start" and event.phase == "prepare":
            event.phase, event.started = "running", now
            for key, profile in event.roster.items():
                next_bot_attack[key] = now + random.uniform(.1, .65)
                peer = world._presence.get(key)
                point = world.random_player_spawn(now)
                if not peer:
                    peer = world._presence[key] = dict(profile["presence"], id=world.uuid4().hex, seen=now)
                peer.update(x=point[0], y=point[1], spawnAt=now)
                base = profile["presence"]["maxHp"]
                world._players[key] = dict(hp=base, maxHp=base, baseHp=base, shield=0, buff="", immuneUntil=now+3)
        elif action == "cancel" and event.phase in ("prepare", "running"):
            finish(now)

    def tick(now, dt):
        nonlocal last_bo_damage
        if event.phase != "running":
            return
        radius, _ = event.circle(now)
        center = (180, 255)
        safe_radius = radius - 3
        for key in event.roster:
            peer = world._presence.get(key)
            if peer:
                peer["seen"] = now
        if now >= last_bo_damage + 1:
            last_bo_damage = now
            for key in event.roster:
                peer = world._presence.get(key)
                vitals = world._players[key]
                if peer and vitals["hp"] > 0 and math.dist((peer["x"], peer["y"]), center) > radius:
                    world._damage_player(now, key, vitals["maxHp"] * .08)
        state = world._snapshot(now)
        live_sects = {profile["sect"] for key, profile in event.roster.items() if event.can_fight(key)}
        if len(live_sects) <= 1:
            finish(now, next(iter(live_sects), ""))
            return
        quarry = {(beast["id"], beast["generation"]): (beast["x"], beast["y"])
                  for beast in state["beasts"] if beast["hp"] > 0
                  and math.dist((beast["x"], beast["y"]), center) <= safe_radius}
        positions = {key: (peer["x"], peer["y"]) for key, peer in world._presence.items()
                     if key in event.roster and world._players.get(key, {}).get("hp", 0) > 0}
        for key, beast_key in list(bot_quarry.items()):
            if (key not in positions or not event.can_fight(key)
                    or now - event.human.get(key, 0) <= 3 or beast_key not in quarry):
                del bot_quarry[key]
        claimed_quarry = set(bot_quarry.values())
        for key, profile in event.roster.items():
            if not event.can_fight(key) or now - event.human.get(key, 0) <= 3:
                continue
            peer, vitals = world._presence[key], world._players[key]
            if vitals["hp"] <= 0 or now < vitals.get("controlledUntil", 0):
                continue
            origin = positions[key]
            rivals = [(other["x"], other["y"]) for other_key, other in world._presence.items()
                      if other_key in event.roster and event.can_fight(other_key)
                      and other["sect"] != profile["sect"] and world._players[other_key]["hp"] > 0
                      and math.dist(origin, (other["x"], other["y"])) < 18]
            safe_rivals = [p for p in rivals if math.dist(p, center) <= safe_radius]
            origin_radius = math.dist(origin, center)
            outside = origin_radius > safe_radius
            if outside or safe_rivals:
                previous = bot_quarry.pop(key, None)
                if previous is not None:
                    claimed_quarry.discard(previous)
                target = center if outside else min(safe_rivals, key=lambda p: math.dist(origin, p))
            else:
                beast_key = bot_quarry.get(key)
                if beast_key is None:
                    beast_key = min((candidate for candidate in quarry if candidate not in claimed_quarry),
                                    key=lambda candidate: math.dist(origin, quarry[candidate]), default=None)
                    if beast_key is None:
                        continue
                    bot_quarry[key] = beast_key
                    claimed_quarry.add(beast_key)
                target = quarry[beast_key]
            distance = math.dist(origin, target)
            vx = vy = 0.0
            if distance > 2.8 or outside:
                if distance > 0:
                    speed = min(6, distance / max(dt, .001))
                    vx = (target[0] - origin[0]) * speed / distance
                    vy = (target[1] - origin[1]) * speed / distance
            if not outside:
                for other_key, (x, y) in positions.items():
                    if other_key == key:
                        continue
                    dx, dy = origin[0] - x, origin[1] - y
                    gap = math.hypot(dx, dy)
                    if gap >= 2.4:
                        continue
                    if gap < .001:
                        dx, dy = (1 if key < other_key else -1), 0
                    else:
                        dx, dy = dx / gap, dy / gap
                    push = 12 * (1 - gap / 2.4)
                    vx += dx * push
                    vy += dy * push
            step = dt / max(1, math.hypot(vx, vy) / 6)
            destination = origin[0] + vx * step, origin[1] + vy * step
            destination_radius = math.dist(destination, center)
            if destination_radius <= safe_radius or (outside and destination_radius < origin_radius):
                peer["x"], peer["y"] = destination
            if outside or distance > 3 or now < next_bot_attack.get(key, 0):
                continue
            next_bot_attack[key] = now + random.uniform(.28, .65)
            for action in (1, 2, 3, 0):
                status, _ = world.attack(now, key, profile["sect"], profile["power"], peer["x"], peer["y"],
                                         action, interval=profile["interval"], ultimate_bonus=profile["ultimate"],
                                         max_hp=profile["presence"]["maxHp"])
                if status == 200:
                    break

    def run():
        last = time.monotonic()
        while True:
            now = time.time()
            tick_time = time.monotonic()
            try:
                if command_file.exists():
                    incoming = command_file.with_suffix(".processing")
                    command_file.replace(incoming)
                    try:
                        action = json.loads(incoming.read_text(encoding="utf-8"))["action"]
                    finally:
                        incoming.unlink(missing_ok=True)
                    entries = roster_loader() if action == "prepare" else ()
                    with world._lock:
                        apply(action, now, entries)
                    logging.info("Expedition event command %s, phase %s", action, event.phase)
                with world._lock:
                    tick(now, min(.4, tick_time - last))
                if event.reward_mail:
                    deliver_rewards()
            except Exception:
                logging.exception("Expedition event update failed")
            last = tick_time
            time.sleep(.25)

    threading.Thread(target=run, name="expedition-event", daemon=True).start()
