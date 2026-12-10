using System;
using Cultivation.Expedition;
using UnityEngine;

public sealed partial class ExpeditionBeastView
{
    [Serializable]
    private sealed class BossCast
    {
        public int id, skill;
        public float x, y, dx, dy, length;
        public double at, impactAt;
        public BossPoint[] points;
    }

    [Serializable]
    private sealed class BossPoint { public float x, y; }

    private BossCast activeBossCast;
    private int drawnBossCast;
    private bool bossImpactShown;
    private const int BossImpactPointLimit = 12;
    private readonly SpriteRenderer[] bossFx = new SpriteRenderer[BossImpactPointLimit];
    private readonly Vector3[] bossFxSize = new Vector3[BossImpactPointLimit];
    private readonly Sprite[,] bossArt = new Sprite[4, 2];
    private const int BossImpactFps = 30;
    private const int BossImpactFrameCount = 18;
    private const double BossImpactDuration = (double)BossImpactFrameCount / BossImpactFps;
    private readonly ResourceRequest[,] bossImpactFrames = new ResourceRequest[4, BossImpactFrameCount];

    private void UpdateBossSkillVisuals(double serverTime)
    {
        var cast = activeBossCast;
        if (cast == null || cast.skill < 1 || cast.skill > 4 || serverTime >= cast.impactAt + BossImpactDuration)
        {
            if (drawnBossCast == 0) return;
            foreach (var effect in bossFx) if (effect) effect.enabled = false;
            drawnBossCast = 0;
            return;
        }

        bool impact = serverTime >= cast.impactAt;
        if (drawnBossCast != cast.id || bossImpactShown != impact)
        {
            drawnBossCast = cast.id;
            bossImpactShown = impact;
            LoadBossImpactFrames(cast.skill);
            SetBossSkillSprites(cast, impact);
        }

        double elapsedImpact = serverTime - cast.impactAt;
        float progress = impact
            ? Mathf.Clamp01((float)(elapsedImpact / BossImpactDuration))
            : Mathf.Clamp01((float)((serverTime - cast.at) / Math.Max(.01, cast.impactAt - cast.at)));
        float alpha = impact
            ? .94f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.28f, 1f, progress)))
            : Mathf.Lerp(.45f, .88f, progress) + .08f * Mathf.Sin(progress * Mathf.PI * 4f);
        int frame = Mathf.Clamp((int)(elapsedImpact * BossImpactFps), 0, BossImpactFrameCount - 1);
        var request = bossImpactFrames[cast.skill - 1, frame];
        Sprite impactFrame = impact && request != null && request.isDone ? request.asset as Sprite : null;
        for (int i = 0; i < bossFx.Length; i++)
        {
            var effect = bossFx[i];
            if (!effect || !effect.enabled) continue;
            if (impactFrame) effect.sprite = impactFrame;
            effect.color = new Color(1f, 1f, 1f, alpha);
            var bounds = effect.sprite.bounds.size;
            float scaleX = bossFxSize[i].x / bounds.x;
            float scaleY = bossFxSize[i].y / bounds.y;
            if (impact) scaleX = scaleY = Mathf.Min(scaleX, scaleY);
            effect.transform.localScale = new Vector3(scaleX, scaleY, 1f);
        }
    }

    private void LoadBossImpactFrames(int skill)
    {
        int row = skill - 1;
        if (bossImpactFrames[row, 0] != null) return;
        for (int i = 0; i < BossImpactFrameCount; i++)
            bossImpactFrames[row, i] =
                GameResources.LoadAsync<Sprite>($"Mobile/UI/Expedition/Boss-Skill-{skill}-Anim-{i + 1:00}");
    }

    private void SetBossSkillSprites(BossCast cast, bool impact)
    {
        int skill = cast.skill;
        int phaseIndex = impact ? 1 : 0;
        var art = bossArt[skill - 1, phaseIndex];
        if (!art)
        {
            string phaseName = impact ? "Impact" : "Warning";
            art = bossArt[skill - 1, phaseIndex] =
                GameResources.Load<Sprite>($"Mobile/UI/Expedition/Boss-Skill-{skill}-{phaseName}");
        }
        int count = skill == 3 ? Mathf.Min(BossImpactPointLimit, cast.points?.Length ?? 0) : 1;
        Vector2 origin = new Vector2(cast.x, cast.y);
        Vector2 forward = new Vector2(cast.dx, cast.dy);
        float direction = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
        for (int i = 0; i < bossFx.Length; i++)
        {
            var effect = bossFx[i];
            if (i >= count || !art)
            {
                if (effect) effect.enabled = false;
                continue;
            }
            if (!effect) bossFx[i] = effect = SpriteChild(transform, art, Color.white);
            effect.sprite = art;
            Vector2 ground = skill == 3 ? new Vector2(cast.points[i].x, cast.points[i].y) : origin;
            if (skill == 2) ground += forward * (cast.length * .5f);
            float width = skill == 1 ? 32f : skill == 2 ? cast.length : skill == 3 ? 7f : 28f;
            float height = skill == 2 ? 4f : width;
            effect.transform.localPosition = ExpeditionTerrain.Project(ground);
            bossFxSize[i] = new Vector3(width, height, 1f);
            effect.transform.localRotation = Quaternion.Euler(0, 0, skill == 2 ? direction : skill == 4 ? direction - 90f : 0f);
            effect.sortingOrder = ExpeditionTerrain.DepthOrder(effect.transform.localPosition.y + height * .5f) - 2;
            effect.enabled = true;
        }
    }
}
