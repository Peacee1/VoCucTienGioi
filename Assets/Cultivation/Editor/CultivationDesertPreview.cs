#if UNITY_EDITOR

using System.IO;

using UnityEditor;

using UnityEditor.SceneManagement;

using UnityEngine;

using UnityEngine.SceneManagement;



[InitializeOnLoad]

public static class CultivationDesertPreview

{

    const string Request="C:/Users/Admin/Downloads/Peacee1 Coop/desert-preview.request";

    static CultivationDesertPreview(){EditorApplication.update+=Tick;}

    [MenuItem("Cultivation/Open Great Wall Desert Scene")]

    static void Open(){if(!EditorApplication.isPlaying)EditorSceneManager.OpenScene("Assets/Scenes/LiveStream/TruongThanhKhangMan.unity");}

    static void Tick()

    {

        if(EditorApplication.isPlaying||EditorApplication.isCompiling||!File.Exists(Request))return;

        File.Delete(Request);Capture();

    }

    public static void Capture()

    {

        var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,Application.isBatchMode?NewSceneMode.Single:NewSceneMode.Additive);

        try

        {

            var root=new GameObject("Desert Preview");var map=root.AddComponent<CultivationDesert>();map.BuildEnvironment();

            var camera=map.PreviewCamera;var rt=new RenderTexture(1080,1920,24);var old=RenderTexture.active;camera.targetTexture=rt;camera.rect=new Rect(0,0,1,1);Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;

            var image=new Texture2D(1080,1920,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1080,1920),0,0);image.Apply();File.WriteAllBytes("C:/Users/Admin/Downloads/Peacee1 Coop/desert-preview.png",image.EncodeToPNG());

            camera.targetTexture=null;RenderTexture.active=old;Object.DestroyImmediate(image);Object.DestroyImmediate(rt);Debug.Log("DESERT_PREVIEW_COMPLETE");

        }

        finally{if(!Application.isBatchMode){EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);}}

    }

}

#endif

