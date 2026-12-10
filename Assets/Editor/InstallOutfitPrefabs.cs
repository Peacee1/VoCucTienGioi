using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class InstallOutfitPrefabs
{
    [MenuItem("Tools/Cultivation/Install Outfit Prefabs")]
    public static void Install()
    {
        const string folder = "Assets/Resources/Mobile/Characters/Outfits";
        Directory.CreateDirectory(folder);
        int count = 0;
        for (int id = 1; id <= 6; id++)
        {
            string name = CultivationAppearances.OutfitAsset(id);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Shared/Cultivation/" + name + ".png");
            if (!texture) throw new System.InvalidOperationException("Missing outfit art: " + name);
            var root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(texture.width, texture.height);
            var image = root.GetComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            PrefabUtility.SaveAsPrefabAsset(root, folder + "/" + name + ".prefab");
            Object.DestroyImmediate(root);
            count++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("OUTFIT_PREFABS_INSTALLED: " + count);
    }
}
