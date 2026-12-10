from pathlib import Path
import re,uuid,json
root=Path(r'C:/Users/Admin/Ghep doi tik tok');script=root/'Assets/Cultivation/Scripts/MobilePortraitMotion.cs';meta=Path(str(script)+'.meta');guid=uuid.uuid4().hex
if meta.exists():guid=re.search(r'^guid: (\w+)',meta.read_text(),re.M)[1]
else:meta.write_text('fileFormatVersion: 2\nguid: '+guid+'\n')
p=root/'Assets/Scenes/Mobile/KhuTapDich.unity';s=p.read_text(encoding='utf-8-sig');bs=re.split(r'(?=^--- !u!)',s,flags=re.M);d={int(re.match(r'--- !u!\d+ &(-?\d+)',b)[1]):b for b in bs if re.match(r'--- !u!\d+ &(-?\d+)',b)}
def go(name):return next(i for i,b in d.items() if b.startswith('--- !u!1 ') and re.search(r'm_Name: "?'+re.escape(name)+r'"?\n',b))
def rt(g):return int(re.search(r'component: \{fileID: (\d+)\}',d[g])[1])
def field(b,k,v):return re.sub(r'^(\s*'+re.escape(k)+r':)[^\n]*',lambda m:m[1]+' '+str(v),b,flags=re.M)
stage=go('Portrait stage');stage_rt=rt(stage);body=go('Body');body_rt=rt(body);components=[int(i) for i in re.findall(r'component: \{fileID: (\d+)\}',d[body])];seq=2700000000;new={};rings=[]
for index,key in enumerate(['ThoiGian','Nhat','Nguyet','Kim','Moc','Thuy','Hoa']):
 path=root/('Assets/Resources/Mobile/Characters/LawRings/LawRing-'+key+'.png');m=Path(str(path)+'.meta')
 if not m.exists():m.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nTextureImporter:\n  mipmaps:\n    enableMipMap: 0\n  alphaIsTransparency: 1\n  textureType: 0\n')
 tg=re.search(r'^guid: (\w+)',m.read_text(),re.M)[1];mapping={i:seq+j+1 for j,i in enumerate([body]+components)};seq+=len(mapping)
 for old,i in mapping.items():
  b=re.sub(r'^(--- !u!\d+ &)-?\d+',lambda m:m[1]+str(i),d[old]);b='\n'.join(re.sub(r'\{fileID: (-?\d+)\}',lambda m:'{fileID: '+str(mapping.get(int(m[1]),int(m[1])))+'}',line) if 'guid:' not in line else line for line in b.splitlines())+'\n'
  if old==body:b=field(b,'m_Name','"Law Ring '+key+'"')
  if old==body_rt:
   size=310-index*21;b=field(b,'m_AnchoredPosition',f'{{x: {199-size/2}, y: {-177+size/2}}}');b=field(b,'m_SizeDelta',f'{{x: {size}, y: {size}}}')
  if 'UnityEngine.UI.RawImage' in b:b=field(b,'m_Texture',f'{{fileID: 2800000, guid: {tg}, type: 3}}');b=field(b,'m_RaycastTarget',0)
  new[i]=b
 rings.append(mapping[body_rt])
children=re.findall(r'^  - \{fileID: (\d+)\}',d[stage_rt],re.M);d[stage_rt]=re.sub(r'  m_Children:.*?(?=  m_Father:)', '  m_Children:\n'+''.join('  - {fileID: '+str(i)+'}\n' for i in rings+[int(i) for i in children]),d[stage_rt],flags=re.S)
seq+=1;d[stage]=d[stage].replace('  m_Component:\n','  m_Component:\n  - component: {fileID: '+str(seq)+'}\n');new[seq]=f'--- !u!114 &{seq}\nMonoBehaviour:\n  m_ObjectHideFlags: 0\n  m_GameObject: {{fileID: {stage}}}\n  m_Enabled: 1\n  m_Script: {{fileID: 11500000, guid: {guid}, type: 3}}\n  floatHeight: 4\n  floatSpeed: 1.5\n  ringSpeed: 5\n'
p.write_text('%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'+''.join(d.values())+''.join(new.values()),encoding='utf-8')
p=root/'Assembly-CSharp.csproj';s=p.read_text(encoding='utf-8-sig');s=s.replace('</Project>','<ItemGroup><Compile Include="Assets/Cultivation/Scripts/MobilePortraitMotion.cs" /></ItemGroup></Project>');p.write_text(s,encoding='utf-8');print('Saved seven native portrait rings and floating motion component')
