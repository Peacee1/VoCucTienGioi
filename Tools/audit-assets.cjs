// Run from the Unity project root: node Tools/audit-assets.cjs [output-directory]
// Read-only. Never delete an asset based on static analysis alone.
const fs = require('node:fs');
const path = require('node:path');
const output = path.resolve(process.argv[2] || 'Temp/AssetAudit');
const read = file => fs.readFileSync(file, 'utf8');
function walk(dir) {
    return fs.readdirSync(dir, {withFileTypes: true}).flatMap(entry => {
        const f = dir + '/' + entry.name;
        return entry.isDirectory() ? walk(f) : entry.isFile() ? [f] : [];
    });
}
const assets = walk('Assets');
const ids = new Map(), files = new Map(), graph = new Map(), incoming = new Map();
const results = new Map(), broken = [];
const target = /^Assets\/(Resources|Art|MobileDownloadContent)\//;
const extensionless = f => f.replace(/\.[^/.]+$/, '');
const keyOf = f => extensionless(f.slice('Assets/Resources/'.length));
const textFormats = /\.(unity|prefab|mat|asset|anim|controller|overrideController|playable|spriteatlas|shadergraph|renderTexture|asmdef|mixer|shadervariants|lighting)$/i;
for (const f of assets.filter(f => f.endsWith('.meta'))) {
    const file = f.slice(0,-5);
    const id = read(f).match(/^guid: ([\da-f]{32})/im)?.[1];
    if (!id || !fs.existsSync(file)) continue;
    if (ids.has(id)) throw new Error('Duplicate GUID: ' + file + ' and ' + ids.get(id));
    ids.set(id,file);
    if (fs.statSync(file).isFile()) files.set(file,id);
}
const queue = [];
function mark(f, status, via) {
    if (!files.has(f) || results.has(f)) return;
    results.set(f,{status,via});
    queue.push(f);
}
function trace(status) {
    for (let i=0;i<queue.length;i++) {
        const file=queue[i];
        for (const dep of graph.get(file) || []) mark(dep,status,file);
    }
    queue.length=0;
}
function links(file, text) {
    const deps=new Set();
    for (const match of text.matchAll(/\b(?:guid|m_GUID|m_AssetGUID):\s*([a-f0-9]{32})/gi)) {
        const dest=ids.get(match[1]);
        if (!dest || dest===file) continue;
        if (!files.has(dest)) {
            if (file.includes('AddressableAssetsData') || file.endsWith('.spriteatlas'))
                for (const f of files.keys()) if (f.startsWith(dest+'/')) deps.add(f);
        } else deps.add(dest);
    }
    for (const dep of deps) {
        if (!incoming.has(dep)) incoming.set(dep,[]);
        incoming.get(dep).push(file);
    }
    graph.set(file,deps);
}
for (const file of files.keys()) {
    if (textFormats.test(file)) links(file,read(file)+'\n'+read(file+'.meta'));
    else if (target.test(file)) links(file,read(file+'.meta'));
    if (file.startsWith('Assets/AddressableAssetsData/AssetGroups/') && file.endsWith('.asset'))
        mark(file,'Addressables',file);
}
const settings='ProjectSettings/EditorBuildSettings.asset';
for(const m of read(settings).matchAll(/enabled: 1\s+path: ([^\r\n]+)/g)) mark(m[1].trim(),'Scene',settings);
for(const f of walk('ProjectSettings').filter(f=>f.endsWith('.asset') && f!==settings)) {
    links(f,read(f));
    for(const dep of graph.get(f)) mark(dep,'Settings',f);
}
trace('Dependency');
const routes=new Map();
const resolver=read('Assets/Cultivation/Scripts/GameResources.cs');
let dir;
for (const line of resolver.split(/\r?\n/)) {
    const label=line.match(/case "([^"]*)":/);
    if(label) dir=label[1];
    const dest=line.match(/return "([^"]+)\/" \+ key\.Substring/);
    if(dest){
        if(!routes.has(dest[1])) routes.set(dest[1],new Set());
        routes.get(dest[1]).add(dir);
    }
}
const literals=new Map(), prefixes=new Map(), names=new Map(), editor=new Map();
for(const f of assets.filter(f=>/\.(cs|json|lua|shader|txt)$/.test(f)&&!f.includes('TextMesh Pro/')&&!f.endsWith('/GameResources.cs'))) {
    const isEditor=f.includes('/Editor/');
    for(const m of read(f).matchAll(/"([^"\r\n]{2,250})"/g)) {
        const value=extensionless(m[1].replace(/^Assets\/Resources\//,''));
        if(isEditor){editor.set(value,f);continue;}
        if(value.includes('/')) {
            literals.set(value,f);
            const stem=value.split('{')[0];
            if (stem.includes('/')) prefixes.set(stem,f);
        } else names.set(value,f);
    }
}
const candidates=[];
for(const f of assets.filter(f=>target.test(f)&&!f.endsWith('.meta'))) {
    if(!files.has(f)) { broken.push(f); continue; }
    const resource=f.startsWith('Assets/Resources/');
    const key=resource?keyOf(f):extensionless(f);
    const name=path.posix.basename(key);
    const aliases=[key];
    if(resource) for(const old of routes.get(path.posix.dirname(key))||[])
        aliases.push(old?old+'/'+name:name);
    const direct=aliases.find(k=>literals.has(k));
    if(direct)mark(f,'Key',literals.get(direct));
    candidates.push({f,name,aliases});
}
trace('Dependency');
for(const {f,name,aliases} of candidates) {
    if(results.has(f))continue;
    if(names.has(name))mark(f,'Name',names.get(name));
    else for(const key of aliases){
        const folder=path.posix.dirname(key)+'/';
        const hit=[...prefixes].find(([stem])=>stem.length>=folder.length && key.startsWith(stem));
        if(hit){mark(f,'Dynamic',hit[1]+' ('+hit[0]+')');break;}
    }
}
trace('Dynamic dependency');
for(const {f,name,aliases} of candidates) {
    if(results.has(f))continue;
    const ref=aliases.find(k=>editor.has(k));
    if(ref||editor.has(name))mark(f,'Editor',editor.get(ref||name));
}
trace('Editor dependency');
const report=candidates.map(({f})=>{
    const refs=incoming.get(f)||[];
    const state=results.get(f)||{status:refs.length?'Unreached chain':'Review',via:refs.slice(0,3).join(' | ')};
    return {file:f,guid:files.get(f),bytes:fs.statSync(f).size,...state};
}).sort((a,b)=>b.bytes-a.bytes);
const review=report.filter(r=>['Review','Unreached chain'].includes(r.status));
fs.mkdirSync(output,{recursive:true});
const bySize = Map.groupBy(report, row => row.bytes);
const duplicates = [];
for (const sameSize of bySize.values()) {
    if (sameSize.length < 2) continue;
    const hashes = Map.groupBy(sameSize, row => require('node:crypto')
        .createHash('sha256').update(fs.readFileSync(row.file)).digest('hex'));
    for (const [sha256, group] of hashes) {
        if (group.length > 1) duplicates.push({sha256, bytes: group[0].bytes, files: group.map(row => row.file)});
    }
}
const duplicateLines = ['# Asset có nội dung trùng nhau', '', 'Đối chiếu bằng SHA-256 trên file nguồn. Từng bản vẫn có GUID, thiết lập import và nơi sử dụng riêng.', ''];
for (const group of duplicates) {
    duplicateLines.push('## ' + path.posix.basename(group.files[0]), '', ...group.files.map(f => '- ' + f), '');
}
fs.writeFileSync(path.join(output,'duplicates.md'), duplicateLines.join('\n'));
console.log('Duplicate groups:', duplicates.length, 'Files:', duplicates.reduce((n,g) => n + g.files.length,0));
fs.writeFileSync(path.join(output,'assets.json'),JSON.stringify({broken,duplicates,report},null,2));
const lines=['# Asset cần kiểm tra thủ công','','Chưa tìm thấy đường dẫn từ scene, cấu hình build, Addressables hoặc khóa tải đã quét. Kiểm tra thêm dữ liệu server, tên ghép động và prefab trước khi di chuyển. Không tự động xóa.','','| MiB | Asset | Tham chiếu chưa xác nhận |','| ---: | --- | --- |'];
for(const r of review) lines.push('| '+(r.bytes/1048576).toFixed(2)+' | '+r.file+' | '+(r.via||'—').replaceAll('|',',')+' |');
fs.writeFileSync(path.join(output,'review.md'),lines.join('\n')+'\n');
console.log({total:report.length,missingMeta:broken.length,groups:Object.fromEntries(Object.entries(Object.groupBy(report,r=>r.status)).map(([k,v])=>[k,v.length])),review:review.length,MiB:(review.reduce((n,r)=>n+r.bytes,0)/1048576).toFixed(2)});
if(broken.length)process.exitCode=1;

