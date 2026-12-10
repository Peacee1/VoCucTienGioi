using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class MobileGameMenus
{
    private const string ContributionPath = "Sections/Contribution/";

    [Serializable]
    private sealed class ContributionState
    {
        public string day, sect, message;
        public int level, cost, used, limit;
        public long xp, required, points, balance;
    }

    [Serializable]
    private sealed class ContributionSubmission
    {
        public string day, sect, requestId;
    }

    private ContributionState contribution;
    private ContributionSubmission pendingContribution;
    private bool contributionBusy;
    private string contributionNote;
    private float contributionReadAt = float.NegativeInfinity;
    private Button contributeButton;
    private RawImage contributionFill;
    private float contributionFillWidth;
    private Text contributionExperience, contributionPoints, contributionAttempts;

    private void BindContribution()
    {
        contributeButton = SectControl<Button>(ContributionPath + "Donate");
        contributionFill = SectControl<RawImage>(ContributionPath + "Progress Fill");
        contributionFillWidth = contributionFill.rectTransform.sizeDelta.x;
        contributionExperience = FindContributionLabel("Experience");
        contributionPoints = FindContributionLabel("Points");
        contributionAttempts = FindContributionLabel("Attempts");
        contributeButton.onClick.RemoveAllListeners();
        contributeButton.onClick.AddListener(() =>
        {
            if (contributionBusy || contribution == null) return;
            pendingContribution ??= new ContributionSubmission
            {
                day = contribution.day,
                sect = contribution.sect,
                requestId = Guid.NewGuid().ToString("N")
            };
            StartCoroutine(RequestContribution(pendingContribution, sectDataRevision));
        });
    }

    private Text FindContributionLabel(string name)
    {
        var item = sectLayout.Find(ContributionPath + name);
        return item ? item.GetComponent<Text>() : null;
    }

    private void ClearContribution()
    {
        contribution = null;
        pendingContribution = null;
        contributionBusy = false;
        contributionNote = null;
        contributionReadAt = float.NegativeInfinity;
    }

    private void DrawContribution(bool knownSect)
    {
        if (knownSect && !contributionBusy && Time.unscaledTime - contributionReadAt > 20f)
            StartCoroutine(RequestContribution(null, sectDataRevision));
        RenderContribution();
    }

    private void RenderContribution()
    {
        var data = contribution;
        string level = data == null ? "Cấp —" : $"Cấp {data.level}";
        string experience = data == null
            ? "Đang tải EXP…"
            : $"{data.xp.ToString("N0", shopCulture)} / {data.required.ToString("N0", shopCulture)} EXP";
        string points = data?.points.ToString("N0", shopCulture) ?? "—";
        string attempts = data == null ? "—" : $"{data.used} / {data.limit}";
        var description = SectControl<Text>(ContributionPath + "Description");
        description.text = level;
        if (contributionExperience) contributionExperience.text = experience;
        else description.text += " · " + experience;
        if (contributionPoints) contributionPoints.text = "Cống hiến\n" + points;
        else description.text += "\nCống hiến: " + points;
        if (contributionAttempts) contributionAttempts.text = "Lượt hôm nay\n" + attempts;
        else description.text += "\nLượt hôm nay: " + attempts;
        SectControl<Text>(ContributionPath + "Balance").text =
            "Tiền đồng  ·  " + (data?.balance.ToString("N0", shopCulture) ?? "—");
        float progress = data != null && data.required > 0 ? Mathf.Clamp01((float)data.xp / data.required) : 0f;
        contributionFill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, contributionFillWidth * progress);
        contributionFill.uvRect = new Rect(0, 0, progress, 1);
        contributeButton.interactable = !contributionBusy && data != null &&
            (pendingContribution != null || (data.used < data.limit && data.balance >= data.cost));
        SectControl<Text>(ContributionPath + "Donate/Label").text =
            pendingContribution == null ? "Đóng góp · 2.500 tiền đồng" : "Thử lại đóng góp";
        SectControl<Text>(ContributionPath + "Status").text = contributionNote ??
            (data != null && data.used >= data.limit ? "Hết lượt hôm nay. Làm mới lúc 00:00." :
             data != null && data.balance < data.cost ? "Cần 2.500 tiền đồng để đóng góp." :
             "+100 Cống hiến  ·  +2.500 EXP Tông Môn");
    }

    private IEnumerator RequestContribution(ContributionSubmission submission, int revision)
    {
        contributionBusy = true;
        contributionNote = submission == null ? null : "Đang đóng góp…";
        RenderContribution();
        var reply = new ApiReply();
        yield return Request("mobile/sect-contribution", submission == null ? null : JsonUtility.ToJson(submission),
            json =>
            {
                if (revision != sectDataRevision) return;
                var result = JsonUtility.FromJson<ContributionState>(json);
                if (result == null || result.level < 1 || result.required < 1)
                    throw new ArgumentException("Missing sect contribution state.");
                contribution = result;
                contributionNote = result.message;
                walletBalance = result.balance;
                if (shopState != null) shopState.balance = result.balance;
            }, reply, note => { if (revision == sectDataRevision) contributionNote = note; });
        if (revision != sectDataRevision) yield break;
        if (submission != null && reply.ok) pendingContribution = null;
        contributionBusy = false;
        contributionReadAt = Time.unscaledTime;
        RenderContribution();
    }
}
