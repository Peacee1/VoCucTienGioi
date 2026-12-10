using System.Collections.Generic;

using UnityEngine;



public sealed class CultivationSiege : MonoBehaviour

{

    private sealed class Ghost

    {

        public SpriteRenderer body;

        public Vector3 start;

        public float born;

        public float lane;

        public float hitAt;

        public double health;

        public double maxHealth;

        public bool dead;

        public LineRenderer spell;

    }



    private readonly List<Ghost> ghosts = new List<Ghost>();

    private readonly Sprite[] sprites = new Sprite[10];

    private SpriteRenderer wall;

    private Material material;

    private readonly List<DiscipleState> fighters = new List<DiscipleState>();

    private sealed class BattleVitals

    {

        public double hp,maxHp;

        public CultivationEquipment.Effects equipment=new CultivationEquipment.Effects();

    }

    private readonly Dictionary<string,BattleVitals> battleVitals=new Dictionary<string,BattleVitals>();

    private BattleVitals Vitals(DiscipleState fighter)

    {

        double max=MaxBattleHealth(fighter);

        if(!battleVitals.TryGetValue(fighter.userId,out BattleVitals v))

        {

            v=new BattleVitals {hp=max,maxHp=max};v.equipment.Reset(fighter,max,Time.time);battleVitals[fighter.userId]=v;

        }

        if(v.maxHp!=max){v.hp*=max/v.maxHp;v.maxHp=max;}

        CultivationEquipment.Tick(fighter,v.equipment,ref v.hp,v.maxHp,Time.time);

        return v;

    }

    private double SiegeDamage(DiscipleState fighter,double raw,bool skill,double targetRatio)

    {

        BattleVitals v=Vitals(fighter);

        double damage=CultivationEquipment.Outgoing(fighter,v.equipment,raw,skill,targetRatio);

        if(skill)CultivationEquipment.AfterUltimate(fighter,ref v.hp,v.maxHp);

        return damage;

    }



    private const float MinimumFortressX = 80;

    private const float FortressClearance = 12;

    public float FortressX => wallX;

    private float pendingWallX = MinimumFortressX;

    private readonly Dictionary<string, int> normalAttackCounts = new Dictionary<string, int>();

    private float wallX;

    private readonly Dictionary<string, Vector3> formations = new Dictionary<string, Vector3>();

    private readonly Dictionary<string, Vector3> homes = new Dictionary<string, Vector3>();

    private readonly Dictionary<string, Vector3> flightStarts = new Dictionary<string, Vector3>();

    private readonly Dictionary<string, float> joinedBattleAt = new Dictionary<string, float>();

    private float returnStarted = -100;

    private bool wasDefending;

    private sealed class Projectile

    {

        public LineRenderer line;

        public readonly LineRenderer[] layers = new LineRenderer[3];

        public LineRenderer impact;

        public bool ultimate;

        public SpriteRenderer sword;

        public Vector3 start;

        public Vector3 end;

        public float born;

        public float duration;

    }

    private readonly Dictionary<string, float> ultimateCasts = new Dictionary<string, float>();

    private GameObject ultimateImpactPrefab;

    private readonly Stack<GameObject> impactPool = new Stack<GameObject>();

    private readonly List<GameObject> activeImpacts = new List<GameObject>();

    private GameObject ultimateChargePrefab;

    private readonly Stack<GameObject> chargePool = new Stack<GameObject>();

    private readonly Dictionary<string, GameObject> activeCharges = new Dictionary<string, GameObject>();

    private AudioClip ultimateImpactSound;

    private readonly List<AudioSource> impactAudioPool = new List<AudioSource>();

    private AudioClip ultimateChargeSound;

    private readonly List<AudioSource> chargeAudioPool = new List<AudioSource>();

    private AudioClip normalSpellSound;

    private readonly List<AudioSource> spellAudioPool = new List<AudioSource>();

    private Sprite ultimateSword;

    private readonly List<Projectile> projectiles = new List<Projectile>();

    private float nextSpawn;

    private float defendUntil;

    [SerializeField, Min(1)] private int waveSize = 100;

    private int spawnedThisWave;

    private readonly Dictionary<string, int> defenders = new Dictionary<string, int>();

    public event System.Action<DiscipleState> BossDefeated;

    public event System.Action<DiscipleState> UltimateStarted;

    private SpriteRenderer boss;

    private LineRenderer bossSpell;

    private float siegeStarted;

    private bool bossSpawned;

    private bool bossAlive;

    private bool bossRewardClaimed;

    private double bossHealth;

    private double bossMaxHealth;

    private LineRenderer bossHealthBorder;

    private LineRenderer bossHealthTrack;

    private LineRenderer bossHealthFill;

    private readonly Dictionary<string, float> nextAttacks = new Dictionary<string, float>();

    private float bossSpellUntil;

    private float nextBossCounter;

    private const float BossCounterInterval = 30;

    private readonly HashSet<string> fallenFighters = new HashSet<string>();



    public bool IsFallen(DiscipleState state) => Defending && fallenFighters.Contains(state.userId);



    private double TotalTeamDamage()

    {

        double total = 0;

        foreach (DiscipleState fighter in fighters) total += AttackDamage(fighter);

        return total;

    }

    private float bossDiedAt = -100;

    private bool siegeActive;

    public bool Defending => siegeActive;

    public bool IsCastingUltimate(DiscipleState state) => ultimateCasts.ContainsKey(state.userId);

    public float CameraZoom(float aspect)

    {

        float left = FortressX - 4;

        foreach (Vector3 position in formations.Values)

            left = Mathf.Min(left, position.x - 1.8f);

        float halfWidth = Mathf.Max(FortressX - left, 8.5f);

        float verticalRoom = 11;

        if (ultimateCasts.Count > 0)

            foreach (Vector3 position in formations.Values)

                verticalRoom = Mathf.Max(verticalRoom, position.y + 8f);

        return Mathf.Max(verticalRoom, halfWidth / Mathf.Max(.1f, aspect) * 1.08f);

    }

    public bool Busy => siegeActive || (bossSpawned && Time.time - returnStarted < 3);

    public bool IsParticipant(DiscipleState state) => Busy && defenders.ContainsKey(state.userId);



    public void Initialize(Material spriteMaterial, bool useBloodTheme = false)

    {

        material = spriteMaterial;

        bloodTheme = useBloodTheme;

        ultimateImpactSound = MobileDownloadArt.Load<AudioClip>("Shared/Cultivation/Audio/UltimateImpact");

        ultimateChargeSound = MobileDownloadArt.Load<AudioClip>("Shared/Cultivation/Audio/UltimateCharge");

        normalSpellSound = MobileDownloadArt.Load<AudioClip>("Shared/Cultivation/Audio/NormalSpell");

        ultimateImpactPrefab = MobileDownloadArt.Load<GameObject>("Shared/Cultivation/UltimateImpact");

        ultimateChargePrefab = MobileDownloadArt.Load<GameObject>("Shared/Cultivation/UltimateCharge");

        ultimateSword = MobileDownloadArt.Load<Sprite>("Shared/Cultivation/UltimateSword");

        wall = new GameObject("Tường thành", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

        wall.transform.SetParent(transform, false);

        wall.sharedMaterial = material;

        wall.sprite = MobileDownloadArt.Load<Sprite>("Shared/Cultivation/FortressWall");

        wall.sortingOrder = 220;

        if (wall.sprite != null)

            wall.transform.localScale = Vector3.one * (8 / wall.sprite.bounds.size.y);

        for (int i = 0; i < sprites.Length; i++)

            sprites[i] = MobileDownloadArt.Load<Sprite>("Shared/Cultivation/Spirits/SilverGhost-" + (i + 1).ToString("D2"));

    }



    public void SetBoundary(float right)

    {

        pendingWallX = Mathf.Max(pendingWallX, right + FortressClearance);

        ApplyBoundary();

    }



    private void ApplyBoundary()

    {

        if (Busy || pendingWallX == wallX) return;

        float target = pendingWallX;

        float shift = target - wallX;

        wallX = target;

        wall.transform.position = new Vector3(wallX, -.6f, 0);

        if (boss != null) boss.transform.position += Vector3.right * shift;

        foreach (Ghost ghost in ghosts)

        {

            ghost.start.x += shift;

            ghost.body.transform.position += Vector3.right * shift;

        }

    }



    public void Mobilize(IReadOnlyList<DiscipleState> disciples)

    {

        normalAttackCounts.Clear();

        defenders.Clear();

        fallenFighters.Clear();

        battleVitals.Clear();

        fighters.Clear();

        formations.Clear();

        flightStarts.Clear();

        joinedBattleAt.Clear();

        foreach (DiscipleState state in disciples)

            if (CanDefend(state))

            {

                defenders[state.userId] = defenders.Count;

                fighters.Add(state);

                formations[state.userId] = new Vector3(

                    FortressX - 3 - defenders[state.userId] / 6 * 1.4f + Random.Range(-.4f, .4f),

                    4 - defenders[state.userId] % 6 * 1.4f + Random.Range(-.4f, .4f), 0);

            }

        defendUntil = Time.time + 180;

        siegeStarted = Time.time;

        siegeActive = true;

        spawnedThisWave = 0;

        foreach (Ghost ghost in ghosts)

        {

            ghost.body.gameObject.SetActive(false);

            if (ghost.spell != null) ghost.spell.enabled = false;

        }

        bossRewardClaimed = false;

        bossSpawned = false;

        bossAlive = false;

        nextAttacks.Clear();

        StopAllCoroutines();

        foreach (AudioSource source in chargeAudioPool) source.Stop();

        foreach (AudioSource source in impactAudioPool) source.Stop();

        foreach (GameObject charge in activeCharges.Values)

        {

            charge.SetActive(false);

            chargePool.Push(charge);

        }

        activeCharges.Clear();

        foreach (GameObject impact in activeImpacts)

        {

            impact.SetActive(false);

            impactPool.Push(impact);

        }

        activeImpacts.Clear();

        ultimateCasts.Clear();

        if (boss != null) boss.gameObject.SetActive(false);

    }



    private static bool CanDefend(DiscipleState state) =>

        state.realm >= DiscipleState.PrimordialRealm;



    public void JoinLate(DiscipleState state)

    {

        if (!Defending || (bossSpawned && !bossAlive) || defenders.ContainsKey(state.userId) ||

            !CanDefend(state)) return;

        int slot = defenders.Count;

        defenders[state.userId] = slot;

        fighters.Add(state);

        formations[state.userId] = new Vector3(FortressX - 3 - slot / 6 * 1.4f + Random.Range(-.4f, .4f),

            4 - slot % 6 * 1.4f + Random.Range(-.4f, .4f), 0);

        joinedBattleAt[state.userId] = Time.time;

        nextAttacks[state.userId] = Time.time + 3;

    }



    public DiscipleState CastRandomUltimate()

    {

        if (!Defending || fighters.Count == 0) return null;

        DiscipleState selected = fighters[Random.Range(0, fighters.Count)];

        if (selected.ultimateCharges < int.MaxValue) selected.ultimateCharges++;

        if (bossAlive) nextAttacks[selected.userId] = Time.time;

        else

        {

            Ghost target = ghosts.Find(ghost => ghost.body.gameObject.activeSelf && !ghost.dead);

            if (target != null)

            {

                BeginUltimate(selected, target.body.transform.position);

            }

        }

        return selected;

    }



    public Vector3 Position(DiscipleState state, Vector3 home)

    {

        if (!homes.ContainsKey(state.userId) || home != Vector3.zero) homes[state.userId] = home;

        if (!formations.TryGetValue(state.userId, out Vector3 destination)) return home;

        if (Defending)

        {

            if (!flightStarts.ContainsKey(state.userId)) flightStarts[state.userId] = home;

            Vector3 position = Vector3.Lerp(flightStarts[state.userId], destination,

                Mathf.SmoothStep(0, 1, (Time.time - (joinedBattleAt.TryGetValue(state.userId, out float joined) ? joined : siegeStarted)) / 3));

            if (ultimateCasts.TryGetValue(state.userId, out float started))

            {

                float elapsed = Time.time - started;

                float rise = elapsed < 2.9f ? Mathf.SmoothStep(0, 1, elapsed / .9f)

                    : 1 - Mathf.SmoothStep(0, 1, (elapsed - 3.6f) / 1.3f);

                float castHeight = 7.5f;

                foreach (Vector3 formation in formations.Values)

                    castHeight = Mathf.Max(castHeight, formation.y + 5f);

                position.y = Mathf.Lerp(position.y, castHeight, rise);

            }

            return position;

        }

        return Vector3.Lerp(destination, home, Mathf.SmoothStep(0, 1, (Time.time - returnStarted) / 3));

    }



    private void BeginUltimate(DiscipleState caster, Vector3 target)

    {

        if (ultimateCasts.ContainsKey(caster.userId) || caster.ultimateCharges <= 0) return;

        caster.ultimateCharges--;

        ultimateCasts[caster.userId] = Time.time;

        nextAttacks[caster.userId] = Time.time + 4.9f + AttackInterval(caster);

        UltimateStarted?.Invoke(caster);

        StartCoroutine(CastUltimate(caster, target));

    }



    private System.Collections.IEnumerator CastUltimate(DiscipleState caster, Vector3 target)

    {

        // Ascend first, then charge for two full seconds at the sword's origin.

        yield return new WaitForSeconds(.9f);

        AudioSource chargeAudio = PlayChargeSound();

        GameObject charge = null;

        if (ultimateChargePrefab != null)

        {

            charge = chargePool.Count > 0 ? chargePool.Pop() : Instantiate(ultimateChargePrefab, transform);

            activeCharges[caster.userId] = charge;

            charge.transform.rotation = Quaternion.identity;

            charge.SetActive(true);

            foreach (ParticleSystem particle in charge.GetComponentsInChildren<ParticleSystem>(true))

            {

                particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = particle.main;

                main.stopAction = ParticleSystemStopAction.None;

                main.loop = true;

                main.prewarm = true;

                main.startDelay = 0;

                main.duration = 1;

                // Keep overlapping particles alive across each loop, including child bursts.

                var lifetime = main.startLifetime;

                lifetime.constantMin = Mathf.Max(2.2f, lifetime.constantMin);

                lifetime.constantMax = Mathf.Max(2.2f, lifetime.constantMax);

                if (lifetime.mode == ParticleSystemCurveMode.Curve ||

                    lifetime.mode == ParticleSystemCurveMode.TwoCurves)

                    lifetime = new ParticleSystem.MinMaxCurve(2.2f);

                main.startLifetime = lifetime;

                var emission = particle.emission;

                for (int i = 0; i < emission.burstCount; i++)

                {

                    var burst = emission.GetBurst(i);

                    burst.time = 0;

                    burst.cycleCount = 0;

                    burst.repeatInterval = .5f;

                    emission.SetBurst(i, burst);

                }

                particle.Clear(false);

                particle.Simulate(1, false, true, true);

                particle.Play(false);

            }

            foreach (Renderer renderer in charge.GetComponentsInChildren<Renderer>(true))

                renderer.sortingOrder = 409;

        }

        float launchAt = Time.time + 2;

        while (Time.time < launchAt)

        {

            if (charge != null)

            {

                charge.transform.position = Position(caster, homes.TryGetValue(caster.userId, out Vector3 h) ? h : Vector3.zero);

                charge.transform.Rotate(0, 0, 90 * Time.deltaTime, Space.Self);

            }

            yield return null;

        }

        if (chargeAudio != null) chargeAudio.Stop();

        if (charge != null)

        {

            charge.SetActive(false);

            activeCharges.Remove(caster.userId);

            chargePool.Push(charge);

        }

        Vector3 home = homes.TryGetValue(caster.userId, out Vector3 cached) ? cached : Vector3.zero;

        bool useDing = !bloodTheme && Random.value < .5f && LoadDingSprite() != null;

        bool usePalm = bloodTheme && Random.value < .5f && LoadBloodPalmSprite() != null;

        if(ElixirTheme)StartCoroutine(PlayDanUltimate(Position(caster,home),target,Random.value<.5f));

        else StartCoroutine(PlayFallingUltimate(Position(caster, home), target, useDing, usePalm));

        yield return new WaitForSeconds(.7f);

        PlayUltimateImpactSound(target);

        if (ultimateImpactPrefab != null) StartCoroutine(PlayUltimateImpact(target));

        if (Defending && !fallenFighters.Contains(caster.userId)) ApplyUltimateAreaDamage(caster, target);

        yield return new WaitForSeconds(1.3f);

        ultimateCasts.Remove(caster.userId);

    }



    private bool bloodTheme;

    public bool ElixirTheme { get; set; }

    private Sprite elixirNormalSword;

    private Sprite dingSprite;

    private Sprite bloodPalmSprite,bloodSwordSprite;

    private Sprite mistSprite;

    private Sprite fragmentSprite;

    private Texture2D mistTexture;

    private sealed class FallingUltimateFx

    {

        public GameObject root;

        public SpriteRenderer weapon;

        public readonly SpriteRenderer[] smoke = new SpriteRenderer[16];

        public readonly SpriteRenderer[] fragments = new SpriteRenderer[36];

    }

    private readonly Stack<FallingUltimateFx> fallingUltimatePool = new Stack<FallingUltimateFx>();



    private Sprite LoadDingSprite()

    {

        if (dingSprite != null) return dingSprite;

        var texture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/TuKhiHoaDinh");

        if (texture != null) dingSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),

            new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);

        return dingSprite;

    }



    private Sprite LoadBloodPalmSprite()

    {

        if(bloodPalmSprite!=null)return bloodPalmSprite;

        var texture=MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/Skills/HuyetThuTranAp/HuyetThu");

        if(texture!=null)bloodPalmSprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);

        return bloodPalmSprite;

    }

    private Sprite LoadBloodSwordSprite()

    {

        if(bloodSwordSprite!=null)return bloodSwordSprite;

        var texture=MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/BloodSlaughterSword");

        if(texture!=null)bloodSwordSprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);

        return bloodSwordSprite;

    }

    private FallingUltimateFx RentFallingUltimate()

    {

        if (fallingUltimatePool.Count > 0) return fallingUltimatePool.Pop();

        if (mistSprite == null)

        {

            mistTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false);

            var pixels = new Color[64 * 64];

            for (int y = 0; y < 64; y++)

            for (int x = 0; x < 64; x++)

            {

                float radius = new Vector2((x - 31.5f) / 32, (y - 31.5f) / 32).magnitude;

                pixels[y * 64 + x] = new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - radius), 1.7f));

            }

            mistTexture.SetPixels(pixels);

            mistTexture.Apply(false, true);

            mistSprite = Sprite.Create(mistTexture, new Rect(0, 0, 64, 64), Vector2.one * .5f, 64);

            fragmentSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1);

        }

        var effect = new FallingUltimateFx { root = new GameObject("Pooled falling ultimate") };

        effect.root.transform.SetParent(transform, false);

        effect.weapon = FallingSprite(effect.root.transform, "Weapon", 24502);

        for (int i = 0; i < effect.smoke.Length; i++)

        {

            effect.smoke[i] = FallingSprite(effect.root.transform, "Spiralling energy", 24501);

            effect.smoke[i].sprite = mistSprite;

        }

        for (int i = 0; i < effect.fragments.Length; i++)

        {

            effect.fragments[i] = FallingSprite(effect.root.transform, "Impact fragment", 24503);

            effect.fragments[i].sprite = fragmentSprite;

        }

        return effect;

    }



    private SpriteRenderer FallingSprite(Transform parent, string label, int order)

    {

        var sprite = new GameObject(label, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

        sprite.transform.SetParent(parent, false);

        sprite.sharedMaterial = material;

        sprite.sortingOrder = order;

        return sprite;

    }



    private System.Collections.IEnumerator PlayFallingUltimate(Vector3 origin, Vector3 target, bool ding, bool palm = false)

    {

        FallingUltimateFx effect = RentFallingUltimate();

        effect.root.transform.position = target;

        effect.root.SetActive(true);

        effect.weapon.sprite = palm ? bloodPalmSprite : ding ? dingSprite : bloodTheme ? (LoadBloodSwordSprite() ?? ultimateSword) : ultimateSword;

        Color tint = bloodTheme ? new Color(1,.08f,.18f) : ding ? new Color(.65f,.18f,1) : new Color(.15f,.7f,1);

        Vector3 start = origin - target;

        start.y = Mathf.Max(5, start.y);

        if (ding || palm) start.x = 0;

        Vector3 landing = Vector3.up * (ding || palm ? 1 : 1.6f);

        effect.weapon.transform.localScale = Vector3.one *

            ((palm ? 4.2f : ding ? 3.4f : 4.6f) / Mathf.Max(.01f, effect.weapon.sprite != null ? effect.weapon.sprite.bounds.size.y : 1));

        effect.weapon.transform.localRotation = ding || palm ? Quaternion.identity : Quaternion.Euler(0, 0,

            Mathf.Atan2((landing - start).y, (landing - start).x) * Mathf.Rad2Deg + 90);

        float began = Time.time;

        while (Time.time - began < 1.65f)

        {

            float age = Time.time - began;

            float fall = Mathf.Clamp01(age / .7f);

            float after = Mathf.Max(0, age - .7f);

            float fade = 1 - Mathf.Clamp01(after / .95f);

            Vector3 point = Vector3.Lerp(start, landing, fall * fall);

            point.x += Mathf.Sin(after * 80) * .14f * Mathf.Exp(-after * 9);

            effect.weapon.transform.localPosition = point;

            effect.weapon.color = new Color(1, 1, 1, Mathf.Clamp01(age * 12) * fade);

            for (int i = 0; i < effect.smoke.Length; i++)

            {

                float phase = Mathf.Repeat(i / 16f + age * 1.8f, 1);

                float angle = i * 2.4f + age * 10;

                var smoke = effect.smoke[i];

                smoke.transform.localPosition = point + new Vector3(Mathf.Sin(angle) * .85f, phase * 2, 0);

                smoke.transform.localScale = Vector3.one * (.65f + phase);

                smoke.color = new Color(tint.r, tint.g, tint.b, Mathf.Sin(phase * Mathf.PI) * .7f * fade);

            }

            for (int i = 0; i < effect.fragments.Length; i++)

            {

                var fragment = effect.fragments[i];

                fragment.enabled = age >= .7f;

                float direction = i * 2.399963f;

                float horizontal = Mathf.Cos(direction) * (2 + i % 5);

                float vertical = 2.5f + i % 7 * .65f;

                fragment.transform.localPosition = new Vector3(horizontal * after,

                    vertical * after - 8 * after * after, 0);

                fragment.transform.localRotation = Quaternion.Euler(0, 0, direction * Mathf.Rad2Deg + after * 280);

                fragment.transform.localScale = new Vector3(.04f + i % 3 * .025f, .16f + i % 5 * .055f, 1);

                fragment.color = new Color(tint.r, tint.g, tint.b, fade);

            }

            yield return null;

        }

        effect.root.SetActive(false);

        fallingUltimatePool.Push(effect);

    }



    private Sprite danPot,danBroken,danLeaf;

    private readonly List<Sprite> danShards=new List<Sprite>();

    private Sprite DanSprite(string path)

    {

        var texture=MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/"+path);

        return texture==null?null:Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);

    }

    private System.Collections.IEnumerator PlayDanUltimate(Vector3 origin,Vector3 target,bool wind)

    {

        var fx=RentFallingUltimate();fx.root.transform.position=target;fx.root.SetActive(true);

        if(danPot==null)danPot=DanSprite("DanKhe/LoDinh");

        if(danBroken==null)danBroken=DanSprite("DanHoaBrokenCauldron");

        if(danLeaf==null)danLeaf=DanSprite("ThanhPhongLeaf");

        if(danShards.Count==0)

        {

            var texture=MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/DanHoaFragments");

            if(texture!=null)for(int i=0;i<6;i++)danShards.Add(Sprite.Create(texture,

                new Rect(i%3*texture.width/3f,(1-i/3)*texture.height/2f,texture.width/3f,texture.height/2f),Vector2.one*.5f,100,0,SpriteMeshType.FullRect));

        }

        var lines=new LineRenderer[wind?7:0];

        // Reuse the pooled energy renderers as smooth wind ribbons.

        for(int i=0;i<lines.Length;i++)

        {

            lines[i]=fx.smoke[i].GetComponent<LineRenderer>();

            if(lines[i]==null)lines[i]=fx.smoke[i].gameObject.AddComponent<LineRenderer>();

            lines[i].sharedMaterial=material;lines[i].useWorldSpace=true;lines[i].positionCount=24;

            lines[i].sortingOrder=24504;lines[i].widthMultiplier=.04f+i*.008f;

            lines[i].numCornerVertices=4;lines[i].enabled=true;

        }

        Vector3 direction=(target-origin).normalized;

        Vector3 across=new Vector3(-direction.y,direction.x,0);

        float began=Time.time;

        try

        {

            while(Time.time-began<1.65f)

            {

                float age=Time.time-began,after=Mathf.Max(0,age-.7f),fade=1-Mathf.Clamp01(after/.95f);

                fx.weapon.enabled=!wind;fx.weapon.sprite=age<.7f?danPot:danBroken;

                if(fx.weapon.sprite!=null)fx.weapon.transform.localScale=Vector3.one*(3.4f/fx.weapon.sprite.bounds.size.y);

                fx.weapon.transform.localRotation=Quaternion.identity;

                fx.weapon.transform.localPosition=Vector3.up*(1+6*(1-Mathf.Pow(Mathf.Clamp01(age/.7f),2)));

                fx.weapon.color=new Color(1,1,1,fade);

                for(int i=0;i<fx.smoke.Length;i++)

                {

                    var smoke=fx.smoke[i];smoke.enabled=!wind;

                    smoke.transform.localPosition=fx.weapon.transform.localPosition+new Vector3(Mathf.Sin(i*2.4f+age*5)*1.1f,Mathf.Repeat(age*2+i*.13f,1)*2,0);

                    smoke.transform.localScale=Vector3.one*(.35f+Mathf.Repeat(age+i*.2f,1)*.7f);

                    smoke.color=new Color(1,.22f,.035f,.45f*fade);

                }

                if(wind)for(int i=0;i<lines.Length;i++)

                {

                    lines[i].transform.localPosition=Vector3.zero;lines[i].transform.localScale=Vector3.one;

                    for(int j=0;j<24;j++)

                    {

                        float u=j/23f,head=Mathf.Clamp01(age/.7f)*1.2f;

                        float t=Mathf.Clamp01(head-.5f+u*.5f);

                        Vector3 point=Vector3.Lerp(origin,target+direction*2,t)+across*(Mathf.Sin(u*8-age*13+i)*(.3f+i*.11f));

                        lines[i].SetPosition(j,point);

                    }

                    lines[i].startColor=new Color(.2f,.8f,.55f,0);lines[i].endColor=new Color(.7f,1,.85f,.65f*fade);

                }

                for(int i=0;i<fx.fragments.Length;i++)

                {

                    var f=fx.fragments[i];f.enabled=wind?i<6:age>=.7f;

                    f.sprite=wind?danLeaf:danShards.Count>0?danShards[i%danShards.Count]:fragmentSprite;

                    float phase=i*2.399963f;

                    if(wind)

                    {

                        float t=Mathf.Clamp01((age-i*.035f)/.85f);

                        f.transform.position=Vector3.Lerp(origin,target+direction*2,t)+across*Mathf.Sin(t*10+phase)*Mathf.Sin(t*Mathf.PI)*1.2f;

                    }

                    else f.transform.localPosition=Vector3.up+new Vector3(Mathf.Cos(phase)*(2+i%5)*after,(3+i%6*.5f)*after-8*after*after,0);

                    f.transform.localRotation=Quaternion.Euler(0,0,phase*Mathf.Rad2Deg+age*(i%2==0?300:-240));

                    f.transform.localScale=Vector3.one*((wind?.6f:.45f)/Mathf.Max(.01f,f.sprite!=null?f.sprite.bounds.size.y:1));

                    f.color=new Color(1,1,1,fade);

                }

                yield return null;

            }

        }

        finally

        {

            foreach(var line in lines)if(line!=null)line.enabled=false;

            foreach(var smoke in fx.smoke)smoke.enabled=true;

            foreach(var f in fx.fragments)f.sprite=fragmentSprite;

            fx.weapon.enabled=true;fx.root.SetActive(false);fallingUltimatePool.Push(fx);

        }

    }



    private void OnDestroy()

    {

        if(danPot!=null)Destroy(danPot);

        if(danBroken!=null)Destroy(danBroken);

        if(danLeaf!=null)Destroy(danLeaf);

        foreach(var shard in danShards)Destroy(shard);

        if (dingSprite != null) Destroy(dingSprite);

        if (bloodPalmSprite != null) Destroy(bloodPalmSprite);

        if (bloodSwordSprite != null) Destroy(bloodSwordSprite);

        if (mistSprite != null) Destroy(mistSprite);

        if (fragmentSprite != null) Destroy(fragmentSprite);

        if (mistTexture != null) Destroy(mistTexture);

    }



    private void ApplyUltimateAreaDamage(DiscipleState caster, Vector3 center)

    {



        var targets = new List<Ghost>();

        foreach (Ghost ghost in ghosts)

            if (ghost.body.gameObject.activeSelf && !ghost.dead) targets.Add(ghost);

        targets.Sort((a, b) => (a.body.transform.position - center).sqrMagnitude.CompareTo(

            (b.body.transform.position - center).sqrMagnitude));

        bool primaryBoss = bossAlive && (targets.Count == 0 ||

            (boss.transform.position - center).sqrMagnitude <=

            (targets[0].body.transform.position - center).sqrMagnitude);

        Ghost primary = !primaryBoss && targets.Count > 0 ? targets[0] : null;

        if (primary == null && !primaryBoss) return;

        double ratio=primaryBoss?bossHealth/System.Math.Max(1,bossMaxHealth):primary.health/System.Math.Max(1,primary.maxHealth);

        double damage=SiegeDamage(caster,AttackDamage(caster)*5,true,ratio);

        double splash=.45*(1+CultivationEquipment.SplashBonus(caster));

        Vector3 impact = primaryBoss ? boss.transform.position : primary.body.transform.position;

        if (primary != null) targets.Remove(primary);

        targets.Sort((a, b) => (a.body.transform.position - impact).sqrMagnitude.CompareTo(

            (b.body.transform.position - impact).sqrMagnitude));

        bool splashBoss = !primaryBoss && bossAlive;

        int index = 0;

        for (int hit = 0; hit < 5; hit++)

        {

            bool hitBoss = splashBoss && (index >= targets.Count ||

                (boss.transform.position - impact).sqrMagnitude <=

                (targets[index].body.transform.position - impact).sqrMagnitude);

            if (hitBoss)

            {

                DamageUltimateBoss(damage * splash, caster);

                splashBoss = false;

            }

            else if (index < targets.Count)

                DamageUltimateGhost(targets[index++], damage * splash);

            else break;

        }

        if (primaryBoss) DamageUltimateBoss(damage, caster);

        else DamageUltimateGhost(primary, damage);

    }



    private void DamageUltimateGhost(Ghost ghost, double damage)

    {

        ghost.health -= damage;

        if (ghost.health <= 0)

        {

            ghost.dead = true;

            ghost.hitAt = Time.time;

        }

    }



    public void ShowWingDrop(int wingId)

    {

        if (boss == null) return;

        Sprite sprite = MobileDownloadArt.Load<Sprite>("Mobile/Characters/Wings/Wing" + wingId);

        if (sprite != null) StartCoroutine(AnimateWingDrop(sprite, boss.transform.position));

    }



    private System.Collections.IEnumerator AnimateWingDrop(Sprite sprite, Vector3 origin)

    {

        var drop = new GameObject("Cánh rơi từ boss", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

        drop.transform.SetParent(transform, false);

        drop.sharedMaterial = material;

        drop.sprite = sprite;

        drop.sortingOrder = 510;

        drop.transform.localScale = Vector3.one * (2.2f / sprite.bounds.size.x);

        float started = Time.time;

        while (Time.time - started < 2.4f)

        {

            float elapsed = Time.time - started;

            float travel = Mathf.Clamp01(elapsed / .95f);

            drop.transform.position = origin + new Vector3(-1.5f * travel,

                Mathf.Sin(travel * Mathf.PI) * 1.6f - travel * .5f, 0);

            drop.color = new Color(1, 1, 1, 1 - Mathf.InverseLerp(1.8f, 2.4f, elapsed));

            yield return null;

        }

        Destroy(drop.gameObject);

    }



    private void DefeatBoss(DiscipleState slayer)

    {

        if (!bossAlive || bossRewardClaimed) return;

        bossAlive = false;

        bossRewardClaimed = true;

        bossDiedAt = Time.time;

        if (bossSpell != null) bossSpell.enabled = false;

        BossDefeated?.Invoke(slayer);

    }



    private void DamageUltimateBoss(double damage, DiscipleState caster)

    {

        if (!bossAlive) return;

        bossHealth -= damage;

        if (bossHealth <= 0) DefeatBoss(caster);

    }



    private System.Collections.IEnumerator PlayUltimateImpact(Vector3 position)

    {

        GameObject effect = impactPool.Count > 0 ? impactPool.Pop() : Instantiate(ultimateImpactPrefab, transform);

        activeImpacts.Add(effect);

        effect.transform.position = position;

        effect.SetActive(true);

        ParticleSystem[] particles = effect.GetComponentsInChildren<ParticleSystem>(true);

        foreach (ParticleSystem particle in particles)

        {

            particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particle.main;

            main.loop = false;

            main.prewarm = false;

            main.stopAction = ParticleSystemStopAction.None;

            var emission = particle.emission;

            for (int i = 0; i < emission.burstCount; i++)

            {

                var burst = emission.GetBurst(i);

                burst.cycleCount = 1;

                emission.SetBurst(i, burst);

            }

            particle.Play(false);

        }

        foreach (Renderer renderer in effect.GetComponentsInChildren<Renderer>(true))

            renderer.sortingOrder = 415;

        yield return null;

        float deadline = Time.time + 30;

        while (Time.time < deadline && System.Array.Exists(particles, particle => particle != null && particle.IsAlive(false)))

            yield return null;

        effect.SetActive(false);

        activeImpacts.Remove(effect);

        impactPool.Push(effect);

    }



    private void PlayUltimateImpactSound(Vector3 position)

    {

        if (ultimateImpactSound == null) return;

        AudioSource source = impactAudioPool.Find(item => !item.isPlaying);

        if (source == null)

        {

            source = new GameObject("Pooled ultimate impact audio", typeof(AudioSource)).GetComponent<AudioSource>();

            source.transform.SetParent(transform, false);

            source.playOnAwake = false;

            source.loop = false;

            source.spatialBlend = 0;

            source.volume = .35f;

            impactAudioPool.Add(source);

        }

        source.transform.position = position;

        source.clip = ultimateImpactSound;

        source.Play();

    }



    private AudioSource PlayChargeSound()

    {

        if (ultimateChargeSound == null) return null;

        AudioSource source = chargeAudioPool.Find(item => !item.isPlaying);

        if (source == null)

        {

            source = new GameObject("Pooled ultimate charge audio", typeof(AudioSource)).GetComponent<AudioSource>();

            source.transform.SetParent(transform, false);

            source.playOnAwake = false;

            source.loop = false;

            source.spatialBlend = 0;

            source.volume = .3f;

            chargeAudioPool.Add(source);

        }

        source.clip = ultimateChargeSound;

        source.Play();

        return source;

    }



    private void PlayNormalSpellSound(Vector3 origin)

    {

        if (normalSpellSound == null) return;

        AudioSource source = spellAudioPool.Find(item => !item.isPlaying);

        if (source == null)

        {

            if (spellAudioPool.Count >= 16) return;

            source = new GameObject("Pooled normal spell audio", typeof(AudioSource)).GetComponent<AudioSource>();

            source.transform.SetParent(transform, false);

            source.playOnAwake = false;

            source.spatialBlend = 0;

            source.volume = .06f;

            spellAudioPool.Add(source);

        }

        source.transform.position = origin;

        source.clip = normalSpellSound;

        source.Play();

    }



    private void FireSpell(Vector3 origin, Vector3 target, bool ultimate, bool playSound = true)

    {

        if (!ultimate && playSound) PlayNormalSpellSound(origin);

        Projectile shot = projectiles.Find(item => !item.line.enabled);

        if (shot == null)

        {

            shot = new Projectile {

                line = new GameObject("Chưởng thủ thành", typeof(LineRenderer)).GetComponent<LineRenderer>()

            };

            shot.line.transform.SetParent(transform, false);

            shot.line.sharedMaterial = material;

            shot.line.useWorldSpace = true;

            shot.line.positionCount = 18;

            shot.line.sortingOrder = 400;

            shot.line.numCapVertices = 4;

            shot.line.widthCurve = AnimationCurve.EaseInOut(0, .02f, 1, 1);

            projectiles.Add(shot);

        }

        for (int layer = 0; layer < 3; layer++)

        {

            if (shot.layers[layer] == null)

            {

                var line = new GameObject("Duel-style spell layer", typeof(LineRenderer)).GetComponent<LineRenderer>();

                line.transform.SetParent(transform, false);

                line.sharedMaterial = material;

                line.useWorldSpace = true;

                line.positionCount = 24;

                line.sortingOrder = 400 + layer;

                line.numCapVertices = 4;

                line.widthCurve = AnimationCurve.EaseInOut(0, .04f, 1, 1);

                shot.layers[layer] = line;

            }

            Color tint = layer == 2 ? new Color(.94f, .99f, 1) :

                ultimate ? new Color(1, .65f, .15f) : ElixirTheme ? new Color(.18f, 1, .68f) : new Color(.15f, .85f, 1);

            tint.a = layer == 0 ? .22f : .94f;

            shot.layers[layer].startColor = new Color(tint.r, tint.g, tint.b, 0);

            shot.layers[layer].endColor = tint;

            shot.layers[layer].widthMultiplier = layer == 0 ? .32f : layer == 1 ? .15f : .055f;

            shot.layers[layer].enabled = false;

        }

        shot.ultimate = ultimate;

        if (shot.sword != null) shot.sword.gameObject.SetActive(false);

        if (ElixirTheme && elixirNormalSword == null)

        {

            var texture = MobileDownloadArt.Load<Texture2D>("Shared/Cultivation/NormalSword");

            if (texture != null) elixirNormalSword = Sprite.Create(texture,

                new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100);

        }

        Sprite blade = ElixirTheme ? elixirNormalSword : ultimateSword;

        if ((ultimate || ElixirTheme) && blade != null)

        {

            if (shot.sword == null)

            {

                shot.sword = new GameObject("Thiên kiếm", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

                shot.sword.transform.SetParent(transform, false);

                shot.sword.sharedMaterial = material;

                shot.sword.sprite = blade;

                shot.sword.sortingOrder = 410;

                shot.sword.transform.localScale = Vector3.one * ((ElixirTheme ? .8f : 3.5f) / blade.bounds.size.y);

            }

            shot.sword.color = ElixirTheme ? new Color(.18f, 1, .68f) : Color.white;

            shot.sword.gameObject.SetActive(true);

            Vector3 direction = target - origin;

            shot.sword.transform.rotation = Quaternion.Euler(0, 0,

                Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90);

        }

        shot.start = origin;

        shot.end = target;

        shot.born = Time.time;

        shot.duration = ultimate ? .7f : .55f;

        shot.line.widthMultiplier = ultimate ? .22f : .09f;

        Color color = ultimate ? new Color(1, .65f, .15f) : new Color(.28f, .85f, 1);

        shot.line.startColor = new Color(color.r, color.g, color.b, 0);

        shot.line.endColor = color;

        shot.line.enabled = true;

    }



    private void UpdateSpells()

    {

        foreach (Projectile shot in projectiles)

        {

            if (!shot.line.enabled) continue;

            float elapsed = Time.time - shot.born;

            float head = Mathf.SmoothStep(0, 1, elapsed / shot.duration);

            bool travelling = elapsed < shot.duration;

            for (int layer = 0; layer < 3; layer++)

            {

                LineRenderer trail = shot.layers[layer];

                trail.enabled = travelling;

                if (!travelling) continue;

                for (int i = 0; i < trail.positionCount; i++)

                {

                    float t = Mathf.Clamp01(head - .42f * (1 - i / (float)(trail.positionCount - 1)));

                    Vector3 point = Vector3.Lerp(shot.start, shot.end, t);

                    if (!shot.ultimate) point.y += Mathf.Sin(t * Mathf.PI) * .65f;

                    trail.SetPosition(i, point);

                }

            }

            // The original line is an occupancy flag for the pooled projectile.

            shot.line.widthMultiplier = 0;

            if (shot.sword != null)

            {

                shot.sword.gameObject.SetActive(travelling && (shot.ultimate || ElixirTheme));

                shot.sword.transform.position = Vector3.Lerp(shot.start, shot.end, head) +

                    (!shot.ultimate ? Vector3.up * Mathf.Sin(head * Mathf.PI) * .65f : Vector3.zero);

            }

            if (travelling) continue;

            float impact = (elapsed - shot.duration) / .3f;

            if (impact >= 1)

            {

                shot.line.enabled = false;

                if (shot.impact != null) shot.impact.enabled = false;

                continue;

            }

            if (shot.impact == null)

            {

                shot.impact = new GameObject("Spell impact wave", typeof(LineRenderer)).GetComponent<LineRenderer>();

                shot.impact.transform.SetParent(transform, false);

                shot.impact.sharedMaterial = material;

                shot.impact.useWorldSpace = true;

                shot.impact.positionCount = 48;

                shot.impact.loop = true;

                shot.impact.sortingOrder = 405;

            }

            shot.impact.enabled = true;

            Color color = shot.ultimate ? new Color(1, .76f, .36f) : ElixirTheme ? new Color(.18f, 1, .68f) : new Color(.15f, .85f, 1);

            color.a = 1 - impact;

            shot.impact.startColor = shot.impact.endColor = color;

            shot.impact.widthMultiplier = Mathf.Lerp(.15f, .025f, impact);

            float radius = Mathf.Lerp(.08f, shot.ultimate ? 1.3f : .52f, Mathf.Sqrt(impact));

            for (int i = 0; i < 48; i++)

            {

                float angle = i * Mathf.PI * 2 / 48;

                shot.impact.SetPosition(i, shot.end +

                    new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * .73f, 0) * radius);

            }

        }

    }



    private void UpdateBoss()

    {

        if (!siegeActive) return;

        if (!bossSpawned && spawnedThisWave >= waveSize &&

            !ghosts.Exists(ghost => ghost.body.gameObject.activeSelf))

        {

            bossSpawned = true;

            bossAlive = true;

            if (boss == null)

            {

                boss = new GameObject("Siêu boss Hồn Triều", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();

                boss.transform.SetParent(transform, false);

                boss.sharedMaterial = material;

                boss.sortingOrder = 360;

                bossSpell = new GameObject("Đòn đánh boss", typeof(LineRenderer)).GetComponent<LineRenderer>();

                bossSpell.transform.SetParent(transform, false);

                bossSpell.sharedMaterial = material;

                bossSpell.positionCount = 2;

                bossSpell.widthMultiplier = .09f;

                bossSpell.sortingOrder = 365;

                bossSpell.startColor = new Color(.3f, .8f, 1);

                bossSpell.endColor = Color.white;

            }

            boss.sprite = sprites[Random.Range(0, sprites.Length)];

            if (boss.sprite != null)

                boss.transform.localScale = Vector3.one * (3.15f / boss.sprite.bounds.size.y);

            boss.transform.position = new Vector3(wallX + 7.5f, 0, 0);

            boss.color = Color.white;

            boss.gameObject.SetActive(true);

            foreach (DiscipleState fighter in fighters)

                nextAttacks[fighter.userId] = Time.time + Random.Range(.8f, 1.5f);

            bossHealth = System.Math.Max(50, TotalTeamDamage() * 50);

            nextBossCounter = Time.time + BossCounterInterval;

            bossSpellUntil = 0;

            bossMaxHealth = bossHealth;

        }

        if (!bossSpawned) return;

        if (!bossAlive)

        {

            float alpha = 1 - Mathf.Clamp01((Time.time - bossDiedAt) / 1.2f);

            boss.color = new Color(1, 1, 1, alpha);

            if (alpha <= 0)

            {

                boss.gameObject.SetActive(false);

                siegeActive = false;

            }

            return;

        }

        boss.transform.position = Vector3.MoveTowards(boss.transform.position,

            new Vector3(wallX + 5.5f, 0, 0), Time.deltaTime * .8f);

        bossSpell.enabled = Time.time < bossSpellUntil;

        if (fighters.Count > 0 && Time.time >= nextBossCounter)

        {

            nextBossCounter = Time.time + BossCounterInterval;

            int index = Random.Range(0, fighters.Count);

            DiscipleState victim = fighters[index];

            bossSpell.SetPosition(0, boss.transform.position);

            bossSpell.SetPosition(1, Position(victim, homes.TryGetValue(victim.userId, out Vector3 home) ? home : Vector3.zero));

            bossSpell.widthMultiplier = .25f;

            bossSpell.startColor = new Color(1, .22f, .12f);

            bossSpellUntil = Time.time + .35f;

            bossSpell.enabled = true;

            BattleVitals victimVitals=Vitals(victim);

            CultivationEquipment.Receive(victim,victimVitals.equipment,ref victimVitals.hp,victimVitals.maxHp,victimVitals.maxHp,true);

            if(victimVitals.hp<=0){fallenFighters.Add(victim.userId);fighters.RemoveAt(index);}

        }

        if (fighters.Count == 0)

        {

            if (Time.time >= bossSpellUntil)

            {

                bossAlive = false;

                bossDiedAt = Time.time;

                bossSpell.enabled = false;

            }

            return;

        }

        foreach (DiscipleState attacker in fighters)

        {

            if (ultimateCasts.ContainsKey(attacker.userId) ||

                (nextAttacks.TryGetValue(attacker.userId, out float readyAt) && Time.time < readyAt)) continue;

            if (attacker.ultimateCharges > 0)

            {

                BeginUltimate(attacker, boss.transform.position);

                continue;

            }

            nextAttacks[attacker.userId] = Time.time + AttackInterval(attacker);

            FireSpell(Position(attacker, homes.TryGetValue(attacker.userId, out Vector3 home) ? home : Vector3.zero),

                boss.transform.position, false);

            RecordNormalAttack(attacker);

            double damage = SiegeDamage(attacker,AttackDamage(attacker),false,bossHealth/System.Math.Max(1,bossMaxHealth));

            double overflow = System.Math.Max(0, damage - bossHealth);

            bossHealth -= damage;

            if (bossHealth <= 0) DefeatBoss(attacker);

            if (overflow > 0) TransferOverflow(overflow, boss.transform.position, attacker);

            if (!bossAlive) break;

        }

    }



    private void RecordNormalAttack(DiscipleState fighter)

    {

        normalAttackCounts.TryGetValue(fighter.userId, out int count);

        count++;

        if (count >= 10)

        {

            count = 0;

            if (fighter.ultimateCharges < int.MaxValue) fighter.ultimateCharges++;

        }

        normalAttackCounts[fighter.userId] = count;

    }




    private static readonly float[] RealmIntervals = { 2.4f, 2.1f, 1.8f, 1.55f, 1.3f, 1.1f, .9f, .75f, .6f, .45f };



    private const double MountBonusPerStar = .05;

    private const double WingStatBonus = .10;



    private static double WingBonus(DiscipleState state) => WingStatBonus * OwnedWingCount(state);



    private static int OwnedWingCount(DiscipleState state)

    {

        int count = 0;

        for (int i = 0; i < DiscipleState.WingCatalogCount; i++)

            if (state.wingId == i + 1 || (state.wingStars != null &&

                i < state.wingStars.Length && state.wingStars[i] > 0)) count++;

        return count;

    }



    private static readonly int[] ExtraMountAttack = { 3,0,2,3,0,2,0,3,0,0,3,0,0,3,0,3 };

    private static readonly int[] ExtraMountHealth = { 3,3,0,0,4,0,3,0,4,0,0,3,3,0,2,0 };



    private static double ExtraMountBonus(DiscipleState state, int[] bonuses)

    {

        double bonus = 0;

        for (int i = 0; i < bonuses.Length; i++)

            bonus += bonuses[i] * state.ExtraMountStars(i) * .01;

        return bonus;

    }



    public static double AttackDamage(DiscipleState state) =>

        (state.position == SectPosition.SectMaster ? 1.1 : 1) * (state.HasThienDuyenTitle ? 1.05 : 1) * (state.HasArenaChampionTitle ? 1.1 : 1) * (state.HasBeastChampionTitle ? 1.1 : 1) * (1 + state.EquippedOutfitStatBonus / 100.0) * (state.HasTopDonorTitle ? 1.15 : 1) * (BaseAttackDamage(state) * (1 + WingBonus(state) + CultivationEquipment.AttackBonus(state) + MountBonusPerStar * (state.MountStars(1) + state.MountStars(3))) + CultivationEquipment.ArmorBonus(state,false,true));



    public static double MaxBattleHealth(DiscipleState state) =>

        (state.position == SectPosition.SectMaster ? 1.1 : 1) * (state.HasThienDuyenTitle ? 1.05 : 1) * (state.HasArenaChampionTitle ? 1.1 : 1) * (state.HasBeastChampionTitle ? 1.1 : 1) * (1 + state.EquippedOutfitStatBonus / 100.0) * (state.HasTopDonorTitle ? 1.15 : 1) * (BaseAttackDamage(state) * 12 * (1 + WingBonus(state) + CultivationEquipment.HealthBonus(state) + MountBonusPerStar * (state.MountStars(2) + state.MountStars(4))) + CultivationEquipment.ArmorBonus(state,true,true));



    public static double CombatPower(DiscipleState state) =>

        (CultivationEquipment.EffectiveAttack(state,AttackDamage(state)) + CultivationEquipment.EffectiveHealth(state,MaxBattleHealth(state)) / 12) * 5000 *

        (1 + (state.Complete ? 0 : System.Math.Clamp(state.cultivation / state.Required, 0d, 1d)) * (state.realm == 0 ? .05 : .1));



    private static double BaseAttackDamage(DiscipleState state)

    {

        int realm = state.realm;

        double stageBonus = realm == 0 ? .05 : .2;

        return PublishedRealms.Get(realm).baseAttack * (1 + state.stage * stageBonus);

    }



    public static float AttackInterval(DiscipleState state)

    {

        int realm = Mathf.Clamp(state.realm, 0, RealmIntervals.Length - 1);

        float stageBonus = realm == 0 ? .015f : .04f;

        return RealmIntervals[realm] / (float)((1 + state.stage * stageBonus)*(1+CultivationEquipment.SpeedBonus(state)));

    }



    private void TransferOverflow(double damage, Vector3 origin, DiscipleState attacker)

    {

        while (damage > 0)

        {

            Ghost nearest = null;

            float distance = float.PositiveInfinity;

            foreach (Ghost candidate in ghosts)

            {

                if (!candidate.body.gameObject.activeSelf || candidate.dead) continue;

                float squared = (candidate.body.transform.position - origin).sqrMagnitude;

                if (squared >= distance) continue;

                distance = squared;

                nearest = candidate;

            }

            if (bossAlive && (nearest == null ||

                (boss.transform.position - origin).sqrMagnitude < distance))

            {

                FireSpell(origin, boss.transform.position, false, false);

                double overflow = System.Math.Max(0, damage - bossHealth);

                bossHealth -= damage;

                if (bossHealth <= 0) DefeatBoss(attacker);

                origin = boss.transform.position;

                damage = overflow;

                continue;

            }

            if (nearest == null) return;

            FireSpell(origin, nearest.body.transform.position, false, false);

            double remaining = System.Math.Max(0, damage - nearest.health);

            nearest.health -= damage;

            if (nearest.health <= 0)

            {

                nearest.dead = true;

                nearest.hitAt = Time.time;

            }

            origin = nearest.body.transform.position;

            damage = remaining;

        }

    }



    private LineRenderer CreateBossHealthLine(string name, Color color, float width, int order)

    {

        var line = new GameObject(name, typeof(LineRenderer)).GetComponent<LineRenderer>();

        line.transform.SetParent(transform, false);

        line.sharedMaterial = material;

        line.useWorldSpace = true;

        line.positionCount = 2;

        line.startColor = line.endColor = color;

        line.widthMultiplier = width;

        line.sortingOrder = order;

        return line;

    }



    private void UpdateBossHealthBar()

    {

        bool visible = bossAlive && boss != null && boss.gameObject.activeSelf;

        if (visible && bossHealthBorder == null)

        {

            bossHealthBorder = CreateBossHealthLine("Boss HP border", new Color(1, .76f, .3f), .34f, 500);

            bossHealthTrack = CreateBossHealthLine("Boss HP background", new Color(.12f, .025f, .035f), .26f, 501);

            bossHealthFill = CreateBossHealthLine("Boss HP remaining", new Color(.95f, .08f, .13f), .22f, 502);

        }

        if (bossHealthBorder == null) return;

        bossHealthBorder.enabled = bossHealthTrack.enabled = bossHealthFill.enabled = visible;

        if (!visible) return;

        Vector3 center = boss.transform.position + Vector3.up * 2.05f;

        Vector3 left = center + Vector3.left * 1.9f;

        Vector3 right = center + Vector3.right * 1.9f;

        bossHealthBorder.SetPosition(0, left - Vector3.right * .04f);

        bossHealthBorder.SetPosition(1, right + Vector3.right * .04f);

        bossHealthTrack.SetPosition(0, left);

        bossHealthTrack.SetPosition(1, right);

        bossHealthFill.SetPosition(0, left);

        bossHealthFill.SetPosition(1, Vector3.Lerp(left, right,

            Mathf.Clamp01((float)(bossHealth / System.Math.Max(1, bossMaxHealth)))));

    }



    private void LateUpdate() => UpdateBossHealthBar();



    private readonly List<(DiscipleState fighter, Ghost target)> ghostAttacks =

        new List<(DiscipleState fighter, Ghost target)>();



    private void UpdateFighterAttacks()

    {

        if (!Defending || bossSpawned || Time.time - siegeStarted < 3) return;

        ghostAttacks.Clear();

        foreach (DiscipleState fighter in fighters)

        {

            if (ultimateCasts.ContainsKey(fighter.userId) ||

                (nextAttacks.TryGetValue(fighter.userId, out float readyAt) && Time.time < readyAt)) continue;

            Vector3 origin = Position(fighter, homes.TryGetValue(fighter.userId, out Vector3 home) ? home : Vector3.zero);

            Ghost target = null;

            float distance = float.PositiveInfinity;

            foreach (Ghost ghost in ghosts)

            {

                if (!ghost.body.gameObject.activeSelf || ghost.dead) continue;

                float squared = (ghost.body.transform.position - origin).sqrMagnitude;

                if (squared >= distance) continue;

                distance = squared;

                target = ghost;

            }

            if (target == null) continue;

            if (fighter.ultimateCharges > 0)

            {

                BeginUltimate(fighter, target.body.transform.position);

                continue;

            }

            nextAttacks[fighter.userId] = Time.time + AttackInterval(fighter);

            FireSpell(origin, target.body.transform.position, false);

            RecordNormalAttack(fighter);

            ghostAttacks.Add((fighter, target));

        }



        foreach (var attack in ghostAttacks)

        {

            Ghost target = attack.target;

            double damage = SiegeDamage(attack.fighter,AttackDamage(attack.fighter),false,target.health/System.Math.Max(1,target.maxHealth));

            double overflow = damage;

            if (!target.dead)

            {

                overflow = System.Math.Max(0, damage - target.health);

                DamageUltimateGhost(target, damage);

            }

            if (overflow > 0) TransferOverflow(overflow, target.body.transform.position, attack.fighter);

        }

    }



    private Vector3 WallFootTarget(float lane)

    {

        // The isometric wall's lower edge rises diagonally toward the right tower.

        // Approach that edge instead of a vertical line through the battlements.

        Bounds bounds = wall.bounds;

        Vector3 nearFoot = new Vector3(bounds.min.x + bounds.size.x * .30f,

            bounds.min.y + bounds.size.y * .04f, 0);

        Vector3 farFoot = new Vector3(bounds.min.x + bounds.size.x * .94f,

            bounds.min.y + bounds.size.y * .50f, 0);

        return Vector3.Lerp(nearFoot, farFoot, Mathf.Clamp01(lane)) + new Vector3(.4f, .35f, 0);

    }



    private void Update()

    {

        ApplyBoundary();

        if (wall == null) return;

        UpdateBoss();

        if (wasDefending && !Defending) returnStarted = Time.time;

        wasDefending = Defending;

        UpdateSpells();

        if (Defending && !bossSpawned && spawnedThisWave < waveSize && Time.time >= nextSpawn)

        {

            nextSpawn = Time.time + (Defending ? .55f : 1.8f);

            Ghost ghost = ghosts.Find(item => !item.body.gameObject.activeSelf);

            if (ghost == null && ghosts.Count < 28)

            {

                ghost = new Ghost {

                    body = new GameObject("Hồn công thành", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>()

                };

                ghost.body.transform.SetParent(transform, false);

                ghost.body.sharedMaterial = material;

                ghosts.Add(ghost);

            }

            if (ghost != null)

            {

                spawnedThisWave++;

                ghost.body.sprite = sprites[Random.Range(0, sprites.Length)];

                ghost.body.flipX = false;

                if (ghost.body.sprite != null)

                    ghost.body.transform.localScale = Vector3.one * (1.05f / ghost.body.sprite.bounds.size.y);

                ghost.lane = Random.Range(.08f, .94f);

                Vector3 foot = WallFootTarget(ghost.lane);

                ghost.start = new Vector3(wallX + Random.Range(6f, 8f), foot.y + Random.Range(-.5f, .5f), 0);

                ghost.born = Time.time;

                ghost.hitAt = 0;

                ghost.dead = false;

                ghost.health = fighters.Count > 0 ? TotalTeamDamage() : 50;

                ghost.maxHealth=ghost.health;



                ghost.body.color = Color.white;

                ghost.body.gameObject.SetActive(true);

            }

        }

        foreach (Ghost ghost in ghosts)

        {

            if (!ghost.body.gameObject.activeSelf) continue;

            float age = Time.time - ghost.born;

            Vector3 target = WallFootTarget(ghost.lane);

            Vector3 position = Vector3.MoveTowards(ghost.start, target, age * 1.35f);

            if (!ghost.dead && (position - target).sqrMagnitude < .0004f)

            {

                if (ghost.hitAt == 0)

                {

                    ghost.hitAt = Time.time;



                }

                position.x -= Mathf.Pow(Mathf.Max(0, Mathf.Sin((Time.time - ghost.hitAt) * 6)), 4) * .35f;

                if (Defending && !ghost.dead && Time.time - ghost.hitAt > 1)

                    ghost.hitAt = 0;

                if (!Defending && Time.time - ghost.hitAt > 4f)

                {

                    float fade = (Time.time - ghost.hitAt - (Defending ? 1.2f : 4f)) / .7f;

                    ghost.body.color = new Color(1, 1, 1, 1 - Mathf.Clamp01(fade));

                    if (fade >= 1)

                    {

                        ghost.body.gameObject.SetActive(false);

                        if (ghost.spell != null) ghost.spell.enabled = false;

                    }

                }

            }

            if (ghost.dead)

            {

                float fade = Mathf.Clamp01((Time.time - ghost.hitAt) / .7f);

                ghost.body.color = new Color(1, 1, 1, 1 - fade);

                if (fade >= 1) ghost.body.gameObject.SetActive(false);

            }

            position.y += Mathf.Sin(age * 3) * .12f;

            bool firing = false;

            if (firing && ghost.spell == null)

            {

                ghost.spell = new GameObject("Defender spell", typeof(LineRenderer)).GetComponent<LineRenderer>();

                ghost.spell.transform.SetParent(transform, false);

                ghost.spell.sharedMaterial = material;

                ghost.spell.positionCount = 8;

                ghost.spell.useWorldSpace = true;

                ghost.spell.widthMultiplier = .045f;

                ghost.spell.sortingOrder = 350;

                ghost.spell.startColor = new Color(.4f, .85f, 1, .8f);

                ghost.spell.endColor = Color.white;

            }

            if (ghost.spell != null)

            {

                ghost.spell.enabled = firing;

                if (firing)

                {

                    int index = Mathf.Abs(Mathf.RoundToInt(ghost.lane * 100)) % fighters.Count;

                    Vector3 origin = Position(fighters[index], Vector3.zero);

                    for (int i = 0; i < 8; i++)

                    {

                        float t = i / 7f;

                        Vector3 point = Vector3.Lerp(origin, position, t);

                        point.y += Mathf.Sin(t * Mathf.PI) * .3f;

                        ghost.spell.SetPosition(i, point);

                    }

                }

            }

            ghost.body.transform.position = position;

            ghost.body.sortingOrder = 225 - Mathf.RoundToInt(position.y * 10);

        }

        UpdateFighterAttacks();

        wall.color = Defending ? new Color(1, .82f + .18f * Mathf.Sin(Time.time * 8), .82f) : Color.white;

    }

}



