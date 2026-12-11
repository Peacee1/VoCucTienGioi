using System.Collections.Generic;
using Cultivation.Expedition;
using UnityEngine;

public sealed class ExpeditionPlayerVisual : MonoBehaviour
{
    [SerializeField] private Vector2 spawn = new(0f, 7f);
    [SerializeField] private MobileExpeditionControls controls;
    [SerializeField] private Camera followCamera;
    [SerializeField, Min(0f)] private float moveSpeed = 6f;
    internal double DemonSpeedUntil { get; set; }
    internal double SlowUntil { get; set; }
    [SerializeField, Min(.1f)] private float nameplateHeight = .72f;
    [SerializeField, Min(.1f)] private float nameplateMinWidth = 3.2f;
    [SerializeField] private float nameplateOffsetY = 2.65f;
    internal static readonly string[] RingStyles = { "Thuy", "Moc", "ThoiGian", "Kim", "Nguyet", "Hoa", "Nhat" };
    private readonly List<Sprite> ownedSprites = new();
    private readonly List<Transform> rings = new();
    private Transform actor;
    private Vector2 ground;
    private Vector2 correction;
    private bool downed;
    internal const float MovingThresholdSquared = .0025f;
    private bool predictionMoving, predictedCorrection;
    private int movementPhase;
    private Vector2 renderOffset;

    internal int ObserveMovement(bool moving)
    {
        if (moving != predictionMoving)
        {
            predictionMoving = moving;
            movementPhase++;
            if (predictedCorrection) correction = Vector2.zero;
        }
        return movementPhase;
    }

    internal void Reconcile(Vector2 error, bool snap, bool prediction = false)
    {
        predictedCorrection = prediction;
        if (!prediction) renderOffset = Vector2.zero;
        if (snap)
        {
            ground += error;
            correction = Vector2.zero;
            if (actor)
            {
                actor.localPosition = ExpeditionTerrain.Project(ground);
                if (followCamera) followCamera.transform.position = actor.position + cameraOffset;
            }
        }
        else if (downed) correction = Vector2.zero;
        else
        {
            // The acknowledged input can straddle a server tick. Do not visibly correct sub-tick drift.
            float tolerance = controls && controls.Movement.sqrMagnitude >= .0025f ? .42f : .035f;
            correction = Vector2.MoveTowards(Vector2.ClampMagnitude(error, 3f), Vector2.zero, tolerance);
        }
    }
    public bool TryGetGround(out Vector2 position)
    {
        position = ground;
        return actor != null;
    }
    private Vector3 cameraOffset;
    internal Transform SpectatorTarget { get; set; }
    private SpriteRenderer body, plate;
    private Canvas titleBanner;
    private SpriteRenderer healthTrack, healthFill, shieldFill;
    private float healthWidth, healthY;
    private MobileWorldWingRig wing;
    private MeshRenderer nameRenderer;
    private CultivationAdornment adornment;
    private int realm, drawOrder;

    private void Start()
    {
        var profile = MobileServantArea.CurrentProfile;
        var state = profile?.character;
        if (state == null) return;

        var root = new GameObject("Nhân vật · " + state.displayName).transform;
        root.SetParent(transform, false);
        actor = root;
        root.localPosition = ExpeditionTerrain.Project(spawn);
        if (followCamera) cameraOffset = followCamera.transform.position - root.position;
        ground = MobileExpeditionLoading.ConsumeSpawn(spawn);
        root.localPosition = ExpeditionTerrain.Project(ground);
        if (followCamera) followCamera.transform.position = root.position + cameraOffset;
        int order = ExpeditionTerrain.DepthOrder(root.position.y);
        drawOrder = order;
        realm = state.realm;
        body = Draw(root, "Tu sĩ", CultivationAppearances.Outfit(state) ??
            Load(CharacterBodyPath(profile.sect,state.Gender)), RiderSize, .88f, order);

        CultivationArtifactSelection.Ensure(state);
        int visible = CultivationArtifactSelection.VisibleWheels(state.realm);
        for (int i = 0; i < visible; i++)
        {
            int index = ((CultivationArtifactSelection.WheelFor(state, i) % 7) + 7) % 7;
            var ring = Draw(root, "Vòng " + RingStyles[index],
                Load("Mobile/Characters/LawRings/LawRing-" + RingStyles[index]),
                CultivationArtifactSelection.WheelDiameter(i), .88f, order - 2 - i);
            rings.Add(ring.transform);
        }

        if (state.wingId > 0)
        {
            string wingPath = "Mobile/Characters/Wings/Wing" + state.wingId;
            var art = MobileDownloadArt.Load<Sprite>(wingPath) ?? Load(wingPath);
            if (art) wing = MobileWorldWingRig.Attach(root, art, 2.65f, .95f, order - 1, state.wingId);
        }

        adornment = root.gameObject.AddComponent<CultivationAdornment>();
        adornment.Initialize(body.sharedMaterial, 0f, state);
        adornment.FollowBody(body);
        adornment.SetWheelsHidden(true);
        adornment.SetRealm(state.realm, order);

        var name = new GameObject("Bảng tên", typeof(TextMesh)).GetComponent<TextMesh>();
        name.transform.SetParent(root, false);
        name.transform.localPosition = new Vector3(0, nameplateOffsetY, 0);
        name.font = GameResources.Load<Font>("Shared/Cultivation/Fonts/BeVietnamPro-SemiBold")
            ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        name.richText = false;
        name.text = state.displayName;
        name.anchor = TextAnchor.MiddleCenter;
        name.alignment = TextAlignment.Center;
        name.fontSize = 48;
        name.characterSize = .145f;
        name.color = profile.sect == "huyetkhe" ? new Color(1f, .42f, .43f) :
            profile.sect == "dankhe" ? new Color(.48f, 1f, .71f) : new Color(.49f, .82f, 1f);
        var renderer = nameRenderer = name.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = name.font.material;
        renderer.sortingOrder = order + 25;
        Bounds textBounds = renderer.localBounds;
        float textScale = Mathf.Min(1f, nameplateHeight * .48f / Mathf.Max(.01f, textBounds.size.y),
            5f / Mathf.Max(.01f, textBounds.size.x));
        name.transform.localScale = Vector3.one * textScale;
        name.transform.localPosition = new Vector3(-textBounds.center.x * textScale,
            nameplateOffsetY - textBounds.center.y * textScale, name.transform.localPosition.z);
        var plateArt = Load("Mobile/UI/Expedition/Player-Nameplate");
        plate = Draw(root, "Nền bảng tên", plateArt, 1f, nameplateOffsetY, order + 24);
        if (plateArt)
        {
            Vector2 size = plateArt.bounds.size;
            plate.transform.localScale = new Vector3(Mathf.Max(nameplateMinWidth, textBounds.size.x * textScale + .85f) / size.x,
                nameplateHeight / size.y, 1f);
        }
        string title = state.equippedTitle;
        if ((string.IsNullOrEmpty(title) || title == "sect-master") && state.position == SectPosition.SectMaster)
            title = "sect-master";
        else if (title == "sect-master")
            title = null;
        titleBanner = DrawTitle(root, title, nameplateOffsetY, order + 30);
        BuildHealthBar(root, order, CultivationSiege.MaxBattleHealth(state));
    }

    private void BuildHealthBar(Transform root, int order, double maxHp)
    {
        var texture = Texture2D.whiteTexture;
        var pixel = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            Vector2.one * .5f, texture.height);
        ownedSprites.Add(pixel);
        healthWidth = Mathf.Max(1.8f, nameplateMinWidth * .76f);
        healthY = nameplateOffsetY - nameplateHeight * .5f - .22f;
        var border = Draw(root, "Viền thanh máu", pixel, 1f, healthY, order + 26);
        border.color = new Color(.79f, .64f, .36f);
        border.transform.localScale = new Vector3(healthWidth + .06f, .15f, 1);
        healthTrack = Draw(border.transform, "Nền máu", pixel, 1f, 0, order + 27);
        healthTrack.color = new Color(.045f, .08f, .09f);
        healthTrack.transform.localScale = new Vector3(healthWidth / (healthWidth + .06f), .72f, 1);
        healthFill = Draw(root, "HP", pixel, 1f, healthY, order + 28);
        healthFill.color = new Color(.18f, .84f, .39f);
        shieldFill = Draw(root, "Khiên", pixel, 1f, healthY, order + 29);
        shieldFill.color = new Color(.80f, .94f, 1f);
        SetHealth(maxHp, maxHp, 0);
    }

    public void SetHealth(double hp, double maxHp, double shield)
    {
        if (!healthFill || !shieldFill) return;
        double capacity = System.Math.Max(maxHp, hp + shield);
        float current = capacity > 0 ? Mathf.Clamp01((float)(hp / capacity)) : 0;
        float guard = capacity > 0 ? Mathf.Clamp01((float)(shield / capacity)) : 0;
        SetBarSegment(healthFill, 0, current);
        SetBarSegment(shieldFill, current, guard);
    }

    private void SetBarSegment(SpriteRenderer segment, float offset, float length)
    {
        segment.enabled = length > 0f;
        segment.transform.localPosition = new Vector3((offset + length * .5f - .5f) * healthWidth, healthY, 0);
        segment.transform.localScale = new Vector3(healthWidth * length, .106f, 1);
    }

    internal Sprite Load(string path)
    {
        var sprite = GameResources.Load<Sprite>(path);
        if (sprite) return sprite;
        var texture = GameResources.Load<Texture2D>(path) ?? MobileDownloadArt.Load<Texture2D>(path);
        if (!texture) return null;
        sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f, 100);
        ownedSprites.Add(sprite);
        return sprite;
    }

    internal Canvas DrawTitle(Transform root, string id, float nameplateY, int order)
    {
        if (string.IsNullOrEmpty(id) || id == "none") return null;
        var asset = GameResources.Load<GameObject>("Mobile/UI/Titles/" + id);
        var prefab = asset ? asset.GetComponent<MobileTitlePrefabFx>() : null;
        if (!prefab || !prefab.badge) return null;
        var size = prefab.badge.rectTransform.sizeDelta;
        float scale = 3.55f / Mathf.Max(1, size.x);
        var canvas = new GameObject("Danh hiệu", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
        var rect = (RectTransform)canvas.transform;
        rect.SetParent(root, false);
        rect.sizeDelta = size;
        rect.localScale = Vector3.one * scale;
        rect.localPosition = Vector3.up * (nameplateY + .40f + size.y * scale / 2);
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.overrideSorting = true;
        canvas.sortingLayerID = body ? body.sortingLayerID : 0;
        canvas.sortingOrder = order;
        Instantiate(prefab, rect, false);
        return canvas;
    }

    internal static SpriteRenderer Draw(Transform root, string name, Sprite sprite, float size, float y, int order)
    {
        var image = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        image.transform.SetParent(root, false);
        image.transform.localPosition = Vector3.up * y;
        image.sprite = sprite;
        image.sortingOrder = order;
        if (sprite) image.transform.localScale = Vector3.one * (size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
        return image;
    }

    internal static float RingAngle(int index) => Time.time * 16f * (index % 2 == 0 ? 1 : -1);

    internal static string CharacterBodyPath(string sect, int gender)
    {
        string family = sect == "huyetkhe" ? "HuyetKhe" : sect == "dankhe" ? "DanKhe" : "LinhKhe";
        return $"Mobile/Characters/{family}/{family}-{(gender == 0 ? "Male" : "Female")}" +
            (family == "LinhKhe" ? "-LuyenKhi" : "");
    }

    internal static string GhostBoatArt => MobileCharacterVisualSettings.Shared.MountArt;
    internal static float GhostBoatWidth => MobileCharacterVisualSettings.Shared.MountSize;
    internal const float SwordHeight = 1.85f;

    internal static Vector2 IdleSwordPose(int index, float clock, out float angle, float amplitude = 1f)
    {
        float slot = index - 1.5f;
        float bob = amplitude * Mathf.Sin(clock + index * .55f);
        angle = 180f - slot * 24f + bob * 3f;
        return new Vector2(slot * .94f, .77f - Mathf.Abs(slot) * .38f + bob * .065f);
    }
    internal static float RiderSize => MobileCharacterVisualSettings.Shared.BodySize;
    internal static Vector2 GhostBoatSeat => MobileCharacterVisualSettings.Shared.MountSeat;
    private SpriteRenderer ghostBoat;
    private bool ridingGhostBoat;

    private bool ridingRay;
    private float companionMoveBonus;
    internal void SetGhostBoat(bool riding, bool ray, float moveBonus)
    {
        companionMoveBonus = moveBonus;
        if (!body || ridingGhostBoat == riding && ridingRay == ray) return;
        if (ghostBoat && ridingRay != ray) { ghostBoat.gameObject.SetActive(false); Destroy(ghostBoat.gameObject); ghostBoat=null; }
        ridingRay=ray;
        ridingGhostBoat = riding;
        if (riding && !ghostBoat)
            ghostBoat = ray ? JadeRayRide.CreateWorld(body.transform.parent,body.sortingOrder-1) : GhostBoatVisual.CreateWorld(body.transform.parent, body.sortingOrder - 1);
        if (ghostBoat) { ghostBoat.gameObject.SetActive(riding); ghostBoat.enabled=riding; }
        if (wing) wing.SetSortingOrder(WingSortingOrder(body.sortingOrder, riding));
        PositionGhostBoatRider(ghostBoat, body, riding);
    }

    internal static int WingSortingOrder(int bodyOrder, bool riding) => bodyOrder - (riding ? 2 : 1);

    internal static void PositionGhostBoatRider(SpriteRenderer mount, SpriteRenderer rider, bool riding)
    {
        if (!mount || !mount.sprite || !rider.sprite || !riding)
        {
            rider.transform.localPosition = Vector3.up * .88f;
            return;
        }

        // Both mounts rest at the same height. Move the seat first, then place the rider on it.
        var mountPosition = mount.transform.localPosition;
        mountPosition.y = .35f + Mathf.Sin(Time.time * 1.5f) * .045f;
        mount.transform.localPosition = mountPosition;

        // Seat center in sprite coordinates, measured from the bottom left.
        var bounds = mount.sprite.bounds;
        if (mount.TryGetComponent<JadeRayRide>(out var ray))
        {
            var pos=ray.transform.localPosition;
            pos.y-=rider.sprite.bounds.min.y*rider.transform.localScale.y;
            rider.transform.localPosition=pos;
            return;
        }
        float seatX = bounds.min.x + bounds.size.x * GhostBoatSeat.x;
        float seatY = bounds.min.y + bounds.size.y * GhostBoatSeat.y;
        mount.flipX = false;
        var seat = new Vector3(seatX, seatY, 0);
        var local = rider.transform.parent.InverseTransformPoint(mount.transform.TransformPoint(seat));
        local.y -= rider.sprite.bounds.min.y * rider.transform.localScale.y;
        rider.transform.localPosition = local;
    }

    private void Update()
    {
        if (!actor || !controls || downed) return;
        Vector2 input = controls.Movement;
        bool moving = input.sqrMagnitude >= MovingThresholdSquared;
        ObserveMovement(moving);
        Vector2 adjustment = correction * (1f - Mathf.Exp(-12f * Time.deltaTime));
        correction -= adjustment;
        Vector2 beforeMove = ground;
        ground += adjustment;
        if (moving)
            ground += ExpeditionTerrain.Unproject(input).normalized * (Mathf.Min(1f, input.magnitude) * moveSpeed * ((ridingRay ? 1.45f : ridingGhostBoat ? 1.4f : 1f) + companionMoveBonus)
                * (Time.realtimeSinceStartupAsDouble < DemonSpeedUntil ? 1.3f : 1f)
                * (Time.realtimeSinceStartupAsDouble < SlowUntil ? .8f : 1f) * Time.deltaTime);
        if (gameObject.scene.path == MobileExpeditionMapPicker.MineScene && CrystalMineTerrain.Clearance(beforeMove) >= 1f)
            ground = CrystalMineTerrain.MoveOnGround(beforeMove, ground);
        bool sea = gameObject.scene.path == MobileExpeditionMapPicker.SeaScene;
        if (sea && LongCungTerrain.Clearance(beforeMove) >= 1f) ground = LongCungTerrain.Move(beforeMove, ground);
        bool lacTran = sea || LacTranTerrain.IsScene(gameObject.scene) || gameObject.scene.path == MobileExpeditionMapPicker.MineScene;
        ground.x = Mathf.Clamp(ground.x, lacTran ? -LacTranTerrain.Width / 2 : ExpeditionTerrain.PlayMinX,
            lacTran ? LacTranTerrain.Width / 2 : ExpeditionTerrain.PlayMaxX);
        ground.y = Mathf.Clamp(ground.y, ExpeditionTerrain.PlayMinY,
            lacTran ? LacTranTerrain.Length : ExpeditionTerrain.PlayMaxY);
        if (controls.EventPreparing && !controls.EventInputLocked)
            ground = controls.PreparationCenter + Vector2.ClampMagnitude(ground - controls.PreparationCenter,
                MobileExpeditionControls.PreparationRadius);
        // Let the simulation settle at the confirmed stop without a visible sub-tick step.
        if (!moving && predictedCorrection)
            renderOffset = Vector2.ClampMagnitude(renderOffset - (ground - beforeMove), .42f);
        else
            renderOffset *= Mathf.Exp(-8f * Time.deltaTime);
        actor.localPosition = ExpeditionTerrain.Project(ground + renderOffset);

        if (Mathf.Abs(input.x) > .05f) body.flipX = input.x < 0;
        if (ridingGhostBoat) PositionGhostBoatRider(ghostBoat, body, true);
        int order = ExpeditionTerrain.DepthOrder(actor.position.y);
        if (order == drawOrder) return;
        drawOrder = order;
        body.sortingOrder = order;
        if (ghostBoat) JadeRayRide.SetOrder(ghostBoat,order-1);
        if (wing) wing.SetSortingOrder(WingSortingOrder(order, ridingGhostBoat));
        for (int i = 0; i < rings.Count; i++)
            rings[i].GetComponent<SpriteRenderer>().sortingOrder = order - 2 - i;
        nameRenderer.sortingOrder = order + 25;
        plate.sortingOrder = order + 24;
        healthTrack.transform.parent.GetComponent<SpriteRenderer>().sortingOrder = order + 26;
        healthTrack.sortingOrder = order + 27;
        healthFill.sortingOrder = order + 28;
        shieldFill.sortingOrder = order + 29;
        if (titleBanner) titleBanner.sortingOrder = order + 30;
        adornment.SetRealm(realm, order);
    }

    private void LateUpdate()
    {
        if (actor && followCamera)
        {
            var target = (SpectatorTarget ? SpectatorTarget : actor).position + cameraOffset;
            followCamera.transform.position = Vector3.Lerp(followCamera.transform.position, target,
                1f - Mathf.Exp(-12f * Time.deltaTime));
        }
        for (int i = 0; i < rings.Count; i++)
            rings[i].localRotation = Quaternion.Euler(0, 0, RingAngle(i));
    }

    internal SpriteRenderer Body => body;

    internal void SetDowned(bool downed)
    {
        this.downed = downed;
        if (downed) correction = Vector2.zero;
        if (!body) return;
        var color = body.color;
        color.a = downed ? .22f : 1f;
        body.color = color;
        float opacity = color.a;
        foreach (var ring in rings) ring.GetComponent<SpriteRenderer>().color = new Color(1, 1, 1, opacity);
        if (adornment) adornment.SetOpacity(opacity);
        if (wing) wing.gameObject.SetActive(!downed);
    }
    internal Transform Actor => actor;
    internal int Realm => realm;

    internal static SpriteRenderer CreateDemon(Transform parent, Sprite art)
    {
        return Draw(parent, "Thập Tượng Man Quỷ Thân", art, 4.5f, -1, 0);
    }

    internal static void AnimateDemon(SpriteRenderer aura, int realm, float age, int order)
    {
        int wheels = CultivationArtifactSelection.VisibleWheels(realm);
        float size = Mathf.Max(4.5f, wheels > 0 ? CultivationArtifactSelection.WheelDiameter(wheels - 1) * 1.35f : 0);
        float rise = Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .8f));
        aura.transform.localPosition = Vector3.up * Mathf.Lerp(-1, 1, rise);
        aura.color = new Color(1, .45f, .45f, (.48f + Mathf.Sin(age * 2) * .07f) * rise);
        aura.sortingOrder = order - 10;
        Vector2 bounds = aura.sprite.bounds.size;
        aura.transform.localScale = Vector3.one * (size * (1 + Mathf.Sin(age * 1.7f) * .025f)
            / Mathf.Max(bounds.x, bounds.y));
    }

    private void OnDestroy()
    {
        foreach (var sprite in ownedSprites) if (sprite) Destroy(sprite);
    }
}
