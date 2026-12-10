using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;
using System.Collections.Generic;
const string path="Assets/Scenes/Mobile/TramChauLongCung.unity";
var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
try{
var terrain=scene.GetRootGameObjects().Select(o=>o.GetComponent<LongCungTerrain>()).Single(t=>t);
var coral=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/LichLuyen/Sprites/LongCung/Coral.png");
var reefs=terrain.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.sprite==coral).ToArray();
if(!coral||reefs.Length==0)throw new System.Exception("Coral missing");
var deck=terrain.GetComponentsInChildren<Transform>().Single(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)&&t.name=="JadeBridge");
var bridge=deck.GetComponentsInChildren<SpriteRenderer>().First().bounds;
foreach(var r in deck.GetComponentsInChildren<SpriteRenderer>())bridge.Encapsulate(r.bounds);
bool OnShelf(Vector2 center,Vector2 extents){
if(LongCungTerrain.Clearance(center)<3.5f+extents.magnitude)return false;
return Mathf.Abs(center.x-bridge.center.x)>bridge.extents.x+extents.x||Mathf.Abs(center.y-bridge.center.y)>bridge.extents.y+extents.y;
}
var valid=reefs.Where(r=>OnShelf(r.bounds.center,r.bounds.extents)).ToList();
int original=valid.Count;
foreach(var r in reefs.Except(valid.ToArray())){
Vector2 start=r.bounds.center;Vector2 size=r.bounds.extents;bool found=false;
for(int radius=2;radius<=180&&!found;radius+=2){
int steps=Mathf.CeilToInt(Mathf.PI*radius);
for(int j=0;j<steps;j++){
float angle=(j+.37f)*2*Mathf.PI/steps;Vector2 point=start+radius*new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
if(!OnShelf(point,size)||valid.Any(v=>Vector2.Distance(v.bounds.center,point)<(v.bounds.extents.x+size.x)*.95f))continue;
r.transform.position+=(Vector3)(point-start);valid.Add(r);found=true;break;}}
if(!found)throw new System.Exception("No shelf available");}
if(reefs.Any(r=>!OnShelf(r.bounds.center,r.bounds.extents)))throw new System.Exception("Invalid coral");
if(original!=reefs.Length){EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Save failed");}
return "Coral total "+reefs.Length+", relocated "+(reefs.Length-original)+", invalid 0";
}finally{EditorSceneManager.CloseScene(scene,true);}
