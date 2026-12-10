from pathlib import Path
import re,yaml,json,copy,uuid
from PIL import Image
root=Path('.');scene=Path('Assets/Scenes/Mobile/KhuTapDich.unity');text=scene.read_text(encoding='utf-8');blocks=re.split(r'(?=^--- !u!)',text,flags=re.M);docs={};indices={}
for i,b in enumerate(blocks):
 m=re.match(r'--- !u!(\d+) &(\d+)(?: stripped)?\n',b)
 if m:docs[int(m[2])]=yaml.safe_load(b[m.end():]);indices[int(m[2])]=i
if any(d.get('GameObject',{}).get('m_Name')=='Mail Scene UI' for d in docs.values()):raise SystemExit('Mail scene already authored; refusing to duplicate')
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
new={};kind={};go_for={};nid=9800000000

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

mail=lambda n:'Assets/Resources/Mobile/UI/Mail/'+n+'.png'
inv=lambda n:'Assets/Resources/Mobile/UI/Inventory/'+n+'.png'
rootid=rect('Mail Scene UI',0,0,0,0,0,False);stretch(rootid);c=copy.deepcopy(canvas_template);c.update(m_Enabled=1,m_RenderMode=0,m_OverrideSorting=1,m_SortingOrder=70,m_Camera={'fileID':0});comp(rootid,223,'Canvas',c);comp(rootid,114,'MonoBehaviour',copy.deepcopy(ray_template));art(rootid,color={'r':0,'g':0,'b':0,'a':.62},ray=True)
layout=rect('Layout',rootid,0,0,430,932);new[layout]['RectTransform'].update(m_AnchorMin={'x':.5,'y':.5},m_AnchorMax={'x':.5,'y':.5},m_Pivot={'x':.5,'y':.5});v={'m_ObjectHideFlags':0,'m_CorrespondingSourceObject':{'fileID':0},'m_PrefabInstance':{'fileID':0},'m_PrefabAsset':{'fileID':0},'m_Enabled':1,'m_EditorHideFlags':0,'m_Script':{'fileID':11500000,'guid':layout_guid,'type':3},'m_Name':'','m_EditorClassIdentifier':'Assembly-CSharp::MobileUILayout'};comp(layout,114,'MonoBehaviour',v)
panel=rect('Background',layout,16,-70,398,792);art(panel,mail('Mail-Panel'))
title=rect('Title',layout,54,-56.76,322,48.48);art(title,mail('Mail-Title'))
button('Close',layout,'Assets/Resources/Mobile/UI/Settings/Settings-Close.png',375,-68,34,34)
inbox=rect('Inbox',layout,0,0,0,0);stretch(inbox);label('Count',inbox,'Hộp thư của bạn',40,-118,350,23,14,color=(.66,.87,.84))
viewport,content=scroll('Viewport',inbox,38,-150,354,550)
for i in range(10):
 row=button('Row '+str(i),content,mail('Mail-Row-Unread'),0,-i*110,354,100);new[go_for[row]]['GameObject']['m_IsActive']=int(i<3)
 icon=rect('Envelope',row,14,-19,60,60);art(icon,mail('Mail-Envelope-Unread'))
 dot=rect('Unread',row,62,-15,13,13);art(dot,'Assets/Resources/Mobile/UI/MenuIcons/Notification-Dot.png')
 label('Title',row,'Tiêu đề thư',84,-17,248,40,17)
 label('Attachment',row,'',84,-59,144,22,12,color=(.73,.91,.80))
 label('Time',row,'',220,-71,116,20,12,align=5)
new[content]['RectTransform']['m_SizeDelta']['y']=550
button('Previous',inbox,inv('Button-Previous'),48,-710,72,27);label('Page',inbox,'1 / 1',150,-710,130,27,14,align=4);button('Next',inbox,inv('Button-Next'),310,-710,72,27)
button('Claim All',inbox,mail('Mail-Claim-All'),48,-755,148,34);button('Delete Read',inbox,mail('Mail-Delete-Read'),234,-755,148,34)
div=rect('Divider',layout,40,-742,350,2);art(div,mail('Mail-Divider'))
reading=rect('Reading',layout,0,0,0,0,False);stretch(reading);vp,detail=scroll('Viewport',reading,40,-145,350,552)
label('Title',detail,'Tiêu đề thư',8,-8,334,50,20);label('Meta',detail,'Người gửi · Thời gian',8,-64,334,26,13,color=(.63,.84,.83));label('Body',detail,'Nội dung thư',8,-104,334,120,16,color=(.93,.91,.82))
for i in range(96):
 cell=rect('Gift '+str(i),detail,8+(i%3)*112,-244-(i//3)*116,104,108,False)
 icon=rect('Icon',cell,22,-2,60,60);art(icon)
 label('Label',cell,'Vật phẩm ×1',0,-65,104,42,11,align=1)
filterpath=inv('Filter-Normal')
button('Back',reading,filterpath,40,-723,106,35,'Danh sách');button('Claim',reading,filterpath,162,-723,106,35,'Nhận quà');button('Delete',reading,filterpath,284,-723,106,35,'Xóa thư')
button('Accept',reading,filterpath,88,-773,112,34,'Chấp nhận');button('Reject',reading,filterpath,230,-773,112,34,'Từ chối')
label('Status',layout,'',40,-808,350,44,13,color=(.95,.81,.48),align=1)
# Save native prefab before parenting root into the scene.
prefab=Path('Assets/Resources/Mobile/UI/Mail/MailPanel.prefab');prefab.write_text('%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'+''.join('--- !u!'+str(kind[k])+' &'+str(k)+'\n'+yaml.safe_dump(d,sort_keys=False,allow_unicode=True,width=100000) for k,d in new.items()),encoding='utf-8')
Path(str(prefab)+'.meta').write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nPrefabImporter:\n  externalObjects: {}\n',encoding='utf-8')
home=next(k for k,d in docs.items() if d.get('RectTransform',{}).get('m_GameObject',{}).get('fileID') in [gid for gid,gd in docs.items() if gd.get('GameObject',{}).get('m_Name')=='Mobile Home UI'])
new[rootid]['RectTransform']['m_Father']={'fileID':home};docs[home]['RectTransform']['m_Children'].append({'fileID':rootid});blocks[indices[home]]='--- !u!224 &'+str(home)+'\n'+yaml.safe_dump(docs[home],sort_keys=False,allow_unicode=True,width=100000)
# Pre-authored unread dot on the existing home button.
mailbutton=next((k for k,d in docs.items() if d.get('RectTransform',{}).get('m_GameObject',{}).get('fileID') in [gid for gid,gd in docs.items() if gd.get('GameObject',{}).get('m_Name')=='Mail Button']),None)
if mailbutton:
 badge=rect('Unread Badge',0,0,0,20,20,False);new[badge]['RectTransform'].update(m_Father={'fileID':mailbutton},m_AnchorMin={'x':.7,'y':.82},m_AnchorMax={'x':.7,'y':.82},m_Pivot={'x':.5,'y':.5});art(badge,'Assets/Resources/Mobile/UI/MenuIcons/Notification-Dot.png');docs[mailbutton]['RectTransform']['m_Children'].append({'fileID':badge});blocks[indices[mailbutton]]='--- !u!224 &'+str(mailbutton)+'\n'+yaml.safe_dump(docs[mailbutton],sort_keys=False,allow_unicode=True,width=100000)
scene.write_text(''.join(blocks)+''.join('--- !u!'+str(kind[k])+' &'+str(k)+'\n'+yaml.safe_dump(d,sort_keys=False,allow_unicode=True,width=100000) for k,d in new.items()),encoding='utf-8')
Path('Tools/MailUI-Props-20261123/art-crops.json').write_text(json.dumps(art_info,indent=2),encoding='utf-8')
print('Authored native mailbox:',len(new),'objects/components; 10 mail rows and 96 attachment cells; scene and prefab saved')
