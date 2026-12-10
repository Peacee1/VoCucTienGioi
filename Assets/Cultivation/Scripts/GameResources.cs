using UnityEngine;

// Existing saves, server payloads and catalogs use these stable resource keys.
public static class GameResources
{
    public static T Load<T>(string key) where T : UnityEngine.Object => Resources.Load<T>(Resolve<T>(key));
    public static ResourceRequest LoadAsync<T>(string key) where T : UnityEngine.Object => Resources.LoadAsync<T>(Resolve<T>(key));

    public static string Resolve<T>(string key)
    {
        if (string.IsNullOrEmpty(key)) return key;
        int split = key.LastIndexOf('/');
        switch (split < 0 ? "" : key.Substring(0, split))
        {
            case "":
                if (key == "RealmCatalog") return "CanhGioi/Data/" + key.Substring(split + 1);
                break;
            case "Mobile/Audio":
                if (typeof(T) == typeof(AudioClip)) return "AmThanh/Audio/" + key.Substring(split + 1);
                break;
            case "Mobile/Characters":
                if (key == "Mobile/Characters/Generation-notes-MultiSect") return "NhanVat/Data/" + key.Substring(split + 1);
                if (typeof(T) == typeof(GameObject)) return "NhanVat/Prefabs/" + key.Substring(split + 1);
                break;
            case "Mobile/Characters/DanKhe":
                return "NhanVat/Sprites/DanKhe/" + key.Substring(split + 1);
            case "Mobile/Characters/HuyetKhe":
                return "NhanVat/Sprites/HuyetKhe/" + key.Substring(split + 1);
            case "Mobile/Characters/LawRings":
                if (key == "Mobile/Characters/LawRings/Generation-notes") return "NhanVat/Data/LawRings/" + key.Substring(split + 1);
                return "NhanVat/Sprites/LawRings/" + key.Substring(split + 1);
            case "Mobile/Characters/LinhKhe":
                if (key == "Mobile/Characters/LinhKhe/Generation-notes") return "NhanVat/Data/LinhKhe/" + key.Substring(split + 1);
                return "NhanVat/Sprites/LinhKhe/" + key.Substring(split + 1);
            case "Mobile/Characters/Outfits":
                return "NgoaiTrang/Prefabs/" + key.Substring(split + 1);
            case "Mobile/Courtyard":
                if (key == "Mobile/Courtyard/CultivationCave-Manhua-iPad-Skylight" || key == "Mobile/Courtyard/GrassTuft" || key == "Mobile/Courtyard/HudCircleMask") return "DongPhu/Sprites/" + key.Substring(split + 1);
                if (key == "Mobile/Courtyard/CourtyardGrassStone-Painted-prompt" || key == "Mobile/Courtyard/CourtyardGround-notes" || key == "Mobile/Courtyard/CultivationCave-Manhua-Background-prompt" || key == "Mobile/Courtyard/Grass-assets-notes") return "DongPhu/Data/" + key.Substring(split + 1);
                if (typeof(T) == typeof(Material)) return "DongPhu/Materials/" + key.Substring(split + 1);
                return "DongPhu/Shaders/" + key.Substring(split + 1);
            case "Mobile/Courtyard/GrassMeshes":
                return "DongPhu/Meshes/GrassMeshes/" + key.Substring(split + 1);
            case "Mobile/Entry":
                if (typeof(T) == typeof(Shader)) return "DangNhap/Shaders/" + key.Substring(split + 1);
                return "DangNhap/Sprites/" + key.Substring(split + 1);
            case "Mobile/Entry/Servant":
                return "DangNhap/Sprites/Servant/" + key.Substring(split + 1);
            case "Mobile/Expedition/Beasts":
                return "LichLuyen/Sprites/Beasts/" + key.Substring(split + 1);
            case "Mobile/Expedition/CrystalMine":
                return "LichLuyen/Data/CrystalMine/" + key.Substring(split + 1);
            case "Mobile/Expedition/LongCung":
                if (key == "Mobile/Expedition/LongCung/Layout") return "LichLuyen/Data/LongCung/" + key.Substring(split + 1);
                if (typeof(T) == typeof(Shader)) return "LichLuyen/Shaders/LongCung/" + key.Substring(split + 1);
                if (typeof(T) == typeof(Material)) return "LichLuyen/Materials/LongCung/" + key.Substring(split + 1);
                return "LichLuyen/Sprites/LongCung/" + key.Substring(split + 1);
            case "Mobile/Expedition/LongCung/JadeBridge":
                if (typeof(T) == typeof(GameObject)) return "LichLuyen/Prefabs/LongCung/JadeBridge/" + key.Substring(split + 1);
                if (typeof(T) == typeof(Shader)) return "LichLuyen/Shaders/LongCung/JadeBridge/" + key.Substring(split + 1);
                if (typeof(T) == typeof(Material)) return "LichLuyen/Materials/LongCung/JadeBridge/" + key.Substring(split + 1);
                return "LichLuyen/Sprites/LongCung/JadeBridge/" + key.Substring(split + 1);
            case "Mobile/Expedition/Map/BeastArt":
                return "LichLuyen/Sprites/Map/BeastArt/" + key.Substring(split + 1);
            case "Mobile/Expedition/Map/LacTran":
                if (typeof(T) == typeof(Shader)) return "LichLuyen/Shaders/Map/LacTran/" + key.Substring(split + 1);
                return "LichLuyen/Sprites/Map/LacTran/" + key.Substring(split + 1);
            case "Mobile/Expedition/Map/Props":
                return "LichLuyen/Sprites/Map/Props/" + key.Substring(split + 1);
            case "Mobile/Expedition/Map/Shaders":
                return "LichLuyen/Shaders/Map/" + key.Substring(split + 1);
            case "Mobile/Expedition/Map/Terrain":
                return "LichLuyen/Sprites/Map/Terrain/" + key.Substring(split + 1);
            case "Mobile/Expedition/Map/Textures":
                return "LichLuyen/Sprites/Map/Textures/" + key.Substring(split + 1);
            case "Mobile/Expedition/Mounts":
                if (typeof(T) == typeof(Shader)) return "ToaKy/Shaders/LichLuyen/" + key.Substring(split + 1);
                if (typeof(T) == typeof(Material)) return "ToaKy/Materials/LichLuyen/" + key.Substring(split + 1);
                if (typeof(T) == typeof(GameObject)) return "ToaKy/Prefabs/LichLuyen/" + key.Substring(split + 1);
                return "ToaKy/Sprites/LichLuyen/" + key.Substring(split + 1);
            case "Mobile/Items":
                return "VatPham/Data/" + key.Substring(split + 1);
            case "Mobile/Settings":
                return "CaiDat/Data/" + key.Substring(split + 1);
            case "Mobile/UI":
                if (key == "Mobile/UI/Skills") return "KyNang/Data/" + key.Substring(split + 1);
                if (key == "Mobile/UI/ExpeditionMapPanoramas") return "LichLuyen/Sprites/UI/" + key.Substring(split + 1);
                if ((key == "Mobile/UI/CollectionGrayscale") && typeof(T) == typeof(Shader)) return "GiaoDien/Shaders/" + key.Substring(split + 1);
                if ((key == "Mobile/UI/CollectionGrayscale") && typeof(T) == typeof(Material)) return "GiaoDien/Materials/" + key.Substring(split + 1);
                break;
            case "Mobile/UI/AppIcon":
                return "GiaoDien/Sprites/AppIcon/" + key.Substring(split + 1);
            case "Mobile/UI/Arena":
                return "DauTruong/Sprites/" + key.Substring(split + 1);
            case "Mobile/UI/Buttons":
                return "GiaoDien/Sprites/Buttons/" + key.Substring(split + 1);
            case "Mobile/UI/Character":
                if (key == "Mobile/UI/Character/EXP-Frame" || key == "Mobile/UI/Character/Header-NhanVat") return "NhanVat/Sprites/UI/" + key.Substring(split + 1);
                if (typeof(T) == typeof(Shader)) return "NhanVat/Shaders/UI/" + key.Substring(split + 1);
                return "NhanVat/Materials/UI/" + key.Substring(split + 1);
            case "Mobile/UI/Chat":
                if (typeof(T) == typeof(GameObject)) return "TroChuyen/Prefabs/" + key.Substring(split + 1);
                return "TroChuyen/Sprites/" + key.Substring(split + 1);
            case "Mobile/UI/Crystals":
                if (typeof(T) == typeof(Shader)) return "HuyenTinh/Shaders/" + key.Substring(split + 1);
                if (typeof(T) == typeof(Material)) return "HuyenTinh/Materials/" + key.Substring(split + 1);
                return "HuyenTinh/Prefabs/" + key.Substring(split + 1);
            case "Mobile/UI/Crystals/JadeObservatory":
                if (typeof(T) == typeof(Shader)) return "HuyenTinh/Shaders/JadeObservatory/" + key.Substring(split + 1);
                if (typeof(T) == typeof(Material)) return "HuyenTinh/Materials/JadeObservatory/" + key.Substring(split + 1);
                return "HuyenTinh/Sprites/JadeObservatory/" + key.Substring(split + 1);
            case "Mobile/UI/Enhancement":
                return "CuongHoa/Sprites/" + key.Substring(split + 1);
            case "Mobile/UI/Equipment":
                return "TrangBi/Prefabs/" + key.Substring(split + 1);
            case "Mobile/UI/Expedition":
                return "LichLuyen/Sprites/UI/" + key.Substring(split + 1);
            case "Mobile/UI/Expedition/FX":
                if (typeof(T) == typeof(Shader)) return "LichLuyen/Shaders/UI/FX/" + key.Substring(split + 1);
                if (typeof(T) == typeof(GameObject)) return "LichLuyen/Prefabs/UI/FX/" + key.Substring(split + 1);
                return "LichLuyen/Sprites/UI/FX/" + key.Substring(split + 1);
            case "Mobile/UI/Expedition/FX/Audio":
                return "LichLuyen/Audio/UI/FX/" + key.Substring(split + 1);
            case "Mobile/UI/Expedition/FX/DanKhe":
                return "LichLuyen/Sprites/UI/FX/DanKhe/" + key.Substring(split + 1);
            case "Mobile/UI/Expedition/FX/Skills/HuyetThuTranAp":
                return "LichLuyen/Sprites/UI/FX/Skills/HuyetThuTranAp/" + key.Substring(split + 1);
            case "Mobile/UI/Expedition/FX/Skills/ThanhDiemHoThe":
                return "LichLuyen/Sprites/UI/FX/Skills/ThanhDiemHoThe/" + key.Substring(split + 1);
            case "Mobile/UI/Expedition/FX/Skills/ThaoMocGiaiBinh":
                return "LichLuyen/Sprites/UI/FX/Skills/ThaoMocGiaiBinh/" + key.Substring(split + 1);
            case "Mobile/UI/Headers":
                return "GiaoDien/Sprites/Headers/" + key.Substring(split + 1);
            case "Mobile/UI/Inventory":
                if (typeof(T) == typeof(Shader)) return "TuiDo/Shaders/" + key.Substring(split + 1);
                if (key == "Mobile/UI/Inventory/EquipmentIconBounds") return "TuiDo/Data/" + key.Substring(split + 1);
                return "TuiDo/Sprites/" + key.Substring(split + 1);
            case "Mobile/UI/Inventory/Rarity":
                if (key == "Mobile/UI/Inventory/Rarity/Generation-Manifest" || key == "Mobile/UI/Inventory/Rarity/RaritySlotConfig") return "TuiDo/Data/Rarity/" + key.Substring(split + 1);
                return "TuiDo/Sprites/Rarity/" + key.Substring(split + 1);
            case "Mobile/UI/Mail":
                if (typeof(T) == typeof(GameObject)) return "Thu/Prefabs/" + key.Substring(split + 1);
                return "Thu/Sprites/" + key.Substring(split + 1);
            case "Mobile/UI/Mentorship":
                if (typeof(T) == typeof(GameObject)) return "SuDo/Prefabs/" + key.Substring(split + 1);
                if (typeof(T) == typeof(Shader)) return "SuDo/Shaders/" + key.Substring(split + 1);
                if (typeof(T) == typeof(Material)) return "SuDo/Materials/" + key.Substring(split + 1);
                return "SuDo/Sprites/" + key.Substring(split + 1);
            case "Mobile/UI/MenuIcons":
                if (key == "Mobile/UI/MenuIcons/Taskbar-generation-notes") return "GiaoDien/Data/MenuIcons/" + key.Substring(split + 1);
                if (typeof(T) == typeof(Shader)) return "GiaoDien/Shaders/MenuIcons/" + key.Substring(split + 1);
                if (typeof(T) == typeof(Material)) return "GiaoDien/Materials/MenuIcons/" + key.Substring(split + 1);
                if (typeof(T) == typeof(GameObject)) return "GiaoDien/Prefabs/MenuIcons/" + key.Substring(split + 1);
                return "GiaoDien/Sprites/MenuIcons/" + key.Substring(split + 1);
            case "Mobile/UI/Mounts":
                if (typeof(T) == typeof(Shader)) return "ToaKy/Shaders/" + key.Substring(split + 1);
                if (typeof(T) == typeof(GameObject)) return "ToaKy/Prefabs/" + key.Substring(split + 1);
                if (key == "Mobile/UI/Mounts/MountSets" || key == "Mobile/UI/Mounts/WaterPalaceArt") return "ToaKy/Data/" + key.Substring(split + 1);
                return "ToaKy/Sprites/" + key.Substring(split + 1);
            case "Mobile/UI/Portraits":
                return "VatPham/Sprites/Icons/" + key.Substring(split + 1);
            case "Mobile/UI/Quests":
                if (typeof(T) == typeof(GameObject)) return "NhiemVu/Prefabs/" + key.Substring(split + 1);
                return "NhiemVu/Sprites/" + key.Substring(split + 1);
            case "Mobile/UI/Rankings":
                return "BangXepHang/Sprites/" + key.Substring(split + 1);
            case "Mobile/UI/Sect":
                return "TongMon/Sprites/" + key.Substring(split + 1);
            case "Mobile/UI/Settings":
                if (typeof(T) == typeof(GameObject)) return "CaiDat/Prefabs/" + key.Substring(split + 1);
                return "CaiDat/Sprites/" + key.Substring(split + 1);
            case "Mobile/UI/Shop":
                if (typeof(T) == typeof(GameObject)) return "CuaHang/Prefabs/" + key.Substring(split + 1);
                return "CuaHang/Sprites/" + key.Substring(split + 1);
            case "Mobile/UI/Skills":
                return "KyNang/Sprites/" + key.Substring(split + 1);
            case "Mobile/UI/Skills/Banners":
                return "KyNang/Sprites/Banners/" + key.Substring(split + 1);
            case "Mobile/UI/SpiritRoots":
                if (key == "Mobile/UI/SpiritRoots/TuLinhThach") return "LinhCan/Sprites/TuLinhThach";
                break;
            case "Mobile/UI/Taskbar":
                if (key == "Mobile/UI/Taskbar/Taskbar-Background") return "GiaoDien/Sprites/Taskbar/" + key.Substring(split + 1);
                if (typeof(T) == typeof(Shader)) return "GiaoDien/Shaders/Taskbar/" + key.Substring(split + 1);
                return "GiaoDien/Materials/Taskbar/" + key.Substring(split + 1);
            case "Mobile/UI/Titles":
                if (key == "Mobile/UI/Titles/KimNguyenBao") return "DanhHieu/Sprites/" + key.Substring(split + 1);
                return "DanhHieu/Prefabs/" + key.Substring(split + 1);
            case "Shared/Cultivation":
                if (key == "Shared/Cultivation/GemChest-Tier1" || key == "Shared/Cultivation/Peach-Petal" || key == "Shared/Cultivation/SectTransferCard") return "DungChung/Sprites/Common/" + key.Substring(split + 1);
                if (key == "Shared/Cultivation/Outfit-BachHacY" || key == "Shared/Cultivation/Outfit-DaoChich" || key == "Shared/Cultivation/Outfit-DaoHoaTienY" || key == "Shared/Cultivation/Outfit-SatThu" || key == "Shared/Cultivation/Outfit-ThiemThuDaiTien" || key == "Shared/Cultivation/Outfit-XichLienBao") return "NgoaiTrang/Sprites/" + key.Substring(split + 1);
                if (key == "Shared/Cultivation/SectMasterTitle" || key == "Shared/Cultivation/Title-Beast-Mist" || key == "Shared/Cultivation/Title-Beast-Shockwave" || key == "Shared/Cultivation/Title-DiaMachChiTon" || key == "Shared/Cultivation/Title-KimDuyenChiTon" || key == "Shared/Cultivation/Title-LoiDaiVoSong" || key == "Shared/Cultivation/Title-ThienDuyenHoiTu" || key == "Shared/Cultivation/Title-VanThuChiTon" || key == "Shared/Cultivation/Title-Violet-Lightning" || key == "Shared/Cultivation/TitleLightning1" || key == "Shared/Cultivation/TitleLightning2" || key == "Shared/Cultivation/TitleLightning3") return "DanhHieu/Sprites/" + key.Substring(split + 1);
                break;
            case "Shared/Cultivation/Artifacts/Relics":
                return "PhapBao/Sprites/" + key.Substring(split + 1);
            case "Shared/Cultivation/Equipment":
                return "TrangBi/Sprites/" + key.Substring(split + 1);
            case "Shared/Cultivation/Fonts":
                if (key == "Shared/Cultivation/Fonts/OFL") return "DungChung/Data/" + key.Substring(split + 1);
                return "DungChung/Fonts/" + key.Substring(split + 1);
            case "Shared/StyleReferences":
                if (key == "Shared/StyleReferences/Cultivation-Manhua-Style") return "DungChung/Sprites/StyleReferences/" + key.Substring(split + 1);
                break;
        }
        return key;
    }
}
