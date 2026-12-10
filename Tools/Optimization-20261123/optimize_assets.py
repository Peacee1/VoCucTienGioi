"""Deterministic, reversible mobile asset optimization. Dry run is the default.

Original source pixels are never re-encoded. Run --apply only with the Unity
Editor stopped (or auto-refresh disabled), then refresh/import through Unity.
Archive and backup MUST be outside Assets. A fresh preflight is generated for
each run so GUID replacements do not overwrite concurrent code edits.
"""
from __future__ import annotations
import argparse, collections, hashlib, json, math, re, shutil, sys
from pathlib import Path
from PIL import Image
import yaml

TEXT_EXTENSIONS = {'.unity','.prefab','.asset','.mat','.controller','.overridecontroller',
                   '.anim','.playable','.spriteatlas','.spriteatlasv2','.cs','.json',
                   '.shader','.cginc','.txt','.xml','.uss','.uxml','.meta'}
GUID_PATTERN = re.compile(r'guid: ([0-9a-f]{32})')
ROOT = Path(__file__).resolve().parent
SETTINGS_CPU_TEXTURES={'Settings-Checkbox-Unchecked','Settings-Knob','Settings-Logout','Settings-Redeem'}
SETTINGS_UV_METHOD=' static Rect UV(Texture2D t){if(!t)return new Rect(0,0,1,1);var path=AssetDatabase.GetAssetPath(t);if(string.IsNullOrEmpty(path)||!File.Exists(path))return new Rect(0,0,1,1);var source=new Texture2D(2,2,TextureFormat.RGBA32,false);try{if(!source.LoadImage(File.ReadAllBytes(path)))return new Rect(0,0,1,1);var p=source.GetPixels32();int l=source.width,r=0,b=source.height,top=0;for(int y=0;y<source.height;y++)for(int x=0;x<source.width;x++)if(p[y*source.width+x].a>24){l=Mathf.Min(l,x);r=Mathf.Max(r,x);b=Mathf.Min(b,y);top=Mathf.Max(top,y);}return r>=l&&top>=b?new Rect(l/(float)source.width,b/(float)source.height,(r-l+1f)/source.width,(top-b+1f)/source.height):new Rect(0,0,1,1);}finally{Object.DestroyImmediate(source);}}'
SETTINGS_TEX_METHOD=' static Texture2D Tex(string n){return AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Mobile/UI/Settings/"+n+".png");}'

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def read_text(path):
    try:
        data=path.read_bytes()
        if b'\0' in data: return None
        return data.decode('utf-8-sig').replace('\r\n','\n')
    except (UnicodeError,OSError): return None

def meta(path):
    return yaml.safe_load(Path(str(path)+'.meta').read_text(encoding='utf-8-sig'))

def guid(path):
    return meta(path)['guid']

def rel(path,project): return path.relative_to(project).as_posix()

def platform_block(text, target):
    blocks=re.finditer(r'^  - serializedVersion: \d+\n(?:^    .*\n)*',text,re.M)
    return next((m for m in blocks if re.search(r'^    buildTarget: '+re.escape(target)+r'$',m.group(),re.M)),None)

def set_scalar(text,key,value,indent=2):
    # A literal indentation avoids replacing nested sprite-sheet fields.
    pattern=r'^'+' '*indent+re.escape(key)+r': .*?$'
    if not re.search(pattern,text,re.M): raise ValueError('Missing importer field '+key)
    return re.sub(pattern,' '*indent+key+': '+str(value),text,count=1,flags=re.M)

def patch_ios(text,max_size):
    block=platform_block(text,'iOS')
    if block:
        value=block.group()
        for k,v in [('maxTextureSize',max_size),('textureFormat',48),('textureCompression',1),('compressionQuality',100),('overridden',1)]:
            value=set_scalar(value,k,v,4)
        return text[:block.start()]+value+text[block.end():]
    value=('  - serializedVersion: 4\n    buildTarget: iOS\n'
           f'    maxTextureSize: {max_size}\n    resizeAlgorithm: 0\n'
           '    textureFormat: 48\n    textureCompression: 1\n    compressionQuality: 100\n'
           '    crunchedCompression: 0\n    allowsAlphaSplitting: 0\n    overridden: 1\n'
           '    ignorePlatformSupport: 0\n    androidETC2FallbackOverride: 0\n'
           '    forceMaximumCompressionQuality_BC6H_BC7: 0\n')
    if '  platformSettings:' not in text:
        return text.rstrip()+'\n  platformSettings:\n'+value
    pos=text.find('  spriteSheet:')
    if pos<0:pos=len(text)
    return text[:pos]+value+text[pos:]

def invalid_rects(importer,size):
    if importer.get('spriteMode')!=2: return []
    w,h=size
    return [s for s in importer.get('spriteSheet',{}).get('sprites',[]) if (
        s['rect']['x']<0 or s['rect']['y']<0 or s['rect']['width']<=0 or s['rect']['height']<=0 or
        s['rect']['x']+s['rect']['width']>w or s['rect']['y']+s['rect']['height']>h)]

def imported_dimensions(size,limit):
    w,h=size
    if max(w,h)<=limit:return w,h
    return max(1,round(w*limit/max(w,h))),max(1,round(h*limit/max(w,h)))

def astc_base(size,limit):
    w,h=imported_dimensions(size,limit)
    return math.ceil(w/4)*math.ceil(h/4)*16

def prepare(project):
    assets=project/'Assets'
    sources={p:read_text(p) for p in assets.rglob('*') if p.is_file() and p.suffix.lower() in TEXT_EXTENSIONS}
    sources={p:t for p,t in sources.items() if t is not None}
    refmap=collections.defaultdict(list)
    for p,t in sources.items():
        for g in set(GUID_PATTERN.findall(t)):
            # The GUID declaration in its own .meta is identity, not a consumer.
            if p.suffix=='.meta' and re.search(r'^guid: '+g+r'$',t,re.M): continue
            refmap[g].append(p)
    def subasset_refs(g):
        result=[]
        for consumer in refmap.get(g,[]):
            for match in re.finditer(r'\{fileID: (-?\d+), guid: '+g+r', type: \d+\}',sources[consumer]):
                if int(match.group(1)) not in (0,2800000):
                    result.append((rel(consumer,project),int(match.group(1))))
        return result
    portraits=assets/'Resources/Mobile/UI/Portraits'
    equipment=assets/'Resources/Shared/Cultivation/Equipment'
    archives=[];remaps={};exclusions=[]
    for old in sorted(portraits.glob('Gear-*.png')):
        keep=equipment/old.name
        if not keep.is_file() or digest(old)!=digest(keep):
            exclusions.append({'path':rel(old,project),'reason':'No byte-identical canonical equipment source'})
            continue
        om,km=meta(old),meta(keep)
        if subasset_refs(om['guid']):
            exclusions.append({'path':rel(old,project),'reason':'Sprite subasset consumer requires explicit fileID mapping','consumers':subasset_refs(om['guid'])})
            continue
        oldg,newg=om['guid'],km['guid'];remaps[oldg]=newg
        archives.append({'path':rel(old,project),'canonical':rel(keep,project),'oldGuid':oldg,'canonicalGuid':newg,
                         'sha256':digest(old),'bytes':old.stat().st_size,'reason':'Byte-identical equipment duplicate',
                         'referenceFiles':[rel(p,project) for p in refmap.get(oldg,[])]})

    # Known obsolete video has no code/string consumer nor serialized reference.
    video=assets/'Resources/Mobile/Entry/Background-PingPong-4K.mp4'
    if video.is_file():
        key=video.stem;vg=guid(video)
        stringrefs=[p for p,t in sources.items() if p.suffix!='.meta' and key in t]
        if not refmap.get(vg) and not stringrefs:
            archives.append({'path':rel(video,project),'sha256':digest(video),'bytes':video.stat().st_size,
                             'oldGuid':vg,'reason':'Unused alternate video; active Background-Loop-4K is retained','referenceFiles':[]})
        else: exclusions.append({'path':rel(video,project),'reason':'Has serialized or string consumer'})

    # Archive-only source copies are not runtime Resources keys. Require exact
    # duplicate elsewhere and zero GUID/path/name consumers for each move.
    oldroot=assets/'Resources/Mobile/SourceAssets/UI/Entry-v1'
    pngs=list((assets/'Resources').rglob('*.png'))
    byhash=collections.defaultdict(list)
    for p in pngs: byhash[digest(p)].append(p)
    for old in sorted(oldroot.glob('*.png')):
        alternatives=[p for p in byhash[digest(old)] if not p.is_relative_to(oldroot)]
        oldg=guid(old)
        stringrefs=[p for p,t in sources.items() if p.suffix!='.meta' and 'Mobile/SourceAssets/UI/' in t]
        if alternatives and not refmap.get(oldg) and not stringrefs:
            archives.append({'path':rel(old,project),'sha256':digest(old),'bytes':old.stat().st_size,'oldGuid':oldg,
                'reason':'Unreferenced archived source duplicate','canonical':rel(alternatives[0],project),'referenceFiles':[]})
        else: exclusions.append({'path':rel(old,project),'reason':'Source archive has a GUID/string consumer or no exact duplicate'})

    mutations={};details=[];archivedpaths={x['path'] for x in archives}
    repair=assets/'Editor/RepairSettingsVisuals.cs'
    repair_text=sources.get(repair,'')
    repair_new=re.sub(r'^ static Rect UV\(Texture2D t\).*$',lambda _:SETTINGS_UV_METHOD,repair_text,flags=re.M)
    repair_new=re.sub(r'^ static Texture2D Tex\(string n\).*$',lambda _:SETTINGS_TEX_METHOD,repair_new,flags=re.M)
    safe_disable='source.GetPixels32()' in repair_new and 'i.isReadable=true' not in repair_new
    if repair_new!=repair_text:mutations[repair]=repair_new
    for p in sorted(pngs):
        if rel(p,project) in archivedpaths: continue
        mp=Path(str(p)+'.meta')
        if not mp.exists():continue
        text=sources.get(mp) or read_text(mp);doc=yaml.safe_load(text);imp=doc.get('TextureImporter')
        if not imp: continue
        with Image.open(p) as im:size=im.size
        ios=next((b for b in imp.get('platformSettings',[]) if b.get('buildTarget')=='iOS'),{})
        missing=not ios.get('overridden') or ios.get('textureFormat')!=48
        isgear=p.parent==equipment and p.name.startswith('Gear-')
        reasons=[];new=text
        if p.stem in SETTINGS_CPU_TEXTURES and p.parent.name=='Settings' and imp.get('isReadable') and safe_disable:
            new=set_scalar(new,'isReadable',0)
            reasons.append('Read/Write disabled; editor crop reads a temporary PNG decode and destroys it')
        # Gear is used as small UI equipment artwork, never a focus character.
        # Original PNG dimensions and filtering remain untouched.
        limit=512 if isgear else (ios.get('maxTextureSize') or min(2048,imp.get('maxTextureSize',2048)))
        if missing or (isgear and ios.get('maxTextureSize',2048)>512):
            new=patch_ios(new,limit)
            reasons.append('iOS ASTC 4x4, max '+str(limit))
        bad=invalid_rects(imp,size)
        if bad:
            g=doc['guid']
            external=subasset_refs(g)
            # All six audited assets are Texture2D RawImage consumers. Clear
            # copied inactive sprite slices without changing the texture GUID.
            if not external:
                new=set_scalar(new,'spriteMode',1 if imp.get('textureType')==8 else 0)
                start=new.index('  internalIDToNameTable:')
                end=new.index('  externalObjects:',start)
                new=new[:start]+'  internalIDToNameTable: []\n'+new[end:]
                start=new.index('    sprites:',new.index('  spriteSheet:'))
                end=new.index('    outline:',start)
                # Find top-level sheet outline, skipping each sub-sprite outline.
                match=re.search(r'^    outline:',new[start:],re.M)
                end=start+match.start()
                new=new[:start]+'    sprites: []\n'+new[end:]
                start=new.index('    nameFileIdTable:',new.index('  spriteSheet:'))
                tail=re.search(r'^  [a-zA-Z]',new[start:],re.M)
                end=start+tail.start() if tail else len(new)
                new=new[:start]+'    nameFileIdTable: {}\n'+new[end:]
                reasons.append('Cleared invalid copied sprite slices; texture-only consumers verified')
            else:
                exclusions.append({'path':rel(p,project),'reason':'Invalid sprites have subasset consumers; retain for explicit authoring','consumers':external})
        if new!=text:
            assert yaml.safe_load(new)['guid']==doc['guid']
            nimp=yaml.safe_load(new)['TextureImporter']
            assert not invalid_rects(nimp,size),str(p)
            mutations[mp]=new
            oldlimit=ios.get('maxTextureSize',imp.get('maxTextureSize',2048))
            details.append({'path':rel(p,project),'sourceDimensions':size,'beforeIosMax':oldlimit,'afterIosMax':limit,
                'beforeAstcBaseBytes':astc_base(size,oldlimit) if ios.get('textureFormat')==48 else None,
                'afterAstcBaseBytes':astc_base(size,limit),'reasons':reasons})
    # Use fresh current contents when applying, preserving concurrent edits.
    for p,text in sources.items():
        if rel(p,project).removesuffix('.meta') in archivedpaths:continue
        if p in mutations:text=mutations[p]
        new=GUID_PATTERN.sub(lambda m:'guid: '+remaps.get(m.group(1),m.group(1)),text)
        # An explicit old Resources path is safe to change; stem-only lookup
        # keeps working because CachedArt includes the canonical Equipment root.
        new=new.replace('Mobile/UI/Portraits/Gear-','Shared/Cultivation/Equipment/Gear-')
        if new!=sources[p]:mutations[p]=new
    return {'schemaVersion':1,'project':str(project),'archives':archives,'guidRemaps':remaps,'importers':details,
            'editedFiles':[rel(p,project) for p in sorted(mutations)],'sourceBytesArchived':sum(a['bytes'] for a in archives),
            'settingsEditorPixelDecodePatched':safe_disable,
            'excluded':exclusions,'measurementNote':'ASTC base estimates exclude mipmaps and are not IPA size or simultaneous GPU residency.'},mutations

def validate(project,plan):
    assets=project/'Assets';errors=[]
    guids=collections.defaultdict(list)
    for mp in assets.rglob('*.meta'):
        text=read_text(mp)
        if not text:continue
        m=re.search(r'^guid: ([0-9a-f]{32})$',text,re.M)
        if m:guids[m.group(1)].append(rel(mp,project))
    for g,paths in guids.items():
        if len(paths)>1:errors.append({'duplicateGuid':g,'files':paths})
    old=set(plan['guidRemaps'])|{a['oldGuid'] for a in plan['archives'] if not a.get('canonicalGuid')}
    for p in assets.rglob('*'):
        if p.is_file() and p.suffix.lower() in TEXT_EXTENSIONS:
            text=read_text(p)
            if text:
                found=old.intersection(GUID_PATTERN.findall(text))
                if found:errors.append({'removedGuidReferences':sorted(found),'path':rel(p,project)})
    for item in plan['importers']:
        p=project/item['path'];imp=meta(p)['TextureImporter']
        with Image.open(p) as im:size=im.size
        bad=invalid_rects(imp,size)
        if bad:errors.append({'invalidSpriteRects':item['path']})
        ios=next(b for b in imp['platformSettings'] if b['buildTarget']=='iOS')
        if ios.get('textureFormat')!=48 or not ios.get('overridden'):errors.append({'invalidIosOverride':item['path']})
        if ios.get('maxTextureSize')!=item['afterIosMax']:errors.append({'invalidIosMax':item['path']})
        if sum(b.get('buildTarget')=='iOS' for b in imp['platformSettings'])!=1:errors.append({'duplicateIosOverride':item['path']})
        if digest(p) != item.get('sourceSha256',digest(p)):errors.append({'sourcePixelsChanged':item['path']})
    return {'ok':not errors,'errors':errors,'remainingMetaCount':sum(len(v) for v in guids.values())}

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--project',type=Path,required=True)
    parser.add_argument('--apply',action='store_true')
    parser.add_argument('--archive',type=Path)
    parser.add_argument('--report',type=Path,default=ROOT/'asset-plan.json')
    args=parser.parse_args();project=args.project.resolve()
    if not (project/'Assets').is_dir():raise SystemExit('Not a Unity project')
    plan,mutations=prepare(project)
    for item in plan['importers']:item['sourceSha256']=digest(project/item['path'])
    args.report.parent.mkdir(parents=True,exist_ok=True)
    args.report.write_text(json.dumps(plan,indent=2,ensure_ascii=False),encoding='utf-8')
    if args.apply:
        if not args.archive:raise SystemExit('--apply requires an archive outside Assets')
        archive=args.archive.resolve()
        if archive.is_relative_to(project):raise SystemExit('Archive must be outside project')
        if archive.exists() and any(archive.iterdir()):raise SystemExit('Archive directory must be new/empty')
        archive.mkdir(parents=True,exist_ok=True)
        (archive/'manifest.json').write_text(json.dumps(plan,indent=2,ensure_ascii=False),encoding='utf-8')
        # Snapshot every touched file before making the first project mutation.
        for p in mutations:
            target=archive/'Before'/p.relative_to(project);target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,target)
        for item in plan['archives']:
            p=project/item['path']
            if digest(p)!=item['sha256']:raise SystemExit('Source changed during preflight: '+str(p))
            for f in [p,Path(str(p)+'.meta')]:
                target=archive/'Removed'/f.relative_to(project);target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(f,target)
        try:
            for p,text in mutations.items():p.write_text(text,encoding='utf-8',newline='\n')
            # Exact paths already checked beneath the selected Unity project.
            for item in plan['archives']:
                p=(project/item['path']).resolve()
                if not p.is_relative_to(project/'Assets'):raise RuntimeError('Archive target escaped Assets')
                p.unlink();Path(str(p)+'.meta').unlink()
            verification=validate(project,plan)
            (archive/'validation.json').write_text(json.dumps(verification,indent=2),encoding='utf-8')
            if not verification['ok']:raise RuntimeError('Post-apply validation failed')
        except Exception:
            for base in ['Before','Removed']:
                for src in (archive/base).rglob('*'):
                    if src.is_file():
                        dest=project/src.relative_to(archive/base);dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(src,dest)
            raise
    print(json.dumps({'applied':args.apply,'archives':len(plan['archives']),'sourceMiBArchived':round(plan['sourceBytesArchived']/1048576,2),
        'guidRemaps':len(plan['guidRemaps']),'importersChanged':len(plan['importers']),'editedFiles':len(mutations),
        'report':str(args.report),'archive':str(args.archive) if args.apply else None},ensure_ascii=False))

if __name__=='__main__':main()
