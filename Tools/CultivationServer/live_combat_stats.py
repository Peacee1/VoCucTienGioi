from pathlib import Path
from contextlib import closing
from threading import Lock
import json
import sqlite3
import time
from equipment_stats import equipment as base_equipment_stats
from spirit_roots import bonuses as spirit_bonuses
from spirit_beasts import panel_bonuses

DB = Path(__file__).resolve().parent / 'accounts.sqlite3'
from offline_training import stage_cost
from realm_catalog import realms

_LOTUS_KEYS = ('ghostBoatProw', 'ghostBoatHull', 'ghostBoatStern', 'ghostBoatOars')
_WATER_KEYS = ('bichThuyGiao', 'kimLanNgu', 'huyenGiapGiai', 'ngocTraiVanXa')
_lotus_cache = {}
_lotus_until = 0
_lotus_lock = Lock()


def mount_bonus_levels(player):
    global _lotus_cache, _lotus_until
    account = (player.get('userId') or '').strip().casefold()
    if not account:
        return (False,) * 4
    with _lotus_lock:
        now = time.monotonic()
        if now >= _lotus_until:
            with closing(sqlite3.connect(DB, timeout=5)) as db:
                tables = {row[0] for row in db.execute(
                    "SELECT name FROM sqlite_master WHERE name IN ('character_accounts','quest_bags')")}
                snapshot = {}
                if len(tables) == 2:
                    for character, payload in db.execute(
                        'SELECT c.character,b.payload FROM character_accounts c JOIN quest_bags b ON b.username=c.username'):
                        items = json.loads(payload).get('items', {})
                        parts = tuple(max(0, min(5, int(items.get(k, 0)))) + max(0, min(5, int(items.get(w, 0))))
                                      for k, w in zip(_LOTUS_KEYS, _WATER_KEYS))
                        if any(parts):
                            snapshot[character.casefold()] = parts
            _lotus_cache = snapshot
            _lotus_until = now + 2
        return _lotus_cache.get(account, (False,) * 4)


def equipment_stats(player):
    gear = base_equipment_stats(player)
    roots = spirit_bonuses(DB, player)
    gear['spiritAttack'] = roots.get('kim', 0)
    gear['spiritHealth'] = roots.get('moc', 0)
    gear['spiritUltimate'] = roots.get('hoa', 0)
    gear['criticalReduction'] = roots.get('tho', 0)
    gear['reduction'] = 1 - (1 - gear['reduction']) * (1 - roots.get('thuy', 0))
    crit, crit_damage, ultimate, reduction, shield, critical_reduction, cooldown, execute, monster_gold = equipped_outfit_bonus(player)
    levels = mount_bonus_levels(player)
    dragon_bonus = giao_long_bonus_scale(player.get('userId'))
    companions = companion_bonuses(player.get('userId'))
    gear['normalDamageBonus'] = companions.get('normalDamage', 0)
    gear['companionAttack'] = companions.get('baseAttack', 0)
    gear['companionHealth'] = companions.get('baseHealth', 0)
    gear['attack'] += .05 * levels[0]
    gear['health'] += .05 * levels[1]
    gear['crit'] = min(.8, gear['crit'] + crit/100 + .02 * levels[2] + companions.get('criticalChance', 0))
    gear['critDamage'] += crit_damage/100 + .05 * levels[3] + .05 * dragon_bonus
    gear['outfitUltimate'] = ultimate/100
    gear['ultimateDamage'] += gear['spiritUltimate'] + gear['outfitUltimate']
    gear['reduction'] += (1 - gear['reduction']) * reduction/100
    gear['openingShield'] += shield/100 + companions.get('openingShield', 0)
    gear['criticalReduction'] = 1-(1-gear['criticalReduction'])*(1-critical_reduction/100)
    gear['cooldownReduction'] = cooldown/100
    gear['openingExecute'] = execute/100
    gear['monsterGoldPercent'] = monster_gold
    return gear


OUTFIT_BASE_STATS = {
    1: (5, 5, 0, 0, 0, 0, 0, 0, 0),
    2: (0, 0, 0, 0, 0, 0, 0, 0, 30),
    3: (0, 0, 0, 5, 0, 5, 0, 0, 0),
    4: (0, 0, 5, 0, 0, 0, 5, 0, 0),
    5: (0, 0, 0, 0, 5, 0, 0, 0, 0),
    6: (0, 0, 0, 0, 0, 0, 0, 1, 0),
}


def equipped_outfit_bonus(player):
    return OUTFIT_BASE_STATS.get(visible_outfit(player), (0,)*9)


_beast_levels = {}
_beast_until = 0
_beast_lock = Lock()


def beast_levels(account):
    global _beast_levels, _beast_until
    if not account or account.startswith("retainer:"):
        return {}
    with _beast_lock:
        now = time.monotonic()
        if now >= _beast_until:
            with closing(sqlite3.connect(DB, timeout=3)) as db:
                rows = db.execute("SELECT c.character,b.shard,b.level FROM spirit_beasts b JOIN character_accounts c USING(username) WHERE b.level>0")
                levels = {}
                for character, shard, level in rows:
                    if character:
                        levels.setdefault(character.casefold(), {})[shard] = level
            _beast_levels = levels
            _beast_until = now + 1
        return _beast_levels.get(account.casefold(), {})


def giao_long_level(account):
    return beast_levels(account).get('shardGiaoLong', 0)


def companion_bonuses(account):
    total = {}
    for shard, level in beast_levels(account).items():
        if shard in ('shardCuuTieuThanhLoan', 'shardHuyenMinhLinhQuy', 'shardLoiVanKyLan', 'shardThietDan'):
            for stat, percent in panel_bonuses(shard, level).items():
                total[stat] = total.get(stat, 0) + percent / 100
    return total


def giao_long_bonus_scale(account):
    level = giao_long_level(account)
    return (1 + (level - 1) / 10) if level > 0 else 0


def battle_stats(player, gear=None, *, base_multiplier=1):
    realm, stage = player['realm'], player['stage']
    stars = player.get('mountStars') or []
    stars = [max(0, min(5, max(stars[i] if i < len(stars) else 0,
                              int(player.get('mountId') == i+1)))) for i in range(4)]
    dragon_bonus = giao_long_bonus_scale(player.get("userId"))
    base = base_multiplier*realms()[realm]["baseAttack"]*(1+stage*(.05 if realm==0 else .2))
    wing = .1 * sum(wing_ratings(player))
    if gear is None:
        gear = equipment_stats(player)
    master=(1.1 if player.get('position')==2 else 1)*(1.05 if 'thien-duyen-hoi-tu' in (player.get('ownedTitles') or []) else 1)*(1.1 if 'loi-dai-vo-song' in (player.get('ownedTitles') or []) else 1)*(1.1 if 'van-thu-chi-ton' in (player.get('ownedTitles') or []) else 1)*(1.25 if visible_outfit(player) else 1)*(1.15 if 'kim-duyen-chi-ton' in (player.get('ownedTitles') or []) else 1)
    attack = master*(base*(1+.12*dragon_bonus+gear.get('companionAttack', 0))*(1+wing+.05*(stars[0]+stars[2])+gear['attack'])+gear['flatAttack'])
    health = master*(base*12*(1+.13*dragon_bonus+gear.get('companionHealth', 0))*(1+wing+.05*(stars[1]+stars[3])+gear['health'])+gear['flatHealth'])
    return attack*(1+gear['spiritAttack']), health*(1+gear['spiritHealth'])

_party_until=0
_party_cache={}
_party_lock=Lock()

def party_bonus(account):
    global _party_cache,_party_until
    if not account or account.startswith("retainer:"):return 0
    with _party_lock:
        now=time.monotonic()
        if now>=_party_until:
            with closing(sqlite3.connect(DB,timeout=3)) as db:
                exists=db.execute("SELECT 1 FROM sqlite_master WHERE name='retainer_accounts'").fetchone()
                _party_cache=dict(db.execute('SELECT account,partyPower FROM retainer_accounts WHERE partyPower>0')) if exists else {}
            _party_until=now+1
        return _party_cache.get(account.casefold(),0)

def combat_power(player, gear=None, stats=None):
    if gear is None:
        gear = equipment_stats(player)
    attack, hp = stats if stats is not None else battle_stats(player, gear)
    realm, stage = player['realm'], player['stage']
    required = stage_cost(realm,stage)
    ratio = min(1, max(0, player['cultivation']/required)) if required else 0
    effective_attack=attack*(1+gear['attackSpeed'])*(1+gear['crit']*(gear['critDamage']-1))
    # Weight ultimate damage at half of outgoing damage and critical hits at
    # 15% of incoming damage when estimating comparable combat power.
    effective_attack *= (1 + .5*(gear['spiritUltimate']+gear['outfitUltimate']))/(1-.5*gear['cooldownReduction'])
    effective_hp=hp*(1+gear['openingShield'])/((1-gear['reduction'])*(1-.15*gear['criticalReduction']))
    return party_bonus(player.get("userId", "")) + (effective_attack+effective_hp/12)*5000*(1+ratio*(.05 if realm==0 else .1))

def wing_ratings(player):
    stars = (player.get('wingStars') or []) + [0]*25
    wing = player.get('wingId')
    return [max(int(wing == i+1), min(10, stars[i])) for i in range(25)]

def visible_outfit(player):
    outfit = player.get('equippedOutfit') or 0
    return outfit if outfit in range(1,7) and outfit in (player.get('ownedOutfits') or []) else 0

