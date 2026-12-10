using System;

using System.Collections;

using System.Collections.Generic;

using UnityEngine;

using UnityEngine.InputSystem;

using UnityEngine.SceneManagement;

using UnityEngine.UI;

using TMPro;



/// <summary>Explorable desert environment for the future Great Wall defense event.</summary>

public sealed class CultivationDesert : MonoBehaviour

{

    public const string SceneName="TruongThanhKhangMan";

    public static bool Active {get;private set;}

    static readonly List<GameObject> suspended=new List<GameObject>();

    static readonly List<AudioSource> paused=new List<AudioSource>();

    readonly Dictionary<string,Sprite> art=new Dictionary<string,Sprite>();

    readonly Dictionary<Texture2D,Material> spriteMaterials=new Dictionary<Texture2D,Material>();

    readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();

    Camera sceneCamera;

    Material material;

    Canvas canvas;

    Vector2 drag;

    bool dragging,closing;

    int width,height;

    float summonCameraStarted=-1,manualCameraUntil;

    bool summonCameraReady;

    const float MapX=112,MapY=80;

    public Camera PreviewCamera=>sceneCamera;



    public static void Open(CultivationGame owner)

    {

        OpenFromScene(owner.gameObject.scene);

    }

    public static void OpenFromScene(Scene origin)

    {

        if(Active||!Application.CanStreamedLevelBeLoaded(SceneName))return;

        Active=true;suspended.Clear();paused.Clear();

        foreach(var root in origin.GetRootGameObjects())

        {

            foreach(var audio in root.GetComponentsInChildren<AudioSource>())if(audio.isPlaying&&audio.loop){audio.Pause();paused.Add(audio);}

            if(root.activeSelf){suspended.Add(root);root.SetActive(false);}

        }

        var load=SceneManager.LoadSceneAsync(SceneName,LoadSceneMode.Additive);

        if(load==null)RestoreOrigin();

    }

    static void RestoreOrigin()

    {

        foreach(var root in suspended)if(root)root.SetActive(true);

        foreach(var audio in paused)if(audio)audio.UnPause();

        suspended.Clear();paused.Clear();Active=false;

    }

    void Start(){Active=true;Application.runInBackground=true;BuildEnvironment();StartCoroutine(SummonSectChampions());}



    public void BuildEnvironment()

    {

        if(sceneCamera)return;

        material=new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));owned.Add(material);

        var cameraObject=new GameObject("Desert Camera",typeof(Camera),typeof(AudioListener));cameraObject.transform.SetParent(transform,false);cameraObject.tag="MainCamera";

        var bars=new GameObject("Desert Portrait Bars",typeof(Camera));bars.transform.SetParent(transform,false);var barsCamera=bars.GetComponent<Camera>();barsCamera.clearFlags=CameraClearFlags.SolidColor;barsCamera.backgroundColor=Color.black;barsCamera.cullingMask=0;barsCamera.depth=-100;

        sceneCamera=cameraObject.GetComponent<Camera>();sceneCamera.orthographic=true;sceneCamera.orthographicSize=45;sceneCamera.nearClipPlane=.1f;sceneCamera.farClipPlane=100;sceneCamera.backgroundColor=new Color(.67f,.48f,.27f);sceneCamera.transform.position=new Vector3(0,0,-20);

        // Continuous ground geometry: no background image edges when the camera explores.

        var ground=Art("Desert/DesertGround");

        for(int y=-5;y<=5;y++)for(int x=-7;x<=7;x++)

        {

            var tile=Place("Cát sa mạc",ground,new Vector2(x*16,y*16),16,-20000);tile.transform.localScale=new Vector3(16/ground.bounds.size.x,16/ground.bounds.size.y,1);

        }

        var rng=new System.Random(6192026);

        for(int i=0;i<130;i++)

        {

            var point=new Vector2((float)rng.NextDouble()*208-104,(float)rng.NextDouble()*144-72);

            // Leave wall approaches and central defender mustering space clear.

            if(CultivationDesertLanes.IsApproach(point))continue;

            bool tree=i%4==0;var sprite=Art(tree?"Desert/DeadTree":"Desert/Sandstone");

            var prop=Place(tree?"Cổ thụ khô":"Nham thạch",sprite,point,(tree?3.1f:3.6f)+(float)rng.NextDouble()*2.1f,Mathf.RoundToInt(-point.y*20));

            prop.flipX=rng.Next(2)==0;prop.color=Color.Lerp(Color.white,new Color(.85f,.72f,.56f),.16f);

        }

        var lanes=new GameObject("Ba đường công thành");lanes.transform.SetParent(transform,false);lanes.AddComponent<CultivationDesertLanes>().Build();

        BuildTeleportMeadow();BuildDust();BuildUI();RefreshViewport();

    }

    void BuildTeleportMeadow()

    {

        Vector2 center=CultivationDesertLanes.Citadel+new Vector2(15,14);

        var texture=Resources.Load<Texture2D>("LiveStream/Zoo/Textures/PlainsGrass");

        if(!texture)return;

        var sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,100);owned.Add(sprite);

        var ground=Place("Thảo nguyên · khu truyền tống tam tông",sprite,center,82,3500);

        ground.transform.localScale=new Vector3(82/sprite.bounds.size.x,34/sprite.bounds.size.y,1);

        var shader=Shader.Find("Cultivation/TeleportMeadow");

        if(shader){var meadowMaterial=new Material(shader);meadowMaterial.mainTexture=texture;owned.Add(meadowMaterial);ground.sharedMaterial=meadowMaterial;}

        var grass=CenteredArt("Hunt/Terrain/SpiritGrass");

        var rng=new System.Random(321);

        for(int i=0;i<34;i++)

        {

            float x=(float)rng.NextDouble()*74-37;

            float y=(i%2==0?1:-1)*(11+(float)rng.NextDouble()*3);

            var prop=Place("Cỏ linh · ven truyền tống",grass,center+new Vector2(x,y),.7f+(float)rng.NextDouble()*.7f,3600);

            prop.flipX=i%2==0;

        }

    }

    Sprite Art(string name)

    {

        if(art.TryGetValue(name,out var sprite))return sprite;

        var texture=GameResources.Load<Texture2D>("Shared/Cultivation/"+name);

        if(!texture){Debug.LogError("Missing desert art: "+name);return null;}

        sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.15f),100);art[name]=sprite;owned.Add(sprite);return sprite;

    }

    SpriteRenderer Place(string label,Sprite sprite,Vector2 point,float size,int order)

    {

        var renderer=new GameObject(label,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();renderer.transform.SetParent(transform,false);renderer.transform.localPosition=point;renderer.sprite=sprite;if(sprite){if(!spriteMaterials.TryGetValue(sprite.texture,out var ownMaterial)){ownMaterial=new Material(material);ownMaterial.mainTexture=sprite.texture;spriteMaterials[sprite.texture]=ownMaterial;owned.Add(ownMaterial);}renderer.sharedMaterial=ownMaterial;}renderer.sortingOrder=order;

        renderer.transform.localPosition=new Vector3(point.x,point.y,order==-20000?5:-.5f);

        if(sprite)renderer.transform.localScale=Vector3.one*(size/Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y));return renderer;

    }

    void BuildDust()

    {

        var texture=new Texture2D(32,32,TextureFormat.RGBA32,false);

        for(int y=0;y<32;y++)for(int x=0;x<32;x++){float d=Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f))/15.5f;texture.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-d),2)));}

        texture.Apply();owned.Add(texture);

        var dustMaterial=new Material(Shader.Find("Particles/Standard Unlit"));dustMaterial.mainTexture=texture;owned.Add(dustMaterial);

        var obj=new GameObject("Cát bụi trôi ngang",typeof(ParticleSystem));obj.transform.SetParent(transform,false);obj.transform.localPosition=new Vector3(0,0,-2);

        var ps=obj.GetComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);

        var main=ps.main;main.loop=true;main.startLifetime=14;main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(.08f,.25f);main.startColor=new Color(1,.83f,.56f,.38f);main.maxParticles=350;main.simulationSpace=ParticleSystemSimulationSpace.World;

        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(190,135,1);

        var emission=ps.emission;emission.rateOverTime=20;

        var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=new ParticleSystem.MinMaxCurve(.7f,1.4f);velocity.y=new ParticleSystem.MinMaxCurve(-.4f,-.15f);velocity.z=new ParticleSystem.MinMaxCurve(0f,0f);

        var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=dustMaterial;renderer.sortingOrder=5000;ps.Play();

    }

    void BuildUI()

    {

        var obj=new GameObject("Trường Thành · giao diện",typeof(Canvas),typeof(CanvasScaler));obj.transform.SetParent(transform,false);canvas=obj.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=sceneCamera;canvas.planeDistance=1;canvas.sortingOrder=200;

        var scaler=obj.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1080,1920);scaler.matchWidthOrHeight=.5f;

        var panel=new GameObject("Tên sự kiện",typeof(Image)).GetComponent<Image>();panel.transform.SetParent(canvas.transform,false);panel.color=new Color(.12f,.075f,.035f,.87f);var rect=panel.rectTransform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.pivot=new Vector2(.5f,1);rect.anchoredPosition=new Vector2(0,-28);rect.sizeDelta=new Vector2(990,108);

        var label=new GameObject("TRƯỜNG THÀNH KHÁNG MAN",typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();label.transform.SetParent(panel.transform,false);label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;label.rectTransform.offsetMin=new Vector2(12,8);label.rectTransform.offsetMax=new Vector2(-12,-8);

        var source=GameResources.Load<Font>("Shared/Cultivation/Fonts/BeVietnamPro-SemiBold");if(source){label.font=TMP_FontAsset.CreateFontAsset(source);owned.Add(label.font);}

        label.text="TRƯỜNG THÀNH KHÁNG MAN";label.fontSize=42;label.color=new Color(1,.81f,.43f);label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;

    }

    void RefreshViewport()

    {

        width=Screen.width;height=Screen.height;float aspect=(float)width/Mathf.Max(1,height);float target=9f/16;

        sceneCamera.rect=aspect>target?new Rect((1-target/aspect)/2,0,target/aspect,1):new Rect(0,(1-aspect/target)/2,1,aspect/target);

        if(canvas){var rect=canvas.GetComponent<RectTransform>();}

    }

    void Update()

    {

        if(!sceneCamera||closing)return;if(width!=Screen.width||height!=Screen.height)RefreshViewport();

        var keyboard=Keyboard.current;var mouse=Mouse.current;Vector2 movement=Vector2.zero;

        if(keyboard!=null){if(keyboard.f8Key.wasPressedThisFrame){StartCoroutine(Close());return;}if(keyboard.leftArrowKey.isPressed||keyboard.aKey.isPressed)movement.x--;if(keyboard.rightArrowKey.isPressed||keyboard.dKey.isPressed)movement.x++;if(keyboard.upArrowKey.isPressed||keyboard.wKey.isPressed)movement.y++;if(keyboard.downArrowKey.isPressed||keyboard.sKey.isPressed)movement.y--;}

        bool manual=movement.sqrMagnitude>0||(mouse!=null&&(mouse.middleButton.isPressed||mouse.scroll.ReadValue().y!=0));

        if(manual)manualCameraUntil=Time.unscaledTime+6;

        if(summonCameraReady&&Time.unscaledTime>=manualCameraUntil)

        {

            if(summonCameraStarted<0)summonCameraStarted=Time.unscaledTime;

            float angle=(Time.unscaledTime-summonCameraStarted)*Mathf.PI*2/30f;

            Vector2 center=CultivationDesertLanes.Citadel+new Vector2(15,14);

            Vector2 destination=center+new Vector2(Mathf.Cos(angle)*22.5f,Mathf.Sin(angle)*13.5f)+Vector2.up*1.5f;

            float blend=1-Mathf.Exp(-Time.unscaledDeltaTime*1.4f);

            sceneCamera.transform.position=Vector3.Lerp(sceneCamera.transform.position,new Vector3(destination.x,destination.y,-20),blend);

            sceneCamera.orthographicSize=Mathf.Lerp(sceneCamera.orthographicSize,14f,blend);

        }

        sceneCamera.transform.position+=(Vector3)(movement.normalized*sceneCamera.orthographicSize*1.25f*Time.unscaledDeltaTime);

        if(mouse!=null){float wheel=mouse.scroll.ReadValue().y;if(wheel!=0)sceneCamera.orthographicSize=Mathf.Clamp(sceneCamera.orthographicSize-wheel*.018f,10,50);

            if(mouse.middleButton.wasPressedThisFrame){drag=mouse.position.ReadValue();dragging=true;}if(mouse.middleButton.wasReleasedThisFrame)dragging=false;

            if(dragging){Vector2 next=mouse.position.ReadValue();float factor=sceneCamera.orthographicSize*2/Mathf.Max(1,Screen.height*sceneCamera.rect.height);sceneCamera.transform.position-=(Vector3)((next-drag)*factor);drag=next;}}

        float halfY=sceneCamera.orthographicSize,halfX=halfY*9/16;var p=sceneCamera.transform.position;p.x=Mathf.Clamp(p.x,-MapX+halfX,MapX-halfX);p.y=Mathf.Clamp(p.y,-MapY+halfY,MapY-halfY);sceneCamera.transform.position=p;

    }

    IEnumerator Close()

    {

        closing=true;if(suspended.Count==0){Active=false;SceneManager.LoadScene("LinhKheTong");yield break;}

        var unload=SceneManager.UnloadSceneAsync(gameObject.scene);if(unload!=null)unload.completed+=_=>RestoreOrigin();else RestoreOrigin();yield break;

    }

    [Serializable] class SummonConfig {public string url,token;}

    [Serializable] class SummonRoster {public DiscipleState[] disciples;}

    readonly List<(Transform root,Vector3 home,float phase)> summoned=new List<(Transform,Vector3,float)>();

    IEnumerator SummonSectChampions()

    {

        Vector2 center=CultivationDesertLanes.Citadel+new Vector2(15,14);

        summonCameraReady=true;

        string[] portalNames={"LinhKhe","HuyetKhe","DanKhe"};

        for(int side=0;side<portalNames.Length;side++)

        {

            var ringTexture=Resources.Load<Texture2D>("LiveStream/Cultivation/Desert/Teleport"+portalNames[side]);

            if(!ringTexture)continue;

            var ringSprite=Sprite.Create(ringTexture,new Rect(0,0,ringTexture.width,ringTexture.height),Vector2.one*.5f,100);owned.Add(ringSprite);

            // Rotate a circular texture in its own plane, then project that plane onto the ground.

            var ground=new GameObject("Truyền tống trận "+portalNames[side]);ground.transform.SetParent(transform,false);

            ground.transform.localPosition=new Vector3(center.x+(side-1)*25,center.y,-.5f);

            ground.transform.localScale=new Vector3(1,.55f,1);

            var portal=Place("Pháp trận",ringSprite,Vector2.zero,25,4000);

            var aura=Place("Ánh sáng pháp trận",ringSprite,Vector2.zero,25.3f,4001);

            portal.transform.SetParent(ground.transform,false);portal.transform.localPosition=Vector3.zero;

            aura.transform.SetParent(ground.transform,false);aura.transform.localPosition=new Vector3(0,0,-.01f);

            var glowShader=Shader.Find("Legacy Shaders/Particles/Additive");

            if(glowShader){var glowMaterial=new Material(glowShader);glowMaterial.mainTexture=ringTexture;owned.Add(glowMaterial);aura.sharedMaterial=glowMaterial;}

            StartCoroutine(AnimateTeleportFormation(portal,aura));

        }

        SummonConfig config=null;

        string path=System.IO.Path.Combine(Application.persistentDataPath,"cultivation-server.json");

        try{config=JsonUtility.FromJson<SummonConfig>(System.IO.File.ReadAllText(path));}catch(Exception e){Debug.LogWarning("Không tải được đội hình truyền tống: "+e.Message);}

        if(config==null)yield break;

        string[] sects={"linhkhe","huyetkhe","dankhe"};

        for(int side=0;side<sects.Length;side++)

        {

            using(var request=new UnityEngine.Networking.UnityWebRequest(config.url.TrimEnd('/')+"/sync/"+sects[side],"POST"))

            {

                request.uploadHandler=new UnityEngine.Networking.UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes("{}"));request.downloadHandler=new UnityEngine.Networking.DownloadHandlerBuffer();

                request.SetRequestHeader("Authorization","Bearer "+config.token);request.SetRequestHeader("Content-Type","application/json");request.timeout=15;

                yield return request.SendWebRequest();

                if(request.result!=UnityEngine.Networking.UnityWebRequest.Result.Success){Debug.LogWarning("Không tải được top16 "+sects[side]);continue;}

                var roster=JsonUtility.FromJson<SummonRoster>(request.downloadHandler.text);

                var players=new List<DiscipleState>(roster?.disciples??Array.Empty<DiscipleState>());

                players.RemoveAll(x=>x==null||x.IsSimulation||!x.IsValid());

                players.Sort((a,b)=>{int rank=CultivationSiege.CombatPower(b).CompareTo(CultivationSiege.CombatPower(a));return rank!=0?rank:StringComparer.Ordinal.Compare(a.userId,b.userId);});

                for(int i=0;i<Math.Min(16,players.Count);i++)

                {

                    var state=players[i];Vector2 point=center+new Vector2((side-1)*25+(i%4-1.5f)*4.5f,(i/4-1.5f)*3f);

                    var root=new GameObject("Triệu hồi · "+sects[side]+" · "+state.displayName);root.transform.SetParent(transform,false);root.transform.localPosition=new Vector3(point.x,point.y,-2);

                    string portrait=sects[side]=="dankhe"?CultivationAppearances.DanKhePath(state.appearance,state.realm):CultivationAppearances.ResourcePath(state.appearance,state.realm,side==1);

                    var body=Place("Tu sĩ",CultivationAppearances.Outfit(state)??GameResources.Load<Sprite>(portrait),Vector2.zero,1.8f,5000+i);body.transform.SetParent(root.transform,false);body.transform.localPosition=Vector3.zero;

                    int wheels=CultivationArtifactSelection.VisibleWheels(state.realm);

                    for(int j=wheels-1;j>=0;j--)

                    {

                        int wheelIndex=CultivationArtifactSelection.WheelFor(state,j);

                        var wheel=CenteredArt("Artifacts/Wheels/"+CultivationArtifacts.WheelFiles[wheelIndex]);

                        var glow=Place("Quy tắc",wheel,Vector2.zero,1.8f*CultivationArtifactSelection.WheelDiameter(j),4800-j);

                        glow.transform.SetParent(root.transform,false);glow.transform.localPosition=new Vector3(0,body.sprite?body.sprite.bounds.center.y*body.transform.localScale.y:0,.1f);

                        StartCoroutine(RotateSummonWheel(glow.transform,(j%2==0?1:-1)*(12+j*2)));

                    }

                    float nameHeight=1.7f;

                    var plate=Place("Bảng tên",CenteredArt("DiscipleNameplate"),Vector2.zero,3.2f,29999);

                    plate.transform.SetParent(root.transform,false);plate.transform.localPosition=new Vector3(0,nameHeight,-.2f);

                    if(plate.sprite)plate.transform.localScale=new Vector3(3.2f/plate.sprite.bounds.size.x,.48f/plate.sprite.bounds.size.y,1);

                    var label=new GameObject("Tên tu sĩ",typeof(TextMeshPro)).GetComponent<TextMeshPro>();label.transform.SetParent(root.transform,false);label.transform.localPosition=new Vector3(0,nameHeight,-.21f);

                    label.font=canvas.GetComponentInChildren<TextMeshProUGUI>().font;label.text=state.displayName;label.fontSize=18;label.enableAutoSizing=true;label.fontSizeMin=10;label.fontSizeMax=18;label.textWrappingMode=TextWrappingModes.NoWrap;label.overflowMode=TextOverflowModes.Ellipsis;label.alignment=TextAlignmentOptions.Center;label.rectTransform.sizeDelta=new Vector2(12,2);label.transform.localScale=Vector3.one*.23f;label.color=side==0?new Color(.4f,.85f,1):side==1?new Color(1,.4f,.4f):new Color(.3f,1,.65f);label.outlineWidth=.2f;label.GetComponent<MeshRenderer>().sortingOrder=30001;

                    summoned.Add((root.transform,root.transform.localPosition,i*.7f));

                    StartCoroutine(RevealSummoned(root.transform));

                    yield return new WaitForSeconds(.06f);

                }

            }

        }

    }

    Sprite CenteredArt(string resource)

    {

        string key=resource+"#center";

        if(art.TryGetValue(key,out var cached))return cached;

        var texture=GameResources.Load<Texture2D>("Shared/Cultivation/"+resource);

        if(!texture)return null;

        var sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,100);

        art[key]=sprite;owned.Add(sprite);return sprite;

    }

    IEnumerator AnimateTeleportFormation(SpriteRenderer portal,SpriteRenderer aura)

    {

        while(portal&&aura)

        {

            float angle=Time.time*8f;

            portal.transform.localRotation=Quaternion.Euler(0,0,angle);

            aura.transform.localRotation=portal.transform.localRotation;

            float pulse=.5f+.5f*Mathf.Sin(Time.time*1.8f);

            portal.color=Color.Lerp(new Color(.7f,.95f,1,.85f),Color.white,pulse);

            aura.color=new Color(1f,1f,1f,.18f+.22f*pulse);

            yield return null;

        }

    }

    IEnumerator RotateSummonWheel(Transform wheel,float speed)

    {

        while(wheel){wheel.Rotate(0,0,speed*Time.deltaTime);yield return null;}

    }

    IEnumerator RevealSummoned(Transform root)

    {

        float began=Time.time;

        while(root&&Time.time-began<.6f){root.localScale=Vector3.one*Mathf.SmoothStep(0,1,(Time.time-began)/.6f);yield return null;}

        if(root)root.localScale=Vector3.one;

    }

    void LateUpdate()

    {

        foreach(var unit in summoned)if(unit.root)unit.root.localPosition=unit.home+Vector3.up*(Mathf.Sin(Time.time*2+unit.phase)*.12f);

    }

    void OnDestroy(){foreach(var asset in owned)if(asset){if(Application.isPlaying)Destroy(asset);else DestroyImmediate(asset);}Active=false;}

}

