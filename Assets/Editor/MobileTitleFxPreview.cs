using UnityEditor;
using UnityEngine;
[InitializeOnLoad]
static class MobileTitleFxPreview
{
 static double next;
 static MobileTitleFxPreview(){EditorApplication.update+=Tick;}
 static void Tick(){if(EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+1.0/30;
  foreach(var fx in Resources.FindObjectsOfTypeAll<MobileTitlePrefabFx>())if(fx&&fx.gameObject.scene.IsValid()&&fx.isActiveAndEnabled){EditorApplication.QueuePlayerLoopUpdate();SceneView.RepaintAll();break;}}
}
