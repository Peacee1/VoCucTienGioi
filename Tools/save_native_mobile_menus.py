from pathlib import Path
import re,json,shutil
root=Path(r'C:/Users/Admin/Ghep doi tik tok');scene=root/'Assets/Scenes/Mobile/KhuTapDich.unity';original=scene.read_text(encoding='utf-8-sig')
helpers=(root/'tools/save_native_inventory_scene.py').read_text(encoding='utf-8-sig');exec(helpers[:helpers.index("base='Assets/Resources/Mobile/UI/Inventory/'")])
s=original;seq=2200000000;nodes=[];out=[]
parts=re.split(r'(?=^--- !u!)',s,flags=re.M);parts=[b for b in parts if not(re.match(r'--- !u!\d+ &(\d+)',b) and 2200000000<int(re.match(r'--- !u!\d+ &(\d+)',b)[1])<2200100000)];s=''.join(parts);s=re.sub(r'^  - \{fileID: 2200\d+\}\n','',s,flags=re.M)
backup=root/'MigrationReports/2026-11-22-native-all-ui';backup.mkdir(exist_ok=True)
if not (backup/'KhuTapDich.before-all-ui.unity').exists():shutil.copy2(scene,backup/'KhuTapDich.before-all-ui.unity')
gold='{r: 0.85, g: 0.72, b: 0.45, a: 1}';jade='{r: 0.45, g: 0.84, b: 0.8, a: 1}';resources=root/'Assets/Resources'
def canvas(name,order):
 n=Node(name,center=True);i=uid();n.components.append(i);b=next(b for b in allblocks if b.startswith('--- !u!223 '));b=re.sub(r'^--- !u!223 &\d+',f'--- !u!223 &{i}',b)
 for k,v in [('m_GameObject',ref(n.go)),('m_SortingOrder',order),('m_Camera',ref(0))]:b=field(b,k,v)
 out.append(b)
 for kind in ['CanvasScaler','GraphicRaycaster']:
  i,b=n.comp(kind)
  if kind=='CanvasScaler':b=field(b,'m_MatchWidthOrHeight',.5)
  out.append(b)
 return n
def script(n,guid,fields=''):
 i=uid();n.components.append(i);out.append(f'--- !u!114 &{i}\nMonoBehaviour:\n  m_ObjectHideFlags: 0\n  m_GameObject: {ref(n.go)}\n  m_Enabled: 1\n  m_Script: {{fileID: 11500000, guid: {guid}, type: 3}}\n  m_Name:\n  m_EditorClassIdentifier:\n'+fields)
def art(parent,name,key,x,y,w,h):
 path=None
 for prefix in ['', 'Mobile/UI/Portraits/','Shared/Cultivation/','Shared/Cultivation/Wings/','Shared/Cultivation/Mounts/','Shared/Cultivation/Equipment/']:
  for ext in ['.png','.jpg']:
   p=resources/(prefix+key+ext)
   if p.exists():path=p.relative_to(root).as_posix();break
  if path:break
 n=Node(name,parent,x,y,w,h);n.raw(path,ray=0)
 if path:
  from PIL import Image
  iw,ih=Image.open(root/path).size;scale=min(w/iw,h/ih);n.size=(iw*scale,ih*scale);n.pos=(x+(w-n.size[0])/2,-y-(h-n.size[1])/2)
 return n
def card(parent,name,x,y,w,h):
 n=Node(name,parent,x,y,w,h);n.raw(ray=0,color='{r: 0.06, g: 0.15, b: 0.19, a: 1}');return n
def scroll(parent,height=744):
 v=Node('Viewport',parent,16,128,398,height);v.raw(color='{r: 0, g: 0, b: 0, a: 0}');mask=re.search(r'^guid: (\w+)',(root/'Library/PackageCache/com.unity.ugui@eb824e41fbc7/Runtime/UGUI/UI/Core/RectMask2D.cs.meta').read_text(),re.M)[1];script(v,mask,'  m_Padding: {x: 0, y: 0, z: 0, w: 0}\n  m_Softness: {x: 0, y: 0}\n');c=Node('Content',v,0,0,398,744)
 script(v,'1aa08ab6e0800fa44ae55d278d1423e3',f'  m_Content: {ref(c.rt)}\n  m_Horizontal: 0\n  m_Vertical: 1\n  m_MovementType: 2\n  m_Inertia: 1\n  m_DecelerationRate: 0.135\n  m_ScrollSensitivity: 24\n  m_Viewport: {ref(v.rt)}\n  m_OnValueChanged:\n    m_PersistentCalls:\n      m_Calls: []\n');return c
menus=canvas('Mobile Menus UI',19);roots=[menus]
keys=['Character','Equipment','Wings','Mounts','Relics','Titles','Outfits','Skills','Enhancement','Sect','Crystals'];labels=['Nhân Vật','Trang bị','Cánh','Tọa Kỵ','Pháp Bảo','Danh Hiệu','Ngoại Trang','Kĩ Năng','Cường Hóa','Tông Môn','Huyền Tinh']
for key,title in zip(keys,labels):
 p=Node(key,menus,stretch=True,active=0);Node('Painted Background',p,stretch=True).raw('Assets/Resources/Mobile/UI/Inventory/InventoryBackground.png');d=Node('Layout',p,w=430,h=932,center=True,scale=2.05)
 back=Node('Back Artwork',d,12,24,84,64);back.raw('Assets/Resources/Mobile/UI/Inventory/Button-Back.png',(391/1835,18/857,1065/1835,813/857),ray=0)
 hit=Node('Back',d,12,24,84,30);hit.button(hit.raw(color='{r: 0, g: 0, b: 0, a: 0}'));d.label('Title',title.upper(),100,24,310,48,22,color=gold);d.label('Feedback','',16,894,398,32,10,color=jade)
 if key!='Character':d.label('Subtitle','Linh Khê Tông',16,91,230,24,11,color=jade)
 if key=='Character':
  d.label('Name','Tên nhân vật',16,91,398,26,18,4,gold);d.label('Realm','Luyện Khí · Sơ kỳ',16,119,398,18,11,4,jade);stage=card(d,'Portrait stage',16,145,398,326)
  for name,image,x,y,w,h in [('Wing','Wing1',48,53,302,245),('Body','Mobile/Characters/LinhKhe/LinhKhe-Male-LuyenKhi',95,53,208,240),('Equipped Title','Title-ThienDuyenHoiTu',95,0,208,54)]:art(stage,name,image,x,y,w,h)
  for i,name in enumerate(['Mũ','Áo giáp','Quần giáp','Giày','Găng tay','Vũ khí']):
   n=stage.btn('Gear '+str(i),'',26 if i<3 else 316,45+i%3*79,56,56);art(n,'Icon','Gear-male-armor-1',4,3,40,36);n.label('Caption',name,2,41,44,14,9,4)
  xp=card(d,'EXP',16,481,398,19);card(xp,'Fill',0,0,80,19);xp.label('Value','EXP tiểu cảnh giới · 0,00%',0,0,398,19,9,4);d.btn('Titles','Danh hiệu',16,511,194,40);d.btn('Outfits','Ngoại trang',220,511,194,40)
  stats=card(d,'Attributes',16,563,398,184);stats.label('Title','THUỘC TÍNH',18,10,362,22,11,color=gold)
  for i,label in enumerate(['Lực chiến','ATK','HP tối đa','Tỷ lệ bạo kích','Giảm sát thương']):stats.label('Key '+str(i),label,18,39+i*26,180,22,11);stats.label('Value '+str(i),'—',202,39+i*26,178,22,17 if i==0 else 11,5,gold)
 elif key=='Skills':
  c=scroll(d,722);c.size=(398,741);data=json.loads((resources/'Mobile/UI/Skills.json').read_text(encoding='utf-8-sig'))['linhkhe']
  for i,item in enumerate(data):
   n=card(c,'Skill '+str(i),0,i*247,398,235);art(n,'Icon',item['image'],14,10,370,88);n.label('Name',item['name'],14,100,370,25,15,color=gold);n.label('Description',item['description'],14,130,370,46,11);n.label('Effect',item['effect'],14,177,370,51,10,color=jade)
 elif key=='Sect':card(d,'Info',16,128,398,200).label('Text','Linh Khê Tông\nSư phụ: Chưa có\nĐệ tử: Chưa có',16,16,366,168,16)
 else:
  d.btn('Previous','‹',255,91,36,28);d.label('Page','1 / 1',293,91,80,28,11,4);d.btn('Next','›',375,91,36,28);c=scroll(d);collection=key in ['Wings','Mounts','Relics','Titles','Outfits'];rh=250 if collection else 144;c.size=(398,rh*12)
  initial={'Wings':'Wing1','Mounts':'ThanhLong','Relics':'Relics01','Titles':'Title-ThienDuyenHoiTu','Outfits':'Outfit-DaoHoaTienY','Crystals':'GemChest-Tier1','Equipment':'Gear-male-armor-1','Enhancement':'Gear-male-armor-1'}[key]
  for i in range(12):
   n=card(c,'Row '+str(i),0,i*rh,398,rh-14);art(n,'Icon',initial,16 if collection else 10,10,366 if collection else 90,130 if collection else 100);n.label('Name',title,16 if collection else 112,145 if collection else 10,366 if collection else 274,28,16 if collection else 12,color=gold);n.label('Detail','Chưa sở hữu',16 if collection else 112,177 if collection else 40,190 if collection else 274,22 if collection else 28,11,color=jade);n.btn('Primary','Hiển thị' if collection else 'Mặc',254 if collection else 112,183 if collection else 81,128 if collection else 125,36 if collection else 34);n.btn('Secondary','Ghép',249,81,125,34)
  d.label('Empty','Chưa có vật phẩm.',16,148,398,60,14,4);d.btn('Unequip','Tháo',16,875,398,32)
home=canvas('Mobile Home UI',1);roots.append(home);safe=Node('Safe Area',home,stretch=True);dock=Node('Taskbar',safe,w=-24,h=180);dock.amin=(0,0);dock.amax=(1,0);dock.pivot=(.5,0);dock.pos=(0,20)
background=Node('Background',dock,w=0,h=140);background.amin=(0,0);background.amax=(1,0);background.pivot=(.5,0);background.pos=(0,0)
i,b=background.comp('Image');background.renderer();guid=re.search(r'^guid: (\w+)',(resources/'Mobile/UI/Taskbar/Taskbar-Background.png.meta').read_text(),re.M)[1]
for k,v in [('m_Sprite',f'{{fileID: 21300000, guid: {guid}, type: 3}}'),('m_Type',1),('m_Color','{r: 1, g: 1, b: 1, a: 0.8}'),('m_PixelsPerUnitMultiplier',4),('m_RaycastTarget',0)]:b=field(b,k,v)
out.append(b)
for i,(label,image) in enumerate(zip(['Nhân Vật','Túi Đồ','Kĩ Năng','Cường Hóa','Tông Môn','Huyền Tinh'],['Character','Inventory','Skills','Enhancement','Sect','CrystalArray'])):
 n=Node('Task '+str(i),dock,w=-8,h=-12);n.amin=(i/6,0);n.amax=((i+1)/6,1);n.pivot=(.5,.5);n.pos=(0,0);n.button(n.raw(color='{r: 1, g: 1, b: 1, a: 0}'));icon=art(n,'Icon','Mobile/UI/MenuIcons/Icon-'+image,0,0,124,124);icon.amin=icon.amax=(.5,1);icon.pivot=(.5,1);icon.pos=(0,-3);text=n.label('Label',label,0,0,0,36,24,4,gold);text.amin=(0,0);text.amax=(1,0);text.pivot=(.5,0);text.pos=(0,4);script(text,'e19747de3f5aca642ab2be37e372fb86','  m_EffectColor: {r: 0, g: 0, b: 0, a: 1}\n  m_EffectDistance: {x: 1.4, y: -1.4}\n  m_UseGraphicAlpha: 1\n')
menuGuid=re.search(r'^guid: (\w+)',(root/'Assets/Cultivation/Scripts/MobileGameMenus.cs.meta').read_text(),re.M)[1];script(home,menuGuid)
focus=canvas('Focus Return',100);roots.append(focus)
for i,b in enumerate(out):
 if b.startswith('--- !u!223 ') and f'm_GameObject: {ref(focus.go)}' in b:out[i]=field(b,'m_Enabled',0)
focus.btn('Back','‹ Trở về',20,20,140,48)
event=Node('Mobile EventSystem');roots.append(event)
for identifier in ['UnityEngine.UI::UnityEngine.EventSystems.EventSystem','Unity.InputSystem::UnityEngine.InputSystem.UI.InputSystemUIInputModule']:
 b=next(b for b in allblocks if 'm_EditorClassIdentifier: '+identifier+'\n' in b);i=uid();event.components.append(i);b=re.sub(r'^--- !u!114 &\d+',f'--- !u!114 &{i}',b);b=field(b,'m_GameObject',ref(event.go));out.append(b)
# Native hidden status label keeps connection feedback out of the visible HUD.
status=safe.label('Mobile Status','',0,0,400,50,16);status.active=0
# The avatar backing exists under the original circular mask in the saved scene.
class Existing:pass
mask=Existing();mask.rt=858044189;mask.children=[]
backing=Node('Sect Avatar Background',mask,stretch=True);i,b=backing.comp('Image');backing.renderer();b=field(b,'m_Color','{r: 0.035, g: 0.16, b: 0.34, a: 1}');b=field(b,'m_Sprite',ref(0));b=field(b,'m_RaycastTarget',0);out.append(b)
parts=re.split(r'(?=^--- !u!)',s,flags=re.M)
for i,b in enumerate(parts):
 if b.startswith('--- !u!224 &858044189\n'):parts[i]=b.replace('  m_Children:\n','  m_Children:\n  - '+ref(backing.rt)+'\n')
s=''.join(parts)
for n in nodes:
 if n.name=='Layout':script(n,"73a1238f8b464f68b01f1fbb3e82a9b7")
for n in nodes:
 comps='\n'.join('  - component: '+ref(i) for i in [n.rt]+n.components);amin=getattr(n,'amin',(.5,.5) if n.center else (0,0) if n.stretch else (0,1));amax=getattr(n,'amax',(.5,.5) if n.center else (1,1) if n.stretch else (0,1));pivot=getattr(n,'pivot',(.5,.5) if n.center else (0,1))
 out.append(f'--- !u!1 &{n.go}\nGameObject:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  serializedVersion: 6\n  m_Component:\n{comps}\n  m_Layer: 5\n  m_Name: {value(n.name)}\n  m_TagString: Untagged\n  m_IsActive: {n.active}\n--- !u!224 &{n.rt}\nRectTransform:\n  m_ObjectHideFlags: 0\n  m_GameObject: {ref(n.go)}\n  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}\n  m_LocalPosition: {{x: 0, y: 0, z: 0}}\n  m_LocalScale: {{x: {n.scale}, y: {n.scale}, z: 1}}\n  m_Children:' + ('\n'+'\n'.join('  - '+ref(c.rt) for c in n.children) if n.children else ' []')+f'\n  m_Father: {ref(n.parent.rt if n.parent else 0)}\n  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}\n  m_AnchorMin: {{x: {amin[0]}, y: {amin[1]}}}\n  m_AnchorMax: {{x: {amax[0]}, y: {amax[1]}}}\n  m_AnchoredPosition: {{x: {n.pos[0]}, y: {n.pos[1]}}}\n  m_SizeDelta: {{x: {n.size[0]}, y: {n.size[1]}}}\n  m_Pivot: {{x: {pivot[0]}, y: {pivot[1]}}}\n')
s=re.sub(r'(  m_Roots:\n)',lambda m:m[1]+''.join('  - '+ref(n.rt)+'\n' for n in roots),s,count=1);scene.write_text(s+'\n'+''.join(out),encoding='utf-8');print('Saved native mobile UI:',len(nodes),'objects; 11 pages, taskbar, focus return, event system')
