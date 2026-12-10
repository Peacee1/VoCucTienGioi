using System;

public enum SectPosition
{
    Disciple = 0,
    Patriarch = 1,
    SectMaster = 2
}

[Serializable]
public sealed class DiscipleState
{
    public string userId;
    public string characterId;
    public int[] armorInventory;
    public int[] armorEquipped;
    public int[] armorEnhancements = new int[6];
    public int weapon10Stars = 1;
    public int[] armor10Stars = Array.Empty<int>();
    public long armorRevision;
    public int equipmentBoxes;
    public int[] huntEquipmentBoxes=new int[3];
    public string masterName;
    public string masterAccount,discipleAccount;
    public string discipleName;
    public bool mentorshipBonus;
    public int mentorshipBonusCount;
    public string displayName;
    public int appearance;
    public long appearanceRevision;
    public int wingId;
    public int[] wingStars;
    public long wingRevision;
    public bool soulTideVictory;
    public string[] soulEquipmentRewards = Array.Empty<string>();
    public int mountId;
    public long mountRevision;
    public int[] mountStars;
    public int mountSet;
    public int[] extraMountStars;
    public const int WingCatalogCount = 25;

    public int ExtraMountStars(int index) =>
        extraMountStars != null && index >= 0 && index < extraMountStars.Length
            ? Math.Max(0, Math.Min(5, extraMountStars[index])) : 0;

    public int EquippedMountStars(int slot) => mountSet == 0 ? MountStars(slot + 1) :
        ExtraMountStars((mountSet - 1) * 4 + slot);

    public int EquippedMountRating => mountSet * 1296 + EquippedMountStars(0) +
        EquippedMountStars(1) * 6 + EquippedMountStars(2) * 36 + EquippedMountStars(3) * 216;

    public int MountStars(int id)
    {
        if (id < 1 || id > 4) return 0;
        int saved = mountStars != null && mountStars.Length == 4 ? mountStars[id - 1] : 0;
        return Math.Max(id == mountId ? 1 : 0, Math.Min(5, saved));
    }

    public bool HasAllMounts => MountStars(1) > 0 && MountStars(2) > 0 &&
        MountStars(3) > 0 && MountStars(4) > 0;

    public void SetMountStars(int id, int stars)
    {
        if (mountStars == null || mountStars.Length != 4) mountStars = new int[4];
        mountStars[id - 1] = Math.Max(MountStars(id), Math.Min(5, stars));
    }

    public int MountRating => MountStars(1) + MountStars(2) * 6 +
        MountStars(3) * 36 + MountStars(4) * 216;

    private bool WaitingForMounts => stage == 3 && (realm == EternalRealm - 1 && !HasAllMounts ||
        realm == EternalRealm && !CanEnterInfinity);
    public const int EternalRealm = 9;
    private bool CanEnterInfinity => MountStars(1) == 5 && MountStars(2) == 5 &&
        MountStars(3) == 5 && MountStars(4) == 5 &&
        (wingId > 0 || wingStars != null && Array.Exists(wingStars, stars => stars > 0));
    public int ultimateCharges;
    public long joinedAt;
    public int wheelStyle;
    public int[] relicStyles;
    public int[] arenaRelics;
    public int realm;
    public int stage;
    public double cultivation;
    public double cultivationSeconds;
    public double giftBoostSeconds;
    public long giftBoostRevision;
    public const int CoreFormationRealm = 2;
    public const int NascentSoulRealm = 3;
    public const int HeavenlyRealm = 4;
    public const int DemigodRealm = 5;
    public const int PrimordialRealm = 7;
    public bool innerSect;
    public SectPosition position;
    public long positionRevision;
    [NonSerialized] public float lastEncouragement = -100f;
    [NonSerialized] public float lastGenderChange = -100f;
    [NonSerialized] public float breakthroughTime = -100f;

    public static string[] Realms => PublishedRealms.Names;
    private static readonly string[] Stages = { "Sơ kỳ", "Trung kỳ", "Hậu kỳ", "Đại viên mãn" };

    private bool FinalStage => realm == Realms.Length - 1 && stage == 3;
    public bool Complete => FinalStage && cultivation >= Required * .9999;
    public bool IsSimulation => userId != null && userId.StartsWith("simulation:", StringComparison.Ordinal);
    public int Gender => appearance / 2;
    public bool HasCave => innerSect;
    public int[] gemInventory;
    public int[] gemEquipped;
    public string[] ownedTitles;
    public int[] ownedOutfits;
    public int peachOutfitStars;
    public int PeachOutfitStars => HasPeachOutfit ? UnityEngine.Mathf.Clamp(peachOutfitStars, 1, 10) : 0;
    public int[] outfitStars;
    public int equippedOutfit;
    public const int OutfitStatBonus = 25;
    public int EquippedOutfitStatBonus => equippedOutfit >= 1 && equippedOutfit <= 6 &&
        ownedOutfits != null && Array.IndexOf(ownedOutfits, equippedOutfit) >= 0 ? OutfitStatBonus : 0;
    public static (int crit, int critDamage, int ultimate, int reduction, int shield,
        int criticalReduction, int cooldownReduction, int openingExecute, int monsterGold) OutfitBonus(int id) => id switch
    {
        1 => (5, 5, 0, 0, 0, 0, 0, 0, 0),
        2 => (0, 0, 0, 0, 0, 0, 0, 0, 30),
        3 => (0, 0, 0, 5, 0, 5, 0, 0, 0),
        4 => (0, 0, 5, 0, 0, 0, 5, 0, 0),
        5 => (0, 0, 0, 0, 5, 0, 0, 0, 0),
        6 => (0, 0, 0, 0, 0, 0, 0, 1, 0),
        _ => default
    };
    public (int crit, int critDamage, int ultimate, int reduction, int shield,
        int criticalReduction, int cooldownReduction, int openingExecute, int monsterGold) EquippedOutfitBonus =>
        EquippedOutfitStatBonus > 0 ? OutfitBonus(equippedOutfit) : default;
    public bool HasPeachOutfit => ownedOutfits!=null && Array.IndexOf(ownedOutfits,1)>=0;
    public string equippedTitle;
    public bool HasTopDonorTitle => ownedTitles!=null && Array.IndexOf(ownedTitles,"kim-duyen-chi-ton")>=0;
    public bool HasBeastChampionTitle => ownedTitles!=null && Array.IndexOf(ownedTitles,"van-thu-chi-ton")>=0;
    public bool HasArenaChampionTitle => ownedTitles!=null && Array.IndexOf(ownedTitles,"loi-dai-vo-song")>=0;
    public bool HasThienDuyenTitle => ownedTitles!=null && Array.IndexOf(ownedTitles,"thien-duyen-hoi-tu")>=0;
    public int CultivationSpeed => HasCave ? 3 : 1;
    public double Required => PublishedRealms.Get(realm).firstStageXp * (1 + stage * .3);
    public float Progress => Complete ? .9999f : (float)(cultivation / Required);
    public string Rank => RankFor(realm, stage);

    public static string RankFor(int realm, int stage)
    {
        realm = Math.Max(0, Math.Min(Realms.Length - 1, realm));
        if (realm == 0) return "Luyện Khí tầng " + (Math.Max(0, Math.Min(8, stage)) + 1);
        return Realms[realm] + " · " + Stages[Math.Max(0, Math.Min(Stages.Length - 1, stage))];
    }
    public string Title => position == SectPosition.SectMaster ? "Chưởng môn" :
        position == SectPosition.Patriarch ? "Lão tổ" :
        realm >= HeavenlyRealm ? "Đại trưởng lão" :
        realm == NascentSoulRealm ? "Trưởng lão" :
        realm == CoreFormationRealm ? "Chấp sự" :
        innerSect ? "Đệ tử nội môn" : "Đệ tử ngoại môn";

    public void ChangeGender(int variation)
    {
        appearanceRevision = Math.Max(appearanceRevision + 1, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        appearance = (1 - Gender) * 2 + Math.Max(0, Math.Min(1, variation));
    }

    public void EnterInnerSect()
    {
        innerSect = true;
    }

    public bool Gain(double amount)
    {
        if (Complete || amount <= 0 || double.IsNaN(amount) || double.IsInfinity(amount)) return false;
        cultivation += amount;
        bool advanced = false;
        while (!Complete && cultivation >= Required)
        {
            if (WaitingForMounts)
            {
                cultivation = Required;
                break;
            }
            cultivation -= Required;
            AdvanceStage();
            advanced = true;
        }
        if (FinalStage) cultivation = Math.Min(cultivation, Required * .9999);
        return advanced;
    }

    public void ActivateGiftBoost(double durationSeconds = 3600)
    {
        giftBoostSeconds = durationSeconds;
        giftBoostRevision = Math.Max(giftBoostRevision+1,DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
    }

    public double offlineGiftXp;
    public double mobileTrainingUntil,mobileEarnedXp;
    public bool offlineTraining;
    public double offlineTrainingAt;

    public bool Cultivate(double seconds, double sectMultiplier = 1)
    {
        if (offlineTraining) return false;
        cultivationSeconds += seconds;
        double boosted = Math.Min(seconds, Math.Max(0, giftBoostSeconds));
        giftBoostSeconds -= boosted;
        double realmMultiplier = realm >= DemigodRealm ? .2 : 1;
        return Gain((seconds + 2 * boosted) * CultivationSpeed * sectMultiplier * realmMultiplier * (1+.1*Math.Max(0,Math.Min(2,mentorshipBonusCount>0?mentorshipBonusCount:(mentorshipBonus?1:0)))) * (position==SectPosition.SectMaster?1.1:1) * (HasThienDuyenTitle?1.05:1) * (HasTopDonorTitle ? 1.10 : 1));
    }

    public void EnsureRealmMembership()
    {
        if (realm >= CoreFormationRealm && !innerSect) EnterInnerSect();
    }

    private void AdvanceStage()
    {
        stage++;
        if (stage >= (realm == 0 ? 9 : 4))
        {
            stage = 0;
            realm++;
        }
        EnsureRealmMembership();
    }

    public void AdvanceGiftMinor()
    {
        if (FinalStage) { cultivation = Required * .9999; return; }
        if (WaitingForMounts)
        {
            cultivation = Required;
            return;
        }
        if (realm == 0)
        {
            stage += 3;
            if (stage >= 9)
            {
                realm = 1;
                stage = 0;
            }
        }
        else AdvanceStage();
        EnsureRealmMembership();
        cultivation = 0;
    }

    public void AdvanceMajor(int count)
    {
        if (count <= 0 || realm >= EternalRealm) return;
        int destination = Math.Min(EternalRealm, realm + count);
        if (destination == EternalRealm && !HasAllMounts)
        {
            realm = destination - 1;
            stage = 3;
            cultivation = Required;
            EnsureRealmMembership();
            return;
        }
        realm = destination;
        EnsureRealmMembership();
        stage = 0;
        cultivation = 0;
    }

    public void RaiseToDemigod()
    {
        if (realm >= DemigodRealm) return;
        realm = DemigodRealm;
        EnsureRealmMembership();
        stage = 0;
        cultivation = 0;
    }

    public int CompareRealm(DiscipleState other)
    {
        int major = realm.CompareTo(other.realm);
        return major != 0 ? major : stage.CompareTo(other.stage);
    }

    public void Migrate(int version)
    {
        EnsureRealmMembership();
        // Version 1 allowed a tenth Qi layer. Carry it into Foundation Establishment.
        if (version < 2 && realm == 0 && stage == 9)
        {
            realm = 1;
            stage = 0;
            cultivation = 0;
        }
        if (FinalStage) cultivation = Math.Min(cultivation, Required * .9999);
    }

    public bool IsValid()
    {
        return !string.IsNullOrWhiteSpace(userId) && realm >= 0 && realm < Realms.Length &&
            stage >= 0 && stage < (realm == 0 ? 9 : 4) &&
            position >= SectPosition.Disciple && position <= SectPosition.SectMaster &&
            cultivationSeconds >= 0 && !double.IsNaN(cultivationSeconds) && !double.IsInfinity(cultivationSeconds) &&
            cultivation >= 0 && !double.IsNaN(cultivation) && !double.IsInfinity(cultivation);
    }
}


// Server entries use permanent sequential IDs. A longer catalog unlocks the former cap.
public static class PublishedRealms
{
    [Serializable] public sealed class Entry
    {
        public int id;
        public string name;
        public double firstStageXp;
        public double baseAttack;
    }
    [Serializable] sealed class Document { public int version; public Entry[] realms; }
    const string CacheKey = "Cultivation.PublishedRealms.v1";
    const string Endpoint = "https://tutienonline.peacee1.io.vn/api/mobile/realms";
    static Document current;
    static string[] names;
    public static string[] Names { get { Initialize(); return names; } }
    public static Entry Get(int id) { Initialize(); return current.realms[Math.Max(0, Math.Min(id,current.realms.Length-1))]; }
    public static bool Ready { get; private set; }

    static void Initialize()
    {
        if (current != null) return;
        var bundled = UnityEngine.Resources.Load<UnityEngine.TextAsset>("RealmCatalog");
        Install(bundled.text);
        if (UnityEngine.PlayerPrefs.HasKey(CacheKey)) Install(UnityEngine.PlayerPrefs.GetString(CacheKey));
    }

    static bool Install(string json)
    {
        Document doc;
        try { doc=UnityEngine.JsonUtility.FromJson<Document>(json); }
        catch (ArgumentException) { return false; }
        if(doc==null || doc.version<1 || doc.realms==null || doc.realms.Length<11 || doc.realms.Length>256) return false;
        if(current!=null && (doc.version<=current.version || doc.realms.Length<current.realms.Length)) return false;
        var newNames=new string[doc.realms.Length];
        for(int i=0;i<doc.realms.Length;i++)
        {
            var r=doc.realms[i];
            if(r==null || r.id!=i || string.IsNullOrWhiteSpace(r.name) ||
               !(r.firstStageXp>0 && r.firstStageXp<=1e30 && r.baseAttack>0 && r.baseAttack<=1e30)) return false;
            if(current!=null && i<current.realms.Length)
            {
                var old=current.realms[i];
                if(old.name!=r.name || old.firstStageXp!=r.firstStageXp || old.baseAttack!=r.baseAttack) return false;
            }
            newNames[i]=r.name;
        }
        current=doc;
        names=newNames;
        return true;
    }

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void StartSync()
    {
        Ready=false;
        Initialize();
        var host=new UnityEngine.GameObject("Realm catalog");
        UnityEngine.Object.DontDestroyOnLoad(host);
        host.AddComponent<RealmCatalogSync>().StartCoroutine(Sync());
    }

    static System.Collections.IEnumerator Sync()
    {
        while(true)
        {
            using(var request=UnityEngine.Networking.UnityWebRequest.Get(Endpoint))
            {
                request.timeout=6;
                yield return request.SendWebRequest();
                if(request.result==UnityEngine.Networking.UnityWebRequest.Result.Success && Install(request.downloadHandler.text))
                {
                    UnityEngine.PlayerPrefs.SetString(CacheKey,request.downloadHandler.text);
                    UnityEngine.PlayerPrefs.Save();
                }
            }
            Ready=true;
            yield return new UnityEngine.WaitForSecondsRealtime(30);
        }
    }
}
