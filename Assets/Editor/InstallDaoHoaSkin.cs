using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

public static class InstallDaoHoaSkin
{
    private const string Art = "Assets/Resources/Shared/Cultivation/Outfit-DaoHoaTienY.png";
    private const string Prefab = "Assets/Resources/Mobile/Characters/Outfits/Outfit-DaoHoaTienY.prefab";

    [MenuItem("Tools/Tu Tien/Install Dao Hoa Outfit Skin")]
    public static void Install()
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(Art);
        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var id = provider.GetSpriteRects()[0].spriteID;
        provider.GetDataProvider<ISpriteBoneDataProvider>().SetBones(id, new List<SpriteBone>());
        var mesh = provider.GetDataProvider<ISpriteMeshDataProvider>();
        mesh.SetVertices(id, System.Array.Empty<Vertex2DMetaData>());
        mesh.SetIndices(id, System.Array.Empty<int>());
        mesh.SetEdges(id, System.Array.Empty<Vector2Int>());
        provider.Apply();
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        var root = PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var skinnedSprite = root.transform.Find("Skinned Sprite");
            if (skinnedSprite) Object.DestroyImmediate(skinnedSprite.gameObject);
            var skin = root.GetComponent<DaoHoaOutfitSkin>();
            if (skin) Object.DestroyImmediate(skin);
            var skinnedImage = root.GetComponent<GhostBoatSkinImage>();
            if (skinnedImage) Object.DestroyImmediate(skinnedImage);
            var image = root.GetComponent<RawImage>() ?? root.AddComponent<RawImage>();
            image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art);
            image.raycastTarget = false;
            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
