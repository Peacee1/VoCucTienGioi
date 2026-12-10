using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The bounds in the catalogue are measured in the original texture's UV space.
[DisallowMultipleComponent]
public sealed class MobileEquipmentIconFit : BaseMeshEffect
{
    [Serializable] sealed class UVBounds { public float x, y, width, height; }
    [Serializable] sealed class Entry { public string name; public UVBounds uv; }
    [Serializable] sealed class Catalogue { public Entry[] entries; }
    static Dictionary<string, Rect> catalogue;
    Texture source;
    Rect artwork;

    public static bool Apply(RawImage icon, Texture source)
    {
        if (!source) return false;
        if (catalogue == null)
        {
            catalogue = new Dictionary<string, Rect>(StringComparer.Ordinal);
            var data = GameResources.Load<TextAsset>("Mobile/UI/Inventory/EquipmentIconBounds");
            if (data)
                foreach (var entry in JsonUtility.FromJson<Catalogue>(data.text).entries)
                {
                    var uv = entry.uv;
                    if (uv != null && uv.width > 0 && uv.height > 0)
                        catalogue[entry.name] = new Rect(uv.x, uv.y, uv.width, uv.height);
                }
        }
        if (!catalogue.TryGetValue(source.name, out Rect bounds)) return false;
        var fit = icon.GetComponent<MobileEquipmentIconFit>() ?? icon.gameObject.AddComponent<MobileEquipmentIconFit>();
        fit.source = source;
        fit.artwork = bounds;
        icon.texture = source;
        icon.uvRect = bounds;
        icon.SetVerticesDirty();
        return true;
    }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || !source || graphic.mainTexture != source ||
            ((RawImage)graphic).uvRect != artwork || mesh.currentVertCount != 4) return;
        Rect slot = graphic.GetPixelAdjustedRect();
        if (slot.width <= 0 || slot.height <= 0) return;
        var pixels = new Vector2(source.width, source.height);
        Vector2 visible = Vector2.Scale(artwork.size, pixels);
        if (visible.x <= 0 || visible.y <= 0) return;
        float scale = .92f * Mathf.Min(slot.width / visible.x, slot.height / visible.y);
        var fit = new Vector2(visible.x * scale / slot.width, visible.y * scale / slot.height);
        UIVertex v = default;
        for (int i = 0; i < mesh.currentVertCount; i++)
        {
            mesh.PopulateUIVertex(ref v, i);
            Vector2 relative = (Vector2)v.position - slot.center;
            v.position = slot.center + Vector2.Scale(relative, fit);
            mesh.SetUIVertex(v, i);
        }
    }
}
