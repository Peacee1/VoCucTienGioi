using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class HuntBeastImporter
{
    private const string Root="Assets/Resources/LiveStream/Cultivation/Hunt/Beasts";
    static HuntBeastImporter(){MobileEditorMigrations.Register(Install);EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredEditMode)MobileEditorMigrations.Register(Install);};}
    private static void Install(){if(!EditorApplication.isPlayingOrWillChangePlaymode&&Directory.Exists(Root))ImportAll(false);}
    [MenuItem("Cultivation/Import Hunt Beast Sprites")]
    public static void ImportMenu()=>ImportAll(true);
    public static void ImportAll(bool force)
    {
        if(!Directory.Exists(Root))return;
        foreach(string file in Directory.GetFiles(Root,"*.png"))
        {
            string path=file.Replace('\\','/');var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null)continue;
            if(!force&&importer.textureType==TextureImporterType.Sprite&&importer.spriteImportMode==SpriteImportMode.Multiple&&AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count()==4)continue;
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.spritePixelsPerUnit=100;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=8192;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;
            importer.filterMode=FilterMode.Bilinear;importer.GetSourceTextureWidthAndHeight(out int width,out int height);
            var metas=new SpriteMetaData[4];string name=Path.GetFileNameWithoutExtension(file);
            for(int i=0;i<4;i++)metas[i]=new SpriteMetaData{name=name+"_"+(i+5),rect=new Rect((i%2)*width*.5f,(i<2?1:0)*height*.5f,width*.5f,height*.5f),alignment=9,pivot=new Vector2(.5f,.15f)};
#pragma warning disable 0618
            importer.spritesheet=metas;
#pragma warning restore 0618
            importer.SaveAndReimport();
        }
        AssetDatabase.SaveAssets();Debug.Log("HUNT_BEAST_ATLASES_READY");
    }
}

