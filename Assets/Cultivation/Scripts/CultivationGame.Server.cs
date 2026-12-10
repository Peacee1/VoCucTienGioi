using System.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public sealed partial class CultivationGame
{
    [Serializable] private sealed class DonationEvent
    {
        public string receiptId,userId,displayName,characterId;
        public long coins,receivedAt,appliedAt;
        public int milestone,beforeRealm,beforeStage,afterRealm,afterStage;
        public double beforeExp,afterExp;
    }
    private readonly List<DonationEvent> pendingDonationEvents=new List<DonationEvent>();
    private void QueueDonation(CultivationGift gift,DiscipleState state,int milestone,int beforeRealm,int beforeStage,double beforeExp)
    {
        if(state.IsSimulation||gift.receiptId.Contains("simulated_gift")||pendingDonationEvents.Any(e=>e.receiptId==gift.receiptId))return;
        long now=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        pendingDonationEvents.Add(new DonationEvent {receiptId=gift.receiptId,userId=state.userId,displayName=state.displayName,characterId=state.characterId,
            coins=gift.totalCoins,milestone=milestone,receivedAt=gift.receivedAt>0?gift.receivedAt:now,appliedAt=now,
            beforeRealm=beforeRealm,beforeStage=beforeStage,beforeExp=beforeExp,afterRealm=state.realm,afterStage=state.stage,afterExp=state.cultivation});
        nextProgressSync=Time.unscaledTime;
    }

    [Serializable] private sealed class ServerConfig
    {
        public string url;
        public string token;
    }

    [Serializable] private sealed class Departure
    {
        public string userId;
        public string eventId;
        public string destination;
        public string displayName;
        public SectPosition position;
        public bool innerSect;
    }

    [Serializable] private sealed class BlockedAdmission { public string userId; public string sect; }

    [Serializable] private sealed class ServerSave
    {
        public List<DiscipleState> disciples;
        public List<string> processedGiftIds;
        public List<Departure> membershipDepartures;
        public List<BlockedAdmission> blockedAdmissions;
        public List<string> archivedAccounts;
        public List<string> donationAcknowledgements;
    }

    private readonly HashSet<string> departedAccounts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Departure> departuresToPresent =
        new Dictionary<string, Departure>(StringComparer.OrdinalIgnoreCase);
    private sealed class PendingAdmission
    {
        public DiscipleState profile;
        public bool silentRestore;
        public readonly List<Action> actions = new List<Action>();
    }

    private readonly Dictionary<string, PendingAdmission> pendingAdmissions =
        new Dictionary<string, PendingAdmission>(StringComparer.OrdinalIgnoreCase);
    private ServerConfig serverConfig;
    private HttpClient progressClient;
    private Task<ServerSave> progressSync;
    private float nextProgressSync;

    private bool HasDeparted(string id) => departuresToPresent.ContainsKey(id);

    [Serializable] private sealed class SoloAdmission
    {
        public bool allowed;
        public int retryAfter;
    }
    [Serializable] private sealed class SoloAdmissionRequest
    {
        public string userId;
        public string requestId;
    }

    private async Task<SoloAdmission> RequestSoloAdmission(string userId, string requestId, bool cancel)
    {
        if (progressClient == null || serverConfig == null) return null;
        try
        {
            string endpoint = serverConfig.url.TrimEnd('/') + (cancel ? "/solo/cancel" : "/solo/admit");
            using var body = new StringContent(JsonUtility.ToJson(new SoloAdmissionRequest {
                userId = userId, requestId = requestId }), Encoding.UTF8, "application/json");
            using var response = await progressClient.PostAsync(endpoint, body);
            response.EnsureSuccessStatusCode();
            return JsonUtility.FromJson<SoloAdmission>(await response.Content.ReadAsStringAsync());
        }
        catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException || error is ObjectDisposedException)
        {
            Debug.LogWarning("Không kiểm tra được lượt solo: " + error.Message);
            return null;
        }
    }

    private bool StageAdmission(string id, string name, Action apply)
    {
        name=CultivationDisplayNames.Safe(name);
        if (progressClient == null || (byId.ContainsKey(id) && !HasDeparted(id)) ||
            id.StartsWith("simulation:", StringComparison.Ordinal)) return false;
        bool first = !pendingAdmissions.TryGetValue(id, out PendingAdmission admission);
        if (first)
        {
            admission = new PendingAdmission {
                profile = new DiscipleState {
                    userId = id, displayName = name, appearance = UnityEngine.Random.Range(0, portraits.Length),
                    joinedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                }
            };
            CultivationArtifactSelection.Ensure(admission.profile);
            pendingAdmissions.Add(id, admission);
        }
        admission.silentRestore = false;
        if (apply != null) admission.actions.Add(apply);
        nextProgressSync = Time.unscaledTime;
        return true;
    }

    private void ConfigureProgressServer()
    {
        string path = Path.Combine(Application.persistentDataPath, "cultivation-server.json");
        if (!File.Exists(path)) return;
        try
        {
            ServerConfig config = JsonUtility.FromJson<ServerConfig>(File.ReadAllText(path));
            if (config == null || string.IsNullOrWhiteSpace(config.token) ||
                !Uri.TryCreate(config.url, UriKind.Absolute, out Uri uri) || uri.Scheme != Uri.UriSchemeHttps)
                throw new ArgumentException("Cần URL HTTPS và token.");
            serverConfig = config;
            progressClient = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            progressClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", config.token);
            if (elixirSect)
            {
                // Old Dan Khe saves were local-only. Admission must resolve the authoritative
                // character before a cached low-level profile can be shown or uploaded.
                foreach (DiscipleState cached in disciples.Where(p => !p.IsSimulation).ToArray())
                {
                    if (cached.joinedAt <= 0) cached.joinedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    pendingAdmissions[cached.userId] = new PendingAdmission { profile = cached, silentRestore = true };
                    byId.Remove(cached.userId);
                    disciples.Remove(cached);
                }
            }
        }
        catch (Exception error) when (error is IOException || error is ArgumentException || error is FormatException)
        {
            Debug.LogWarning("Không đọc được cấu hình server tu vi: " + error.Message);
        }
    }

    private async Task<ServerSave> SendProgress(string json)
    {
        string endpoint = serverConfig.url.TrimEnd('/') + "/sync/" + (elixirSect ? "dankhe" : bloodSect ? "huyetkhe" : "linhkhe");
        using var body = new StringContent(json, Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await progressClient.PostAsync(endpoint, body);
        response.EnsureSuccessStatusCode();
        return JsonUtility.FromJson<ServerSave>(await response.Content.ReadAsStringAsync());
    }

    private void UpdateProgressServer()
    {
        PresentDepartures();
        if (progressClient == null) return;
        if (progressSync != null)
        {
            if (!progressSync.IsCompleted) return;
            if (progressSync.Status == TaskStatus.RanToCompletion)
                ApplyServerSave(progressSync.Result);
            else
                Debug.LogWarning("Không đồng bộ được tu vi với server: " + progressSync.Exception?.GetBaseException().Message);
            progressSync = null;
            nextProgressSync = Time.unscaledTime + 2;
        }
        if (Time.unscaledTime >= nextProgressSync)
        {
            SaveData snapshot = CaptureProgress();
            foreach (PendingAdmission admission in pendingAdmissions.Values)
                snapshot.admissions.Add(admission.profile);
            snapshot.donationEvents=pendingDonationEvents.Take(500).ToList();
            progressSync = SendProgress(JsonUtility.ToJson(snapshot));
        }
    }

    private void ApplyServerSave(ServerSave data)
    {
        if (data?.disciples == null) return;
        bool changed = false;
        if(data.donationAcknowledgements!=null)
        {
            var ack=new HashSet<string>(data.donationAcknowledgements,StringComparer.Ordinal);
            pendingDonationEvents.RemoveAll(e=>ack.Contains(e.receiptId));
        }
        if(data.archivedAccounts!=null)
        {
            var archived=new HashSet<string>(data.archivedAccounts,StringComparer.OrdinalIgnoreCase);
            foreach(var account in archived){pendingAdmissions.Remove(account);byId.Remove(account);world?.TryRemoveDisciple(account);}
            if(disciples.RemoveAll(p=>archived.Contains(p.userId))>0)changed=true;
        }
        var admitted = new List<PendingAdmission>();
        if (data.blockedAdmissions != null)
            foreach (BlockedAdmission blocked in data.blockedAdmissions)
                if (blocked != null && !string.IsNullOrWhiteSpace(blocked.userId))
                {
                    pendingAdmissions.Remove(blocked.userId);
                    Debug.Log("Tự chuyển tông đã tắt cho @" + blocked.userId);
                }
        var wingRecipients = new List<DiscipleState>();
        var newMounts = new List<(DiscipleState recipient, int mountId)>();
        if (data.membershipDepartures != null)
        {
            var activeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DiscipleState profile in data.disciples)
                if (profile != null) activeIds.Add(profile.userId);
            foreach (Departure departure in data.membershipDepartures)
            {
                if (departure == null || string.IsNullOrWhiteSpace(departure.userId) ||
                    string.IsNullOrWhiteSpace(departure.eventId)) continue;
                if (activeIds.Contains(departure.userId))
                {
                    departuresToPresent.Remove(departure.userId);
                    departedAccounts.Add(departure.eventId);
                    continue;
                }
                if (departedAccounts.Contains(departure.eventId)) continue;
                departuresToPresent[departure.userId] = departure;
            }
        }

        foreach (DiscipleState remote in data.disciples)
        {
            if (remote == null || !remote.IsValid() || remote.IsSimulation || HasDeparted(remote.userId)) continue;
            remote.displayName=CultivationDisplayNames.Safe(remote.displayName);
            if (!byId.TryGetValue(remote.userId, out DiscipleState local))
            {
                if (string.IsNullOrWhiteSpace(remote.displayName)) remote.displayName = remote.userId;
                CultivationArtifactSelection.Ensure(remote);
                byId.Add(remote.userId, remote);
                disciples.Add(remote);
                if (pendingAdmissions.TryGetValue(remote.userId, out PendingAdmission admission))
                {
                    pendingAdmissions.Remove(remote.userId);
                    admission.profile = remote;
                    admitted.Add(admission);
                }
                changed = true;
                continue;
            }

            bool offlineSync = local.offlineTraining || remote.offlineTraining ||
                local.offlineTrainingAt != remote.offlineTrainingAt;
            local.offlineGiftXp=Math.Max(local.offlineGiftXp,remote.offlineGiftXp);
            local.offlineTraining=remote.offlineTraining;
            local.offlineTrainingAt=remote.offlineTrainingAt;
            if(local.masterName!=remote.masterName || local.discipleName!=remote.discipleName || local.mentorshipBonus!=remote.mentorshipBonus || local.mentorshipBonusCount!=remote.mentorshipBonusCount)
            {local.masterName=remote.masterName;local.discipleName=remote.discipleName;local.mentorshipBonus=remote.mentorshipBonus;local.mentorshipBonusCount=remote.mentorshipBonusCount;changed=true;}
            if(!string.IsNullOrWhiteSpace(remote.displayName)&&local.displayName!=remote.displayName)
            {local.displayName=remote.displayName;changed=true;}
            if (remote.joinedAt > local.joinedAt)
            {
                local.joinedAt = remote.joinedAt;
                local.appearance = remote.appearance;
                local.position = remote.position;
                local.innerSect = remote.innerSect;
                local.giftBoostSeconds = remote.giftBoostSeconds;
                if (pendingAdmissions.TryGetValue(remote.userId, out PendingAdmission admission))
                {
                    pendingAdmissions.Remove(remote.userId);
                    admission.profile = local;
                    admitted.Add(admission);
                }
                changed = true;
            }
            if (remote.appearanceRevision > local.appearanceRevision)
            {
                local.appearance = remote.appearance;
                local.appearanceRevision = remote.appearanceRevision;
                changed = true;
            }
            if(remote.giftBoostRevision>local.giftBoostRevision)
            {
                local.giftBoostSeconds=remote.giftBoostSeconds;
                local.giftBoostRevision=remote.giftBoostRevision;changed=true;
            }
            if (remote.positionRevision > local.positionRevision)
            {
                local.positionRevision = remote.positionRevision;
                local.position = remote.position;
                local.innerSect = remote.innerSect;
                changed = true;
            }
            if(remote.mountRevision>local.mountRevision)
            {
                local.mountRevision=remote.mountRevision;local.mountId=remote.mountId;
                local.mountStars=remote.mountStars ?? new int[4];
                local.mountSet=remote.mountSet;local.extraMountStars=remote.extraMountStars;
                changed=true;
            }
            for (int id = 1; id <= 4; id++)
            {
                int stars = remote.MountStars(id);
                if (stars <= local.MountStars(id)) continue;
                if (local.MountStars(id) == 0) newMounts.Add((local, id));
                local.SetMountStars(id, stars);
                changed = true;
            }
            if (remote.wingRevision > local.wingRevision ||
                (local.wingRevision == 0 && local.wingId == 0 && remote.wingId >= 1 && remote.wingId <= DiscipleState.WingCatalogCount))
            {
                int wingIndex = remote.wingId - 1;
                bool gainedWing = wingIndex >= 0 && remote.wingStars != null &&
                    wingIndex < remote.wingStars.Length && remote.wingStars[wingIndex] >
                    (local.wingStars != null && wingIndex < local.wingStars.Length
                        ? local.wingStars[wingIndex] : local.wingId == remote.wingId ? 1 : 0);
                if (gainedWing && remote.wingId <= DiscipleState.WingCatalogCount)
                    wingRecipients.Add(local);
                local.wingId = remote.wingId;
                local.wingRevision = remote.wingRevision;
                changed = true;
            }
            if (remote.arenaRelics != null && !System.Linq.Enumerable.SequenceEqual(
                local.arenaRelics ?? Array.Empty<int>(),remote.arenaRelics))
            { local.arenaRelics=remote.arenaRelics;changed=true; }
            if (remote.relicStyles != null && !System.Linq.Enumerable.SequenceEqual(
                local.relicStyles ?? Array.Empty<int>(), remote.relicStyles))
            {
                local.relicStyles = remote.relicStyles;
                world.RefreshDiscipleSprite(local);
                changed = true;
            }
            if(local.characterId!=remote.characterId){local.characterId=remote.characterId;changed=true;}
            if(local.equippedOutfit!=remote.equippedOutfit){local.equippedOutfit=remote.equippedOutfit;changed=true;}
            if(local.peachOutfitStars!=remote.peachOutfitStars){local.peachOutfitStars=remote.peachOutfitStars;changed=true;}
            if(!(local.ownedOutfits??Array.Empty<int>()).SequenceEqual(remote.ownedOutfits??Array.Empty<int>())){local.ownedOutfits=remote.ownedOutfits;changed=true;}
            if(local.equippedTitle!=remote.equippedTitle){local.equippedTitle=remote.equippedTitle;changed=true;}
            if(!(local.ownedTitles??Array.Empty<string>()).SequenceEqual(remote.ownedTitles??Array.Empty<string>()))
            {local.ownedTitles=remote.ownedTitles;changed=true;}
            if(!(local.gemEquipped??Array.Empty<int>()).SequenceEqual(remote.gemEquipped??Array.Empty<int>()) ||
               !(local.gemInventory??Array.Empty<int>()).SequenceEqual(remote.gemInventory??Array.Empty<int>()))
            {local.gemEquipped=remote.gemEquipped;local.gemInventory=remote.gemInventory;changed=true;}

            if(remote.armorRevision!=local.armorRevision || remote.weapon10Stars!=local.weapon10Stars || !System.Linq.Enumerable.SequenceEqual(local.armor10Stars??Array.Empty<int>(),remote.armor10Stars??Array.Empty<int>()) || !System.Linq.Enumerable.SequenceEqual(local.armorEnhancements??Array.Empty<int>(),remote.armorEnhancements??Array.Empty<int>()) || !System.Linq.Enumerable.SequenceEqual(local.armorEquipped??Array.Empty<int>(),remote.armorEquipped??Array.Empty<int>()) || !System.Linq.Enumerable.SequenceEqual(local.armorInventory??Array.Empty<int>(),remote.armorInventory??Array.Empty<int>()))
            {local.armorInventory=remote.armorInventory;local.armorEquipped=remote.armorEquipped;local.armorEnhancements=remote.armorEnhancements;local.armor10Stars=remote.armor10Stars;local.weapon10Stars=remote.weapon10Stars;local.armorRevision=remote.armorRevision;changed=true;}
            local.equipmentBoxes=remote.equipmentBoxes;
            if(local.mountSet!=remote.mountSet || !System.Linq.Enumerable.SequenceEqual(local.extraMountStars??Array.Empty<int>(),remote.extraMountStars??Array.Empty<int>())) changed=true;
            local.mountSet = remote.mountSet;
            local.extraMountStars = remote.extraMountStars;
            if (remote.wingStars != null && !System.Linq.Enumerable.SequenceEqual(
                local.wingStars ?? System.Array.Empty<int>(), remote.wingStars))
            {
                local.wingStars = remote.wingStars;
                changed = true;
            }
            local.soulTideVictory |= remote.soulTideVictory;
            int comparison = remote.CompareRealm(local);
            if (!offlineSync && (comparison < 0 || (comparison == 0 && remote.cultivation <= local.cultivation))) continue;
            int previousRealm = local.realm;
            local.realm = remote.realm;
            local.stage = remote.stage;
            local.cultivation = remote.cultivation;
            local.cultivationSeconds = Math.Max(local.cultivationSeconds, remote.cultivationSeconds);
            QueueDemigodChallenge(local, previousRealm);
            changed = true;
        }

        if (changed)
        {
            RefreshWorld();
            foreach (var mount in newMounts)
                world.FocusMount(mount.recipient, mount.mountId, waitForSiege: true);
            foreach (DiscipleState recipient in wingRecipients)
                world.FocusWingGift(recipient);
            foreach (PendingAdmission admission in admitted)
            {
                if (admission.silentRestore) continue;
                AnnounceSpoken(admission.profile.cultivationSeconds > 0 || admission.profile.realm > 0 || admission.profile.stage > 0
                    ? "Chào mừng " + admission.profile.displayName + " đã trở lại, cảnh giới " + admission.profile.Rank + " vẫn còn nguyên đó."
                    : admission.profile.displayName + " đã gia nhập " + SectName + ".", joinVoicePriority);
                welcomedReturning.Add(admission.profile.userId);
                world.FocusJoin(admission.profile);
                foreach (Action action in admission.actions) action();
            }
            SaveProgress();
        }
        if (data.processedGiftIds != null)
            foreach (string receipt in data.processedGiftIds)
                if (!string.IsNullOrWhiteSpace(receipt) && processedGifts.Add(receipt))
                    savedGiftIds.Add(receipt);
        while (savedGiftIds.Count > 10000)
        {
            processedGifts.Remove(savedGiftIds[0]);
            savedGiftIds.RemoveAt(0);
        }
        SaveProgress();
    }

    private void PresentDepartures()
    {
        if (departuresToPresent.Count == 0) return;
        var shown = new List<string>();
        foreach (var entry in departuresToPresent)
        {
            if (!world.TryRemoveDisciple(entry.Key)) continue;
            if (byId.TryGetValue(entry.Key, out DiscipleState departed))
            {
                byId.Remove(entry.Key);
                disciples.Remove(departed);
            }
            Departure notice = entry.Value;
            var oldRole = new DiscipleState { position = notice.position, innerSect = notice.innerSect };
            string destination = notice.destination == "dankhe" ? "Đan Khê Tông" : notice.destination == "huyetkhe" ? "Huyết Khê Tông" : "Linh Khê Tông";
            if (notice.destination != "tiktok") AnnounceSpoken(notice.displayName + ", " + oldRole.Title +
                " của " + SectName + ", đã rời tông sang " + destination + ".", giftVoicePriority);
            departedAccounts.Add(notice.eventId);
            shown.Add(entry.Key);
        }
        if (shown.Count == 0) return;
        foreach (string id in shown) departuresToPresent.Remove(id);
        RefreshWorld();
        SaveProgress();
    }
    private void ResolveSoloTarget(DiscipleState challenger, string targetName)
        => ResolveSoloAcrossSects(challenger.userId, challenger.displayName, targetName);

    private async void ResolveSoloAcrossSects(string challengerId,string challengerName,string targetName)
    {
        if(requestingSolo||switchingSect||SectBattle.SoloActive||world.SiegeBusy)return;
        if(string.IsNullOrWhiteSpace(targetName))return;
        string origin=elixirSect?"dankhe":bloodSect?"huyetkhe":"linhkhe";
        var candidates=new Dictionary<string,(DiscipleState state,string sect)>(StringComparer.OrdinalIgnoreCase);
        foreach(var p in disciples)candidates[p.userId]=(p,origin);
        requestingSolo=true;
        try
        {
            if(serverConfig!=null)
            {
                using var client=new HttpClient {Timeout=TimeSpan.FromSeconds(10)};
                foreach(string sect in new[]{"linhkhe","huyetkhe","dankhe"})
                {
                    using var request=new HttpRequestMessage(HttpMethod.Post,serverConfig.url.TrimEnd('/')+"/sync/"+sect);
                    request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",serverConfig.token);
                    request.Content=new StringContent("{}",Encoding.UTF8,"application/json");
                    using var response=await client.SendAsync(request);
                    response.EnsureSuccessStatusCode();
                    var roster=JsonUtility.FromJson<ServerSave>(await response.Content.ReadAsStringAsync());
                    if(roster?.disciples!=null)foreach(var p in roster.disciples)
                        if(!p.IsSimulation)candidates[p.userId]=(p,sect);
                }
            }
        }
        catch(Exception error){Debug.LogWarning("Không tải được đội hình solo: "+error.Message);return;}
        finally{requestingSolo=false;}
        if(this==null||switchingSect||origin!=(elixirSect?"dankhe":bloodSect?"huyetkhe":"linhkhe"))return;
        if(!candidates.TryGetValue(challengerId,out var challenger))return;
        targetName=targetName.Trim().TrimStart('+').Trim().TrimStart('@');
        var matches=new List<(DiscipleState state,string sect)>();
        foreach(var p in candidates.Values)if(string.Equals(p.state.userId,targetName,StringComparison.OrdinalIgnoreCase))matches.Add(p);
        if(matches.Count==0)foreach(var p in candidates.Values)if(string.Equals(p.state.displayName,targetName,StringComparison.OrdinalIgnoreCase))matches.Add(p);
        if(matches.Count!=1){world.QueueComment(challenger.state,matches.Count>1?"Trùng tên, hãy dùng @TikTok.":"Không tìm thấy tu sĩ trong ba tông.");return;}
        var target=matches[0];
        StartSolo(challenger.state,target.state,opponentBlood:target.sect=="huyetkhe",
            challengerSect:challenger.sect,opponentSect:target.sect);
    }
}
