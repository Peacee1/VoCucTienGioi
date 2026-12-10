import sqlite3,tempfile,time
from pathlib import Path
from contextlib import closing
from mentorship import handle
with tempfile.TemporaryDirectory() as tmp:
 path=Path(tmp)/'accounts.sqlite3'
 with closing(sqlite3.connect(path)) as db,db:
  db.execute('CREATE TABLE accounts(username TEXT PRIMARY KEY)');db.execute('CREATE TABLE sessions(token TEXT,username TEXT,expires REAL)');db.execute('CREATE TABLE character_accounts(username TEXT PRIMARY KEY,character TEXT)')
  for u in ['master','middle','disciple']:
   db.execute('INSERT INTO accounts VALUES(?)',(u,));db.execute('INSERT INTO sessions VALUES(?,?,?)',(u,u,time.time()+3600));db.execute('INSERT INTO character_accounts VALUES(?,?)',(u,u))
 roster={u:('linhkhe',{'userId':u,'displayName':u,'realm':realm,'stage':0}) for u,realm in [('master',9),('middle',8),('disciple',7)]}
 code,data=handle(path,'middle',roster,'request',{'target':'@master'});assert code==200 and len(data['pending'])==1;rid=data['pending'][0]['id']
 code,data=handle(path,'master',roster,'accept',{'requestId':rid});assert code==200 and data['disciple']['account']=='middle'
 code,data=handle(path,'middle',roster,'invite',{'target':'disciple'});assert code==200;rid=data['pending'][0]['id']
 code,data=handle(path,'disciple',roster,'accept',{'requestId':rid});assert code==200
 code,data=handle(path,'middle',roster);assert code==200 and data['bonusPercent']==20 and data['master'] and data['disciple']
 assert handle(path,'disciple',roster,'accept',{'requestId':rid})[0]==409
 assert handle(path,'middle',roster,'request',{'target':'middle'})[0]==409
 assert handle(path,'none',roster)[0]==401
 code,data=handle(path,'middle',roster,'release');assert code==200 and data['disciple'] is None and data['master'] is not None and data['bonusPercent']==10
 print('PASS: request, invite, accept, replay rejection, self rejection, auth, simultaneous master/disciple +20%, release preserves master')
