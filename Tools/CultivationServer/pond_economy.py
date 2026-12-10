"""Rod progression and authenticated mobile lake catches."""
import json
import secrets
import sqlite3
import time
import uuid
from contextlib import closing
from offline_training import settle, mobile_advance, stage_limit, at_cultivation_cap

RODS = (
    ('Cần Gỗ', 0), ('Cần Thanh Trúc', 150000), ('Cần Hàn Ngọc', 400000),
    ('Cần Tử Lôi', 900000), ('Cần Thiên Long', 1800000),
)
DAILY_CAST_LIMIT = 20
VIETNAM_OFFSET = 7 * 3600
HOURS = (1,5,10,24)
FISH_CHANCES = (
    (65,20,10,5),
    (57,23,13,7),
    (50,26,15,9),
    (43,28,18,11),
    (36,31,20,13),
)

def catch_tier(level, roll):
    threshold = 0
    for tier, chance in enumerate(FISH_CHANCES[level-1], 1):
        threshold += chance
        if roll < threshold:
            return tier
    raise ValueError("Invalid fish roll")
COINS = {'copper500k':(5,500000),'copper1200k':(10,1200000),'copper3000k':(20,3000000)}

def rod_level(db, identity):
    db.execute('CREATE TABLE IF NOT EXISTS fishing_rods(character TEXT PRIMARY KEY, level INTEGER NOT NULL)')
    row=db.execute('SELECT level FROM fishing_rods WHERE character=?',(identity,)).fetchone()
    return row[0] if row else 1

def bite_window(level):
    minimum = 60 - 6 * (level - 1)
    return minimum, minimum * 2

def rod_products(level):
    return [dict(id=f'fishingRod{n}',name=RODS[n-1][0],description=f'Cần cấp {n}. Tăng cơ hội câu cá hiếm. Cá cắn sau {bite_window(n)[0]}–{bite_window(n)[1]} giây. Tự trang bị sau khi mua.',unit='cần',image='Mobile/UI/Shop/FishingRod'+str(n),hours=0,price=RODS[n-1][1],weeklyLimit=1,remaining=int(n==level+1))
            for n in range(max(2,level), min(5,level+1)+1)]

def handle(path,progress,token,payload):
    try:
        op=payload['action']
        run=uuid.UUID(hex=payload['run']).hex if op in ('cast','catch') else None
        if op not in ('cast','catch','rods','equip'): raise ValueError()
    except (ValueError,TypeError,KeyError,AttributeError):
        return 400,dict(error='Lượt câu không hợp lệ.')
    with closing(sqlite3.connect(path,timeout=12)) as db,db:
        db.execute('ATTACH DATABASE ? AS game',(str(progress),))
        db.execute('BEGIN IMMEDIATE')
        now=time.time()
        row=db.execute('SELECT c.character,s.username FROM sessions s JOIN character_accounts c ON s.username=c.username WHERE s.token=? AND s.expires>?',(token,now)).fetchone()
        if not row:return 403,dict(error='Hãy đăng nhập trước khi câu cá.')
        for sect,raw in db.execute('SELECT sect,payload FROM game.saves'):
            save=json.loads(raw)
            p=next((p for p in save.get('disciples',[]) if p['userId'].casefold()==row[0].casefold()),None)
            if p:break
        else:return 404,dict(error='Chưa tìm thấy tu sĩ.')
        identity=p.get('characterId') or row[0].casefold()
        unlocked=rod_level(db,identity)
        db.execute('CREATE TABLE IF NOT EXISTS pond_selected_rod(character TEXT PRIMARY KEY, rod INTEGER NOT NULL, unlocked INTEGER NOT NULL)')
        choice=db.execute('SELECT rod,unlocked FROM pond_selected_rod WHERE character=?',(identity,)).fetchone()
        selected=choice[0] if choice and choice[1]==unlocked else unlocked
        day = int((now + VIETNAM_OFFSET) // 86400)
        db.execute('CREATE TABLE IF NOT EXISTS pond_daily_casts(username TEXT NOT NULL, day INTEGER NOT NULL, run TEXT NOT NULL, PRIMARY KEY(username,day,run))')
        account = row[1]
        # Keep only the current day for this account. The active cast survives midnight.
        db.execute('DELETE FROM pond_daily_casts WHERE username=? AND day<?',(account,day))
        used = db.execute('SELECT COUNT(*) FROM pond_daily_casts WHERE username=? AND day=?',(account,day)).fetchone()[0]
        quota = dict(dailyLimit=DAILY_CAST_LIMIT,remaining=max(0, DAILY_CAST_LIMIT-used),
                     resetsAt=(day+1)*86400-VIETNAM_OFFSET)
        if op=='equip':
            selected=payload.get('rod')
            if type(selected) is not int or not 1<=selected<=unlocked:
                return 409,dict(error='Bạn chưa sở hữu cần này.')
            db.execute('INSERT OR REPLACE INTO pond_selected_rod VALUES(?,?,?)',(identity,selected,unlocked))
        if op in ('equip','rods'):
            return 200,dict(rod=selected,unlocked=unlocked,rodName=RODS[selected-1][0],**quota)
        db.execute('CREATE TABLE IF NOT EXISTS pond_casts(character TEXT PRIMARY KEY,run TEXT NOT NULL,bite REAL NOT NULL,rod INTEGER NOT NULL,tier INTEGER NOT NULL DEFAULT 0)')
        cast=db.execute('SELECT run,bite,rod,tier FROM pond_casts WHERE character=?',(identity,)).fetchone()
        if op=='cast':
            if not cast or cast[0]!=run:
                if used >= DAILY_CAST_LIMIT:
                    return 409,dict(error='Đã hết 20 lượt câu hôm nay. Lượt mới bắt đầu lúc 0h.',**quota)
                if db.execute('SELECT 1 FROM pond_daily_casts WHERE username=? AND day=? AND run=?',(account,day,run)).fetchone():
                    return 409,dict(error='Lượt câu đã kết thúc.',**quota)
                from gift_rod_pass import use
                level=use(db,identity,'pond:'+run,selected,'game')
                minimum, maximum = bite_window(level)
                bite = now + minimum + secrets.randbelow((maximum - minimum) * 1000 + 1) / 1000
                db.execute('INSERT OR REPLACE INTO pond_casts VALUES(?,?,?,?,0)',(identity,run,bite,level))
                db.execute('INSERT INTO pond_daily_casts VALUES(?,?,?)',(account,day,run))
                quota['remaining'] -= 1
            else:_,bite,level,_=cast
            return 200,dict(rod=level,rodName=RODS[level-1][0],wait=max(0,bite-now),**quota)
        if not cast or cast[0]!=run:return 409,dict(error='Lượt câu đã kết thúc.')
        _,bite,level,tier=cast
        if not tier:
            if now<bite or now>bite+5:return 409,dict(error='Chưa đúng nhịp giật cần hoặc cá đã tuột.')
            tier=catch_tier(level,secrets.randbelow(100))
            settle(p)
            grant_training(p,HOURS[tier-1]*3600)
            db.execute('UPDATE game.saves SET payload=? WHERE sect=?',(json.dumps(save,allow_nan=False),sect))
            db.execute('UPDATE pond_casts SET tier=? WHERE character=?',(tier,identity))
        return 200,dict(tier=tier,hours=HOURS[tier-1],rod=level,**quota)

def grant_training(p,seconds):
    while seconds > 1e-7 and not at_cultivation_cap(p):
        realm,stage=p['realm'],p['stage']
        cost=stage_limit(realm,stage)
        rate=(3 if p.get('innerSect') else 1)*(.2 if realm>=5 else 1)
        need=max(0,cost-p.get('cultivation',0))
        seconds_to_stage=need/rate
        used=min(seconds,seconds_to_stage)
        # Dividing and multiplying by rate can round a full stage just below its cost.
        amount=need+1e-6 if seconds>=seconds_to_stage else seconds*rate
        earned=mobile_advance(p,amount)
        p['offlineGiftXp']=p.get('offlineGiftXp',0)+earned
        seconds-=used
        if (realm,stage)==(p['realm'],p['stage']):break
