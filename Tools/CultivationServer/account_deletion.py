"""Authenticated, delayed deletion for the sect website and its mobile client."""
import hmac
import json
import logging
import os
import sqlite3
import threading
import time
from contextlib import closing

RETENTION = 30 * 86400


def initialize(db):
    with closing(sqlite3.connect(db)) as conn, conn:
        conn.execute("""CREATE TABLE IF NOT EXISTS pending_account_deletions(
            username TEXT PRIMARY KEY, character TEXT NOT NULL UNIQUE, identity TEXT NOT NULL,
            sect TEXT NOT NULL, profile TEXT NOT NULL, purge_at INTEGER NOT NULL)""")
        for name, event, condition in (
            ('session', 'INSERT ON sessions', 'username=NEW.username'),
            ('claim', 'INSERT ON character_accounts', 'character=NEW.character OR username=NEW.username'),
            ('relink', 'UPDATE ON character_accounts', 'character=OLD.character OR username=OLD.username'),
        ):
            conn.execute(f"""CREATE TRIGGER IF NOT EXISTS pending_deletion_{name}
                BEFORE {event} WHEN EXISTS(SELECT 1 FROM pending_account_deletions WHERE {condition})
                BEGIN SELECT RAISE(ABORT,'account pending deletion'); END""")


def connect(accounts, progress):
    conn = sqlite3.connect(accounts, timeout=10)
    conn.execute('ATTACH DATABASE ? AS game', (str(progress),))
    return conn


def schedule(accounts, progress, token, password, hash_password, now):
    with closing(connect(accounts, progress)) as conn, conn:
        conn.execute('BEGIN IMMEDIATE')
        row = conn.execute("""SELECT a.username,c.character,a.salt,a.digest FROM sessions s
            JOIN accounts a USING(username) JOIN character_accounts c USING(username)
            WHERE s.token=? AND s.expires>?""", (token, now)).fetchone()
        if not row:
            return 401, {'error':'Phiên đăng nhập đã hết hạn.'}
        user, character, salt, digest = row
        if not hmac.compare_digest(hash_password(password, salt), digest):
            return 403, {'error':'Mật khẩu chưa đúng.'}
        matches = []
        for sect, payload in conn.execute('SELECT sect,payload FROM game.saves'):
            roster = json.loads(payload)
            for index, profile in enumerate(roster['disciples']):
                if profile.get('userId','').casefold() == character.casefold():
                    matches.append((sect, roster, index, profile))
        if len(matches) != 1 or not matches[0][3].get('characterId'):
            return 409, {'error':'Chưa xác định được nhân vật. Vui lòng liên hệ hỗ trợ.'}
        sect, roster, index, profile = matches[0]
        identity = profile['characterId']
        deadline = int(now) + RETENTION
        conn.execute('INSERT INTO pending_account_deletions VALUES (?,?,?,?,?,?)',
                     (user,character,identity,sect,json.dumps(profile,ensure_ascii=False),deadline))
        conn.execute('INSERT INTO game.retired_tiktok(account,owner) VALUES (?,?)',
                     (character,'archive:'+identity))
        del roster['disciples'][index]
        conn.execute('UPDATE game.saves SET payload=? WHERE sect=?',(json.dumps(roster,ensure_ascii=False),sect))
        for table in ('sessions','mobile_device_sessions'):
            conn.execute(f'DELETE FROM {table} WHERE username=?',(user,))
        conn.execute('DELETE FROM invites WHERE character=?',(character,))
    return 200, {'purgeAt':deadline}


# Each group uses the identity convention of its owning subsystem.
USER_ROWS = {
 'username':'sessions mobile_device_sessions item_bags quest_bags mentorship_achievements bag_use_receipts mobile_app_logins inventory_operation_receipts inventory_discard_restorations sect_card_receipts spirit_beasts spirit_swords pond_daily_casts',
 'recipient':'mail_messages mobile_private_chat', 'sender':'mobile_private_chat', 'owner':'herb_garden_beds mine_jobs',
 'master':'mentorship mentorship_requests', 'disciple':'mentorship mentorship_requests',
 'initiator':'mentorship_requests','receiver':'mentorship_mail',
}
CHAR_ROWS = {
 'character':'invites outreach',
 'owner':'retainer_drops',
 'account':'retainer_accounts retainer_trips', 'sender':'mobile_chat',
}
ID_ROWS = {
 'character':'shop_wallets shop_purchases expedition_coin_daily shop_spirit_wallets shop_spirit_donations shop_spirit_month_adjustments shop_manual_spirit_grants spirit_root_levels fishing_rods pond_selected_rod pond_casts mobile_sect_points mobile_sect_receipts sect_chest_entries',
 'id':'mobile_arena_slots mobile_arena_daily mobile_arena_honor mobile_arena_attempt_buys mine_jobs',
 'owner_id':'hunt_delivered_items',
}
GAME_ROWS = {
 'account':'departures solo_admissions sect_preferences archived_characters arena_awards donation_events donation_month_baselines live_sect_selections soul_boss_mount_drops live_boss_mount_rewards tiktok_character_history stream_heart_rewards stream_fishing_catches stream_training_repairs stream_fishing_battles stream_carp_captures stream_rod_casts',
}


def clear_rows(conn, schema, groups, key):
    tables = {row[0] for row in conn.execute(f"SELECT name FROM {schema}.sqlite_master WHERE type='table'")}
    for column, names in groups.items():
        for name in names.split():
            if name in tables:
                conn.execute(f'DELETE FROM {schema}.{name} WHERE {column}=?',(key,))


def purge_due(accounts, progress, now):
    with closing(connect(accounts,progress)) as conn, conn:
        conn.execute('BEGIN IMMEDIATE')
        due = conn.execute('SELECT username,character,identity FROM pending_account_deletions WHERE purge_at<=?',(now,)).fetchall()
        for user,character,identity in due:
            link = conn.execute('SELECT username FROM character_accounts WHERE character=?',(character,)).fetchone()
            if link != (user,):
                raise ValueError('Pending deletion identity mismatch')
            clear_rows(conn,'main',USER_ROWS,user)
            clear_rows(conn,'main',CHAR_ROWS,character)
            clear_rows(conn,'main',ID_ROWS,identity)
            clear_rows(conn,'game',GAME_ROWS,character)
            clear_rows(conn,'game',{'owner':'gift_rod_pass'},identity)
            clear_rows(conn,'game',{'character_id':'donation_events donation_month_baselines tiktok_character_history'},identity)
            conn.execute('DELETE FROM game.retired_tiktok WHERE account=? AND owner=?',(character,'archive:'+identity))
            conn.execute('DELETE FROM character_accounts WHERE character=? AND username=?',(character,user))
            conn.execute('DELETE FROM accounts WHERE username=?',(user,))
            conn.execute('DELETE FROM pending_account_deletions WHERE username=?',(user,))
        return len(due)


def restore(accounts, progress, user, now):
    """Operator recovery following account ownership verification, before expiry."""
    with closing(connect(accounts,progress)) as conn, conn:
        conn.execute('BEGIN IMMEDIATE')
        row = conn.execute("""SELECT character,identity,sect,profile FROM pending_account_deletions
            WHERE username=? AND purge_at>?""",(user,now)).fetchone()
        if not row:
            return False
        character,identity,sect,profile=row
        if conn.execute('SELECT username FROM character_accounts WHERE character=?',(character,)).fetchone() != (user,):
            raise ValueError('Character link changed')
        rosters={s:json.loads(b) for s,b in conn.execute('SELECT sect,payload FROM game.saves')}
        if any(d.get('characterId')==identity or d.get('userId','').casefold()==character.casefold()
               for roster in rosters.values() for d in roster['disciples']):
            raise ValueError('Character already active')
        rosters[sect]['disciples'].append(json.loads(profile))
        conn.execute('UPDATE game.saves SET payload=? WHERE sect=?',(json.dumps(rosters[sect],ensure_ascii=False),sect))
        conn.execute('DELETE FROM game.retired_tiktok WHERE account=? AND owner=?',(character,'archive:'+identity))
        conn.execute('DELETE FROM pending_account_deletions WHERE username=?',(user,))
        return True


def start(accounts,progress):
    initialize(accounts)
    def run():
        while True:
            try:
                purge_due(accounts,progress,time.time())
            except Exception:
                logging.exception('Account deletion worker')
            time.sleep(60)
    threading.Thread(target=run,daemon=True,name='account-deletion').start()


def handle(handler,db,origin,hash_password):
    if handler.headers.get('Origin') != origin:
        return handler.reply(403,{'error':'Yêu cầu không hợp lệ.'})
    try:
        size=int(handler.headers.get('Content-Length','0'))
        if not 0 < size <= 2048:
            raise ValueError()
        data=json.loads(handler.rfile.read(size))
        if not isinstance(data,dict) or data.get('confirm') is not True:
            raise ValueError()
        password=data.get('password')
        if not isinstance(password,str) or not 8 <= len(password) <= 128:
            raise ValueError()
    except (TypeError,ValueError):
        return handler.reply(400,{'error':'Hãy xác nhận và nhập mật khẩu hiện tại.'})
    try:
        status,result=schedule(db,os.environ['SECT_PROGRESS_DB'],handler.session_token(),password,hash_password,time.time())
    except (sqlite3.Error,ValueError):
        logging.exception('Scheduling account deletion')
        return handler.reply(503,{'error':'Chưa thể lên lịch xóa. Vui lòng thử lại.'})
    return handler.reply(status,result)
