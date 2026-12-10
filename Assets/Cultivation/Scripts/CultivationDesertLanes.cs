using System.Collections.Generic;

using UnityEngine;

using TMPro;



/// <summary>Three fixed approaches to the southwest citadel; each monster keeps its own lane.</summary>

public sealed class CultivationDesertLanes : MonoBehaviour

{

    public static readonly Vector2 Citadel=new Vector2(-90,-60);

    // LoL-style topology: outer top lane, diagonal mid lane, outer bottom lane.

    // All routes lead from the northeast monster camp to the southwest citadel.

    static readonly Vector2[][] paths={

        new[]{new Vector2(92,60),new Vector2(76,64),new Vector2(40,64),new Vector2(0,64),new Vector2(-40,64),new Vector2(-78,64),new Vector2(-94,50),new Vector2(-96,20),new Vector2(-96,-15),new Vector2(-95,-40),new Vector2(-91,-53)},

        new[]{new Vector2(92,60),new Vector2(74,49),new Vector2(48,32),new Vector2(23,14),new Vector2(0,0),new Vector2(-25,-16),new Vector2(-49,-32),new Vector2(-73,-48),new Vector2(-84,-55)},

        new[]{new Vector2(92,60),new Vector2(97,43),new Vector2(98,15),new Vector2(98,-15),new Vector2(96,-44),new Vector2(80,-62),new Vector2(45,-65),new Vector2(5,-65),new Vector2(-35,-65),new Vector2(-66,-64),new Vector2(-82,-61)}

    };

    public static bool IsApproach(Vector2 point)

    {

        if((point-Citadel).sqrMagnitude<120)return true;

        foreach(var path in paths)for(int i=1;i<path.Length;i++)

        {var a=path[i-1];var delta=path[i]-a;float t=Mathf.Clamp01(Vector2.Dot(point-a,delta)/delta.sqrMagnitude);if((point-(a+delta*t)).sqrMagnitude<25)return true;}

        return false;

    }

    class Unit {public float hp=100,maxHp=100;public SpriteRenderer hpTrack,hpFill;public SpriteRenderer body;public int lane,next;public float clock,phase;public Vector2 offset;}

    readonly List<Unit> units=new List<Unit>();

    readonly List<Object> owned=new List<Object>();

    readonly Sprite[] beasts=new Sprite[10];

    Sprite healthPixel;

    Material material;TMP_FontAsset font;TextMeshPro health;SpriteRenderer citadel;float spawnClock;float hp=10000,flash;bool built;

    public const int MonstersPerLane=10000;

    public int ActiveMonsterCount=>crowdReady?MonstersPerLane*3:units.Count;

    public float CitadelHealth=>hp;

    public int LaneCount=>paths.Length;

    public void Build()

    {

        if(built)return;built=true;

        material=new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));owned.Add(material);

        var source=GameResources.Load<Font>("Shared/Cultivation/Fonts/BeVietnamPro-SemiBold");font=TMP_FontAsset.CreateFontAsset(source);owned.Add(font);

        for(int i=0;i<3;i++)

        {

            Road(paths[i],7.5f,new Color(.34f,.20f,.09f,.4f),-19000);

            Road(paths[i],6.2f,new Color(.71f,.47f,.23f,.85f),-18999);

            Label(new[]{"ĐƯỜNG TRÊN","ĐƯỜNG GIỮA","ĐƯỜNG DƯỚI"}[i],new[]{new Vector2(0,69),new Vector2(0,6),new Vector2(5,-59)}[i],3.4f);



        }

        for(int i=0;i<beasts.Length;i++)beasts[i]=GameResources.Load<Sprite>("Shared/Cultivation/Spirits/SilverGhost-"+(i+1).ToString("D2"));

        healthPixel=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),new Vector2(0,.5f),1);owned.Add(healthPixel);

        var mineTexture=Resources.Load<Texture2D>("LiveStream/Cultivation/Desert/CrystalMine");

        if(mineTexture)

        {

            var mine=Sprite.Create(mineTexture,new Rect(0,0,mineTexture.width,mineTexture.height),new Vector2(.5f,.18f),100);owned.Add(mine);

            Body("Mỏ linh thạch huyền tinh · nơi xuất hồn",mine,paths[0][0]+new Vector2(0,5),16);

        }

        var wallTexture=GameResources.Load<Texture2D>("Shared/Cultivation/FortressWall");

        var wall=Sprite.Create(wallTexture,new Rect(0,0,wallTexture.width,wallTexture.height),new Vector2(.5f,.15f),100);owned.Add(wall);

        citadel=Body("Thành chính · Tây Nam",wall,Citadel,13);

        health=Label("THÀNH CHÍNH\n10.000 / 10.000",Citadel+new Vector2(0,9),2.8f);

        for(int lane=0;lane<3;lane++)for(int j=0;j<3;j++)Spawn(lane,j*3);

    }

    void Road(Vector2[] path,float width,Color color,int order)

    {

        var line=new GameObject("Đường hành quân",typeof(LineRenderer)).GetComponent<LineRenderer>();line.transform.SetParent(transform,false);line.useWorldSpace=false;line.positionCount=path.Length;line.widthMultiplier=width;line.numCornerVertices=8;line.numCapVertices=8;line.sharedMaterial=material;line.startColor=line.endColor=color;line.sortingOrder=order;

        for(int i=0;i<path.Length;i++)line.SetPosition(i,new Vector3(path[i].x,path[i].y,2));

    }

    SpriteRenderer Body(string name,Sprite sprite,Vector2 point,float size)

    {

        var body=new GameObject(name,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();body.transform.SetParent(transform,false);body.sprite=sprite;

        var mat=new Material(material);if(sprite)mat.mainTexture=sprite.texture;body.sharedMaterial=mat;owned.Add(mat);

        body.transform.localPosition=new Vector3(point.x,point.y,-.8f);body.sortingOrder=Mathf.RoundToInt(-point.y*20)+200;

        if(sprite)body.transform.localScale=Vector3.one*(size/Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y));return body;

    }

    TextMeshPro Label(string text,Vector2 point,float width)

    {

        var label=new GameObject(text,typeof(TextMeshPro)).GetComponent<TextMeshPro>();label.transform.SetParent(transform,false);label.transform.localPosition=new Vector3(point.x,point.y,-3);label.font=font;label.fontSize=3.8f;label.alignment=TextAlignmentOptions.Center;label.color=new Color(1,.88f,.57f);label.outlineWidth=.18f;label.outlineColor=new Color(.13f,.07f,.025f);label.rectTransform.sizeDelta=new Vector2(width*4,5);label.text=text;label.GetComponent<MeshRenderer>().sortingOrder=7000;return label;

    }

    void Spawn(int lane,float back=0)

    {

        var ghost=beasts[Random.Range(0,beasts.Length)];

        if(!ghost)return;

        var offset=new Vector2(Random.Range(-.7f,.7f),Random.Range(-.5f,.5f));

        var point=paths[lane][0]+new Vector2(back*.5f,back*.3f)+offset;

        var unit=new Unit{body=Body("Hồn ma · đường "+(lane+1),ghost,point,2.6f),lane=lane,next=0,phase=Random.value*6.28f,offset=offset};

        unit.hpTrack=Body("Nền máu hồn ma",healthPixel,point,1);

        unit.hpFill=Body("Máu hồn ma",healthPixel,point,1);

        unit.hpTrack.color=new Color(.08f,.035f,.045f,.95f);unit.hpFill.color=new Color(.9f,.12f,.18f);

        units.Add(unit);

    }

    void Update()

    {

        if(!built)return;

        if(crowdReady){UpdateCrowd();return;}

        if(hp<=0)return;

        float dt=Time.deltaTime;spawnClock+=dt;

        if(spawnClock>=6&&units.Count<72){spawnClock=0;for(int i=0;i<3;i++)Spawn(i);}

        foreach(var u in units)

        {

            u.clock+=dt;Vector2 point=u.body.transform.localPosition;

            if(u.next<paths[u.lane].Length)

            {

                Vector2 target=paths[u.lane][u.next]+u.offset;

                Vector2 next=Vector2.MoveTowards(point,target,3.3f*dt);

                if((target-next).sqrMagnitude<.01f)u.next++;

                u.body.flipX=target.x<point.x;u.body.transform.localPosition=new Vector3(next.x,next.y,-.8f);

                u.body.transform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(u.clock*8+u.phase)*2);

            }

            else

            {

                // Attack in place instead of crossing the wall or walking through the citadel.

                float pulse=Mathf.Max(0,Mathf.Sin(u.clock*5+u.phase));u.body.transform.localRotation=Quaternion.Euler(0,0,-pulse*10);

                int hitBefore=Mathf.FloorToInt((u.clock-dt+u.phase)/1.3f),hitNow=Mathf.FloorToInt((u.clock+u.phase)/1.3f);

                if(hitNow>hitBefore){hp=Mathf.Max(0,hp-12);flash=.15f;}

            }

            u.body.sortingOrder=Mathf.RoundToInt(-u.body.transform.localPosition.y*20)+200;

            // Bars remain world-sized, independent of sprite texture scale/rotation.

            Vector3 bar=u.body.transform.localPosition+Vector3.up*1.7f;

            bar.x-=.85f;bar.z=-1.2f;

            u.hpTrack.transform.localPosition=bar;u.hpTrack.transform.localScale=new Vector3(1.7f,.18f,1);

            u.hpFill.transform.localPosition=bar+Vector3.forward*-.01f;

            u.hpFill.transform.localScale=new Vector3(1.7f*Mathf.Clamp01(u.hp/u.maxHp),.12f,1);

            u.hpTrack.sortingOrder=30000;u.hpFill.sortingOrder=30001;

        }

        flash=Mathf.Max(0,flash-dt);citadel.color=flash>0?new Color(1,.42f,.32f):Color.white;

        health.text=hp>0?"THÀNH CHÍNH\n"+Mathf.CeilToInt(hp).ToString("N0")+" / 10.000":"THÀNH CHÍNH THẤT THỦ";

    }

    // Thirty thousand logical units; no per-monster Transform, Update or health-bar objects.

    const int BatchSize=1023;

    Mesh crowdMesh;

    Material[] crowdMaterials;

    MaterialPropertyBlock[] crowdProperties;

    readonly Matrix4x4[][] crowdMatrices=new Matrix4x4[10][];

    readonly int[] crowdCounts=new int[10];

    readonly float[][] routeLengths=new float[3][];

    readonly float[] routeTotal=new float[3];

    Camera crowdCamera;float crowdStart,nextCrowdTick,nextCrowdAttack;int crowdAtCitadel;bool crowdReady;

    Vector2[] crowdPoints;byte[] crowdKinds;bool[] crowdFacing;

    void BuildCrowd()

    {

        var shader=Resources.Load<Shader>("LiveStream/Cultivation/Desert/CrowdGhost");

        if(shader==null||!SystemInfo.supportsInstancing){Debug.LogError("Desert crowd requires GPU instancing.");return;}

        crowdMesh=new Mesh{name="Shared ghost and health bar quad"};

        crowdMesh.vertices=new[]{new Vector3(-.5f,0,0),new Vector3(.5f,0,0),new Vector3(-.5f,1,0),new Vector3(.5f,1,0)};

        crowdMesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};crowdMesh.triangles=new[]{0,2,1,2,3,1};crowdMesh.RecalculateBounds();owned.Add(crowdMesh);

        crowdMaterials=new Material[10];crowdProperties=new MaterialPropertyBlock[10];

        for(int i=0;i<10;i++)

        {

            crowdMatrices[i]=new Matrix4x4[BatchSize];

            if(!beasts[i])continue;

            var mat=new Material(shader){enableInstancing=true,mainTexture=beasts[i].texture};crowdMaterials[i]=mat;owned.Add(mat);

            var rect=beasts[i].textureRect;var tex=beasts[i].texture;

            var props=new MaterialPropertyBlock();props.SetVector("_UVRect",new Vector4(rect.x/tex.width,rect.y/tex.height,rect.width/tex.width,rect.height/tex.height));crowdProperties[i]=props;

        }

        for(int lane=0;lane<3;lane++)

        {

            routeLengths[lane]=new float[paths[lane].Length];

            for(int j=1;j<paths[lane].Length;j++)routeLengths[lane][j]=routeLengths[lane][j-1]+Vector2.Distance(paths[lane][j-1],paths[lane][j]);

            routeTotal[lane]=routeLengths[lane][paths[lane].Length-1];

        }

        crowdPoints=new Vector2[MonstersPerLane*3];crowdKinds=new byte[crowdPoints.Length];crowdFacing=new bool[crowdPoints.Length];

        crowdStart=Time.time;crowdReady=true;nextCrowdTick=-1;

    }

    Vector2 CrowdPoint(int lane,float distance,out bool left)

    {

        var route=paths[lane];var lengths=routeLengths[lane];

        int segment=1;while(segment<route.Length-1&&distance>lengths[segment])segment++;

        left=route[segment].x<route[segment-1].x;

        float t=Mathf.InverseLerp(lengths[segment-1],lengths[segment],distance);

        return Vector2.LerpUnclamped(route[segment-1],route[segment],t);

    }

    void UpdateCrowd()

    {

        if(!crowdCamera)

        {

            var map=GetComponentInParent<CultivationDesert>();

            crowdCamera=map!=null?map.PreviewCamera:Camera.main;

        }

        if(!crowdCamera)return;

        float now=Time.time;

        // Shared 10Hz simulation; rendering follows the camera every frame.

        if(now>=nextCrowdTick)

        {

            nextCrowdTick=now+.1f;

            float elapsed=now-crowdStart;

            crowdAtCitadel=0;

            for(int lane=0;lane<3;lane++)for(int i=0;i<MonstersPerLane;i++)

            {

                int index=lane*MonstersPerLane+i;

                // Fill the whole approach instead of stacking 10,000 at the mine mouth.

                float initial=(i+.5f)/MonstersPerLane*routeTotal[lane];

                float distance=Mathf.Min(routeTotal[lane],initial+elapsed*3.3f);

                Vector2 point=CrowdPoint(lane,distance,out bool left);

                uint hash=unchecked((uint)(index*747796405+2891336453));

                float lateral=((hash&65535)/65535f-.5f)*5.2f;

                float stagger=(((hash>>16)&65535)/65535f-.5f)*.8f;

                Vector2 delta=paths[lane][1]-paths[lane][0];

                // Sample local tangent for lane-width spreading around corners.

                var ahead=CrowdPoint(lane,Mathf.Min(routeTotal[lane],distance+.2f),out _);

                var behind=CrowdPoint(lane,Mathf.Max(0,distance-.2f),out _);

                delta=(ahead-behind).normalized;

                point+=new Vector2(-delta.y,delta.x)*lateral+delta*stagger;

                if(distance>=routeTotal[lane])

                {

                    crowdAtCitadel++;

                    float angle=(hash&65535)*.000095875f;

                    float radius=2+((hash>>16)&65535)/65535f*9;

                    point=paths[lane][paths[lane].Length-1]+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;

                }

                crowdPoints[index]=point;crowdFacing[index]=left;crowdKinds[index]=(byte)(hash%10);

            }

        }

        if(hp>0&&now>=nextCrowdAttack)

        {

            nextCrowdAttack=now+1.3f;

            if(crowdAtCitadel>0){hp=Mathf.Max(0,hp-crowdAtCitadel*12f);flash=.15f;}

        }

        flash=Mathf.Max(0,flash-Time.deltaTime);

        citadel.color=flash>0?new Color(1,.42f,.32f):Color.white;

        health.text=hp>0?"THÀNH CHÍNH\n"+Mathf.CeilToInt(hp).ToString("N0")+" / 10.000":"THÀNH CHÍNH THẤT THỦ";

        float halfH=crowdCamera.orthographicSize,halfW=halfH*crowdCamera.aspect;

        Vector3 cameraPos=crowdCamera.transform.position;

        System.Array.Clear(crowdCounts,0,crowdCounts.Length);

        // At far zoom only a stable subset is drawn; all 30k logical units remain.

        int stride=halfH>35?8:halfH>20?4:halfH>12?2:1;

        float size=2.6f;

        for(int i=0;i<crowdPoints.Length;i+=stride)

        {

            Vector2 point=crowdPoints[i];

            if(Mathf.Abs(point.x-cameraPos.x)>halfW+3||Mathf.Abs(point.y-cameraPos.y)>halfH+3)continue;

            int kind=crowdKinds[i];if(crowdMaterials[kind]==null)continue;

            int count=crowdCounts[kind];

            var sprite=beasts[kind];float ratio=sprite.rect.width/sprite.rect.height;

            float h=size/Mathf.Max(1,ratio),w=h*ratio;

            float bob=Mathf.Sin(now*2+i*.71f)*.07f;

            crowdMatrices[kind][count++]=Matrix4x4.TRS(new Vector3(point.x,point.y+bob,-1.5f+point.y*.0001f),Quaternion.identity,new Vector3(crowdFacing[i]?-w:w,h/.88f,1));

            crowdCounts[kind]=count;

            if(count==BatchSize){DrawCrowdBatch(kind);crowdCounts[kind]=0;}

        }

        for(int i=0;i<10;i++)if(crowdCounts[i]>0)DrawCrowdBatch(i);

    }

    void DrawCrowdBatch(int kind)

    {

        Graphics.DrawMeshInstanced(crowdMesh,0,crowdMaterials[kind],crowdMatrices[kind],crowdCounts[kind],crowdProperties[kind],

            UnityEngine.Rendering.ShadowCastingMode.Off,false,gameObject.layer,crowdCamera,UnityEngine.Rendering.LightProbeUsage.Off);

    }

    void OnDestroy(){foreach(var obj in owned)if(obj){if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);}}

}

