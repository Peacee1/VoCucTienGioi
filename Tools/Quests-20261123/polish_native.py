from pathlib import Path
import re,yaml,copy
from PIL import Image
root=Path('.');rawguid='1344c3c82d62a2a41a3576d8abb8e3ea';dotguid=re.search('guid: (\\w+)',Path('Assets/Resources/Mobile/UI/MenuIcons/Notification-Dot.png.meta').read_text())[1];fitguid=re.search('guid: (\\w+)',Path('Assets/Cultivation/Scripts/MobileQuestPanelFit.cs.meta').read_text())[1]
frame=Path('Assets/Resources/Mobile/UI/Inventory/Rarity/InventorySlot-Do.png');frameguid=re.search('guid: (\\w+)',Path(str(frame)+'.meta').read_text())[1];im=Image.open(frame).convert('RGBA');l,t,r,b=im.getchannel('A').point(lambda a:255 if a>24 else 0).getbbox();uv={'serializedVersion':2,'x':l/im.width,'y':1-b/im.height,'width':(r-l)/im.width,'height':(b-t)/im.height}
for p in [Path('Assets/Scenes/Mobile/KhuTapDich.unity'),Path('Assets/Resources/Mobile/UI/Mail/MailPanel.prefab')]:
 blocks=re.split(r'(?=^--- !u!)',p.read_text(encoding='utf-8'),flags=re.M);docs={};ids={};kinds={};changed=set();new={};nid=13000000000
 for i,block in enumerate(blocks):
  m=re.match(r'--- !u!(\d+) &(\d+)\n',block)
  if m:docs[int(m[2])]=yaml.load(block[m.end():],Loader=yaml.CSafeLoader);ids[int(m[2])]=i;kinds[int(m[2])]=int(m[1])
 def add(kind,data):
  global nid
  while nid in docs or nid in new:nid+=1
  fid=nid;nid+=1;new[fid]=data;kinds[fid]=kind;return fid
 template=next(copy.deepcopy(d['MonoBehaviour']) for d in docs.values() if d.get('MonoBehaviour',{}).get('m_Script',{}).get('guid')==rawguid)
 for fid,d in list(docs.items()):
  raw=d.get('MonoBehaviour',{})
  if raw.get('m_Texture',{}).get('guid')==dotguid:raw['m_UVRect']={'serializedVersion':2,'x':378/1254,'y':384/1254,'width':487/1254,'height':492/1254};changed.add(fid)
  go=d.get('GameObject',{})
  if go.get('m_Name')=='Quest HUD':
   rid=go['m_Component'][0]['component']['fileID'];r=docs[rid]['RectTransform'];r.update(m_AnchorMin={'x':.02,'y':.82},m_AnchorMax={'x':.02,'y':.82},m_AnchoredPosition={'x':0,'y':0},m_SizeDelta={'x':168,'y':110});changed.add(rid)
   comp=copy.deepcopy(template);comp.update(m_GameObject={'fileID':fid},m_Script={'fileID':11500000,'guid':fitguid,'type':3},m_EditorClassIdentifier='Assembly-CSharp::MobileQuestPanelFit');comp={k:v for k,v in comp.items() if k in ['m_ObjectHideFlags','m_CorrespondingSourceObject','m_PrefabInstance','m_PrefabAsset','m_GameObject','m_Enabled','m_EditorHideFlags','m_Script','m_Name','m_EditorClassIdentifier']};newid=add(114,{'MonoBehaviour':comp});go['m_Component'].append({'component':{'fileID':newid}});changed.add(fid)
   for c in go['m_Component']:
    cid=c['component']['fileID'];v=docs.get(cid,{}).get('MonoBehaviour',{})
    if v.get('m_Script',{}).get('guid')==rawguid:v['m_RaycastTarget']=1;changed.add(cid)
  if not re.fullmatch(r'Gift \d+',go.get('m_Name','')):continue
  rid=go['m_Component'][0]['component']['fileID'];rect=docs[rid]['RectTransform'];icon=next(c['fileID'] for c in rect['m_Children'] if docs[docs[c['fileID']]['RectTransform']['m_GameObject']['fileID']]['GameObject']['m_Name']=='Icon')
  gid=nid;nrid=nid+1;crid=nid+2;rawid=nid+3;nid+=4
  g=copy.deepcopy(go);g.update(m_Name='Frame',m_IsActive=1,m_Component=[{'component':{'fileID':nrid}},{'component':{'fileID':crid}},{'component':{'fileID':rawid}}])
  r=copy.deepcopy(docs[icon]['RectTransform']);r.update(m_GameObject={'fileID':gid},m_Father={'fileID':rid},m_Children=[],m_AnchoredPosition={'x':16,'y':0},m_SizeDelta={'x':72,'y':72})
  raw=copy.deepcopy(template);raw.update(m_GameObject={'fileID':gid},m_Texture={'fileID':2800000,'guid':frameguid,'type':3},m_UVRect=uv,m_Color={'r':1,'g':1,'b':1,'a':1},m_Material={'fileID':0},m_RaycastTarget=0)
  new.update({gid:{'GameObject':g},nrid:{'RectTransform':r},crid:{'CanvasRenderer':{'m_ObjectHideFlags':0,'m_GameObject':{'fileID':gid},'m_CullTransparentMesh':1}},rawid:{'MonoBehaviour':raw}});kinds.update({gid:1,nrid:224,crid:222,rawid:114});rect['m_Children'].insert(0,{'fileID':nrid});changed.add(rid)
  ir=docs[icon]['RectTransform'];ir['m_AnchoredPosition']={'x':27,'y':-11};ir['m_SizeDelta']={'x':50,'y':50};changed.add(icon)
  lab=next(c['fileID'] for c in rect['m_Children'] if c['fileID'] in docs and docs[docs[c['fileID']]['RectTransform']['m_GameObject']['fileID']]['GameObject']['m_Name']=='Label');docs[lab]['RectTransform']['m_AnchoredPosition']['y']=-78;changed.add(lab)
 for fid in changed:blocks[ids[fid]]='--- !u!'+str(kinds[fid])+' &'+str(fid)+'\n'+yaml.safe_dump(docs[fid],sort_keys=False,allow_unicode=True)
 p.write_text(''.join(blocks)+''.join('--- !u!'+str(kinds[fid])+' &'+str(fid)+'\n'+yaml.safe_dump(d,sort_keys=False,allow_unicode=True) for fid,d in new.items()),encoding='utf-8');print('Updated',p.name,'mail frames / cropped badge / quest HUD')
