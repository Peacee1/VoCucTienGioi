using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
[InitializeOnLoad]
static class MobileCaveInstaller
{
    const string Flag="Library/MobileCaveInstall.pending";
    static MobileCaveInstaller(){if(File.Exists(Flag))MobileEditorMigrations.Register(Install);}
    static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating){MobileEditorMigrations.Register(Install);return;}
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Mobile/KhuTapDich.unity");
        var camera=Camera.main;
        foreach(var root in scene.GetRootGameObjects())
            if(root.name.StartsWith("Mat san")||root.name.StartsWith("Co manhua")||root.name.StartsWith("Bau troi"))root.SetActive(false);
        var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Mobile/Courtyard/CourtyardGround.shader");
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Mobile/Courtyard/CultivationCave-Manhua-iPad-Skylight.png");
        string path="Assets/Resources/Mobile/Courtyard/CultivationCaveBackground.mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}
        mat.mainTexture=texture;mat.mainTextureScale=Vector2.one;mat.mainTextureOffset=Vector2.zero;
        var existing=camera.transform.Find("Cave Background");
        var bg=existing?existing.gameObject:GameObject.CreatePrimitive(PrimitiveType.Quad);
        bg.name="Cave Background";bg.transform.SetParent(camera.transform,false);
        var collider=bg.GetComponent<Collider>();if(collider)Object.DestroyImmediate(collider);
        bg.transform.localPosition=new Vector3(0,0,40);bg.transform.localRotation=Quaternion.identity;
        float height=camera.orthographicSize*2;bg.transform.localScale=new Vector3(height*.75f,height,1);
        bg.GetComponent<MeshRenderer>().sharedMaterial=mat;
        bg.GetComponent<MeshRenderer>().sortingOrder=-1000;
        var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
        importer.wrapMode=TextureWrapMode.Clamp;importer.maxTextureSize=4096;importer.SaveAndReimport();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.Delete(Flag);
        Debug.Log("MOBILE_CAVE_INSTALLED");
    }
}
