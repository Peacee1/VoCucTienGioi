using UnityEngine;

public static class CultivationAppearances
{
    // Persistent sprite indices: 0 and 1 are male, 2 and 3 are female.
    public static readonly string[] Characters = {
        "DeTu-Nam-Trang", "DeTu-Nam-Lam", "DeTu-Nu-Ngoc", "DeTu-Nu-Tim"
    };
    public static readonly string[] RealmFiles = {
        "", "01-TrucCo", "02-KetDan", "03-NguyenAnh", "04-ThienNhan",
        "05-BanThan", "06-ThienTon", "07-ThaiCo", "08-ChuaTe", "09-VinhHang"
    };

    public static readonly string[] OutfitNames = { "", "Đào Hoa Tiên Y", "Dạ Hành Đạo Chích", "Bạch Hạc Chân Nhân", "Xích Liên Hộ Pháp", "Thiềm Thử Đại Tiên", "Huyết Ảnh Sát Thủ" };
    static readonly string[] OutfitAssets = { null, "Outfit-DaoHoaTienY", "Outfit-DaoChich", "Outfit-BachHacY", "Outfit-XichLienBao", "Outfit-ThiemThuDaiTien", "Outfit-SatThu" };
    static readonly Sprite[] OutfitSprites = new Sprite[OutfitAssets.Length];
    static readonly GameObject[] OutfitPrefabs = new GameObject[OutfitAssets.Length];
    public static GameObject OutfitPrefab(int id)
    {
        if (OutfitAsset(id) == null) return null;
        if (!OutfitPrefabs[id]) OutfitPrefabs[id] = GameResources.Load<GameObject>("Mobile/Characters/Outfits/" + OutfitAssets[id]);
        return OutfitPrefabs[id];
    }
    public static Texture2D OutfitTexture(int id)
    {
        var prefab = OutfitPrefab(id);
        var image = prefab ? prefab.GetComponent<UnityEngine.UI.RawImage>() : null;
        return image ? image.texture as Texture2D : null;
    }

    public static Texture2D OutfitTexture(string asset)
    {
        for (int id = 1; id < OutfitAssets.Length; id++)
            if (OutfitAssets[id] == asset) return OutfitTexture(id);
        return null;
    }

    public static string OutfitAsset(int id) => id > 0 && id < OutfitAssets.Length ? OutfitAssets[id] : null;
    public static bool Owns(DiscipleState state, int id) => state?.ownedOutfits != null && System.Array.IndexOf(state.ownedOutfits, id) >= 0;

    public static Sprite Outfit(DiscipleState state)
    {
        int id = state?.equippedOutfit ?? 0;
        return Owns(state,id) ? OutfitSprite(id) : null;
    }

    public static Sprite OutfitSprite(int id)
    {
        if (OutfitAsset(id) == null) return null;
        if (!OutfitSprites[id])
        {
            var texture = OutfitTexture(id) ?? GameResources.Load<Texture2D>("Shared/Cultivation/" + OutfitAssets[id]);
            if (texture) OutfitSprites[id] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f,.5f), 100);
        }
        return OutfitSprites[id];
    }
    public static string DanKhePath(int appearance, int realm, bool casting = false)
    {
        appearance = Mathf.Clamp(appearance, 0, Characters.Length - 1);
        realm = Mathf.Clamp(realm, 0, 9); // Vô Cực shares the Vĩnh Hằng outfit.
        return "Shared/Cultivation/DanKhe/Characters/Realm" + realm + "-Disciple" + appearance +
            (casting && realm >= 4 ? "-Cast" : "");
    }

    public static string ResourcePath(int appearance, int realm, bool bloodSect = false)
    {
        appearance = Mathf.Clamp(appearance, 0, Characters.Length - 1);
        realm = Mathf.Clamp(realm, 0, RealmFiles.Length - 1);
        if (bloodSect)
            return "Shared/Cultivation/HuyetKhe/Realm" + realm + "-Disciple" + appearance;
        return realm == 0 ? "Shared/Cultivation/" + Characters[appearance] :
            "Shared/Cultivation/Realms/" + Characters[appearance] + "-" + RealmFiles[realm];
    }
}
