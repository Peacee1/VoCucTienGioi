from pathlib import Path
import re,yaml,json,copy,uuid
from PIL import Image
root=Path('.');scene=Path('Assets/Scenes/Mobile/KhuTapDich.unity');text=scene.read_text(encoding='utf-8');blocks=re.split(r'(?=^--- !u!)',text,flags=re.M);docs={};indices={}
for i,b in enumerate(blocks):
 m=re.match(r'--- !u!(\d+) &(\d+)(?: stripped)?\n',b)
 if m:docs[int(m[2])]=yaml.load(b[m.end():],Loader=yaml.CSafeLoader);indices[int(m[2])]=i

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
new={};kind={};go_for={};nid=21000000000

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

inv=lambda n:'Assets/Resources/Mobile/UI/Inventory/'+n+'.png'
cardpath='Assets/Resources/Mobile/UI/Mounts/Mount-Set-Card.png'
def aratio(path):
 im=Image.open(path).convert('RGBA');l,t,r,b=im.getchannel('A').point(lambda a:255 if a>24 else 0).getbbox();return (r-l)/(b-t)
rootid=rect('Mount Browser',0,0,0,430,932);stretch(rootid)
viewport,content=scroll('Viewport',rootid,16,-130,398,600)
sets=json.loads(Path('Assets/Resources/Mobile/UI/Mounts/MountSets.json').read_text(encoding='utf-8'))['sets']
for setinfo in sets:
 sid=setinfo['id'];card=rect('Set '+str(sid),content,0,-sid*400,398,398/aratio(cardpath));art(card,cardpath)
 label('Name',card,setinfo['name'],16,-12,366,26,18)
 label('Status',card,'Đang tải…',16,-43,230,23,12,color=(.55,.85,.77))
 button('Equip',card,inv('Filter-Normal'),260,-41,120,120/aratio(inv('Filter-Normal')),'Trang bị bộ')
 for i,member in enumerate(setinfo['members']):
  cell=button('Member '+str(i),card,None,14+(i%2)*193,-78-(i//2)*148,177,140)
  rid=next(c['component']['fileID'] for c in new[go_for[cell]]['GameObject']['m_Component'] if 'm_Texture'in new[c['component']['fileID']].get('MonoBehaviour',{}));new[rid]['MonoBehaviour']['m_Color']={'r':0,'g':0,'b':0,'a':0}
  selected=rect('Selected',cell,8,-136,161,2,False);art(selected,color={'r':1,'g':.8,'b':.35,'a':1})
  icon=rect('Icon',cell,43,0,90,90);art(icon,'Assets/Resources/Shared/Cultivation/Mounts/'+member['image']+'.png')
  label('Name',cell,member['name'],0,-95,177,23,14,align=4)
  label('Stars',cell,'Chưa sở hữu',0,-119,177,21,12,color=(.55,.6,.59),align=4)
new[content]['RectTransform']['m_SizeDelta']['y']=2000
inspector=rect('Inspector',rootid,16,-750,398,398/aratio('Assets/Resources/Mobile/UI/Skills/Skill-Card.png'));art(inspector,'Assets/Resources/Mobile/UI/Skills/Skill-Card.png')
icon=rect('Icon',inspector,16,-20,66,66);art(icon,'Assets/Resources/Shared/Cultivation/Mounts/ThanhLong.png')
label('Name',inspector,'Chọn linh thú để xem chỉ số',96,-12,284,26,17)
label('Stars',inspector,'',96,-41,284,22,13)
label('Stats',inspector,'Bấm một linh thú trong từng bộ phía trên.',96,-67,282,73,12,color=(.62,.87,.8))
prefab=Path('Assets/Resources/Mobile/UI/Mounts/MountBrowser.prefab');prefab.write_text('%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'+''.join('--- !u!'+str(kind[k])+' &'+str(k)+'\n'+yaml.safe_dump(d,sort_keys=False,allow_unicode=True) for k,d in new.items()),encoding='utf-8');Path(str(prefab)+'.meta').write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nPrefabImporter:\n  externalObjects: {}\n')
mountgo=next(k for k,d in docs.items() if d.get('GameObject',{}).get('m_Name')=='Mounts');mountrt=docs[mountgo]['GameObject']['m_Component'][0]['component']['fileID'];layout=next(c['fileID'] for c in docs[mountrt]['RectTransform']['m_Children'] if docs[docs[c['fileID']]['RectTransform']['m_GameObject']['fileID']]['GameObject']['m_Name']=='Layout')
new[rootid]['RectTransform']['m_Father']={'fileID':layout};docs[layout]['RectTransform']['m_Children'].append({'fileID':rootid});blocks[indices[layout]]='--- !u!224 &'+str(layout)+'\n'+yaml.safe_dump(docs[layout],sort_keys=False,allow_unicode=True)
for child in docs[layout]['RectTransform']['m_Children']:
 rid=child['fileID']
 if rid in new:continue
 gid=docs[rid]['RectTransform']['m_GameObject']['fileID'];g=docs[gid]['GameObject']
 if g['m_Name'] in ['Viewport','Page','Previous','Next','Empty','Unequip']:g['m_IsActive']=0;blocks[indices[gid]]='--- !u!1 &'+str(gid)+'\n'+yaml.safe_dump(docs[gid],sort_keys=False,allow_unicode=True)
scene.write_text(''.join(blocks)+''.join('--- !u!'+str(kind[k])+' &'+str(k)+'\n'+yaml.safe_dump(d,sort_keys=False,allow_unicode=True) for k,d in new.items()),encoding='utf-8')
print('Mount browser authored: 5 sets, 20 member buttons, one shared inspector')
