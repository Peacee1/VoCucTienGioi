from pathlib import Path
import re,yaml,json,copy,uuid
from PIL import Image
root=Path('.');scene=Path('Assets/Scenes/Mobile/KhuTapDich.unity');text=scene.read_text(encoding='utf-8');blocks=re.split(r'(?=^--- !u!)',text,flags=re.M);docs={};indices={}
for i,b in enumerate(blocks):
 m=re.match(r'--- !u!(\d+) &(\d+)(?: stripped)?\n',b)
 if m:docs[int(m[2])]=yaml.safe_load(b[m.end():]);indices[int(m[2])]=i
if any(d.get('GameObject',{}).get('m_Name')=='Shop Scene UI' for d in docs.values()):raise SystemExit('Shop already authored')
rect_template=next(copy.deepcopy(d['RectTransform']) for d in docs.values() if d.get('RectTransform',{}).get('m_GameObject'))
go_template=next(copy.deepcopy(d['GameObject']) for d in docs.values() if d.get('GameObject',{}).get('m_Name')=='Settings Scene UI')
def component(kind):
 path=next(Path('Library/PackageCache/com.unity.ugui@eb824e41fbc7/Runtime/UGUI').rglob(kind+'.cs.meta'));guid=re.search(r'guid: (\w+)',path.read_text())[1]
 found=next((copy.deepcopy(d['MonoBehaviour']) for d in docs.values() if d.get('MonoBehaviour',{}).get('m_Script',{}).get('guid')==guid),None)
 if found:return found
 return {'m_ObjectHideFlags':0,'m_CorrespondingSourceObject':{'fileID':0},'m_PrefabInstance':{'fileID':0},'m_PrefabAsset':{'fileID':0},'m_Enabled':1,'m_EditorHideFlags':0,'m_Script':{'fileID':11500000,'guid':guid,'type':3},'m_Name':'','m_EditorClassIdentifier':'UnityEngine.UI::UnityEngine.UI.'+kind}

raw_template=component('RawImage');button_template=component('Button');text_template=component('Text');scroll_template=component('ScrollRect');mask_template=component('RectMask2D')
canvas_template=next(copy.deepcopy(d['Canvas']) for d in docs.values() if 'Canvas' in d)
ray_template=component('GraphicRaycaster')
font_guid=re.search(r'guid: (\w+)',Path('Assets/Resources/Shared/Cultivation/Fonts/BeVietnamPro-SemiBold.ttf.meta').read_text())[1]
layout_guid=re.search(r'guid: (\w+)',Path('Assets/Cultivation/Scripts/MobileUILayout.cs.meta').read_text())[1]
new={};kind={};go_for={};nid=10000000000

def alloc():
 global nid
 nid+=1
 while nid in docs or nid in new:nid+=1
 return nid

def add(k,data):
 fid=alloc();new[fid]=data;kind[fid]=k;return fid

def comp(rid,k,name,data):
 go=go_for[rid];data['m_GameObject']={'fileID':go};fid=add(k,{name:data});new[go]['GameObject']['m_Component'].append({'component':{'fileID':fid}});return fid

def rect(name,parent,x,y,w,h,active=True):
 go=alloc();rid=alloc();g=copy.deepcopy(go_template);g.update(m_Name=name,m_IsActive=int(active),m_Layer=5,m_Component=[{'component':{'fileID':rid}}]);new[go]={'GameObject':g};kind[go]=1
 r=copy.deepcopy(rect_template);r.update(m_GameObject={'fileID':go},m_LocalPosition={'x':0,'y':0,'z':0},m_LocalScale={'x':1,'y':1,'z':1},m_LocalRotation={'x':0,'y':0,'z':0,'w':1},m_Children=[],m_Father={'fileID':parent},m_AnchorMin={'x':0,'y':1},m_AnchorMax={'x':0,'y':1},m_Pivot={'x':0,'y':1},m_AnchoredPosition={'x':x,'y':y},m_SizeDelta={'x':w,'y':h});new[rid]={'RectTransform':r};kind[rid]=224;go_for[rid]=go
 if parent in new:new[parent]['RectTransform']['m_Children'].append({'fileID':rid})
 return rid

def stretch(rid):
 new[rid]['RectTransform'].update(m_AnchorMin={'x':0,'y':0},m_AnchorMax={'x':1,'y':1},m_Pivot={'x':.5,'y':.5},m_AnchoredPosition={'x':0,'y':0},m_SizeDelta={'x':0,'y':0})

def renderer(rid):
 comp(rid,222,'CanvasRenderer',{'m_ObjectHideFlags':0,'m_CorrespondingSourceObject':{'fileID':0},'m_PrefabInstance':{'fileID':0},'m_PrefabAsset':{'fileID':0},'m_CullTransparentMesh':1})

art_info={}
def art(rid,path=None,color=None,ray=False):
 renderer(rid);v=copy.deepcopy(raw_template);v.update(m_Enabled=1,m_Material={'fileID':0},m_RaycastTarget=int(ray),m_Color=color or {'r':1,'g':1,'b':1,'a':1},m_Texture={'fileID':0},m_UVRect={'serializedVersion':2,'x':0,'y':0,'width':1,'height':1})
 if path:
  p=Path(path);guid=re.search(r'guid: (\w+)',Path(str(p)+'.meta').read_text(encoding='utf-8'))[1];im=Image.open(p).convert('RGBA');box=im.getchannel('A').point(lambda x:255 if x>24 else 0).getbbox();l,t,r,b=box;uv={'serializedVersion':2,'x':l/im.width,'y':1-b/im.height,'width':(r-l)/im.width,'height':(b-t)/im.height};v.update(m_Texture={'fileID':2800000,'guid':guid,'type':3},m_UVRect=uv);art_info[p.stem]=uv
 return comp(rid,114,'MonoBehaviour',v)

def label(name,parent,value,x,y,w,h,size=16,color=(1,.9,.65),align=0):
 rid=rect(name,parent,x,y,w,h);renderer(rid);v=copy.deepcopy(text_template);v.update(m_Text=value,m_Enabled=1,m_Material={'fileID':0},m_RaycastTarget=0,m_Color={'r':color[0],'g':color[1],'b':color[2],'a':1});v['m_FontData'].update(m_Font={'fileID':12800000,'guid':font_guid,'type':3},m_FontSize=size,m_BestFit=0,m_Alignment=align,m_HorizontalOverflow=0,m_VerticalOverflow=1,m_RichText=0);comp(rid,114,'MonoBehaviour',v);return rid

def button(name,parent,path,x,y,w,h,text=None):
 rid=rect(name,parent,x,y,w,h);graphic=art(rid,path,ray=True);v=copy.deepcopy(button_template);v['m_TargetGraphic']={'fileID':graphic};v['m_Interactable']=1;v['m_OnClick']={'m_PersistentCalls':{'m_Calls':[]}};v['m_Navigation'].update(m_Mode=0,m_SelectOnUp={'fileID':0},m_SelectOnDown={'fileID':0},m_SelectOnLeft={'fileID':0},m_SelectOnRight={'fileID':0});comp(rid,114,'MonoBehaviour',v)
 if text is not None:label('Label',rid,text,3,-2,w-6,h-4,14,align=4)
 return rid

def scroll(name,parent,x,y,w,h):
 rid=rect(name,parent,x,y,w,h);art(rid,color={'r':0,'g':0,'b':0,'a':0},ray=True);mask=copy.deepcopy(mask_template);mask['m_Padding']={'x':0,'y':0,'z':0,'w':0};comp(rid,114,'MonoBehaviour',mask)
 content=rect('Content',rid,0,0,w,h);new[content]['RectTransform'].update(m_AnchorMin={'x':0,'y':1},m_AnchorMax={'x':1,'y':1},m_SizeDelta={'x':0,'y':h})
 v=copy.deepcopy(scroll_template);v.update(m_Content={'fileID':content},m_Horizontal=0,m_Vertical=1,m_MovementType=2,m_Elasticity=.1,m_Inertia=1,m_DecelerationRate=.135,m_ScrollSensitivity=30,m_Viewport={'fileID':rid},m_HorizontalScrollbar={'fileID':0},m_VerticalScrollbar={'fileID':0},m_OnValueChanged={'m_PersistentCalls':{'m_Calls':[]}});comp(rid,114,'MonoBehaviour',v);return rid,content

shop=lambda n:'Assets/Resources/CuaHang/Sprites/'+n+'.png'
inv=lambda n:'Assets/Resources/Mobile/UI/Inventory/'+n+'.png'
rootid=rect('Shop Scene UI',0,0,0,0,0,False);stretch(rootid)
c=copy.deepcopy(canvas_template);c.update(m_Enabled=1,m_RenderMode=0,m_OverrideSorting=1,m_SortingOrder=65,m_Camera={'fileID':0});comp(rootid,223,'Canvas',c);comp(rootid,114,'MonoBehaviour',copy.deepcopy(ray_template));art(rootid,color={'r':0,'g':0,'b':0,'a':.8},ray=True)
layout=rect('Layout',rootid,0,0,430,932);new[layout]['RectTransform'].update(m_AnchorMin={'x':.5,'y':.5},m_AnchorMax={'x':.5,'y':.5},m_Pivot={'x':.5,'y':.5})
comp(layout,114,'MonoBehaviour',{'m_ObjectHideFlags':0,'m_CorrespondingSourceObject':{'fileID':0},'m_PrefabInstance':{'fileID':0},'m_PrefabAsset':{'fileID':0},'m_Enabled':1,'m_EditorHideFlags':0,'m_Script':{'fileID':11500000,'guid':layout_guid,'type':3},'m_Name':'','m_EditorClassIdentifier':'Assembly-CSharp::MobileUILayout'})
bg=rect('Background',layout,0,0,430,932);art(bg,inv('InventoryBackground'))
button('Back',layout,inv('Button-Back'),16,-22,94,65)
title=rect('Title',layout,116,-46,290,52.72);art(title,shop('Shop-Title'))
tabs=rect('Tabs',layout,0,0,430,0)
for i,name in enumerate(['Tiền đồng','Linh thạch','Cống hiến','Vinh dự']):button('Tab '+str(i),tabs,shop('Shop-Tab-Normal'),16+i*101.5,-137,93.5,25.4,name)
icon=rect('Currency Icon',layout,22,-183,26,26);art(icon,shop('Currency-Copper'))
label('Balance',layout,'Tiền đồng: —',56,-184,260,28,16)
button('Refresh',layout,shop('Shop-Tab-Normal'),318,-183,92,25,'Làm mới')
vp,content=scroll('Viewport',layout,16,-230,398,575)
for i in range(12):
 r=button('Item '+str(i),content,shop('Shop-Item-Card'),8+(i%3)*128,-(i//3)*145,120,121.7)
 icon=rect('Icon',r,35,-7,50,50);art(icon)
 label('Name',r,'',6,-59,108,31,12,align=1)
 coin=rect('Coin',r,14,-96,12,12);art(coin,shop('Currency-Copper'))
 label('Price',r,'',29,-92,86,22,12,align=4)
 label('Remaining',r,'',0,-125,120,18,10,align=1)
new[content]['RectTransform']['m_SizeDelta']['y']=580
label('Unavailable',layout,'',40,-812,350,42,14,align=1)
label('Hint',layout,'Chọn vật phẩm để xem chi tiết',25,-857,380,23,13,align=1)
label('Feedback',layout,'',25,-881,380,44,13,color=(.96,.78,.46),align=1)
purchase=rect('Purchase',layout,0,0,430,932,False);art(purchase,color={'r':0,'g':0,'b':0,'a':.78},ray=True)
dialog=rect('Dialog',purchase,39,-275,352,357);art(dialog,shop('Shop-Item-Card'),ray=True)
icon=rect('Icon',dialog,20,-22,60,60);art(icon)
label('Name',dialog,'',92,-23,235,50,18)
label('Description',dialog,'',24,-97,304,72,15)
label('Limit',dialog,'',24,-172,304,26,13)
button('Minus',dialog,shop('Shop-Tab-Normal'),24,-207,40,29,'−')
label('Quantity',dialog,'1',72,-207,55,29,18,align=4)
button('Plus',dialog,shop('Shop-Tab-Normal'),135,-207,40,29,'+')
button('Maximum',dialog,shop('Shop-Tab-Normal'),204,-207,124,29,'Tối đa')
label('Total',dialog,'',24,-250,304,28,17,align=4)
button('Confirm',dialog,shop('Shop-Tab-Normal'),24,-304,140,33,'Mua')
button('Cancel',dialog,shop('Shop-Tab-Normal'),188,-304,140,33,'Đóng')
prefab=Path('Assets/Resources/CuaHang/Prefabs/ShopPanel.prefab');prefab.write_text('%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'+''.join('--- !u!'+str(kind[k])+' &'+str(k)+'\n'+yaml.safe_dump(d,sort_keys=False,allow_unicode=True,width=100000) for k,d in new.items()),encoding='utf-8')
Path(str(prefab)+'.meta').write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nPrefabImporter:\n  externalObjects: {}\n',encoding='utf-8')
home=next(k for k,d in docs.items() if d.get('RectTransform',{}).get('m_GameObject',{}).get('fileID') in [gid for gid,gd in docs.items() if gd.get('GameObject',{}).get('m_Name')=='Mobile Home UI'])
new[rootid]['RectTransform']['m_Father']={'fileID':home};docs[home]['RectTransform']['m_Children'].append({'fileID':rootid});blocks[indices[home]]='--- !u!224 &'+str(home)+'\n'+yaml.safe_dump(docs[home],sort_keys=False,allow_unicode=True,width=100000)
gid=next(gid for gid,d in docs.items() if d.get('GameObject',{}).get('m_Name')=='Shop Icon');rid=next(k for k,d in docs.items() if d.get('RectTransform',{}).get('m_GameObject',{}).get('fileID')==gid)
graphic=next(k for k,d in docs.items() if d.get('MonoBehaviour',{}).get('m_GameObject',{}).get('fileID')==gid)
docs[graphic]['MonoBehaviour']['m_RaycastTarget']=1;blocks[indices[graphic]]='--- !u!114 &'+str(graphic)+'\n'+yaml.safe_dump(docs[graphic],sort_keys=False)
v=copy.deepcopy(button_template);v.update(m_GameObject={'fileID':gid},m_TargetGraphic={'fileID':graphic},m_Interactable=1,m_OnClick={'m_PersistentCalls':{'m_Calls':[]}});fid=add(114,{'MonoBehaviour':v});docs[gid]['GameObject']['m_Component'].append({'component':{'fileID':fid}});blocks[indices[gid]]='--- !u!1 &'+str(gid)+'\n'+yaml.safe_dump(docs[gid],sort_keys=False,allow_unicode=True)
scene.write_text(''.join(blocks)+''.join('--- !u!'+str(kind[k])+' &'+str(k)+'\n'+yaml.safe_dump(d,sort_keys=False,allow_unicode=True,width=100000) for k,d in new.items()),encoding='utf-8')
print('SHOP_NATIVE_SAVED',len(new),'components')
