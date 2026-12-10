using UnityEngine;

public static class CultivationArtifacts
{
    public static readonly string[] WheelFiles = {
        "01-HaiLam", "02-ThanhNgoc", "03-BichLuc", "04-KimQuang",
        "05-TuDien", "06-XichViem", "07-BachNgan"
    };
    public static readonly string[] RelicFiles = {
        "01-ThanhVanKiem", "02-XichViemKiem", "03-BangPhachKiem", "04-TuDienKiem",
        "05-KimLongKiem", "06-HuyenThietDao", "07-BanNguyetLuan", "08-LongVanThuong",
        "09-PhongLoiChuy", "10-NhuYBong", "11-TuanHonPhan", "12-CuongPhongPhien",
        "13-ThanhNgocHoLo", "14-TuKimHoLo", "15-NguHanhDinh", "16-CuuLongThap",
        "17-TranSonAn", "18-LinhKheLenh", "19-HuyenThienKinh", "20-KimCuongChung",
        "21-NhiepHonLinh", "22-ThienCoBan", "23-NgocGian", "24-VoTuThienThu",
        "25-SonHaQuyen", "26-HuyenBangChau", "27-XichDuongChau", "28-ThanhLienDang",
        "29-TamBaoNgocNhuY", "30-CuuTietTien"
    };

    public static readonly string[] RuleNames = {
        "Thuỷ chi quy tắc", "Thời Gian quy tắc", "Mộc chi quy tắc", "Nhật chi quy tắc",
        "Lôi chi quy tắc", "Hoả chi quy tắc", "Nguyệt chi quy tắc"
    };

    private static Sprite[] wheels;
    private static Sprite[] relics;

    public static void Load()
    {
        if (wheels != null) return;
        wheels = new Sprite[WheelFiles.Length];
        relics = new Sprite[RelicFiles.Length];
        for (int i = 0; i < wheels.Length; i++)
            wheels[i] = GameResources.Load<Sprite>("Shared/Cultivation/Artifacts/Wheels/" + WheelFiles[i]);
        for (int i = 0; i < relics.Length; i++)
            relics[i] = GameResources.Load<Sprite>("Shared/Cultivation/Artifacts/Relics/" + RelicFiles[i]);
    }

    public static Sprite Wheel(int index)
    {
        Load();
        return wheels[Mathf.Clamp(index, 0, wheels.Length - 1)];
    }

    public static Sprite Relic(int index)
    {
        Load();
        return relics[Mathf.Clamp(index, 0, relics.Length - 1)];
    }
}
