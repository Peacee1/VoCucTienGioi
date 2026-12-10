from pathlib import Path
import json,shutil,uuid,re,yaml,copy
from PIL import Image
report=Path('Tools/HomeSideIcons-20261123.json');data=json.loads(report.read_text(encoding='utf-8'));arts={}
for item in data['assets']:
 p=Path('Assets/Resources/GiaoDien/Sprites/MenuIcons')/(item['name']+'.png');shutil.copy2(item['source'],p);meta=Path(str(p)+'.meta')
 if not meta.exists():meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nTextureImporter:\n  externalObjects: {}\n  serializedVersion: 13\n  mipmaps:\n    enableMipMap: 0\n    sRGBTexture: 1\n  textureType: 0\n  textureShape: 1\n  alphaUsage: 1\n  alphaIsTransparency: 1\n  npotScale: 0\n  maxTextureSize: 1024\n  textureCompression: 0\n',encoding='utf-8')
 guid=re.search(r'^guid: (\w+)',meta.read_text(),re.M)[1];im=Image.open(p).convert('RGBA');l,t,r,b=im.getchannel('A').point(lambda x:255 if x>24 else 0).getbbox();uv={'serializedVersion':2,'x':l/im.width,'y':1-b/im.height,'width':(r-l)/im.width,'height':(b-t)/im.height};arts[item['name']]={'guid':guid,'uv':uv,'height':72*(b-t)/(r-l)};item['destination']=str(p);item['uv']=uv
report.write_text(json.dumps(data,ensure_ascii=False,indent=2),encoding='utf-8')
p=Path('Assets/Scenes/Mobile/KhuTapDich.unity');bs=re.split(r'(?=^--- !u!)',p.read_text(encoding='utf-8'),flags=re.M);ds={};ix={}
for i,b in enumerate(bs):
 m=re.match(r'--- !u!(\d+) &(\d+)(?: stripped)?\n',b)
 if m:ds[int(m[2])]=yaml.safe_load(b[m.end():]);ix[int(m[2])]=i
assert not any(d.get('GameObject',{}).get('m_Name')=='Home Side Icons' for d in ds.values())
rects={k:d['RectTransform'] for k,d in ds.items() if 'RectTransform' in d}
def name(rid):return ds.get(rects[rid].get('m_GameObject',{}).get('fileID'),{}).get('GameObject',{}).get('m_Name','')
chat=next(k for k in rects if name(k)=='Chat HUD');safe=rects[chat]['m_Father']['fileID'];scriptGuid=re.search(r'guid: (\w+)',Path('Assets/Cultivation/Scripts/MobileHomeSideIcons.cs.meta').read_text())[1];new={};kinds={};idx=9900000000
rtbase=copy.deepcopy(rects[chat]);gobase=next(copy.deepcopy(d['GameObject']) for d in ds.values() if d.get('GameObject',{}).get('m_Name')=='Settings Scene UI')
rawbase=next(copy.deepcopy(d['MonoBehaviour']) for d in ds.values() if d.get('MonoBehaviour',{}).get('m_Script',{}).get('guid')=='1344c3c82d62a2a41a3576d8abb8e3ea')
def add(kind,data):
 global idx
 idx+=1
 while idx in ds or idx in new:idx+=1
 new[idx]=data;kinds[idx]=kind;return idx

def rect(label,parent,x,y,w,h):
 go=add(1,{'GameObject':copy.deepcopy(gobase)});rt=copy.deepcopy(rtbase);rt.update(m_GameObject={'fileID':go},m_Father={'fileID':parent},m_Children=[],m_AnchorMin={'x':1,'y':0},m_AnchorMax={'x':1,'y':0},m_Pivot={'x':1,'y':0},m_AnchoredPosition={'x':x,'y':y},m_SizeDelta={'x':w,'y':h},m_LocalScale={'x':1,'y':1,'z':1});rid=add(224,{'RectTransform':rt});new[go]['GameObject'].update(m_Name=label,m_IsActive=1,m_Component=[{'component':{'fileID':rid}}],m_Layer=5)
 if parent in new:new[parent]['RectTransform']['m_Children'].append({'fileID':rid})
 return go,rid
rootgo,root=rect('Home Side Icons',safe,-8,310,72,180)
refs=[]
for label,key in [('Shop Icon','Icon-Shop'),('Mentorship Icon','Icon-Mentorship')]:
 art=arts[key];go,rid=rect(label,root,0,0,72,art['height']);refs.append(rid);cr=add(222,{'CanvasRenderer':{'m_ObjectHideFlags':0,'m_CorrespondingSourceObject':{'fileID':0},'m_PrefabInstance':{'fileID':0},'m_PrefabAsset':{'fileID':0},'m_GameObject':{'fileID':go},'m_CullTransparentMesh':1}});raw=copy.deepcopy(rawbase);raw.update(m_GameObject={'fileID':go},m_Texture={'fileID':2800000,'guid':art['guid'],'type':3},m_UVRect=art['uv'],m_Material={'fileID':0},m_Color={'r':1,'g':1,'b':1,'a':1},m_Enabled=1,m_RaycastTarget=0);rc=add(114,{'MonoBehaviour':raw});new[go]['GameObject']['m_Component'] += [{'component':{'fileID':cr}},{'component':{'fileID':rc}}]
new[refs[0]]['RectTransform']['m_AnchoredPosition']['y']=arts['Icon-Mentorship']['height']+8
new[root]['RectTransform']['m_SizeDelta']['y']=sum(a['height'] for a in arts.values())+8
mono={'m_ObjectHideFlags':0,'m_CorrespondingSourceObject':{'fileID':0},'m_PrefabInstance':{'fileID':0},'m_PrefabAsset':{'fileID':0},'m_GameObject':{'fileID':rootgo},'m_Enabled':1,'m_EditorHideFlags':0,'m_Script':{'fileID':11500000,'guid':scriptGuid,'type':3},'m_Name':'','m_EditorClassIdentifier':'Assembly-CSharp::MobileHomeSideIcons','chat':{'fileID':0},'shop':{'fileID':refs[0]},'mentorship':{'fileID':refs[1]},'designWidth':72,'gap':8,'rightPadding':8};mid=add(114,{'MonoBehaviour':mono});new[rootgo]['GameObject']['m_Component'].append({'component':{'fileID':mid}})
prefab=Path('Assets/Resources/GiaoDien/Prefabs/MenuIcons/HomeSideIcons.prefab');new[root]['RectTransform']['m_Father']={'fileID':0};prefab.write_text('%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'+''.join('--- !u!'+str(kinds[k])+' &'+str(k)+'\n'+yaml.safe_dump(d,sort_keys=False,allow_unicode=True,width=100000) for k,d in new.items()),encoding='utf-8');Path(str(prefab)+'.meta').write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nPrefabImporter:\n  externalObjects: {}\n',encoding='utf-8')
new[root]['RectTransform']['m_Father']={'fileID':safe};mono['chat']={'fileID':chat};rects[safe]['m_Children'].append({'fileID':root});bs[ix[safe]]='--- !u!224 &'+str(safe)+'\n'+yaml.safe_dump(ds[safe],sort_keys=False,allow_unicode=True,width=100000);p.write_text(''.join(bs)+''.join('--- !u!'+str(kinds[k])+' &'+str(k)+'\n'+yaml.safe_dump(d,sort_keys=False,allow_unicode=True,width=100000) for k,d in new.items()),encoding='utf-8');print('Saved both icons, native scene and prefab; authored UVs preserve original proportions')
