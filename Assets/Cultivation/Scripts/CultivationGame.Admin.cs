using System;
using System.IO;
using UnityEngine;

public sealed partial class CultivationGame
{
    [Serializable] private sealed class AdminContestCommand
    {
        public string userId;
        public string sect;
    }
    private float nextAdminCommandCheck;
    private void UpdateAdminCommands()
    {
        if (world == null || world.SiegeBusy || world.IsFocusing ||
            Time.unscaledTime < nextAdminCommandCheck) return;
        nextAdminCommandCheck = Time.unscaledTime + 1;
        string path = Path.Combine(Application.persistentDataPath, "admin-contest.json");
        if (!File.Exists(path)) return;
        try
        {
            var command = JsonUtility.FromJson<AdminContestCommand>(File.ReadAllText(path));
            if (command == null || command.sect != (bloodSect ? "huyetkhe" : "linhkhe") ||
                !byId.TryGetValue(command.userId, out DiscipleState challenger) || HasDeparted(command.userId)) return;
            var result = new CultivationReward();
            if (challenger.position == SectPosition.SectMaster)
            {
                DiscipleState opponent = null;
                foreach (DiscipleState candidate in disciples)
                {
                    if (candidate == challenger || HasDeparted(candidate.userId)) continue;
                    if (opponent == null || candidate.CompareRealm(opponent) > 0) opponent = candidate;
                }
                if (opponent == null) return;
                CultivationRules.ResolveDuel(challenger, opponent, result);
            }
            else CultivationRules.ContestSectMaster(challenger, disciples, result);
            RefreshWorld();
            if (result.loser != null)
                world.QueueDuel(challenger, result.winner == challenger ? result.loser : result.winner,
                    result, () => AnnounceContest(result, giftVoicePriority));
            else if (result.winner != null)
                AnnounceSpoken(result.winner.displayName + " trở thành chưởng môn.", giftVoicePriority);
            SaveProgress();
            nextProgressSync = Time.unscaledTime;
            File.Delete(path);
        }
        catch (Exception error) when (error is IOException || error is ArgumentException)
        {
            Debug.LogWarning("Không đọc được lệnh tranh đoạt: " + error.Message);
        }
    }
}
