"""Persistent mobile arena ladder and daily rewards."""
import datetime
import json
import os
from arena_title_rotation import reconcile
import random
import sqlite3
import time
from contextlib import closing

BOT_COUNT = 3000
ZONE = datetime.timezone(datetime.timedelta(hours=7))
SECTS = ("linhkhe", "huyetkhe", "dankhe")
SKILLS = (
    ("Thảo Mộc Giai Binh", "Tử Khí Hóa Đỉnh", "Long Tượng"),
    ("Ma Thể", "Huyết Sát Kiếm", "Huyết Thủ Trấn Áp"),
    ("Thanh Diễm Hộ Thể", "Đan Hỏa Phần Thiên", "Thanh Phong Quyển Diệp"),
)


def reward(rank):
    return (3 if rank <= 10 else 2 if rank <= 100 else 1,
            50 + (1000 - rank) * 450 // 999,
            5000 + (1000 - rank) * 15000 // 999)


def bot(rank):
    rng = random.Random(731982 + rank)
    power = round(5000 * (1 + (BOT_COUNT - rank) / 230) ** 5)
    sect = rng.choice(SECTS)
    attack_weight = rng.uniform(.085,.14)
    hp_weight = rng.uniform(.68,1.12)
    crit = rng.uniform(.03,.18)
    reduction = rng.uniform(0,.12)
    shield = rng.uniform(0,.12)
    ultimate = rng.uniform(0,.15)
    # Match combat_power's effective attack and health scale.
    effective = attack_weight*(1+crit*.5) + hp_weight*(1+shield)/(12*(1-reduction))
    scale = power/(5000*effective)
    return dict(name=f"Th\u1ee7 v\u1ec7 \u0110\u1ea5u Tr\u01b0\u1eddng {rank}", sect=sect, power=power,
                attack=scale*attack_weight, maximum=scale*hp_weight,
                realm=sum(power >= threshold for threshold in (300000,900000,2700000,8100000,24300000,72900000,218700000,656100000,1968300000,5904900000)), wheelStyle=rank % 7,
                crit=crit, crit_damage=1.5, reduction=reduction, shield=shield, ultimate=ultimate)



def receive(actor, raw, skill):
    reduction = min(.9, actor["reduction"] + (actor.get("skill_reduction",0) if skill else 0))
    damage = raw * (1-reduction)
    absorbed = min(damage, actor["barrier"])
    actor["barrier"] -= absorbed
    previous = actor["hp"]
    actor["hp"] = max(0, previous-(damage-absorbed))
    if 0 < actor["hp"] < actor["maximum"]*.3 and not actor.get("emergency_used"):
        actor["emergency_used"] = True
        actor["barrier"] += actor["maximum"]*actor.get("emergency_shield",0)
    return previous-actor["hp"]


def simulate(first, second):
    actors = [dict(first),dict(second)]
    for actor in actors:
        actor.update(hp=actor["maximum"], barrier=actor["maximum"]*actor["shield"], burn=0,
                     burn_damage=0, weak=0, buff=1)
    order = (1,0) if second["power"] > first["power"] else (0,1)
    rng = random.SystemRandom()
    hits = []
    exchanged_damage = False
    opening = dict(playerShield=actors[0]["shield"], opponentShield=actors[1]["shield"])
    for turn in range(160):
        i = order[turn % 2]
        a, b = actors[i], actors[1-i]
        damage, burn_damage, name = 0, 0, "Đánh thường"
        if a["burn"]:
            burn_damage = receive(a,a["burn_damage"],True)
            a["burn"] -= 1
        slot = turn // 2
        if a["hp"] <= 0:
            name = "Thiêu đốt"
        else:
            side = SECTS.index(a["sect"])
            attack = a["attack"]*a["buff"]
            skill = slot < 3
            if skill:
                name = SKILLS[side][slot]
            if skill and side == 2 and slot == 0:
                extra = a["maximum"]*.5
                a["maximum"] += extra
                a["hp"] += extra
                a["barrier"] += a["maximum"]*.25
            elif skill and side == 1 and slot == 0:
                extra = a["maximum"]*.5
                a["maximum"] += extra
                a["hp"] += extra
            else:
                mult = 1
                if skill and side == 2:
                    burning = b["burn"] > 0
                    mult = 1.8 if slot == 1 else 3.5 if burning else 3
                    if slot == 1:
                        b.update(burn=5,burn_damage=attack*.2)
                    elif burning:
                        b["burn_damage"] = max(b["burn_damage"],attack*.4)
                elif skill and side == 1:
                    mult = 2.5
                    if slot == 2:
                        b["weak"] = 4
                elif skill:
                    if slot == 0:
                        extra = a["maximum"]*.3
                        a["maximum"] += extra
                        a["hp"] += extra
                    mult = 1.8 if slot == 1 else 3
                elif a["weak"]:
                    a["weak"] -= 1
                    mult = .75
                raw = attack*mult*(1+a["ultimate"] if skill else 1+a.get("normalDamageBonus",0))
                if rng.random() < a["crit"]:
                    raw *= a["crit_damage"] * (1-b.get("critical_reduction",0))
                execute = a.get("opening_execute", 0)
                if not exchanged_damage and execute and rng.random() < execute:
                    damage = b["hp"]
                    b["hp"] = b["barrier"] = 0
                else:
                    damage = receive(b,raw,skill)
                exchanged_damage = True
        hits.append(dict(attacker=i,action=name,damage=round(damage),burnDamage=round(burn_damage),
                         playerBurnTurns=actors[0]['burn'],opponentBurnTurns=actors[1]['burn'],
                         playerHp=actors[0]["hp"]/actors[0]["maximum"],
                         opponentHp=actors[1]["hp"]/actors[1]["maximum"],
                         playerShield=actors[0]["barrier"]/actors[0]["maximum"],
                         opponentShield=actors[1]["barrier"]/actors[1]["maximum"]))
        if a["hp"] <= 0 or b["hp"] <= 0:
            return dict(winner=1-i if a["hp"] <= 0 else i,hits=hits, **opening)
    return dict(winner=-1,hits=hits, **opening)


def handle(path, account, roster, fighter, payload):
    day = datetime.datetime.now(ZONE).date().isoformat()
    with closing(sqlite3.connect(path,timeout=12)) as db, db:
        db.execute("BEGIN IMMEDIATE")
        db.execute("CREATE TABLE IF NOT EXISTS mobile_arena_slots(rank INTEGER PRIMARY KEY, id TEXT UNIQUE)")
        db.execute("CREATE TABLE IF NOT EXISTS mobile_arena_daily(day TEXT,id TEXT,used INTEGER NOT NULL DEFAULT 0,"
                   "claimed INTEGER NOT NULL DEFAULT 0,PRIMARY KEY(day,id))")
        db.execute("CREATE TABLE IF NOT EXISTS mobile_arena_honor(id TEXT PRIMARY KEY,balance INTEGER NOT NULL)")
        progress = os.environ.get("SECT_PROGRESS_DB")
        if progress: reconcile(db, progress)
        if not db.execute("SELECT 1 FROM mobile_arena_slots LIMIT 1").fetchone():
            db.executemany("INSERT INTO mobile_arena_slots VALUES (?,?)",
                           ((rank,f"bot:{rank}") for rank in range(1,BOT_COUNT+1)))
        players = {}
        for key,(sect,player) in roster.items():
            if not key.startswith(("bot:","simulation:","test:")) and sect in SECTS:
                players[player.get("characterId") or key] = (key,sect,player)
        key, sect, player = next((v for v in players.values() if v[0] == account),(None,None,None))
        if player is None:
            return 404, {"error":"Không tìm thấy nhân vật."}
        identity = player.get("characterId") or key
        existing = {r[0] for r in db.execute("SELECT id FROM mobile_arena_slots")}
        new_ids = sorted(set(players)-existing)
        end = db.execute("SELECT max(rank) FROM mobile_arena_slots").fetchone()[0]
        db.executemany("INSERT INTO mobile_arena_slots VALUES (?,?)",
                       ((end+i,uid) for i,uid in enumerate(new_ids,1)))
        rank = db.execute("SELECT rank FROM mobile_arena_slots WHERE id=?",(identity,)).fetchone()[0]
        db.execute("INSERT OR IGNORE INTO mobile_arena_daily(day,id) VALUES (?,?)",(day,identity))
        used, claimed = db.execute("SELECT used,claimed FROM mobile_arena_daily WHERE day=? AND id=?",
                                  (day,identity)).fetchone()
        if not payload or payload.get("action") == "buy_attempt":
            db.execute("CREATE TABLE IF NOT EXISTS mobile_arena_attempt_buys (day TEXT NOT NULL,id TEXT NOT NULL, request TEXT NOT NULL, PRIMARY KEY(id,request))")
            purchased = db.execute("SELECT count(*) FROM mobile_arena_attempt_buys WHERE day=? AND id=?", (day,identity)).fetchone()[0]
        if payload and payload.get("action") == "buy_attempt":
            request = payload.get("requestId")
            if not isinstance(request,str) or len(request)!=32 or any(c not in "0123456789abcdef" for c in request):
                return 400, {"error":"Invalid purchase request."}
            if db.execute("SELECT 1 FROM mobile_arena_attempt_buys WHERE id=? AND request=?",(identity,request)).fetchone():
                return 200, {"attempts":5-used,"purchased":purchased}
            if purchased >= 5:
                return 409, {"error":"Đã mua đủ 5 lượt hôm nay."}
            db.execute("CREATE TABLE IF NOT EXISTS shop_wallets(character TEXT PRIMARY KEY,balance INTEGER NOT NULL CHECK(balance>=0),checkpoint REAL NOT NULL)")
            if db.execute("UPDATE shop_wallets SET balance=balance-5000 WHERE character=? AND balance>=5000",(identity,)).rowcount != 1:
                return 409, {"error":"Không đủ 5.000 tiền đồng."}
            db.execute("UPDATE mobile_arena_daily SET used=used-1 WHERE day=? AND id=?",(day,identity))
            db.execute("INSERT INTO mobile_arena_attempt_buys VALUES (?,?,?)",(day,identity,request))
            return 200, {"attempts":6-used,"purchased":purchased+1}
        if payload and payload.get("action") == "claim":
            if rank > 1000 or claimed:
                return 409, {"error":"Chưa đủ hạng nhận thưởng hoặc đã nhận hôm nay."}
            linked = db.execute("SELECT username FROM character_accounts WHERE character=?",(account,)).fetchone()
            if not linked:
                return 403, {"error":"Tài khoản chưa liên kết."}
            stone, points, coins = reward(rank)
            db.execute("CREATE TABLE IF NOT EXISTS quest_bags(username TEXT PRIMARY KEY,payload TEXT NOT NULL)")
            row = db.execute("SELECT payload FROM quest_bags WHERE username=?",linked).fetchone()
            bag = json.loads(row[0]) if row else {"items":{},"claimed":[]}
            bag["items"]["spiritRootStone"] = bag["items"].get("spiritRootStone",0)+stone
            db.execute("INSERT OR REPLACE INTO quest_bags VALUES (?,?)",(linked[0],json.dumps(bag)))
            db.execute("CREATE TABLE IF NOT EXISTS shop_wallets(character TEXT PRIMARY KEY,"
                       "balance INTEGER NOT NULL CHECK(balance>=0),checkpoint REAL NOT NULL)")
            db.execute("INSERT INTO shop_wallets VALUES (?,?,?) ON CONFLICT(character) DO UPDATE "
                       "SET balance=balance+excluded.balance",(identity,coins,time.time()))
            db.execute("INSERT INTO mobile_arena_honor VALUES (?,?) ON CONFLICT(id) DO UPDATE "
                       "SET balance=balance+excluded.balance",(identity,points))
            db.execute("UPDATE mobile_arena_daily SET claimed=1 WHERE day=? AND id=?",(day,identity))
            return 200,dict(stones=stone,honor=points,coins=coins)
        def resolve(uid):
            if uid.startswith("bot:"):
                return bot(int(uid[4:]))
            key, side, profile = players[uid]
            return dict(fighter(side,profile),name=profile.get("displayName") or key, realm=profile["realm"], wheelStyle=profile.get("wheelStyle",0))

        reach = max(10,rank//12)
        low, high = max(1,rank-reach), rank+reach
        eligible = "rank BETWEEN ? AND ? AND rank != ?"
        if payload:
            if used >= 5:
                return 409, {"error":"Đã hết lượt khiêu chiến hôm nay."}
            uid = payload.get("opponent")
            target = db.execute(f"SELECT rank,id FROM mobile_arena_slots WHERE id=? AND {eligible}",
                                (uid,low,high,rank)).fetchone()
            if not target or not (uid.startswith("bot:") or uid in players):
                return 409, {"error":"Đối thủ đã đổi hạng. Hãy tải lại danh sách."}
            target_rank, uid = target
            rival = resolve(uid)
            result = simulate(fighter(sect,player),rival)
            advances = result["winner"] == 0 and target_rank < rank
            if advances:
                db.execute("UPDATE mobile_arena_slots SET rank=0 WHERE rank=?",(rank,))
                db.execute("UPDATE mobile_arena_slots SET rank=? WHERE rank=?",(rank,target_rank))
                db.execute("UPDATE mobile_arena_slots SET rank=? WHERE rank=0",(target_rank,))
            db.execute("UPDATE mobile_arena_daily SET used=used+1 WHERE day=? AND id=?",(day,identity))
            return 200,dict(result,opponentName=rival["name"],rank=target_rank if advances else rank)
        candidates = [(r,uid) for r,uid in db.execute(
            f"SELECT rank,id FROM mobile_arena_slots WHERE {eligible} ORDER BY rank",(low,high,rank))
                      if uid.startswith("bot:") or uid in players]
        picks = sorted(random.SystemRandom().sample(candidates,3)) if len(candidates)>3 else candidates
        opponents = [(r,uid,resolve(uid)) for r,uid in picks]
        own = fighter(sect,player)
        honor = db.execute("SELECT balance FROM mobile_arena_honor WHERE id=?",(identity,)).fetchone()
        rank_reward = None
        if rank <= 1000:
            stones, points, coins = reward(rank)
            rank_reward = dict(stones=stones, honor=points, coins=coins)
        return 200, dict(entries=[dict(rank=r,account=uid,name=f["name"],sect=f["sect"],value=f["power"],realm=f["realm"],wheelStyle=f["wheelStyle"])
                                  for r,uid,f in opponents],rank=rank,power=own["power"],attempts=5-used,purchased=purchased,
                         honor=honor[0] if honor else 0,canClaim=rank<=1000 and not claimed,rankReward=rank_reward)
