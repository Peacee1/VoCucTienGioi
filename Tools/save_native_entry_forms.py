from pathlib import Path
import re,json,shutil
root=Path(r'C:/Users/Admin/Ghep doi tik tok');p=root/'Assets/Scenes/Mobile/MobileEntry.unity';s=p.read_text(encoding='utf-8-sig');backup=root/'MigrationReports/2026-11-22-native-all-ui/MobileEntry.before-native-forms.unity'
if not backup.exists():shutil.copy2(p,backup)
blocks=re.split(r'(?=^--- !u!)',s,flags=re.M);d={int(re.match(r'--- !u!\d+ &(-?\d+)',b)[1]):b for b in blocks if re.match(r'--- !u!\d+ &(-?\d+)',b)};seq=2400000000
assert not any(seq<=i<seq+100000 for i in d)
def uid():
 global seq
 seq+=1;return seq
def field(b,k,v):return re.sub(r'^(\s*'+re.escape(k)+r':)[^\n]*',lambda m:m[1]+' '+str(v),b,flags=re.M)
def refs(rect):return [int(i) for i in re.findall(r'^  - \{fileID: (\d+)\}',d[rect],re.M)]
def subtree(rect):
 go=int(re.search(r'm_GameObject: \{fileID: (\d+)\}',d[rect])[1]);ids=[go]+[int(i) for i in re.findall(r'component: \{fileID: (\d+)\}',d[go])]
 for child in refs(rect):ids+=subtree(child)
 return ids
def clone(rect,parent=None):
 ids=subtree(rect);mapping={i:uid() for i in ids};result={}
 for i in ids:
  b=d[i];b=re.sub(r'^(--- !u!\d+ &)-?\d+',lambda m:m[1]+str(mapping[i]),b)
  lines=[]
  for line in b.splitlines():
   if 'guid:' not in line:line=re.sub(r'\{fileID: (-?\d+)\}',lambda m:'{fileID: '+str(mapping.get(int(m[1]),int(m[1])))+'}',line)
   lines.append(line)
  result[mapping[i]]='\n'.join(lines)+'\n'
 if parent is not None:result[mapping[rect]]=field(result[mapping[rect]],'m_Father','{fileID: '+str(parent)+'}')
 return mapping,result

def rename(result,go,name):result[go]=field(result[go],'m_Name',json.dumps(name,ensure_ascii=False))
def position(result,rt,y,w=None,h=None):
 result[rt]=field(result[rt],'m_AnchoredPosition',f'{{x: 0, y: {y}}}')
 if w is not None:result[rt]=field(result[rt],'m_SizeDelta',f'{{x: {w}, y: {h}}}')
def text(result,go,value):
 for cid in [int(i) for i in re.findall(r'component: \{fileID: (\d+)\}',result[go])]:
  if 'UnityEngine.UI.Text' in result[cid]:result[cid]=field(result[cid],'m_Text',json.dumps(value,ensure_ascii=False))
# Give saved login objects stable semantic names.
for go,name in [(1798289020,'Feedback'),(24954114,'Switcher'),(1086527737,'Form Help')]:d[go]=field(d[go],'m_Name',json.dumps(name))
reg,rd=clone(283985569);rename(rd,reg[283985568],'Register Form');rd[reg[283985568]]=field(rd[reg[283985568]],'m_IsActive',0)
position(rd,reg[1827122463],210);position(rd,reg[1107140588],80);position(rd,reg[1798289021],-260);position(rd,reg[1522006313],-350);position(rd,reg[24954115],-445);position(rd,reg[1086527738],-610,800,100)
text(rd,reg[24954114],'Đã có tài khoản? Đăng nhập');text(rd,reg[1086527737],'Tài khoản dùng chung với web. Có thể liên kết nhân vật bằng link riêng.')
rename(rd,reg[1522006312],'Button-Register')
# Swap existing native Image references to the registered panel/button sprites.
for old,new in [('Panel-Login','Panel-Register'),('Button-Login','Button-Register')]:
 meta=(root/('Assets/Resources/DangNhap/Sprites/'+new+'.png.meta')).read_text();guid=re.search(r'^guid: (\w+)',meta,re.M)[1];spriteid=re.search(r'      internalID: (-?\d+)',meta)[1]
 oldgo=1103656366 if old=='Panel-Login' else 1522006312
 for cid in [int(i) for i in re.findall(r'component: \{fileID: (\d+)\}',rd[reg[oldgo]])]:
  if 'UnityEngine.UI.Image' in rd[cid]:rd[cid]=field(rd[cid],'m_Sprite',f'{{fileID: {spriteid}, guid: {guid}, type: 3}}')
for hint,y in [('Nhập lại mật khẩu',-40),('Link liên kết nhân vật (nếu có)',-160)]:
 mapping,new=clone(1107140588,reg[283985569]);rename(new,mapping[1107140587],hint);position(new,mapping[1107140588],y)
 # Replace password placeholder, clear inherited text, and use plain text for the optional link.
 for cid,b in new.items():
  if 'UnityEngine.UI.Text' in b:
   existing=re.search(r'  m_Text: (.*)',b)
   if existing and existing[1] not in ['', '""']:new[cid]=field(b,'m_Text',json.dumps(hint,ensure_ascii=False))
  if 'UnityEngine.UI.InputField' in b and hint.startswith('Link'):
   new[cid]=field(field(b,'m_ContentType',0),'m_InputType',0);new[cid]=field(new[cid],'m_CharacterLimit',512)
 rd[reg[283985569]]=rd[reg[283985569]].replace('  m_Children:\n','  m_Children:\n  - {fileID: '+str(mapping[1107140588])+'}\n');rd.update(new)
sign,sd=clone(283985569);rename(sd,sign[283985568],'Signed In');sd[sign[283985568]]=field(sd[sign[283985568]],'m_IsActive',0)
for go in [1827122462,1107140587,1522006312,1086527737]:sd[sign[go]]=field(sd[sign[go]],'m_IsActive',0)
rename(sd,sign[1798289020],'Summary');position(sd,sign[1798289021],70,650,440);text(sd,sign[1798289020],'Đăng nhập thành công')
rename(sd,sign[24954114],'WebButton');position(sd,sign[24954115],-240);text(sd,sign[24954114],'Xem tài khoản trên web')
mapping,new=clone(24954115,sign[283985569]);rename(new,mapping[24954114],'SignOutButton');position(new,mapping[24954115],-370);text(new,mapping[24954114],'Đăng xuất');sd[sign[283985569]]=sd[sign[283985569]].replace('  m_Children:\n','  m_Children:\n  - {fileID: '+str(mapping[24954115])+'}\n');sd.update(new)
d[107922345]=d[107922345].replace('  m_Children:\n','  m_Children:\n  - {fileID: '+str(reg[283985569])+'}\n  - {fileID: '+str(sign[283985569])+'}\n')
p.write_text('%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'+''.join(d.values())+''.join(rd.values())+''.join(sd.values()),encoding='utf-8');print('Saved native login, registration and sign-in result UI')
