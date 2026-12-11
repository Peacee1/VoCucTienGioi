"""Account-owned spirit beasts and their matching inventory fragments."""
import json
import sqlite3
import time
from threading import Lock
from contextlib import closing

SHARDS = ('shardGiaoLong', 'shardNganSuongHo', 'shardLoiVanKyLan',
          'shardCuuTieuThanhLoan', 'shardHuyenMinhLinhQuy')


def install(path):
    with closing(sqlite3.connect(path)) as db, db:
        db.execute('CREATE TABLE IF NOT EXISTS spirit_beasts(username TEXT, shard TEXT, level INTEGER NOT NULL, PRIMARY KEY(username,shard))')

        db.execute('BEGIN IMMEDIATE')
        if not db.execute("SELECT 1 FROM sqlite_master WHERE type='table' AND name='spirit_swords'").fetchone():
            db.execute("CREATE TABLE spirit_swords(username TEXT PRIMARY KEY, shard TEXT NOT NULL)")
            db.execute("INSERT INTO spirit_swords SELECT username,shard FROM spirit_beasts WHERE shard='shardGiaoLong' AND level>0")


_swords_until = 0
_swords = {}
_swords_lock = Lock()

def equipped(path, character):
    global _swords_until, _swords
    with _swords_lock:
        now = time.monotonic()
        if now >= _swords_until:
            with closing(sqlite3.connect(path, timeout=3)) as db:
                _swords = {c.casefold():s for c,s in db.execute('SELECT c.character,s.shard FROM spirit_swords s JOIN character_accounts c USING(username)') if c}
            _swords_until = now + 1
        return _swords.get((character or '').casefold(), '')


# Percentages shown by the mobile beast detail panel.
BASE_BONUSES = {
    'shardThietDan': (24, 30, 'normalDamage', 10),
    'shardGiaoLong': (12, 13, 'criticalDamage', 5),
    'shardCuuTieuThanhLoan': (12, 13, 'moveSpeed', 5),
    'shardHuyenMinhLinhQuy': (12, 13, 'openingShield', 5),
    'shardLoiVanKyLan': (12, 13, 'criticalChance', 5),
    'shardNganSuongHo': (18, 20, 'dodge', 2),
}


def panel_bonuses(shard, level):
    base = BASE_BONUSES.get(shard)
    if base is None:
        return None
    attack, health, special, value = base
    upgrades = max(0, level - 1)
    return {
        'baseAttack': attack * (10 + upgrades) / 10,
        'baseHealth': health * (10 + upgrades) / 10,
        special: value * (20 + upgrades) / 20,
    }


def cost(level):
    return 100 if level == 0 else 10 + 5 * (level - 1)


def handle(path, progress, token, data):
    action = data.get('action')
    if action not in ('view', 'advance', 'equip', 'unequip'):
        return 400, {'error': 'Thao tác không hợp lệ.'}
    with closing(sqlite3.connect(path, timeout=10)) as db, db:
        db.execute('BEGIN IMMEDIATE' if action != 'view' else 'BEGIN')
        row = db.execute('SELECT s.username FROM sessions s JOIN character_accounts c ON c.username=s.username WHERE s.token=? AND s.expires>?', (token, time.time())).fetchone()
        if not row:
            return 401, {'error': 'Hãy đăng nhập tài khoản đã liên kết.'}
        user = row[0]
        row = db.execute('SELECT payload FROM quest_bags WHERE username=?', (user,)).fetchone()
        bag = json.loads(row[0]) if row else {}
        items = bag.get('items', {})
        levels = dict(db.execute('SELECT shard,level FROM spirit_beasts WHERE username=?', (user,)))
        selected = db.execute('SELECT shard FROM spirit_swords WHERE username=?', (user,)).fetchone()
        sword = selected[0] if selected else ''
        if action in ('equip','unequip'):
            key = data.get('shard')
            if key not in SHARDS or levels.get(key,0) < 1:
                return 409, {'error':'Chưa sở hữu linh thú này.'}
            if action == 'equip':
                db.execute('INSERT OR REPLACE INTO spirit_swords VALUES(?,?)',(user,key))
                sword = key
            elif sword == key:
                db.execute('DELETE FROM spirit_swords WHERE username=?',(user,))
                sword = ''
            elif sword:
                return 409, {'error':'Kiếm khí đang dùng đã thay đổi.'}
            db.commit()
            global _swords_until
            with _swords_lock:
                _swords_until = 0
        if action == 'advance':
            key = data.get('shard')
            if key not in SHARDS or type(data.get('level')) is not int:
                return 400, {'error': 'Linh thú không hợp lệ.'}
            level = levels.get(key, 0)
            price = cost(level)
            if data['level'] != level:
                return 409, {'error': 'Cấp linh thú đã thay đổi. Hãy tải lại.'}
            if items.get(key, 0) < price:
                return 409, {'error': 'Chưa đủ mảnh của linh thú này.'}
            items[key] -= price
            del bag.get('itemIds', {}).get(key, [])[:price]
            db.execute('UPDATE quest_bags SET payload=? WHERE username=?', (json.dumps(bag), user))
            levels[key] = level + 1
            db.execute('INSERT OR REPLACE INTO spirit_beasts VALUES(?,?,?)', (user, key, level + 1))
        return 200, {'equippedSword':sword, 'beasts': [dict(shard=k, count=items.get(k, 0), level=levels.get(k, 0),
                                     bonuses=panel_bonuses(k, levels.get(k, 0)), required=cost(levels.get(k, 0))) for k in (*SHARDS, 'shardThietDan')]}
