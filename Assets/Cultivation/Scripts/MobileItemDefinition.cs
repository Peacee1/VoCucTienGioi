using UnityEngine;

[CreateAssetMenu(menuName = "Tu Tiên/Vật phẩm")]
public sealed class MobileItemDefinition : ScriptableObject
{
    public string displayName;
    public Sprite sprite;
    public Texture2D icon;
    [Range(1, 10)] public int tier = 1;
    public string itemType;
    [TextArea] public string description;
    public static MobileItemDefinition Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (id == "wing") return Resources.Load<MobileItemDefinition>("Canh/Data/wing");
        if (id == "spiritRootStone") return Resources.Load<MobileItemDefinition>("LinhCan/Data/spiritRootStone");
        if (id is "retainerOuterTicket" or "retainerInnerTicket" or "retainerEliteTicket" or "tongQuanUyenInvite")
            return Resources.Load<MobileItemDefinition>("MonKhach/Data/Tickets/" + id);
        if (id.StartsWith("shard", System.StringComparison.Ordinal))
        {
            var shard = Resources.Load<MobileItemDefinition>("LinhThu/Data/Shards/" + id);
            if (shard) return shard;
        }
        return GameResources.Load<MobileItemDefinition>("Mobile/Items/" + id);
    }
}
