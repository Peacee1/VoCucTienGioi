using System.Collections.Generic;

public sealed class CultivationReward
{
    public int milestone;
    public DiscipleState winner;
    public DiscipleState loser;
}

public static class CultivationRules
{
    public static readonly int[] GiftMilestones = { 1, 5, 10, 20, 50, 200 };

    public static int Milestone(long totalCoins)
    {
        for (int i = GiftMilestones.Length - 1; i >= 0; i--)
            if (totalCoins >= GiftMilestones[i]) return GiftMilestones[i];
        return 0;
    }

    public static CultivationReward ApplyGift(DiscipleState disciple, long totalCoins,
        IReadOnlyList<DiscipleState> disciples, bool deferContest = false)
    {
        var result = new CultivationReward { milestone = Milestone(totalCoins) };
        switch (result.milestone)
        {
            case 1:
                for (int i = 0; i < totalCoins; i++)
                    ApplyOneCoinReward(disciple);
                break;
            case 5:
                disciple.EnterInnerSect();
                disciple.ActivateGiftBoost();
                for (int i = 0; i < 5; i++) ApplyOneCoinReward(disciple);
                break;
            case 10:
                disciple.EnterInnerSect();
                ApplyTrainingTime(disciple, 12 * 3600);
                disciple.ActivateGiftBoost(3 * 3600);
                break;
            case 20:
                // Same cultivation reward as 10 coins, plus the sect-master challenge.
                disciple.EnterInnerSect();
                ApplyTrainingTime(disciple, 12 * 3600);
                disciple.ActivateGiftBoost(3 * 3600);
                if (!deferContest) ContestSectMaster(disciple, disciples, result);
                break;
            case 50:
                disciple.EnterInnerSect();
                ApplyTrainingTime(disciple, 3 * 86400);
                if (!deferContest) ContestSectMaster(disciple, disciples, result);
                break;
            case 200:
                disciple.EnterInnerSect();
                for (int id = 1; id <= 4; id++) disciple.SetMountStars(id, 1);
                if (disciple.realm >= DiscipleState.EternalRealm)
                {
                    // Apply sequentially so each reward uses the current minor realm's EXP cost.
                    ApplyTrainingTime(disciple, 10 * 86400);
                }
                else
                {
                    int targetRealm = DiscipleState.EternalRealm;
                    disciple.AdvanceMajor(targetRealm - disciple.realm);
                }
                if (!deferContest) ContestSectMaster(disciple, disciples, result);
                break;
        }
        return result;
    }

    private static void ApplyOneCoinReward(DiscipleState disciple)
    {
        ApplyTrainingTime(disciple, 3600);
    }

    private static void ApplyTrainingTime(DiscipleState disciple, double seconds)
    {
        while (!disciple.Complete && seconds > 0)
        {
            double speed = disciple.CultivationSpeed * (disciple.realm >= DiscipleState.DemigodRealm ? .2 : 1);
            double needed = System.Math.Max(0, disciple.Required - disciple.cultivation);
            double used = System.Math.Min(seconds, needed / speed);
            int oldRealm = disciple.realm;
            int oldStage = disciple.stage;
            double giftXp = used * speed + (used * speed >= needed ? 0.000001 : 0);
            disciple.offlineGiftXp += giftXp;
            disciple.Gain(giftXp);
            seconds -= used;
            if (oldRealm == disciple.realm && oldStage == disciple.stage) break;
        }
    }

    private static void ApplyTenCoinReward(DiscipleState disciple, double eternalFraction = .5)
    {
        disciple.EnterInnerSect();
        if (disciple.realm == 0)
            disciple.AdvanceMajor(DiscipleState.CoreFormationRealm);
        else if (disciple.realm >= DiscipleState.CoreFormationRealm && disciple.realm < DiscipleState.HeavenlyRealm)
        {
            int steps = DiscipleState.HeavenlyRealm - disciple.realm;
            disciple.AdvanceMajor(steps);
            disciple.Gain(disciple.Required * .1667 * (3 - steps));
        }
        else if (disciple.realm < DiscipleState.HeavenlyRealm)
            disciple.AdvanceMajor(3);
        else
        {
            double giftXp = disciple.Required * (disciple.realm == DiscipleState.EternalRealm ? eternalFraction : .5);
            disciple.offlineGiftXp += giftXp;
            disciple.Gain(giftXp);
        }
    }

    private static void ApplyFiftyCoinReward(DiscipleState disciple)
    {
        disciple.EnterInnerSect();
        int majorSteps = disciple.realm >= DiscipleState.HeavenlyRealm
            ? 2
            : DiscipleState.HeavenlyRealm - disciple.realm + 1;
        disciple.AdvanceMajor(majorSteps);
    }

    public static void EnsureSingleSectMaster(IReadOnlyList<DiscipleState> disciples)
    {
        DiscipleState master = null;
        foreach (DiscipleState candidate in disciples)
        {
            if (candidate.position != SectPosition.SectMaster) continue;
            if (master == null)
            {
                master = candidate;
                continue;
            }
            DiscipleState winner = candidate.positionRevision > master.positionRevision ||
                (candidate.positionRevision == master.positionRevision &&
                 CultivationSiege.CombatPower(candidate) > CultivationSiege.CombatPower(master)) ? candidate : master;
            (winner == candidate ? master : candidate).position = SectPosition.Patriarch;
            master = winner;
        }
    }

    public static void ContestSectMaster(DiscipleState challenger,
        IReadOnlyList<DiscipleState> disciples, CultivationReward result)
    {
        DiscipleState incumbent = null;
        foreach (DiscipleState candidate in disciples)
        {
            if (candidate.position == SectPosition.SectMaster)
            {
                incumbent = candidate;
                break;
            }
        }

        if (incumbent == null || incumbent == challenger)
        {
            challenger.EnterInnerSect();
            challenger.position = SectPosition.SectMaster;
            challenger.positionRevision = System.Math.Max(challenger.positionRevision + 1,
                System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            result.winner = challenger;
            return;
        }

        ResolveDuel(challenger, incumbent, result);
    }

    public static void ResolveDuel(DiscipleState challenger, DiscipleState incumbent, CultivationReward result)
    {
        challenger.EnterInnerSect();
        incumbent.EnterInnerSect();
        // Reserve the two participants; roles change only after the arena returns a result.
        result.winner = challenger;
        result.loser = incumbent;
    }

    public static void CompleteDuel(DiscipleState winner, DiscipleState loser, CultivationReward result)
    {
        result.winner = winner;
        result.loser = loser;
        result.winner.position = SectPosition.SectMaster;
        result.loser.position = SectPosition.Patriarch;
        long revision = System.Math.Max(System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            System.Math.Max(winner.positionRevision, loser.positionRevision) + 1);
        result.winner.positionRevision = result.loser.positionRevision = revision;
    }
}
