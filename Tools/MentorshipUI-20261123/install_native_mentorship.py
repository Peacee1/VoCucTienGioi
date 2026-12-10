from pathlib import Path
import re,yaml,json,copy,uuid
from PIL import Image
root=Path('.');scene=Path('Assets/Scenes/Mobile/KhuTapDich.unity');text=scene.read_text(encoding='utf-8');blocks=re.split(r'(?=^--- !u!)',text,flags=re.M);docs={};indices={}
for i,b in enumerate(blocks):
 m=re.match(r'--- !u!(\d+) &(\d+)(?: stripped)?\n',b)
 if m:docs[int(m[2])]=yaml.load(b[m.end():],Loader=yaml.CSafeLoader);indices[int(m[2])]=i
if any(d.get('GameObject',{}).get('m_Name')=='Mentorship Scene UI' for d in docs.values()):raise SystemExit('Mentorship already exists')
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
new={};kind={};go_for={};nid=19000000000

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

mentor=lambda n:'Assets/Resources/Mobile/UI/Mentorship/Mentorship-'+n+'.png'
inv=lambda n:'Assets/Resources/Mobile/UI/Inventory/'+n+'.png'
def ratio(path):
 im=Image.open(path).convert('RGBA');l,t,r,b=im.getchannel('A').point(lambda a:255 if a>24 else 0).getbbox();return (r-l)/(b-t)
def fitart(name,parent,path,x,y,w):
 rid=rect(name,parent,x,y,w,w/ratio(path));art(rid,path);return rid
rootid=rect('Mentorship Scene UI',0,0,0,0,0,False);stretch(rootid);c=copy.deepcopy(canvas_template);c.update(m_Enabled=1,m_RenderMode=0,m_OverrideSorting=1,m_SortingOrder=66,m_Camera={'fileID':0});comp(rootid,223,'Canvas',c);comp(rootid,114,'MonoBehaviour',copy.deepcopy(ray_template));art(rootid,color={'r':0,'g':0,'b':0,'a':.8},ray=True)
layout=rect('Layout',rootid,0,0,430,932);new[layout]['RectTransform'].update(m_AnchorMin={'x':.5,'y':.5},m_AnchorMax={'x':.5,'y':.5},m_Pivot={'x':.5,'y':.5});comp(layout,114,'MonoBehaviour',{'m_ObjectHideFlags':0,'m_CorrespondingSourceObject':{'fileID':0},'m_PrefabInstance':{'fileID':0},'m_PrefabAsset':{'fileID':0},'m_Enabled':1,'m_EditorHideFlags':0,'m_Script':{'fileID':11500000,'guid':layout_guid,'type':3},'m_Name':'','m_EditorClassIdentifier':'Assembly-CSharp::MobileUILayout'})
back=rect('Background',layout,0,0,430,932);art(back,inv('InventoryBackground'))
# Exact Back Artwork size and hit area used by other menus.
b=button('Back',layout,None,12,-24,96,44);rawid=next(c['component']['fileID'] for c in new[go_for[b]]['GameObject']['m_Component'] if 'm_Texture' in new[c['component']['fileID']].get('MonoBehaviour',{}));new[rawid]['MonoBehaviour']['m_Color']={'r':0,'g':0,'b':0,'a':0}
fitart('Artwork',b,inv('Button-Back'),0,-22.1,84)
fitart('Title',layout,mentor('Header'),112,-24,292)
label('Motto',layout,'Đồng hành tu luyện · Sư đồ đồng tâm',28,-134,374,25,13,align=4)
vp,content=scroll('Viewport',layout,16,-168,398,678)
matguid=re.search(r'guid: (\w+)',Path('Assets/Resources/Mobile/UI/Mentorship/MentorshipAvatar.mat.meta').read_text())[1]
for key,title,y in [('Master','Sư phụ',0),('Disciple','Đệ tử',-151)]:
 card=fitart(key,content,mentor('Card'),0,y,398)
 label('Role',card,title,10,-105,100,24,14,align=4)
 avatar=rect('Avatar',card,16,-14,88,88);aid=art(avatar);new[aid]['MonoBehaviour']['m_Material']={'fileID':2100000,'guid':matguid,'type':2}
 label('Name',card,'Đang tải…',117,-36,262,28,18)
 label('Sect',card,'',117,-66,262,22,13,color=(.43,.85,.81))
 label('Realm',card,'',117,-91,145,35,13)
 w=110;button('Remove',card,inv('Filter-Normal'),270,-89,w,w/ratio(inv('Filter-Normal')),'Rời sư môn' if key=='Master' else 'Giải trừ')
benefits=fitart('Benefits',content,mentor('Buff'),0,-308,398)
label('Heading',benefits,'Phúc lợi sư đồ',108,-10,272,22,15)
label('Bonus',benefits,'— EXP',108,-33,272,29,22,color=(.7,1,.7))
label('Note',content,'Mỗi quan hệ cùng tông +10% EXP · Có cả hai +20%',8,-407,382,26,12,color=(.6,.87,.79),align=4)
invite=rect('Invite',content,0,-445,398,143)
label('Heading',invite,'Kết duyên sư đồ',12,0,370,27,18)
# Native InputField components, fully authored, no runtime UI creation.
target=rect('Target',invite,12,-36,374,38);targetgraphic=art(target,color={'r':.025,'g':.075,'b':.09,'a':1},ray=True)
txt=label('Text',target,'',12,-3,350,32,14);placeholder=label('Placeholder',target,'Nhập @TikTok của đạo hữu',12,-3,350,32,14,color=(.52,.68,.68))
def mono_id(rid,key):return next(c['component']['fileID'] for c in new[go_for[rid]]['GameObject']['m_Component'] if key in new[c['component']['fileID']].get('MonoBehaviour',{}))
v=component('InputField');v.update(m_TargetGraphic={'fileID':targetgraphic},m_TextComponent={'fileID':mono_id(txt,'m_Text')},m_Placeholder={'fileID':mono_id(placeholder,'m_Text')},m_Text='',m_CharacterLimit=40,m_ContentType=0,m_InputType=0,m_KeyboardType=0,m_LineType=0,m_ReadOnly=0,m_Interactable=1,m_OnEndEdit={'m_PersistentCalls':{'m_Calls':[]}},m_OnValueChanged={'m_PersistentCalls':{'m_Calls':[]}});comp(target,114,'MonoBehaviour',v)
for name,text,x in [('Request','Bái sư',12),('Invite','Nhận đệ tử',212)]:button(name,invite,inv('Filter-Normal'),x,-90,174,174/ratio(inv('Filter-Normal')),text)
pending=rect('Pending',content,0,-600,398,360)
label('Heading',pending,'Lời mời đang chờ',12,0,370,27,18)
for i in range(3):
 row=rect('Row '+str(i),pending,12,-38-i*95,374,86,False);art(row,color={'r':.035,'g':.11,'b':.13,'a':.96})
 label('Name',row,'',10,-7,352,24,15);label('Role',row,'',10,-31,352,21,12,color=(.63,.84,.8))
 button('Accept',row,inv('Filter-Normal'),116,-55,116,116/ratio(inv('Filter-Normal')),'Chấp nhận');button('Reject',row,inv('Filter-Normal'),246,-55,116,116/ratio(inv('Filter-Normal')),'Từ chối')
button('Previous',pending,inv('Button-Previous'),12,-330,80,80/ratio(inv('Button-Previous')));label('Count',pending,'Chưa có lời mời',100,-330,198,25,13,align=4);button('Next',pending,inv('Button-Next'),306,-330,80,80/ratio(inv('Button-Next')))
label('Rules',content,'Mỗi tu sĩ có thể có 1 sư phụ và 1 đệ tử cùng lúc. Sư phụ cao hơn ít nhất một tiểu cảnh giới. Lời mời cần được chấp nhận.',12,-983,374,65,13,color=(.77,.84,.78))
new[content]['RectTransform']['m_SizeDelta']['y']=1060
button('Refresh',layout,inv('Filter-Normal'),151,-862,128,128/ratio(inv('Filter-Normal')),'Làm mới')
label('Feedback',layout,'',24,-904,382,25,12,align=4)
confirm=rect('Confirmation',layout,0,0,430,932,False);art(confirm,color={'r':0,'g':0,'b':0,'a':.88},ray=True)
label('Message',confirm,'',40,-330,350,90,19,align=4)
button('Confirm',confirm,inv('Filter-Normal'),46,-455,150,150/ratio(inv('Filter-Normal')),'Đồng ý');button('Cancel',confirm,inv('Filter-Normal'),234,-455,150,150/ratio(inv('Filter-Normal')),'Hủy')
prefab=Path('Assets/Resources/Mobile/UI/Mentorship/MentorshipPanel.prefab');prefab.write_text('%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'+''.join('--- !u!'+str(kind[k])+' &'+str(k)+'\n'+yaml.safe_dump(d,sort_keys=False,allow_unicode=True) for k,d in new.items()),encoding='utf-8');Path(str(prefab)+'.meta').write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nPrefabImporter:\n  externalObjects: {}\n')
home=next(k for k,d in docs.items() if d.get('RectTransform',{}).get('m_GameObject',{}).get('fileID') in [gid for gid,gd in docs.items() if gd.get('GameObject',{}).get('m_Name')=='Mobile Home UI'])
new[rootid]['RectTransform']['m_Father']={'fileID':home};docs[home]['RectTransform']['m_Children'].append({'fileID':rootid});blocks[indices[home]]='--- !u!224 &'+str(home)+'\n'+yaml.safe_dump(docs[home],sort_keys=False,allow_unicode=True)
gid=next(k for k,d in docs.items() if d.get('GameObject',{}).get('m_Name')=='Mentorship Icon');graphic=next(c['component']['fileID'] for c in docs[gid]['GameObject']['m_Component'] if 'm_Texture' in docs[c['component']['fileID']].get('MonoBehaviour',{}));docs[graphic]['MonoBehaviour']['m_RaycastTarget']=1;blocks[indices[graphic]]='--- !u!114 &'+str(graphic)+'\n'+yaml.safe_dump(docs[graphic],sort_keys=False,allow_unicode=True)
v=copy.deepcopy(button_template);v.update(m_GameObject={'fileID':gid},m_TargetGraphic={'fileID':graphic},m_Interactable=1,m_OnClick={'m_PersistentCalls':{'m_Calls':[]}});bid=add(114,{'MonoBehaviour':v});docs[gid]['GameObject']['m_Component'].append({'component':{'fileID':bid}});blocks[indices[gid]]='--- !u!1 &'+str(gid)+'\n'+yaml.safe_dump(docs[gid],sort_keys=False,allow_unicode=True)
scene.write_text(''.join(blocks)+''.join('--- !u!'+str(kind[k])+' &'+str(k)+'\n'+yaml.safe_dump(d,sort_keys=False,allow_unicode=True) for k,d in new.items()),encoding='utf-8')
Path('Tools/MentorshipUI-20261123/Art-Crops.json').write_text(json.dumps(art_info,indent=2),encoding='utf-8')
print('Mentorship scene and prefab authored:',len(new),'components')
