using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

// Downloads are shared across screens, bounded, and separate from Resources-owned textures.
public sealed class MobileRemoteTextureCache : MonoBehaviour
{
 const int MaxEntries=64,MaxConcurrent=2,MaxQueued=128;
 const long MaxBytes=64L*1024*1024;
 sealed class Entry {public string url;public Texture2D texture;public bool complete;public float touched;public readonly HashSet<UnityEngine.Object> owners=new HashSet<UnityEngine.Object>();}
 static MobileRemoteTextureCache instance;
 readonly Dictionary<string,Entry> entries=new Dictionary<string,Entry>();
 readonly Queue<Entry> queued=new Queue<Entry>();int downloading;long bytes;bool shuttingDown;
 static MobileRemoteTextureCache Instance
 {
  get{if(!instance){var host=new GameObject("Mobile remote art cache");DontDestroyOnLoad(host);instance=host.AddComponent<MobileRemoteTextureCache>();}return instance;}
 }
 public static IEnumerator Acquire(UnityEngine.Object owner,string url,Action<Texture2D> ready)
 {
  Texture2D result=null;
  try
  {
   if(!owner||!Allowed(url))yield break;
   var cache=Instance;var entry=cache.Get(owner,url);if(entry==null)yield break;
   float deadline=Time.realtimeSinceStartup+25;
   while(owner&&cache&&!entry.complete&&Time.realtimeSinceStartup<deadline)yield return null;
   if(owner&&entry.complete){entry.touched=Time.realtimeSinceStartup;result=entry.texture;}
  }
  finally{if(ready!=null){try{ready(result);}catch(Exception e){Debug.LogWarning("Remote art callback failed: "+e.GetType().Name);}}}
 }
 static bool Allowed(string url)=>url!=null&&(url.StartsWith("https://tutienonline.peacee1.io.vn/portraits/",StringComparison.Ordinal)||url.StartsWith("https://tutienonline.peacee1.io.vn/quest-assets/",StringComparison.Ordinal));
 Entry Get(UnityEngine.Object owner,string url)
 {
  var id=owner;
  if(entries.TryGetValue(url,out var existing))
  {
   existing.owners.Add(id);existing.touched=Time.realtimeSinceStartup;
   if(existing.complete&&!existing.texture){entries.Remove(url);}else return existing;
  }
  Prune(0);
  if(entries.Count>=MaxEntries||queued.Count>=MaxQueued)return null;
  var entry=new Entry{url=url,touched=Time.realtimeSinceStartup};entry.owners.Add(id);entries[url]=entry;queued.Enqueue(entry);Pump();return entry;
 }
 void Pump(){if(shuttingDown)return;while(downloading<MaxConcurrent&&queued.Count>0){var entry=queued.Dequeue();downloading++;StartCoroutine(Download(entry));}}
 IEnumerator Download(Entry entry)
 {
  Texture2D downloaded=null;
  try
  {
   using(var request=UnityWebRequestTexture.GetTexture(entry.url,true))
   {
    request.timeout=15;var operation=request.SendWebRequest();float deadline=Time.realtimeSinceStartup+18;
    while(!operation.isDone&&Time.realtimeSinceStartup<deadline)yield return null;
    if(!operation.isDone)request.Abort();
    if(request.result==UnityWebRequest.Result.Success)
    {
     try{downloaded=DownloadHandlerTexture.GetContent(request);}catch(Exception e){Debug.LogWarning("Remote art decode failed: "+e.GetType().Name);}
     if(downloaded&&downloaded.width<=2048&&downloaded.height<=2048)
     {
      long size=(long)downloaded.width*downloaded.height*4;Prune(size);
      if(bytes+size<=MaxBytes){entry.texture=downloaded;downloaded=null;bytes+=size;}
     }
    }
   }
  }
  finally{if(downloaded)Destroy(downloaded);entry.complete=true;downloading--;Pump();}
 }
 void Prune(long incoming)
 {
  foreach(var entry in entries.Values)entry.owners.RemoveWhere(owner=>!owner);
  while(entries.Count>=MaxEntries||bytes+incoming>MaxBytes)
  {
   Entry victim=null;foreach(var entry in entries.Values)if(entry.complete&&entry.owners.Count==0&&(victim==null||entry.touched<victim.touched))victim=entry;
   if(victim==null)break;entries.Remove(victim.url);if(victim.texture){bytes-=(long)victim.texture.width*victim.texture.height*4;Destroy(victim.texture);}
  }
 }
 public static void Release(UnityEngine.Object owner)
 {
  if(!instance||ReferenceEquals(owner,null))return;var id=owner;foreach(var entry in instance.entries.Values)entry.owners.Remove(id);
  // Unowned downloads are released on screen teardown, rather than retaining an entire catalogue.
  var remove=new List<string>();foreach(var pair in instance.entries)if(pair.Value.complete&&pair.Value.owners.Count==0)remove.Add(pair.Key);
  foreach(var key in remove){var entry=instance.entries[key];instance.entries.Remove(key);if(entry.texture){instance.bytes-=(long)entry.texture.width*entry.texture.height*4;Destroy(entry.texture);}}
 }
 void OnDestroy(){shuttingDown=true;StopAllCoroutines();foreach(var entry in entries.Values)if(entry.texture)Destroy(entry.texture);entries.Clear();queued.Clear();if(instance==this)instance=null;}
}
