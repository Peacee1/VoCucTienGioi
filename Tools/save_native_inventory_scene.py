from pathlib import Path
import re,json,shutil
root=Path(r'C:/Users/Admin/Ghep doi tik tok');scene=root/'Assets/Scenes/Mobile/KhuTapDich.unity'
s=scene.read_text(encoding='utf-8-sig')
parts=re.split(r'(?=^--- !u!)',s,flags=re.M)
parts=[b for b in parts if not (re.match(r'--- !u!\d+ &(\d+)',b) and 2100000000<int(re.match(r'--- !u!\d+ &(\d+)',b)[1])<2100010000)]
s=''.join(parts);s=re.sub(r'^  - \{fileID: 2100000002\}\n','',s,flags=re.M)
shutil.copy2(scene,root/'MigrationReports/2026-11-22-resource-layout/KhuTapDich.before-native-inventory.unity')
allblocks=[]
for p in (root/'Assets/Scenes').rglob('*.unity'):allblocks+=re.split(r'(?=^--- !u!)',p.read_text(encoding='utf-8-sig'),flags=re.M)
def template(name):return next(b for b in allblocks if 'm_EditorClassIdentifier: UnityEngine.UI::UnityEngine.UI.'+name+'\n' in b)
seq=2100000000
nodes=[];out=[]
def uid():
 global seq
 seq+=1;return seq
def value(text):return json.dumps(text,ensure_ascii=False)
def field(b,k,v):return re.sub(r'^(\s*'+re.escape(k)+r':)[^\n]*',lambda m:m[1]+' '+str(v),b,flags=re.M)
def ref(i):return '{fileID: '+str(i)+'}'
def tex(asset):
 meta=root/(asset+'.meta')
 assert meta.exists(),meta
 guid=re.search(r'^guid: (\w+)',meta.read_text(),re.M)[1]
 return '{fileID: 2800000, guid: '+guid+', type: 3}'
fontmeta=root/'Assets/Resources/Shared/Cultivation/Fonts/BeVietnamPro-SemiBold.ttf.meta'
fontguid=re.search(r'^guid: (\w+)',fontmeta.read_text(),re.M)[1]
class Node:
 def __init__(self,name,parent=None,x=0,y=0,w=0,h=0,active=1,center=False,stretch=False,scale=1):
  self.go=uid();self.rt=uid();self.name=name;self.parent=parent;self.children=[];self.components=[];self.pos=(x,-y);self.size=(w,h);self.active=active;self.center=center;self.stretch=stretch;self.scale=scale
  if parent:parent.children.append(self)
  nodes.append(self)
 def comp(self,kind):
  i=uid();self.components.append(i)
  b=template(kind);b=re.sub(r'^--- !u!114 &\d+',f'--- !u!114 &{i}',b);b=field(b,'m_GameObject',ref(self.go));return i,b
 def renderer(self):
  i=uid();self.components.append(i);out.append(f'--- !u!222 &{i}\nCanvasRenderer:\n  m_ObjectHideFlags: 0\n  m_GameObject: {ref(self.go)}\n  m_CullTransparentMesh: 1\n')
 def raw(self,asset=None,uv=(0,0,1,1),ray=1,color='{r: 1, g: 1, b: 1, a: 1}'):
  self.renderer();i,b=self.comp('RawImage');b=field(b,'m_Texture',tex(asset) if asset else ref(0));b=field(b,'m_RaycastTarget',ray);b=field(b,'m_Color',color)
  b=re.sub(r'  m_UVRect:.*',f'  m_UVRect:\n    serializedVersion: 2\n    x: {uv[0]}\n    y: {uv[1]}\n    width: {uv[2]}\n    height: {uv[3]}\n',b,flags=re.S);out.append(b);return i
 def text(self,text,size=12,align=3,color='{r: 1, g: 0.94, b: 0.82, a: 1}'):
  self.renderer();i,b=self.comp('Text')
  for k,v in [('m_Font',f'{{fileID: 12800000, guid: {fontguid}, type: 3}}'),('m_Text',value(text)),('m_FontSize',size),('m_Alignment',align),('m_BestFit',0),('m_MinSize',size),('m_MaxSize',size),('m_Color',color)]:b=field(b,k,v)
  out.append(b);return i
 def button(self,graphic):
  i,b=self.comp('Button');b=field(b,'m_TargetGraphic',ref(graphic));b=field(b,'m_Transition',0);out.append(b)
 def label(self,name,text,x,y,w,h,size=12,align=3,color=None):
  n=Node(name,self,x,y,w,h);n.text(text,size,align,**({'color':color} if color else {}));return n
 def btn(self,name,text,x,y,w,h,asset=None,uv=(0,0,1,1)):
  n=Node(name,self,x,y,w,h);g=n.raw(asset,uv,color='{r: 1, g: 1, b: 1, a: 1}' if asset else '{r: 0.09, g: 0.23, b: 0.27, a: 1}');n.button(g)
  if text is not None:n.label('Label',text,3,0,w-6,h,12,4)
  return n
base='Assets/Resources/Mobile/UI/Inventory/'
canvas=Node('Inventory Scene UI',center=True)
i=uid();canvas.components.append(i)
canvasblock=next(b for b in allblocks if b.startswith('--- !u!223 '));canvasblock=re.sub(r'^--- !u!223 &\d+',f'--- !u!223 &{i}',canvasblock);canvasblock=field(canvasblock,'m_GameObject',ref(canvas.go));canvasblock=field(canvasblock,'m_SortingOrder',20);canvasblock=field(canvasblock,'m_Camera',ref(0));out.append(canvasblock)
for kind in ['CanvasScaler','GraphicRaycaster']:
 i,b=canvas.comp(kind)
 if kind=='CanvasScaler':b=field(b,'m_MatchWidthOrHeight',.5)
 out.append(b)
panel=Node('Inventory Scene Panel',canvas,active=0,stretch=True)
bg=Node('Painted Background',panel,stretch=True);bg.raw(base+'InventoryBackground.png',ray=1)
layout=Node('Inventory Layout',panel,w=430,h=932,center=True,scale=2.05)
back=Node('Back Artwork',layout,12,24,84,64);back.raw(base+'Button-Back.png',(391/1835,18/857,1065/1835,813/857),ray=0)
hit=Node('Back button hit area',layout,12,24,84,30);hit.button(hit.raw(color='{r: 0, g: 0, b: 0, a: 0}'))
gold='{r: 0.85, g: 0.72, b: 0.45, a: 1}';jade='{r: 0.45, g: 0.84, b: 0.8, a: 1}'
layout.label('Page Top','Trang 1 / 1',260,94,154,25,11,5,jade)
for i,f in enumerate(['Tất cả','Trang bị','Tiêu hao','Huyền tinh']):
 n=layout.btn('Filter '+f,f,16+i*99,130,92,32,base+('Filter-Selected.png' if i==0 else 'Filter-Normal.png'),(.045,.08,.91,.84))
layout.label('Hint','64 ô mỗi trang   ·   Vật phẩm cùng loại xếp chồng',16,176,398,22,10,color=jade)
for i in range(64):
 n=Node('Inventory slot '+str(i),layout,16+i%8*50,206+i//8*50,46,46);n.button(n.raw(base+'InventorySlot.png',(.08,.09,.82,.82)))
 icon=Node('Item Icon',n,23,21.5,38,35,active=0);icon.raw(ray=0)
 n.label('Stack','',2,31,41,13,9,5)
layout.btn('Trước',None,93,627,88,32,base+'Button-Previous.png',(.12,.18,.76,.64));layout.label('Page Bottom','1 / 1',179,627,72,32,12,4,gold);layout.btn('Sau',None,249,627,88,32,base+'Button-Next.png',(.12,.18,.76,.64))
help=Node('Bag help',layout,16,689,398,80);help.raw(ray=0,color='{r: 0.035, g: 0.1, b: 0.14, a: 1}');help.label('Help Title','Chọn vật phẩm để xem chi tiết',14,10,370,25,12,color=gold);help.label('Help Text','Dùng nhiều vật phẩm trong một lần.\nTrang bị đang mặc không chiếm ô túi đồ.',14,36,370,37,11)
layout.label('Feedback','',16,894,398,32,10,color=jade)
popup=Node('Item Popup',layout,28,250,374,380,active=0);popup.raw(color='{r: 0.035, g: 0.1, b: 0.14, a: 1}')
icon=Node('Icon',popup,52,52,64,64);icon.raw(ray=0)
popup.label('Name','',98,20,256,40,15);popup.label('Amount','',98,61,256,24);popup.label('Description','',20,100,334,70)
q=Node('Quantity',popup,128,176,90,34);graphic=q.raw(color='{r: 0.09, g: 0.23, b: 0.27, a: 1}');v=Node('Value',q,5,0,80,34);textid=v.text('1',13,4)
i,b=q.comp('InputField')
for k,val in [('m_TargetGraphic',ref(graphic)),('m_TextComponent',ref(textid)),('m_Placeholder',ref(0)),('m_ContentType',2),('m_InputType',0),('m_CharacterValidation',2),('m_Text','"1"')]:b=field(b,k,val)
out.append(b)
for name,label,x,y,w,h in [('Max','Tối đa',232,176,122,34),('Primary','Sử dụng',20,230,160,42),('Secondary','Ghép 4 → 1',194,230,160,42),('Close','Đóng',20,300,334,42)]:popup.btn(name,label,x,y,w,h)
for i,label in enumerate(['Linh Khê','Huyết Khê','Đan Khê']):popup.btn('Sect '+str(i),label,20+i*114,230,106,42)
for n in nodes:
 comps='\n'.join('  - component: '+ref(i) for i in [n.rt]+n.components)
 out.append(f'''--- !u!1 &{n.go}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
{comps}
  m_Layer: 5
  m_Name: {value(n.name)}
  m_TagString: Untagged
  m_IsActive: {n.active}
--- !u!224 &{n.rt}
RectTransform:
  m_ObjectHideFlags: 0
  m_GameObject: {ref(n.go)}
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: {n.scale}, y: {n.scale}, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children:'''+ ('\n'+'\n'.join('  - '+ref(c.rt) for c in n.children) if n.children else ' []')+f'''
  m_Father: {ref(n.parent.rt if n.parent else 0)}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
  m_AnchorMin: {{x: {0 if n.stretch else .5 if n.center else 0}, y: {0 if n.stretch else .5 if n.center else 1}}}
  m_AnchorMax: {{x: {1 if n.stretch else .5 if n.center else 0}, y: {1 if n.stretch else .5 if n.center else 1}}}
  m_AnchoredPosition: {{x: {n.pos[0]}, y: {n.pos[1]}}}
  m_SizeDelta: {{x: {n.size[0]}, y: {n.size[1]}}}
  m_Pivot: {{x: {.5 if n.center or n.name in ["Item Icon","Icon"] else 0}, y: {.5 if n.center or n.name in ["Item Icon","Icon"] else 1}}}
''')
s=re.sub(r'(  m_Roots:\n)',lambda m:m[1]+'  - '+ref(canvas.rt)+'\n',s,count=1)
s+='\n'+''.join(out)
scene.write_text(s,encoding='utf-8');pending=root/'Library/MobileInventoryScene.pending'
if pending.exists():pending.unlink()
print('Saved native inventory:',len(nodes),'objects, 64 slots and item popup')
