using System.Collections;
using UnityEngine.Networking;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed partial class MobileFishingPond : Graphic, IPointerClickHandler
{
    public const string ScenePath = "Assets/Scenes/Mobile/LinhNguHo.unity";
    [SerializeField] private Text status;
    [SerializeField] private Text actionLabel;
    [SerializeField] private Button action;
    [SerializeField] private Button back;

    [SerializeField] private RawImage[] shoal;
    [SerializeField] private RawImage landedFish;
    private FishingKoiSwim[] swimmers;
    private RawImage angler;
    private FishingRodGraphic rodVisual;
    private const float ApproachDuration = 1.8f;
    private static readonly Vector2 DockEntrance = new Vector2(.18f, -.20f);
    private static readonly Vector2 FishingSpot = new Vector2(.72f, .49f);
    private const float CastDuration = .72f;
    private float revealUntil, biteStarted;
    private bool pullingBite;
    private float recastAt = float.PositiveInfinity;
    private static readonly Color[] FloatColors = {
        new Color(.72f,.29f,.12f), new Color(.18f,.71f,.43f), new Color(.33f,.82f,.96f),
        new Color(.70f,.40f,.95f), new Color(.99f,.65f,.16f)
    };
    private const float ReelDuration = .95f;
    private string reelResult, run, rodName = "Cần Gỗ";
    private int rodLevel = 1;
    private int remainingCasts = -1, dailyLimit, rewardHours;
    private long quotaReset;
    private Text rewardLabel;
    private bool OutOfCasts => remainingCasts == 0 && System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() < quotaReset;
    private void ReadQuota(PondReply reply)
    {
        if (reply == null || reply.dailyLimit <= 0) return;
        dailyLimit = reply.dailyLimit;
        remainingCasts = reply.remaining;
        quotaReset = reply.resetsAt;
    }

    private string QuotaText => remainingCasts < 0 ? "" : $" · Còn {remainingCasts}/{dailyLimit} lượt";
    private static readonly Color[] RodColors = { new Color(.39f,.22f,.09f), new Color(.34f,.68f,.29f),
        new Color(.44f,.88f,.96f), new Color(.70f,.44f,.98f), new Color(1f,.73f,.21f) };
    [System.Serializable] private sealed class PondReply { public int tier,hours,rod,unlocked,dailyLimit,remaining; public long resetsAt; public float wait; public string rodName; }
    [System.Serializable] private sealed class PondCommand { public string action,run; public int rod; }

    private static readonly Color[] FishColors = { new Color(.78f,.96f,1), Color.white, new Color(.85f,.68f,1), new Color(1,.9f,.5f) };

    private enum Phase { Ready, Approaching, Casting, Waiting, Bite, Contacting, Reeling }
    private Phase phase;
    private Vector2 target = new Vector2(.55f,.48f);
    private float started, deadline;
    private bool leaving;
    private static readonly string[] Fish = { "Thanh Khê Ngân Ngư", "Xích Vân Cẩm Lý", "Tử Điện Linh Ngư", "Nhật Miện Long Lý" };

    protected override void Start()
    {
        base.Start();
        if (!Application.isPlaying) return;
        swimmers = new FishingKoiSwim[shoal.Length];
        for (int i = 0; i < shoal.Length; i++)
        {
            swimmers[i] = shoal[i].gameObject.AddComponent<FishingKoiSwim>();
            shoal[i].rectTransform.localRotation = Quaternion.identity;
        }
        action.onClick.AddListener(UseRod);
        back.onClick.AddListener(Leave);
        var art = new GameObject("Cần câu đang cầm", typeof(RectTransform), typeof(CanvasRenderer), typeof(FishingRodGraphic));
        rodVisual = art.GetComponent<FishingRodGraphic>();
        var r = rodVisual.rectTransform;
        r.SetParent(rectTransform,false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.pivot = rectTransform.pivot;
        r.offsetMin = r.offsetMax = Vector2.zero;
        rodVisual.raycastTarget = false;
        rodVisual.enabled = false;
        SetupRodMenu();
        SetupStones();
        StartCoroutine(RodSelection(0, true));
    }

    private void Leave()
    {
        if (leaving) return;
        leaving = true;
        SceneManager.LoadSceneAsync(MobileServantArea.SceneName);
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (leaving || e.button != PointerEventData.InputButton.Left) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position, e.pressEventCamera, out var local)) return;
        var uv = Rect.PointToNormalized(rectTransform.rect, local);
        if (uv.y < .34f || uv.y > .64f || uv.x < .06f || uv.x > .94f) return;
        if (throwingStone) return;
        if (phase == Phase.Ready) target = uv;
        UseRod();
    }

    private void UseRod()
    {
        if (throwingStone || rodMenu.activeSelf || loadingRods || leaving || phase == Phase.Contacting || phase == Phase.Approaching || phase == Phase.Casting || phase == Phase.Reeling) return;
        if (phase == Phase.Ready)
        {
            recastAt = float.PositiveInfinity;
            if (OutOfCasts) { status.text = "Đã hết lượt câu hôm nay. Làm mới lúc 0h."; return; }
            landedFish.enabled = false;
            action.interactable = false;
            if (angler)
            {
                BeginCast(Time.unscaledTime);
                return;
            }
            ShowAngler();
            phase = Phase.Approaching;
            started = Time.unscaledTime;
            deadline = started + ApproachDuration;
            status.text = "Đang ra cầu…";
        }
        else
        {
            if (phase == Phase.Bite)
            {
                StartCoroutine(PondRequest(true));
            }
            else BeginReel("Đã thu cần.");
        }
    }

    private IEnumerator PondRequest(bool collect)
    {
        pullingBite = collect;
        phase = Phase.Contacting;
        action.interactable = false;
        status.text = collect ? "Đang giật cá…" : "Đang thả phao…";
        const string origin = "https://tutienonline.peacee1.io.vn";
        var payload = JsonUtility.ToJson(new PondCommand { action = collect ? "catch" : "cast", run = run });
        string session = MobileEntry.SessionCookie;
        string error = "Chưa kết nối được hồ câu.";
        for (int attempt = 0; attempt < 2; attempt++)
        {
            using var req = new UnityWebRequest(origin + "/api/mobile/pond", "POST");
            req.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(payload));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type","application/json");
            req.SetRequestHeader("Origin",origin);
            if (!string.IsNullOrEmpty(session)) req.SetRequestHeader("Cookie",session);
            req.timeout = 8;
            yield return req.SendWebRequest();
            if (leaving) yield break;
            if (session != MobileEntry.SessionCookie) break;
            string body = req.downloadHandler.text;
            if (req.result == UnityWebRequest.Result.Success && MobileApiPayload.IsObject(body))
            {
                var reply = JsonUtility.FromJson<PondReply>(body);
                ReadQuota(reply);
                if (collect && reply.tier >= 1 && reply.tier <= Fish.Length)
                {
                    landedFish.rectTransform.pivot = new Vector2(.92f,.52f);
                    landedFish.color = FishColors[reply.tier-1];
                    landedFish.enabled = true;
                    BeginReel(Fish[reply.tier-1] + " · +" + reply.hours + " giờ tu vi" + QuotaText, reply.hours);
                    yield break;
                }
                if (!collect && reply.rod >= 1 && reply.rod <= RodColors.Length)
                {
                    rodLevel = reply.rod;
                    rodName = reply.rodName;
                    phase = Phase.Waiting;
                    deadline = Time.unscaledTime + reply.wait;
                    status.text = rodName + " · Đợi cá cắn câu…" + QuotaText;
                    actionLabel.text = "Thu cần";
                    action.interactable = true;
                    yield break;
                }
            }
            if (req.responseCode >= 400 && req.responseCode < 500)
            {
                if (MobileApiPayload.IsObject(body)) ReadQuota(JsonUtility.FromJson<PondReply>(body));
                error = MobileApiPayload.Error(body,error);
                break;
            }
        }
        Ready(error);
    }

    private void BeginReel(string result, int hours = 0)
    {
        phase = Phase.Reeling;
        started = Time.unscaledTime;
        deadline = started + ReelDuration;
        revealUntil = deadline + .7f;
        reelResult = result;
        rewardHours = hours;
        status.text = landedFish.enabled ? "Đang kéo cá lên…" : "Đang thu cần…";
        action.interactable = false;
    }

    private IEnumerator FloatCatchReward(int hours)
    {
        if (!rewardLabel)
        {
            rewardLabel = new GameObject("Tu vi câu cá", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Outline)).GetComponent<Text>();
            rewardLabel.rectTransform.SetParent(rectTransform, false);
            rewardLabel.rectTransform.anchorMin = rewardLabel.rectTransform.anchorMax = rectTransform.pivot;
            rewardLabel.font = status.font;
            rewardLabel.fontStyle = FontStyle.Bold;
            rewardLabel.alignment = TextAnchor.MiddleCenter;
            rewardLabel.raycastTarget = false;
            rewardLabel.GetComponent<Outline>().effectColor = new Color(.1f,.16f,.17f,.9f);
        }
        float unit = rectTransform.rect.height / 900f;
        rewardLabel.fontSize = Mathf.Max(14, Mathf.RoundToInt(24 * unit));
        rewardLabel.rectTransform.sizeDelta = new Vector2(240*unit, 45*unit);
        Vector2 start = HandPosition() + Vector2.up * (32*unit);
        var bounds = rectTransform.rect;
        start.x = Mathf.Clamp(start.x,bounds.xMin+120*unit,bounds.xMax-120*unit);
        rewardLabel.text = "+" + hours + " giờ tu vi";
        rewardLabel.enabled = true;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 1.4f)
        {
            rewardLabel.rectTransform.anchoredPosition = start + Vector2.up * (56*unit*t);
            rewardLabel.color = new Color(1f,.86f,.42f,1f-Mathf.InverseLerp(.55f,1f,t));
            yield return null;
        }
        rewardLabel.enabled = false;
    }

    private float ReelProgress(float now) => Mathf.Clamp01((now - started) / ReelDuration);

    private static float ReelPull(float f) =>
        Mathf.SmoothStep(0, 1, f / .28f) * (1 - Mathf.SmoothStep(0, 1, (f - .60f) / .40f));

    private Vector2 HandPosition()
    {
        if (!angler || !angler.enabled)
            return Rect.NormalizedToPoint(rectTransform.rect, new Vector2(.27f, .16f));
        var body = angler.rectTransform;
        return rectTransform.InverseTransformPoint(body.TransformPoint(
            Rect.NormalizedToPoint(body.rect, new Vector2(.58f, .34f))));
    }

    private static void CurvedStroke(VertexHelper mesh, Vector2 start, Vector2 control, Vector2 end, float width, Color tint)
    {
        Vector2 prev = start;
        for (int i=1;i<=10;i++)
        {
            float f=i/10f;
            Vector2 next=Vector2.Lerp(Vector2.Lerp(start,control,f),Vector2.Lerp(control,end,f),f);
            Stroke(mesh,prev,next,width,tint);
            prev=next;
        }
    }

    private Vector2 ReeledFloat(float progress, Vector2 hand)
    {
        float f = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.14f,1f,progress));
        return Vector2.Lerp(Rect.NormalizedToPoint(rectTransform.rect, target), hand, f)
            + Vector2.up * (Mathf.Sin(Mathf.PI * f) * rectTransform.rect.height * .095f);
    }

    private void BeginCast(float now)
    {
        angler.rectTransform.anchorMin = angler.rectTransform.anchorMax = FishingSpot;
        angler.rectTransform.anchoredPosition = Vector2.zero;
        phase = Phase.Casting;
        started = now;
        deadline = now + CastDuration;
        status.text = "Đang thả câu…";
    }

    private void ShowAngler()
    {
        if (!angler)
        {
            var dock = canvas.transform.Find("Phong cảnh/Cầu gỗ");
            angler = new GameObject("Tu sĩ câu cá", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            angler.raycastTarget = false;
            var body = angler.rectTransform;
            body.SetParent(dock, false);
            body.anchorMin = body.anchorMax = DockEntrance;
            body.pivot = new Vector2(.5f, 0f);
            body.anchoredPosition = Vector2.zero;
            var profile = MobileServantArea.CurrentProfile;
            string path = ExpeditionPlayerVisual.CharacterBodyPath(profile?.sect, profile?.character?.Gender ?? 0);
            angler.texture = GameResources.Load<Texture2D>(path) ?? MobileDownloadArt.Load<Texture2D>(path);
        }
        angler.enabled = angler.texture;
    }

    private float CastPose(float progress)
    {
        // Lean back before the forward flick, then settle into the waiting pose.
        if (progress < .32f) return Mathf.SmoothStep(0, -1, progress / .32f);
        if (progress < .66f) return Mathf.SmoothStep(-1, 1, (progress - .32f) / .34f);
        return Mathf.SmoothStep(1, 0, (progress - .66f) / .34f);
    }
    private void Ready(string message)
    {
        phase = Phase.Ready;
        status.text = message;
        actionLabel.text = "Thả câu";
        action.interactable = true;
    }

    private void Update()
    {
        if (!Application.isPlaying) return;
        float now = Time.unscaledTime;
        if (now >= deadline)
        {
            switch (phase)
            {
                case Phase.Approaching:
                    BeginCast(now);
                    break;
                case Phase.Casting:
                    FloatImpact(.50f);
                    run = System.Guid.NewGuid().ToString("N");
                    StartCoroutine(PondRequest(false));
                    break;
                case Phase.Waiting:
                    phase = Phase.Bite;
                    biteStarted = now;
                    FloatImpact(.65f);
                    deadline = now + (rodLevel >= 2 ? 1.2f : 3f);
                    status.text = rodLevel >= 2 ? "Cá cắn câu · Tự giật cần…" : "Cá cắn câu!";
                    actionLabel.text = "Giật cần";
                    break;
                case Phase.Bite:
                    if (rodLevel >= 2) StartCoroutine(PondRequest(true));
                    else BeginReel("Cá đã tuột câu.");
                    break;
                case Phase.Reeling:
                    if (rewardHours > 0) StartCoroutine(FloatCatchReward(rewardHours));
                    Ready(reelResult);
                    if (rodLevel == 5 && landedFish.enabled && !OutOfCasts) recastAt = now + .75f;
                    break;
            }
        }
        if (phase == Phase.Ready && now >= recastAt)
        {
            recastAt = float.PositiveInfinity;
            if (rodLevel == 5) UseRod();
        }
        if (angler && angler.enabled)
        {
            var body = angler.rectTransform;
            float height = rectTransform.rect.height * .115f;
            if (phase == Phase.Approaching)
            {
                float walk = Mathf.SmoothStep(0f, 1f, (now - started) / ApproachDuration);
                body.anchorMin = body.anchorMax = Vector2.Lerp(DockEntrance, FishingSpot, walk);
                body.anchoredPosition = Vector2.up * (Mathf.Abs(Mathf.Sin(walk * Mathf.PI * 5f)) * height * .022f);
            }
            body.sizeDelta = new Vector2(height * angler.texture.width / angler.texture.height, height);
            float pose = phase == Phase.Casting ? CastPose((now - started) / CastDuration) : 0;
            if (phase == Phase.Reeling) pose = -1.5f * ReelPull(ReelProgress(now));
            body.localRotation = Quaternion.Euler(0, 0, -8f * pose);
        }
        changeRod.interactable = phase == Phase.Ready && !loadingRods;
        bool showRod = phase != Phase.Approaching && phase != Phase.Ready;
        rodVisual.enabled = showRod;
        if (showRod)
        {
            RodPose(now,rectTransform.rect.height/900f,out var grip,out var tip,out _,out _,out var flex);
            rodVisual.Pose(rodLevel,grip,tip,flex);
        }
        TickStone(now);
        AnimateFish(now);
        SetVerticesDirty();
    }

    private void AnimateFish(float now)
    {
        for (int i = 0; i < shoal.Length; i++)
        {
            var fish = shoal[i].rectTransform;
            float rhythm = now * .73f + i * 2.4f;
            float t = now * (.26f + .025f * i) + 2.2f * i + .15f * Mathf.Sin(rhythm);
            float bend = 2f * t + i;
            Vector2 point = new Vector2(.29f + i * .20f + .155f * Mathf.Sin(t),
                .47f + .045f * Mathf.Cos(t) + .018f * Mathf.Sin(bend));
            Vector2 previous=fish.anchorMin;
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
            fleeSpeed[i]*=Mathf.Exp(-2.1f*dt);
            fleeOffset[i]=fleeOffset[i]*Mathf.Exp(-.72f*dt)+fleeSpeed[i]*dt;
            point+=fleeOffset[i];
            point=new Vector2(Mathf.Clamp(point.x,.06f,.94f),Mathf.Clamp(point.y,.34f,.64f));
            fish.anchorMin = fish.anchorMax = point;
            var velocity = Vector2.Scale(((RectTransform)fish.parent).rect.size,
                new Vector2(.155f * Mathf.Cos(t), -.045f * Mathf.Sin(t) + .036f * Mathf.Cos(bend)));
            if(fleeOffset[i].sqrMagnitude>.000004f)
                velocity=Vector2.Scale(((RectTransform)fish.parent).rect.size,point-previous);
            float heading = Mathf.Atan2(velocity.y / .65f, velocity.x);
            float stroke = .5f + .5f * Mathf.Cos(rhythm) + Mathf.Min(1,fleeSpeed[i].magnitude*3);
            swimmers[i].Pose(heading, now * (6f + i * .23f) + Mathf.Sin(rhythm) + i, .055f + .055f * stroke);
        }
        if (!landedFish.enabled) return;
        float f = phase == Phase.Reeling ? ReelProgress(now) : 1f;
        var caught = landedFish.rectTransform;
        caught.position = rectTransform.TransformPoint(ReeledFloat(f, HandPosition()));
        float emerge = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.48f,f));
        caught.localScale = Vector3.one * Mathf.Lerp(.18f,1f,emerge);
        caught.localRotation = Quaternion.Euler(0,0, f*58f + Mathf.Sin(f*31f)*Mathf.Sin(f*Mathf.PI)*24f);
        landedFish.enabled = now < revealUntil;
    }

    private void RodPose(float t,float u,out Vector2 grip,out Vector2 tip,out float progress,out float reel,out float flex)
    {
        grip = HandPosition();
        progress = Mathf.Clamp01((t - started) / CastDuration);
        float swing = phase == Phase.Casting ? CastPose(progress) : 0;
        float angle = (56f - (swing < 0 ? 62f : 31f) * swing) * Mathf.Deg2Rad;
        reel = ReelProgress(t);
        if (phase == Phase.Reeling) angle += ReelPull(reel) * 48f * Mathf.Deg2Rad;
        tip = grip + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (122f * u);
        flex=(phase==Phase.Reeling ? ReelPull(reel)*(landedFish.enabled?28f:13f) : swing*14f)*u;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        if (r.height <= 0) return;
        float t = Application.isPlaying ? Time.unscaledTime : 0;
        float u = r.height / 900f;
        // Two offset rings break the reflection even before the first cast.
        for (int i = 0; i < 2; i++)
        {
            var spot = Rect.NormalizedToPoint(r, new Vector2(.28f + i * .41f, .54f - i * .13f));
            Ripple(mesh, spot, Mathf.Repeat(t * .29f + i * .51f, 1), u);
        }
        StoneArt(mesh,t,u);
        if (phase == Phase.Ready || phase == Phase.Approaching) return;
        RodPose(t,u,out var grip,out var tip,out var progress,out var reel,out _);
        var point = Rect.NormalizedToPoint(r, target);
        if (phase == Phase.Casting)
        {
            float f = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.36f, 1f, progress));
            point = Vector2.Lerp(tip, point, f) + Vector2.up * (Mathf.Sin(Mathf.PI*f)*48*u);
        }
        else if (phase == Phase.Reeling) point = ReeledFloat(reel, grip);
        bool biting = phase == Phase.Bite || (phase == Phase.Contacting && pullingBite);
        float age = Mathf.Max(0,t-biteStarted);
        float dip = biting ? BiteDip(age) : 0f;
        bool afloat = phase == Phase.Waiting || phase == Phase.Bite || phase == Phase.Contacting;
        if (afloat)
            point += new Vector2(1.5f*Mathf.Sin(t*1.8f) + dip*4f,1.7f*Mathf.Sin(t*2.6f))*u;

        float lean = phase == Phase.Casting ? -Mathf.Sin(progress*Mathf.PI)*.85f :
                     phase == Phase.Reeling ? ReelPull(reel)*.70f :
                     .12f*Mathf.Sin(t*2.1f) + dip*.30f;
        Vector2 axis = new Vector2(Mathf.Sin(lean),Mathf.Cos(lean));
        Vector2 floatBase = point - axis * (dip*18f*u);
        Vector2 eye = floatBase + axis*(19f*u);
        float slack = Mathf.Min(24*u,Vector2.Distance(tip,eye)*.12f);
        if (phase==Phase.Reeling || biting) slack *= .10f;
        float loop = phase==Phase.Casting ? Mathf.Sin(progress*Mathf.PI)*38f*u : 0;
        var control = (tip+eye)*.5f + Vector2.up*(loop-slack);
        CurvedStroke(mesh,tip,control,eye,2.1f*u,new Color(.07f,.17f,.18f,.52f));
        CurvedStroke(mesh,tip,control,eye,1.05f*u,new Color(.91f,.97f,.87f,.94f));
        if (phase==Phase.Reeling && landedFish.enabled && reel<.55f)
            Ripple(mesh,Rect.NormalizedToPoint(r,target),reel/.55f,u*1.5f);
        if (phase==Phase.Reeling && landedFish.enabled && reel>.12f && reel<.48f)
        {
            float f=(reel-.12f)/.36f;
            var surface=Rect.NormalizedToPoint(r,target);
            for(int i=0;i<5;i++)
            {
                float dx=(i-2)*10f;
                float lift=21f+7f*Mathf.Cos(i*2f);
                var drop=surface+new Vector2(dx*f,lift*4f*f*(1f-f))*u;
                Stroke(mesh,drop,drop+Vector2.up*3*u,1.8f*u,new Color(.76f,.96f,1f,1f-f));
            }
        }
        if (afloat) Ripple(mesh,point,Mathf.Repeat(t*(biting ? 1.7f : .55f),1),u*(biting ? 1f : .75f));
        DrawFloat(mesh,floatBase,axis,u,dip);
    }

    private void FloatImpact(float strength)
    {
        if (waterImpacts)
            waterImpacts.Touch(rectTransform.TransformPoint(Rect.NormalizedToPoint(rectTransform.rect,target)),strength);
    }

    private static float BiteDip(float seconds)
    {
        if (seconds < .76f)
        {
            float pulse = Mathf.Sin(seconds/.38f*Mathf.PI);
            return .48f*pulse*pulse;
        }
        return Mathf.SmoothStep(0,.88f,Mathf.InverseLerp(.76f,1.18f,seconds));
    }

    private void DrawFloat(VertexHelper mesh,Vector2 origin,Vector2 axis,float u,float dip)
    {
        var side = Vector2.Perpendicular(axis);
        Color lacquer = FloatColors[rodLevel-1];
        Color brass = new Color(.99f,.81f,.42f);
        // Cross sections of the lacquered body. Clip each strip at the waterline as it dives.
        float waterline = dip*18;
        void Strip(float low,float high,float lowerWidth,float upperWidth,Color bottom,Color top)
        {
            if (high<=waterline) return;
            float clip=Mathf.InverseLerp(low,high,waterline);
            lowerWidth=Mathf.Lerp(lowerWidth,upperWidth,clip);
            bottom=Color.Lerp(bottom,top,clip);
            Vector2 lower=origin+axis*(Mathf.Max(low,waterline)*u);
            Vector2 upper=origin+axis*(high*u);
            int k=mesh.currentVertCount;
            mesh.AddVert(lower-side*lowerWidth*u,bottom,Vector2.zero);
            mesh.AddVert(upper-side*upperWidth*u,top,Vector2.zero);
            mesh.AddVert(upper+side*upperWidth*u,top*.87f,Vector2.zero);
            mesh.AddVert(lower+side*lowerWidth*u,bottom*.87f,Vector2.zero);
            mesh.AddTriangle(k,k+1,k+2);
            mesh.AddTriangle(k,k+2,k+3);
        }
        Strip(0,4,1,4,Color.Lerp(lacquer,Color.black,.48f),lacquer);
        Strip(4,6,4,4.4f,brass,new Color(1,.92f,.65f));
        Strip(6,10,4.4f,1.2f,lacquer,Color.Lerp(lacquer,Color.white,.48f));
        Strip(10,15,1.1f,.95f,new Color(.22f,.16f,.11f),brass);
        Strip(15,17,.95f,2.2f,Color.white,Color.white);
        Strip(17,20,2.2f,1,new Color(1,.36f,.12f),new Color(1,.70f,.32f));
    }

    private static void Ripple(VertexHelper mesh, Vector2 center, float f,float u)
    {
        float radius=(4+26*f)*u;
        Color color=new Color(.85f,1,1,.58f*(1-f));
        var previous=center+Vector2.right*radius;
        for(int i=1;i<=28;i++)
        {
            float angle=i*(2*Mathf.PI/28);
            var next=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)*.28f)*radius;
            Stroke(mesh,previous,next,u,color);
            previous=next;
        }
    }

    private static void Stroke(VertexHelper mesh, Vector2 a, Vector2 b,float width,Color color)
    {
        var normal=Vector2.Perpendicular(b-a).normalized*(width*.5f);
        int i=mesh.currentVertCount;
        mesh.AddVert(a+normal,color,Vector2.zero);
        mesh.AddVert(b+normal,color,Vector2.zero);
        mesh.AddVert(b-normal,color,Vector2.zero);
        mesh.AddVert(a-normal,color,Vector2.zero);
        mesh.AddTriangle(i,i+1,i+2);
        mesh.AddTriangle(i,i+2,i+3);
    }
}
