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
new={};kind={};go_for={};nid=12000000000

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

questguid=re.search(r'guid: (\w+)',Path('Assets/Cultivation/Scripts/MobileQuestBoard.cs.meta').read_text())[1]
boardid=next(k for k,d in docs.items() if d.get('MonoBehaviour',{}).get('m_Script',{}).get('guid')==questguid);board=docs[boardid]['MonoBehaviour'];detailgo=docs[board['details']['fileID']]['GameObject'];detail=detailgo['m_Component'][0]['component']['fileID']
inv=lambda n:'Assets/Resources/Mobile/UI/Inventory/'+n+'.png'
rootid=rect('Quest Interaction',0,0,0,406,780);stretch(rootid)
previous=button('Previous',rootid,inv('Button-Previous'),24,-669,84,31);page=label('Page',rootid,'1 / 1',140,-669,126,30,14,align=4);nxt=button('Next',rootid,inv('Button-Next'),298,-669,84,31)
sel=rect('Selection',rootid,8,-62,390,642,False);art(sel,color={'r':.03,'g':.09,'b':.12,'a':1},ray=True)
label('Title',sel,'Tên nhiệm vụ',18,-15,354,48,20)
vp,content=scroll('Viewport',sel,18,-75,354,490)
label('Description',content,'Mô tả nhiệm vụ',0,0,340,110,16)
label('Progress',content,'Tiến độ',0,-124,340,32,14,color=(.48,.88,.81))
label('Rewards',content,'Phần thưởng',0,-170,340,28,16)
icons=[];texts=[]
for i in range(16):
 cell=rect('Reward '+str(i),content,(i%4)*87,-210-(i//4)*84,82,78)
 icon=rect('Icon',cell,20,0,42,42);art(icon);icons.append(icon)
 texts.append(label('Name',cell,'',0,-45,82,33,10,align=1))
new[content]['RectTransform']['m_SizeDelta']['y']=554
button('Back',sel,inv('Filter-Normal'),18,-590,150,34,'Danh sách');button('Claim',sel,inv('Filter-Normal'),222,-590,150,34,'Nhận thưởng')
def componentid(rid,field):return next(c['component']['fileID'] for c in new[go_for[rid]]['GameObject']['m_Component'] if field in new[c['component']['fileID']].get('MonoBehaviour',{}))
def child(rid,name):return next(c['fileID'] for c in new[rid]['RectTransform']['m_Children'] if new[go_for[c['fileID']]]['GameObject']['m_Name']==name)
fields={'previous':componentid(previous,'m_OnClick'),'next':componentid(nxt,'m_OnClick'),'pageLabel':componentid(page,'m_Text'),'selection':go_for[sel],'selectionTitle':componentid(child(sel,'Title'),'m_Text'),'selectionDescription':componentid(child(content,'Description'),'m_Text'),'selectionProgress':componentid(child(content,'Progress'),'m_Text'),'selectionRewards':componentid(child(content,'Rewards'),'m_Text'),'selectionBack':componentid(child(sel,'Back'),'m_OnClick'),'selectionClaim':componentid(child(sel,'Claim'),'m_OnClick')}
for key,fid in fields.items():board[key]={'fileID':fid}
board['rewardIcons']=[{'fileID':componentid(r,'m_Texture')} for r in icons];board['rewardLabels']=[{'fileID':componentid(r,'m_Text')} for r in texts]
# Resize existing native rows and enable click anywhere on the mission text.
for i,entry in enumerate(board['labels']):
 textid=entry['fileID'];t=docs[textid]['MonoBehaviour'];go=t['m_GameObject']['fileID'];rid=docs[go]['GameObject']['m_Component'][0]['component']['fileID'];docs[rid]['RectTransform']['m_AnchoredPosition']['y']=-64-i*72;t['m_RaycastTarget']=1;t['m_FontData']['m_VerticalOverflow']=0
 b=copy.deepcopy(button_template);b.update(m_GameObject={'fileID':go},m_TargetGraphic={'fileID':textid},m_Interactable=1,m_OnClick={'m_PersistentCalls':{'m_Calls':[]}});bid=add(114,{'MonoBehaviour':b});docs[go]['GameObject']['m_Component'].append({'component':{'fileID':bid}})
 claimid=board['claims'][i]['fileID'];cgo=docs[claimid]['MonoBehaviour']['m_GameObject']['fileID'];crid=docs[cgo]['GameObject']['m_Component'][0]['component']['fileID'];docs[crid]['RectTransform']['m_AnchoredPosition']['y']=-72-i*72
 for fid in [textid,rid,go,crid]:blocks[indices[fid]]='--- !u!'+('224' if 'RectTransform'in docs[fid] else '1' if 'GameObject'in docs[fid] else '114')+' &'+str(fid)+'\n'+yaml.safe_dump(docs[fid],sort_keys=False,allow_unicode=True)
# Prefab contains only the new authored interaction hierarchy, not row Button components on existing objects.
rowbuttons={k for k,d in new.items() if 'MonoBehaviour' in d and d['MonoBehaviour'].get('m_GameObject',{}).get('fileID') not in new}
prefab=Path('Assets/Resources/Mobile/UI/Quests/QuestInteraction.prefab');prefab.write_text('%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'+''.join('--- !u!'+str(kind[k])+' &'+str(k)+'\n'+yaml.safe_dump(d,sort_keys=False,allow_unicode=True) for k,d in new.items() if k not in rowbuttons),encoding='utf-8');Path(str(prefab)+'.meta').write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nPrefabImporter:\n  externalObjects: {}\n',encoding='utf-8')
new[rootid]['RectTransform']['m_Father']={'fileID':detail};docs[detail]['RectTransform']['m_Children'].append({'fileID':rootid})
for fid in [detail,boardid]:blocks[indices[fid]]='--- !u!'+('224' if fid==detail else '114')+' &'+str(fid)+'\n'+yaml.safe_dump(docs[fid],sort_keys=False,allow_unicode=True)
scene.write_text(''.join(blocks)+''.join('--- !u!'+str(kind[k])+' &'+str(k)+'\n'+yaml.safe_dump(d,sort_keys=False,allow_unicode=True) for k,d in new.items()),encoding='utf-8')
print('Quest native detail installed; 16 reward icons; page controls; row click targets')
