using System.Collections.Generic;
using UnityEngine;

namespace Cultivation.Expedition
{
public sealed class ExpeditionTerrain : MonoBehaviour
{
    [SerializeField] Camera mapCamera;
    [SerializeField] int seed = 19317;
    readonly List<Vector2> lakeCenters = new();
    readonly HashSet<Vector2Int> terrainCells = new();
    Vector2 plainsSoilSeed;
    Material savannaLeafMaterial, waterMaterial, riverMaterial, savannaTreeMaterial;
    static Sprite Square, Circle;
    static Font Font;
    static Material groundMaterial;

    public static Vector2 Project(Vector2 point) => point;

    internal static Vector2 Unproject(Vector2 point) => point;

    void Awake()
    {
        EnsureArt();
        if (!mapCamera) mapCamera = Camera.main;
        ConfigurePlayCamera(mapCamera);
        var state = Random.state;
        try { Random.InitState(seed); BuildWorld(); }
        finally { Random.state = state; }
    }

    internal static void ConfigurePlayCamera(Camera camera)
    {
        if (!camera) return;
        Vector2 center = Project(new Vector2(0, 7));
        camera.orthographic = true;
        camera.orthographicSize = 14;
        camera.backgroundColor = new Color(.18f,.32f,.24f);
        camera.transform.SetPositionAndRotation(new Vector3(center.x, center.y, -10), Quaternion.identity);
    }

    const int ForestColumns=9, OriginalLandColumns=18, SandFirstColumn=46, MapRows=54;
    const int LandColumns=MapRows;
    internal const float MapLeft=-85f, MapBottom=-5f;
    internal const float PlayMinX=-75f, PlayMinY=0f, PlayMaxY=510f;
    internal const float PlayMaxX=PlayMinX+PlayMaxY-PlayMinY;
    internal const float MapRight=(LandColumns-8.5f)*TerritorySpacing;
    internal const float MapTop=MapBottom+MapRows*TerritorySpacing;
    const float RiverEndX=106f;

    const float TerritorySpacing=10f;

    public static int DepthOrder(float nearestY)=>12000-Mathf.RoundToInt(nearestY*20);


    void BuildWorld()

    {

        BuildForestEdge();

        float mapLength=MapRows*TerritorySpacing;

        float mapWidth=LandColumns*TerritorySpacing;

        float eastEdge=MapRight;

        BuildMountainRange("Snowy forest mountains",88f,mapLength,1f,true,(outward,along)=>new Vector2(-85f-outward,along-5f));

        BuildMountainRange("Rocky east border",44f,mapLength,.72f,false,(outward,along)=>new Vector2(eastEdge+outward,along-5f));

        BuildMountainRange("Rocky near border",49f,mapWidth,.80f,false,(outward,along)=>new Vector2(along-85f,-5f-outward));

        BuildMountainRange("Rocky far border",49f,mapWidth,.85f,false,(outward,along)=>new Vector2(along-85f,mapLength-5f+outward));

        BuildMountainRange("Forest near corner ridge",88f,49f,.85f,true,

            (outward,along)=>new Vector2(-85f-outward,-5f-along));

        BuildMountainRange("Forest far corner ridge",88f,49f,.85f,true,

            (outward,along)=>new Vector2(-85f-outward,mapLength-5f+along));

        BuildMountainRange("East near corner ridge",44f,49f,.73f,false,

            (outward,along)=>new Vector2(eastEdge+outward,-5f-along));

        BuildMountainRange("East far corner ridge",44f,49f,.73f,false,

            (outward,along)=>new Vector2(eastEdge+outward,mapLength-5f+along));

        BuildRiver();

        BuildSandTerrain();

        plainsSoilSeed=new Vector2(Random.Range(0f,512f),Random.Range(0f,512f));

        BuildPlainsFeatures();

        DrawBiome("Đồng bằng",ForestColumns,LandColumns-ForestColumns,Color.white,true);


        BuildRiverbankPlants();

        BuildForestPlants();

        BuildDeepForestMushrooms();

        BuildForestUndergrowth();

        BuildForestMist();

    }


    void BuildMountainRange(string name,float width,float length,float heightScale,bool snowy,

        System.Func<float,float,Vector2> toGround)

    {
        var mesh = CreateMountainRangeMesh(name, width, length, heightScale, snowy, toGround);

        var root=new GameObject(mesh.name);

        root.transform.SetParent(transform,false);

        root.AddComponent<MeshFilter>().sharedMesh=mesh;

        var renderer=root.AddComponent<MeshRenderer>();

        renderer.sharedMaterial=groundMaterial;

        renderer.sortingOrder=-100;

        if(!name.Contains("corner"))

            BuildMountainFoot(length,toGround,snowy);

    }

    internal static Mesh CreateMountainRangeMesh(string name, float width, float length, float heightScale,
        bool snowy, System.Func<float,float,Vector2> toGround)
    {

        int across=Mathf.CeilToInt(width/3f),along=Mathf.CeilToInt(length/3f);

        const float forestEdge=-85f;

        var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};

        var vertices=new List<Vector3>(across*along*6);

        var colors=new List<Color>(vertices.Capacity);

        var indices=new List<int>(vertices.Capacity);


        float Height(float x,float y)

        {

            float u=(forestEdge-x)/width;

            float ridge=.61f+.10f*Mathf.Sin(y*.027f)+.06f*Mathf.Sin(y*.079f);

            float cross=Mathf.Pow(Mathf.Clamp01(1f-Mathf.Abs(u-ridge)/(u<ridge?ridge:1f-ridge)),1.65f);

            float peaks=.38f+.62f*Mathf.Pow(.5f+.5f*Mathf.Sin(y*.061f+.7f*Mathf.Sin(y*.022f)),1.45f);

            float stone=Mathf.PerlinNoise(x*.115f+52f,y*.115f+91f);

            float fade=Mathf.SmoothStep(0,1,Mathf.Min(y+5f,length-5f-y)/18f);

            return cross*fade*(peaks*39f+stone*10f)*heightScale;

        }


        void AddFace(Vector3 a,Vector3 b,Vector3 c)

        {

            float elevation=(a.y+b.y+c.y)/3f;

            float grain=Mathf.PerlinNoise(a.x*.14f+31f,a.z*.14f+17f);

            float shade=.78f+Mathf.Clamp(Vector3.Cross(c-a,b-a).normalized.x,-.5f,.5f)*.33f+grain*.15f;

            Color rock=Color.Lerp(new Color(.33f,.38f,.40f),new Color(.56f,.59f,.59f),grain);

            float snow=snowy?Mathf.SmoothStep(0,1,Mathf.InverseLerp(24f+grain*5f,34f+grain*4f,elevation)):0f;

            Color baseColor=snowy?new Color(.25f,.33f,.24f):new Color(.36f,.39f,.37f);

            Color face=Color.Lerp(baseColor,rock,Mathf.Clamp01(elevation/10f));

            face=Color.Lerp(face,new Color(.86f,.92f,.96f),snow)*shade;

            face.a=1f;

            AddVertex(a,face);AddVertex(b,face);AddVertex(c,face);

        }


        void AddVertex(Vector3 point,Color color)

        {

            indices.Add(vertices.Count);

            vertices.Add(Project(toGround(forestEdge-point.x,point.z+5f))+Vector2.up*point.y);

            colors.Add(color);

        }


        for(int row=along-1;row>=0;row--)

        for(int col=across-1;col>=0;col--)

        {

            float x0=forestEdge-width+width*col/across,x1=forestEdge-width+width*(col+1)/across;

            float y0=-5f+length*row/along,y1=-5f+length*(row+1)/along;

            var a=new Vector3(x0,Height(x0,y0),y0);

            var b=new Vector3(x1,Height(x1,y0),y0);

            var c=new Vector3(x1,Height(x1,y1),y1);

            var d=new Vector3(x0,Height(x0,y1),y1);

            AddFace(a,b,c);AddFace(a,c,d);

        }


        mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();

        return mesh;
    }

    void BuildMountainFoot(float length,System.Func<float,float,Vector2> toGround,bool forest)

    {

        const int lanes=4;

        int sections=Mathf.CeilToInt(length/2.5f);

        var vertices=new Vector3[(sections+1)*lanes];

        var colors=new Color[vertices.Length];

        var triangles=new int[sections*(lanes-1)*6];

        var baseTint=forest?new Color(.25f,.33f,.24f):new Color(.36f,.39f,.37f);

        for(int row=0;row<=sections;row++)

        {

            float distance=length*row/sections;

            float width=7.5f+Mathf.PerlinNoise(distance*.13f,19f)*8f;

            for(int lane=0;lane<lanes;lane++)

            {

                float t=lane/(float)(lanes-1);

                var point=toGround(-width*t,distance);

                int index=row*lanes+lane;

                vertices[index]=Project(point);

                Color tint=baseTint;

                if(!forest&&point.x>SandEdge(point.y))

                    tint=Color.Lerp(tint,new Color(.75f,.67f,.47f),t*.8f);

                tint.a=1f-Mathf.SmoothStep(0,1,t);

                colors[index]=tint;

                if(row==sections||lane==lanes-1)continue;

                int f=(row*(lanes-1)+lane)*6;

                triangles[f]=index;triangles[f+1]=index+1;triangles[f+2]=index+lanes+1;

                triangles[f+3]=index;triangles[f+4]=index+lanes+1;triangles[f+5]=index+lanes;

            }

        }

        var mesh=new Mesh{name="Soft mountain foothills"};

        mesh.vertices=vertices;mesh.colors=colors;mesh.triangles=triangles;mesh.RecalculateBounds();

        var root=new GameObject(mesh.name);

        root.transform.SetParent(transform,false);

        root.AddComponent<MeshFilter>().sharedMesh=mesh;

        var renderer=root.AddComponent<MeshRenderer>();

        renderer.sharedMaterial=groundMaterial;

        renderer.sortingOrder=-98;

    }

    void BuildForestEdge()

    {

        Color forest=new Color(.78f,.88f,.87f);

        Color deepForest=new Color(.19f,.53f,.33f);

        var floor=new Material(ExpeditionGroundCover.Plains){name="Forest Leaf Litter"};

        floor.mainTexture=GameResources.Load<Texture2D>("Mobile/Expedition/Map/Textures/ForestFloor");

        floor.mainTexture.wrapMode=TextureWrapMode.Mirror;

        floor.SetFloat("_Tiling",.085f);

        float boundary=(ForestColumns-8.5f)*TerritorySpacing;

        float depth=MapRows*TerritorySpacing;

        var underlay=Draw("Forest edge meadow",new Vector2(boundary-10f,depth*.5f-5f),

            new Vector2(20f,depth),Color.white,-100,transform);

        underlay.GetComponent<MeshRenderer>().sharedMaterial=ExpeditionGroundCover.Plains;


        const int sections=180;

        var vertices=new Vector3[(sections+1)*5];

        var colors=new Color[vertices.Length];

        var triangles=new int[sections*24];

        var uv=new Vector2[vertices.Length];

        for(int i=0;i<=sections;i++)

        {

            float y=-5f+depth*i/sections;

            float edge=ForestEdge(y);

            int start=i*5;

            uv[start]=new Vector2(-85f,y);

            uv[start+1]=new Vector2(-30f,y);

            uv[start+2]=new Vector2(-19f,y);

            uv[start+3]=new Vector2(edge-9f,y);

            uv[start+4]=new Vector2(edge+3f,y);

            for(int lane=0;lane<5;lane++)vertices[start+lane]=Project(uv[start+lane]);

            colors[start]=colors[start+1]=deepForest;

            colors[start+2]=colors[start+3]=forest;

            colors[start+4]=new Color(forest.r,forest.g,forest.b,0);

            if(i==sections)break;

            for(int lane=0;lane<4;lane++)

            {

                int v=start+lane,t=i*24+lane*6;

                triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+6;

                triangles[t+3]=v;triangles[t+4]=v+6;triangles[t+5]=v+5;

            }

        }

        var mesh=new Mesh{name="Feathered woodland edge"};

        mesh.vertices=vertices;mesh.colors=colors;mesh.triangles=triangles;mesh.uv=uv;mesh.uv2=uv;

        mesh.RecalculateBounds();

        var root=new GameObject("Feathered woodland edge");

        root.transform.SetParent(transform,false);

        root.AddComponent<MeshFilter>().sharedMesh=mesh;

        var renderer=root.AddComponent<MeshRenderer>();

        renderer.sharedMaterial=floor;

        renderer.sortingOrder=-99;

    }


    void BuildRiverbankPlants()

    {

        for(int col=1;col<OriginalLandColumns-1;col++)

        {

            float x=TerritoryCenter(new Vector2Int(col,0)).x+Random.Range(-3f,3f);

            float side=Random.value<.5f?-1:1;

            DrawPlainsPlant(new Vector2(x,RiverCenter(x)+side*Random.Range(10.5f,13.5f)),1,Random.Range(1,1000000));

        }

    }

    void BuildForestPlants()

    {

        var sprites=new Sprite[6];

        var foliage=new Sprite[4];

        // Immortal tree sprites include their complete canopy.

        for(int i=0;i<sprites.Length;i++)sprites[i]=GameResources.Load<Sprite>("Mobile/Expedition/Map/Terrain/"+(i>=4?"SpiritFern":i==2?"SpiritBlossom":i==3?"SpiritPine":"ForestBanyan"));

        var random=new System.Random(Random.Range(1,int.MaxValue));

        for(int row=0;row<MapRows;row++)

        for(int col=0;col<=ForestColumns;col++)

        {

            if(terrainCells.Contains(new Vector2Int(col,row)))continue;

            int count=col<ForestColumns-3?11:col<ForestColumns-1?4:2;

            for(int i=0;i<count;i++)

            {

                if(col==ForestColumns&&random.NextDouble()>.28)continue;

                var center=TerritoryCenter(new Vector2Int(col,row));

                var point=center+new Vector2(((float)random.NextDouble()-.5f)*9f,

                    col<ForestColumns-3?((float)random.NextDouble()-.5f)*9f:(i%2==0?1f:-1f)*(3.3f+(float)random.NextDouble()*1.2f));

                if(col<ForestColumns-3&&Mathf.PerlinNoise(point.x*.115f+40,point.y*.115f)<.38f)continue;

                int kind=col>=ForestColumns-1?random.Next(3):random.Next(6);

                var sprite=sprites[kind];

                if(!sprite||NearRiver(point,3.2f))continue;

                float width=(kind>=4?3.9f:5.2f)*(.72f+(float)random.NextDouble()*.57f);

                var root=new GameObject(sprite.name).transform;

                root.SetParent(transform,false);

                root.localPosition=Project(point);

                root.localScale=Vector3.one*(width/sprite.bounds.size.x);

                bool flip=random.NextDouble()<.5;

                var renderer=AddSavannaSprite(root,sprite,0,flip,false);

                if(col<ForestColumns-3)renderer.color=new Color(.88f,.96f,.94f);

                if(kind<foliage.Length&&foliage[kind])

                {

                    var canopy=AddSavannaSprite(root,foliage[kind],1,flip,true);

                    if(col<ForestColumns-3)canopy.color=new Color(.48f,.72f,.54f);

                }

                root.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder=

                    DepthOrder(renderer.bounds.min.y);

            }

        }

    }

    internal static float RiverCenter(float x)=>220f-x*1.35f+Mathf.Sin(x*.069f)*12f+Mathf.Sin(x*.151f)*4f;


    internal static bool NearRiver(Vector2 position,float clearance)

    {

        if(position.x<-99f-clearance||position.x>RiverEndX+clearance)return false;

        for(int sample=-1;sample<=1;sample++)

        {

            float x=position.x+sample*clearance;

            const float halfWidth=6.9f;

            if(Mathf.Abs(position.y-RiverCenter(x))<halfWidth+clearance)return true;

        }

        return false;

    }


    void BuildRiver()

    {

        const float startX=MapLeft;

        for(int row=0;row<MapRows;row++)

        for(int col=0;col<LandColumns;col++)

        {

            var cell=new Vector2Int(col,row);

            var p=TerritoryCenter(cell);

            if(NearRiver(p,5f))terrainCells.Add(cell);

        }


        DrawRiverRibbon("River banks",startX,RiverEndX,6.4f,new Color(.58f,.59f,.32f),-96,false);

        DrawRiverRibbon("River water",startX,RiverEndX,5.2f,new Color(.19f,.55f,.64f),-95,true);

        BuildRiverFissure(new Vector2(startX,RiverCenter(startX)));
        DrawIrregularLake(new Vector2(RiverEndX,RiverCenter(RiverEndX)));

    }


    void BuildRiverFissure(Vector2 location)

    {

        var root=new GameObject("Mountain river fissure").transform;

        root.SetParent(transform,false);

        root.localPosition=Project(location);

        Vector2 Along(float x,float across)=>Project(new Vector2(x,RiverCenter(location.x+x)-location.y+across*1.705f));

        var left=new[]{Along(-14f,-.25f),Along(-10f,-1.35f),Along(-6f,-.8f),

            Along(-3f,-2.45f),Along(1f,-3.5f),Along(3.5f,-4.6f)};

        var right=new[]{Along(-14f,.25f),Along(-10f,.9f),Along(-6f,2.1f),

            Along(-3f,1.65f),Along(1f,3.6f),Along(3.5f,4.7f)};

        var dark=new Color(.08f,.13f,.15f);

        for(int i=0;i<left.Length-1;i++)

        {

            Color bed=Color.Lerp(dark,new Color(.19f,.55f,.64f),Mathf.InverseLerp(0f,4f,i));

            CaveFace("Fissure channel",root,new[]{left[i],left[i+1],right[i+1],right[i]},bed,-94);

        }


        // Build both lips along the water, leaving the center visible from above.

        float[] heights={4.8f,6.5f,6.2f,8.3f,5.3f,1.7f};

        for(int i=0;i<left.Length-1;i++)

        {

            AddFissureWall(left,i,-1f,heights[i],heights[i+1]);

            AddFissureWall(right,i,1f,heights[i]*.73f,heights[i+1]*.73f);

        }


        var marker=Label("Sông ngầm",Along(-6f,0)+Vector2.up*8.5f,.24f,new Color(.85f,.91f,.89f),root);

        marker.GetComponent<MeshRenderer>().sortingOrder=DepthOrder(root.position.y)+2;


        void AddFissureWall(Vector2[] bank,int i,float side,float heightA,float heightB)

        {

            Vector2 a=bank[i],b=bank[i+1];

            Vector2 offset=Project(new Vector2(-.35f,side*1.75f));

            Vector2 topA=a+offset+Vector2.up*heightA;

            Vector2 topB=b+offset+Vector2.up*heightB;

            Color face=side<0?new Color(.36f,.42f,.42f):new Color(.24f,.32f,.33f);

            if(i%2==0)face=Color.Lerp(face,new Color(.48f,.53f,.52f),.22f);

            CaveFace("Fissure wall",root,new[]{a,b,topB,topA},face,-92);

            Vector2 ledge=Project(new Vector2(-1.15f,side*1.15f));

            CaveFace("Fissure rock lip",root,new[]{topA,topB,topB+ledge,topA+ledge},

                new Color(.49f,.55f,.53f),-91);

        }

    }

    void CaveFace(string name,Transform parent,Vector2[] polygon,Color tint,int order)

    {

        var vertices=new Vector3[polygon.Length];

        var colors=new Color[vertices.Length];

        var triangles=new int[(polygon.Length-2)*3];

        for(int i=0;i<polygon.Length;i++)

        {

            vertices[i]=polygon[i];colors[i]=tint;

            if(i<2)continue;

            int t=(i-2)*3;

            triangles[t]=0;triangles[t+1]=i-1;triangles[t+2]=i;

        }

        var mesh=new Mesh{name=name};

        mesh.vertices=vertices;mesh.colors=colors;mesh.triangles=triangles;mesh.RecalculateBounds();

        var root=new GameObject(name);

        root.transform.SetParent(parent,false);

        root.AddComponent<MeshFilter>().sharedMesh=mesh;

        var renderer=root.AddComponent<MeshRenderer>();

        renderer.sharedMaterial=groundMaterial;

        renderer.sortingOrder=order;

    }

    void DrawRiverRibbon(string name,float startX,float endX,float width,Color tint,int order,bool water)

    {

        const int sections=100;

        var points=new Vector2[(sections+1)*2];

        var flow=new Vector2[points.Length];

        var vertices=new Vector3[points.Length];

        var colors=new Color[points.Length];

        var triangles=new int[sections*6];

        for(int i=0;i<=sections;i++)

        {

            float t=i/(float)sections;

            float x=Mathf.Lerp(startX,endX,t);

            float y=RiverCenter(x);

            float halfWidth=width*(1f+Mathf.Sin(x*.071f)*.07f);

            int v=i*2;

            points[v]=new Vector2(x,y-halfWidth);

            points[v+1]=new Vector2(x,y+halfWidth);

            flow[v]=new Vector2(x,-1f);flow[v+1]=new Vector2(x,1f);

            vertices[v]=Project(points[v]);vertices[v+1]=Project(points[v+1]);

            colors[v]=colors[v+1]=tint;

            if(i==sections)break;

            int f=i*6;

            triangles[f]=v;triangles[f+1]=v+2;triangles[f+2]=v+3;

            triangles[f+3]=v;triangles[f+4]=v+3;triangles[f+5]=v+1;

        }

        var mesh=new Mesh{name=name};

        mesh.vertices=vertices;mesh.colors=colors;mesh.uv=flow;mesh.uv2=points;mesh.triangles=triangles;

        mesh.RecalculateBounds();

        var root=new GameObject(name);

        root.transform.SetParent(transform,false);

        root.AddComponent<MeshFilter>().sharedMesh=mesh;

        var renderer=root.AddComponent<MeshRenderer>();

        renderer.sharedMaterial=groundMaterial;

        renderer.sortingOrder=order;

        if(water)AddWaterMotion(root,true);

    }

    internal static float ForestEdge(float y) => (ForestColumns-8.5f)*TerritorySpacing
        +Mathf.Sin(y*.15f)*4f+Mathf.Sin(y*.052f)*5f;

    internal static float SandEdge(float y)=>(SandFirstColumn-8.5f)*TerritorySpacing+Mathf.Sin(y*.19f)*1.7f+Mathf.Sin(y*.071f)*2.3f;


    void BuildSandTerrain()

    {

        const int sections=270;

        float length=MapRows*TerritorySpacing;

        var vertices=new Vector3[(sections+1)*3];

        var colors=new Color[vertices.Length];

        var triangles=new int[sections*12];

        var sand=new Color(.84f,.73f,.48f);

        for(int i=0;i<=sections;i++)

        {

            float y=-5f+length*i/sections;

            float edge=SandEdge(y);

            int v=i*3;

            vertices[v]=Project(new Vector2(edge-.55f,y));

            vertices[v+1]=Project(new Vector2(edge+.55f,y));

            vertices[v+2]=Project(new Vector2(MapRight,y));

            colors[v]=new Color(sand.r,sand.g,sand.b,0);

            colors[v+1]=sand;

            colors[v+2]=new Color(.89f,.80f,.55f);

            if(i==sections)break;

            for(int lane=0;lane<2;lane++)

            {

                int a=v+lane,t=i*12+lane*6;

                triangles[t]=a;triangles[t+1]=a+1;triangles[t+2]=a+4;

                triangles[t+3]=a;triangles[t+4]=a+4;triangles[t+5]=a+3;

            }

        }

        var mesh=new Mesh{name="Sandy terrain"};

        mesh.vertices=vertices;mesh.colors=colors;mesh.triangles=triangles;var uv=new Vector2[vertices.Length];

        for(int i=0;i<vertices.Length;i++)

        {

            Vector3 point=vertices[i];

            uv[i]=Unproject(point);

        }

        mesh.uv=uv;

        mesh.RecalculateBounds();

        var root=new GameObject("Sandy terrain");

        root.transform.SetParent(transform,false);

        root.AddComponent<MeshFilter>().sharedMesh=mesh;

        var renderer=root.AddComponent<MeshRenderer>();

        var shader=GameResources.Load<Shader>("Mobile/Expedition/Map/Shaders/ZooPaintedSurface");

        if(shader&&shader.isSupported)

        {

            var material=new Material(shader){name="Fine Sand"};

            material.SetFloat("_SandGrain",1);

            renderer.sharedMaterial=material;

        }

        else renderer.sharedMaterial=groundMaterial;

        renderer.sortingOrder=-99;


        for(int row=0;row<MapRows;row++)

        {

            for(int col=SandFirstColumn;col<LandColumns;col++)
                terrainCells.Add(new Vector2Int(col,row));


            int count=Random.Range(0,4);

            for(int i=0;i<count;i++)

            {

                float y=row*TerritorySpacing+Random.Range(-4f,4f);

                float x=Random.Range(SandEdge(y)+2f,MapRight-1.5f);

                DrawCactus(new Vector2(x,y));

            }

        }

    }


    void DrawCactus(Vector2 ground)

    {

        Vector2 point=Project(ground);

        int order=DepthOrder(point.y);

        float size=Random.Range(.7f,1.4f);

        var sprite=GameResources.Load<Sprite>("Mobile/Expedition/Map/Props/CoastalCactus");

        if(!sprite)return;

        Draw("Cactus shadow",ground,new Vector2(size*.75f,size*.40f),new Color(.36f,.29f,.13f,.22f),-94,transform,true);

        var root=new GameObject("Coastal cactus").transform;

        root.SetParent(transform,false);

        root.localPosition=point;

        root.localScale=Vector3.one*(size/sprite.bounds.size.x);

        AddSavannaSprite(root,sprite,order,Random.value<.5f,false);

    }

    void BuildForestUndergrowth()

    {

        var plants=new Sprite[12];

        var life=new Sprite[8];

        for(int i=0;i<plants.Length;i++)plants[i]=GameResources.Load<Sprite>($"Mobile/Expedition/Map/Props/Undergrowth{i:00}");

        for(int i=0;i<life.Length;i++)life[i]=GameResources.Load<Sprite>($"Mobile/Expedition/Map/Props/ForestLife{i:00}");

        for(int row=0;row<MapRows;row++)

        for(int col=0;col<ForestColumns;col++)

        {

            var cell=new Vector2Int(col,row);

            if(terrainCells.Contains(cell))continue;

            var center=TerritoryCenter(cell);

            bool deep=col<ForestColumns-3;

            int count=deep?Random.Range(5,9):Random.Range(2,5);

            var cluster=center+Random.insideUnitCircle*2.1f;

            for(int i=0;i<count;i++)

                DrawForestDetail(plants[Random.Range(0,plants.Length)],cluster+Random.insideUnitCircle*2.6f,

                    Random.Range(1.0f,2.4f),deep,true);

            if(Random.value<.28f)

            {

                int kind=Random.Range(0,life.Length);

                float width=kind<5?Random.Range(.65f,1.15f):Random.Range(.27f,.52f);

                DrawForestDetail(life[kind],center+Random.insideUnitCircle*3.7f,width,deep,kind<4);

            }

        }

    }


    void DrawForestDetail(Sprite sprite,Vector2 point,float width,bool deep,bool sway)

    {

        if(!sprite||NearRiver(point,width*.5f+.6f))return;

        var root=new GameObject(sprite.name).transform;

        root.SetParent(transform,false);

        root.localPosition=Project(point);

        root.localScale=Vector3.one*(width/sprite.bounds.size.x);

        var renderer=AddSavannaSprite(root,sprite,0,Random.value<.5f,sway);

        renderer.sortingOrder=DepthOrder(renderer.bounds.min.y);

        if(deep)renderer.color=new Color(.71f,.82f,.74f);

    }

    void BuildForestMist()

    {

        var shader=GameResources.Load<Shader>("Mobile/Expedition/Map/Shaders/ZooForestMist");

        if(!shader||!shader.isSupported)return;

        float width=(ForestColumns-3)*TerritorySpacing;

        float length=MapRows*TerritorySpacing;

        const float left=-85f, bottom=-5f, bandHeight=1.6f;

        float right=left+width, top=bottom+length;

        var footprint=new List<Vector2>{new(left,bottom),new(right,bottom),new(right,top),new(left,top)};

        var root=new GameObject("Deep forest drifting mist");

        root.transform.SetParent(transform,false);

        var material=new Material(shader){name="Deep Forest Mist"};

        material.SetFloat("_MistWeight",.65f);

        var raisedMaterial=new Material(material){name="Raised Forest Mist"};

        raisedMaterial.SetFloat("_MistWeight",.42f);

        raisedMaterial.SetFloat("_HeightPhase",.37f);

        float start=(left+bottom)*.5f;

        float end=(right+top)*.5f;

        for(float near=start;near<end;near+=bandHeight)

        {

            var shape=ClipMistBand(footprint,near,true);

            shape=ClipMistBand(shape,near+bandHeight,false);

            if(shape.Count<3)continue;

            var vertices=new Vector3[shape.Count];

            var uv=new Vector2[shape.Count];

            var indices=new int[(shape.Count-2)*3];

            for(int i=0;i<shape.Count;i++)

            {

                vertices[i]=Project(shape[i]);

                uv[i]=new Vector2((shape[i].x-left)/width,(shape[i].y-bottom)/length);

                if(i<2)continue;

                int t=(i-2)*3;

                indices[t]=0;indices[t+1]=i-1;indices[t+2]=i;

            }

            var mesh=new Mesh{name="Forest mist depth band"};

            mesh.vertices=vertices;mesh.uv=uv;mesh.uv2=shape.ToArray();mesh.triangles=indices;

            mesh.RecalculateBounds();

            var band=new GameObject(mesh.name);

            band.transform.SetParent(root.transform,false);

            band.AddComponent<MeshFilter>().sharedMesh=mesh;

            var renderer=band.AddComponent<MeshRenderer>();

            renderer.sharedMaterial=material;

            renderer.sortingOrder=DepthOrder(near+bandHeight*.5f);

            var raised=new GameObject("Raised mist band");

            raised.transform.SetParent(root.transform,false);

            raised.transform.localPosition=new Vector3(.22f,1.1f,0);

            raised.AddComponent<MeshFilter>().sharedMesh=mesh;

            var raisedRenderer=raised.AddComponent<MeshRenderer>();

            raisedRenderer.sharedMaterial=raisedMaterial;

            raisedRenderer.sortingOrder=renderer.sortingOrder;

        }

    }


    static List<Vector2> ClipMistBand(List<Vector2> polygon,float limit,bool keepAbove)

    {

        var result=new List<Vector2>();

        for(int i=0;i<polygon.Count;i++)

        {

            Vector2 a=polygon[i],b=polygon[(i+1)%polygon.Count];

            float ay=(a.x+a.y)*.5f,by=(b.x+b.y)*.5f;

            bool insideA=keepAbove?ay>=limit:ay<=limit;

            bool insideB=keepAbove?by>=limit:by<=limit;

            if(insideA)result.Add(a);

            if(insideA!=insideB)result.Add(Vector2.Lerp(a,b,(limit-ay)/(by-ay)));

        }

        return result;

    }

    void BuildDeepForestMushrooms()

    {

        for(int row=0;row<MapRows;row++)

        for(int col=0;col<ForestColumns-3;col++)

        {

            var center=TerritoryCenter(new Vector2Int(col,row));

            if(terrainCells.Contains(new Vector2Int(col,row)))continue;

            var cluster=center+new Vector2(Random.Range(-4f,4f),Random.Range(-4f,4f));

            var cap=Random.value<.5f?new Color(.82f,.57f,.29f):new Color(.89f,.76f,.49f);

            int count=Random.Range(2,5);

            for(int i=0;i<count;i++)

            {

                var point=Project(cluster+Random.insideUnitCircle*.9f);

                float size=Random.Range(.18f,.42f);

                Draw("Mushroom stalk",point+Vector2.up*size*.19f,new Vector2(size*.24f,size*.42f),

                    new Color(.87f,.78f,.58f),750,transform,false,false);

                Draw("Mushroom cap",point+Vector2.up*size*.40f,new Vector2(size,size*.50f),

                    cap,751,transform,true,false);

            }

        }

    }


    void AddWaterMotion(GameObject surface,bool river=false)

    {

        if(!waterMaterial)

        {

            var shader=GameResources.Load<Shader>("Mobile/Expedition/Map/Shaders/ZooWater");

            if(!shader||!shader.isSupported)return;

            waterMaterial=new Material(shader){name="Wildlife Water"};

        }

        if(river&&!riverMaterial)

        {

            riverMaterial=new Material(waterMaterial){name="Forest River Current"};

            riverMaterial.SetFloat("_RiverFlow",1f);

        }

        var renderer=surface.GetComponent<MeshRenderer>();

        renderer.sharedMaterial=river?riverMaterial:waterMaterial;

    }

    void BuildPlainsFeatures()

    {

        var lakeCell=new Vector2Int(13,5);

        var lake=TerritoryCenter(lakeCell);

        for(int y=-1;y<=1;y++)

        for(int x=-1;x<=1;x++)

            terrainCells.Add(lakeCell+new Vector2Int(x,y));


        DrawIrregularLake(lake);


        for(int lakeIndex=0;lakeIndex<2;lakeIndex++)

        {

            var sites=new List<Vector2Int>();

            for(int row=18+lakeIndex*16;row<33+lakeIndex*16;row++)

            for(int col=ForestColumns+1;col<SandFirstColumn-2;col++)

            {

                var candidate=new Vector2Int(col,row);

                bool clear=true;

                for(int y=-1;y<=1;y++)

                for(int x=-1;x<=1;x++)

                    clear&=!terrainCells.Contains(candidate+new Vector2Int(x,y));

                if(clear)sites.Add(candidate);

            }

            if(sites.Count==0)continue;

            var chosen=sites[Random.Range(0,sites.Count)];

            for(int y=-1;y<=1;y++)

            for(int x=-1;x<=1;x++)terrainCells.Add(chosen+new Vector2Int(x,y));

            DrawIrregularLake(TerritoryCenter(chosen));

        }

        var plots=new List<Vector2Int>();

        for(int row=0;row<MapRows;row++)

        for(int col=ForestColumns;col<LandColumns;col++)

        {

            var cell=new Vector2Int(col,row);

            if(!terrainCells.Contains(cell)&&(col<OriginalLandColumns||(col+row*2)%4==0))plots.Add(cell);

        }


        // Draw without replacement so rocks never stack or occupy the lake.

        for(int i=0;i<12&&plots.Count>0;i++)

        {

            int index=Random.Range(0,plots.Count);

            var cell=plots[index];

            plots.RemoveAt(index);

            terrainCells.Add(cell);

            DrawPlainsRock(TerritoryCenter(cell),i%4);

        }


        int plantOffset=Random.Range(0,8);

        for(int i=0;i<plots.Count;i++)

        {

            int index=Random.Range(i,plots.Count);

            (plots[i],plots[index])=(plots[index],plots[i]);

            var cell=plots[i];

            var point=TerritoryCenter(cell)+new Vector2(Random.Range(-2.5f,2.5f),Random.value<.5f?-4.25f:4.25f);

            int style=(i+plantOffset)%8;

            if(style>=4||!IsBarePlainsSoil(point))DrawPlainsPlant(point,style,Random.Range(1,1000000));

            // Irregular spirit groves along plot edges leave the central routes open.

            if(style>=4)

            {

                int companions=Random.Range(1,3);

                for(int j=0;j<companions;j++)

                {

                    var grovePoint=TerritoryCenter(cell)+new Vector2(Random.Range(-4f,4f),

                        point.y<TerritoryCenter(cell).y?Random.Range(-4.8f,-3f):Random.Range(3f,4.8f));

                    if((grovePoint-new Vector2(35,85)).sqrMagnitude<100f)continue;

                    DrawPlainsPlant(grovePoint,Random.value<.35f?5:6,Random.Range(1,1000000));

                }

            }

        }

        for(int i=0;i<16;i++)

        {

            float angle=i*Mathf.PI*2/16;

            var point=lake+new Vector2(Mathf.Cos(angle)*11.4f,Mathf.Sin(angle)*8.8f);

            DrawPlainsPlant(point,i%2==0?1:3,1200+i);

        }

    }


    void DrawIrregularLake(Vector2 center)

    {

        lakeCenters.Add(center);

        const int segments=48;

        float radiusX=Random.Range(8.5f,11.5f),radiusY=Random.Range(5.5f,8f);

        float rotation=Random.Range(0f,Mathf.PI);

        float phase=Random.Range(0f,Mathf.PI*2);

        var shore=new Vector2[segments];

        for(int i=0;i<segments;i++)

        {

            float angle=i*Mathf.PI*2/segments;

            float inlet=Mathf.Pow(Mathf.Max(0,Mathf.Cos(angle-phase)),8f);

            float shape=1f-.32f*inlet+Mathf.Sin(angle*2+phase)*.12f

                +Mathf.Sin(angle*3+phase)*.16f+Mathf.Sin(angle*5-phase)*.08f;

            float x=Mathf.Cos(angle)*radiusX*shape,y=Mathf.Sin(angle)*radiusY*shape;

            shore[i]=new Vector2(x*Mathf.Cos(rotation)-y*Mathf.Sin(rotation),x*Mathf.Sin(rotation)+y*Mathf.Cos(rotation));

        }

        DrawLakeLayer("Lake bank",center,shore,1f,new Color(.71f,.68f,.42f),-98);

        AddWaterMotion(DrawLakeLayer("Lake shallows",center,shore,.90f,new Color(.29f,.70f,.64f),-97));

        AddWaterMotion(DrawLakeLayer("Lake water",center,shore,.74f,new Color(.18f,.53f,.65f),-96));

    }


    GameObject DrawLakeLayer(string name,Vector2 center,Vector2[] shore,float scale,Color tint,int order)

    {
        var mesh = CreateLakeMesh(name, center, shore, scale, tint);

        var root=new GameObject(name);

        root.transform.SetParent(transform,false);

        root.AddComponent<MeshFilter>().sharedMesh=mesh;

        var renderer=root.AddComponent<MeshRenderer>();

        renderer.sharedMaterial=groundMaterial;

        renderer.sortingOrder=order;

        return root;

    }

    internal static Mesh CreateLakeMesh(string name, Vector2 center, Vector2[] shore, float scale, Color tint)
    {
        var vertices=new Vector3[shore.Length+1];

        var colors=new Color[vertices.Length];

        var uv=new Vector2[vertices.Length];

        var triangles=new int[shore.Length*3];

        vertices[0]=Project(center);colors[0]=tint;uv[0]=center;

        for(int i=0;i<shore.Length;i++)

        {

            uv[i+1]=center+shore[i]*scale;

            vertices[i+1]=Project(uv[i+1]);colors[i+1]=tint;

            triangles[i*3]=0;triangles[i*3+1]=i+1;triangles[i*3+2]=(i+1)%shore.Length+1;

        }

        var mesh=new Mesh{name=name};

        mesh.vertices=vertices;mesh.colors=colors;mesh.uv2=uv;mesh.triangles=triangles;mesh.RecalculateBounds();

        return mesh;
    }

    void DrawPlainsRock(Vector2 rock,int style,float scale=1f)

    {

        var point=Project(rock);

        Vector2 size=style switch

        {

            0=>new Vector2(3.4f,1.2f),

            1=>new Vector2(1.55f,2.55f),

            2=>new Vector2(2.8f,2.0f),

            _=>new Vector2(3.8f,1.65f)

        };

        var sprite=GameResources.Load<Sprite>("Mobile/Expedition/Map/Props/SavannaRock"+style);

        if(!sprite)return;

        size*=scale;

        Draw("Rock shadow",rock,new Vector2(size.x+1,2),new Color(.18f,.23f,.16f,.24f),-94,transform,true);

        var root=new GameObject("Savanna rock");

        root.transform.SetParent(transform,false);

        root.transform.localPosition=point;

        root.transform.localScale=Vector3.one*(size.x/sprite.bounds.size.x);

        var rockRenderer=AddSavannaSprite(root.transform,sprite,0,Random.value<.5f,false);

        rockRenderer.sortingOrder=DepthOrder(rockRenderer.bounds.min.y);

    }

    void DrawPlainsPlant(Vector2 point,int style,int seed)

    {

        if(NearRiver(point,style<4?1.15f:3f)||style>=4&&(point-new Vector2(35,85)).sqrMagnitude<110f)return;

        var projected=Project(point);

        if(style<4)

        {

            var tuft=new GameObject(style switch{0=>"Meadow tuft",1=>"Lake reeds",2=>"Golden grass",_=>"Fern patch"});

            tuft.transform.SetParent(transform,false);

            tuft.transform.localPosition=projected;

            tuft.transform.localScale=style switch

            {

                1=>new Vector3(.85f,1.45f,1),

                2=>new Vector3(1.35f,.8f,1),

                3=>new Vector3(1.45f,.60f,1),

                _=>Vector3.one

            };

            var grassSprite=GameResources.Load<Sprite>("Mobile/Expedition/Map/Terrain/"+(style==3?"SpiritFern":"SpiritGrass"));

            if(grassSprite){var blade=AddSavannaSprite(tuft.transform,grassSprite,0,seed%2==0,true);tuft.transform.localScale*=2.1f/grassSprite.bounds.size.x;tuft.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder=DepthOrder(blade.bounds.min.y);}

            return;

        }


        string name=style switch

        {

            4=>"SavannaUmbrellaAcacia",

            5=>"SavannaBaobab",

            6=>"SavannaYoungAcacia",

            _=>"SavannaThornScrub"

        };

        var trunk=GameResources.Load<Sprite>("Mobile/Expedition/Map/Terrain/"+(style==5?"GrasslandGinkgo":style==7?"ForestBanyan":"SpiritPine"));

        Sprite leaves=null;

        if(!trunk)return;

        float width=(style switch{4=>5.7f,5=>4.6f,6=>4.1f,_=>2.7f})*Random.Range(.85f,1.15f);

        Draw("Savanna tree shadow",point,new Vector2(width*.65f,1.25f),

             new Color(.20f,.27f,.11f,.23f),-93,transform,true);

        var tree=new GameObject(name).transform;

        tree.SetParent(transform,false);

        tree.localPosition=projected;

        tree.localScale=Vector3.one*(width/trunk.rect.width*trunk.pixelsPerUnit);

        bool flip=Random.value<.5f;

        var trunkRenderer=AddSavannaSprite(tree,trunk,0,flip,false);

        if(leaves)AddSavannaSprite(tree,leaves,1,flip,true);

        tree.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder=DepthOrder(trunkRenderer.bounds.min.y);

    }


    SpriteRenderer AddSavannaSprite(Transform parent,Sprite sprite,int order,bool flip,bool sway)

    {

        var layer=new GameObject(sprite.name);

        layer.transform.SetParent(parent,false);

        var renderer=layer.AddComponent<SpriteRenderer>();

        renderer.sprite=sprite;

        renderer.flipX=flip;

        renderer.sortingOrder=order;

        if(!savannaTreeMaterial)

        {

            var shader=GameResources.Load<Shader>("Mobile/Expedition/Map/Shaders/ChickenCartoon");

            savannaTreeMaterial=new Material(shader){name="Savanna Solid"};

            savannaTreeMaterial.SetFloat("_CartoonStrength",0);

            savannaLeafMaterial=new Material(savannaTreeMaterial){name="Savanna Leaves"};

            savannaLeafMaterial.SetFloat("_LeafWind",.065f);

        }

        renderer.sharedMaterial=sway?savannaLeafMaterial:savannaTreeMaterial;

        return renderer;

    }

    float PlainsSoil(Vector2 position)

    {

        Vector2 p=position*.105f+plainsSoilSeed;

        float broad=Mathf.PerlinNoise(p.x,p.y);

        float edge=Mathf.PerlinNoise(p.x*3.1f+13f,p.y*3.1f+7f);

        return Mathf.SmoothStep(0,1,Mathf.InverseLerp(.54f,.64f,broad*.78f+edge*.22f));

    }


    bool IsBarePlainsSoil(Vector2 position)=>PlainsSoil(position)>.23f;

    bool ExcludePlainsGrass(Vector2 position)=>IsBarePlainsSoil(position)||NearRiver(position,1.25f);


    void DrawPlainsSoil(int firstColumn,int columns)

    {

        const int subdivisions=1;

        int across=columns*(int)TerritorySpacing*subdivisions;

        int along=MapRows*(int)TerritorySpacing*subdivisions;

        int stride=across+1;

        var vertices=new Vector3[stride*(along+1)];

        var colors=new Color32[vertices.Length];

        var uv=new Vector2[vertices.Length];

        var triangles=new int[across*along*6];

        float startX=(firstColumn-8.5f)*TerritorySpacing;

        for(int y=0;y<=along;y++)

        for(int x=0;x<=across;x++)

        {

            int v=y*stride+x;

            var position=new Vector2(startX+x/(float)subdivisions,-5f+y/(float)subdivisions);

            vertices[v]=Project(position);

            uv[v]=position;

            float alpha=PlainsSoil(position)*Mathf.SmoothStep(0,1,Mathf.Clamp01((position.x-startX)*.5f));

            colors[v]=new Color(1f,1f,1f,alpha);

            if(x==across||y==along)continue;

            int t=(y*across+x)*6;

            triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+stride+1;

            triangles[t+3]=v;triangles[t+4]=v+stride+1;triangles[t+5]=v+stride;

        }


        var mesh=new Mesh{name="Irregular plains soil patches",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};

        mesh.vertices=vertices;mesh.colors32=colors;mesh.uv=uv;mesh.uv2=uv;mesh.triangles=triangles;

        mesh.RecalculateBounds();

        var root=new GameObject(mesh.name);

        root.transform.SetParent(transform,false);

        root.AddComponent<MeshFilter>().sharedMesh=mesh;

        var renderer=root.AddComponent<MeshRenderer>();

        var soil=new Material(ExpeditionGroundCover.Plains){name="Plains Dry Soil"};

        var drySoil=GameResources.Load<Texture2D>("Mobile/Expedition/Map/Textures/PlainsDrySoil");

        if(drySoil)drySoil.wrapMode=TextureWrapMode.Mirror;

        soil.mainTexture=drySoil;

        soil.SetFloat("_Tiling",.12f);

        renderer.sharedMaterial=soil;

        renderer.sortingOrder=-100;

        var dustShader=GameResources.Load<Shader>("Mobile/Expedition/Map/Shaders/ZooForestMist");

        if(!dustShader||!dustShader.isSupported)return;

        var dust=new GameObject("Plains drifting dust");

        dust.transform.SetParent(root.transform,false);

        dust.AddComponent<MeshFilter>().sharedMesh=mesh;

        var dustRenderer=dust.AddComponent<MeshRenderer>();

        var dustMaterial=new Material(dustShader){name="Plains Dust"};

        dustMaterial.SetFloat("_Dust",1);

        dustMaterial.SetVector("_DustLimits",new Vector4(startX,MapRight,0,0));

        dustRenderer.sharedMaterial=dustMaterial;

        dustRenderer.sortingOrder=-99;

    }

    void DrawBiome(string name,int firstColumn,int columns,Color color,bool plains=false)

    {

        float center=(firstColumn+(columns-1)*.5f-8)*TerritorySpacing;

        float length=MapRows*TerritorySpacing;

        var surface=Draw(name,new Vector2(center,length*.5f-TerritorySpacing*.5f),

             new Vector2(columns*TerritorySpacing,length),color,-100,transform);

        if(plains)

        {

            var groundRenderer=surface.GetComponent<MeshRenderer>();

            groundRenderer.sharedMaterial=ExpeditionGroundCover.Plains;

            groundRenderer.sortingOrder=-101;

            DrawPlainsSoil(firstColumn,columns);

            for(int row=0;row<MapRows;row++)

            {

                int col=firstColumn;

                while(col<SandFirstColumn)

                {

                    int start=col;

                    while(col<SandFirstColumn&&!terrainCells.Contains(new Vector2Int(col,row)))col++;

                    if(col>start)

                    {

                        var strip=new GameObject("Plains grass patch mesh");

                        strip.transform.SetParent(transform,false);

                        float x=(start+(col-start-1)*.5f-8)*TerritorySpacing;

                        strip.transform.localPosition=Project(new Vector2(x,row*TerritorySpacing));

                        ExpeditionGroundCover.AddGrass(strip.transform,new Vector2((col-start)*TerritorySpacing,TerritorySpacing),Random.Range(1,1000000),0,true,exclude:ExcludePlainsGrass);

                        if(col<=OriginalLandColumns)
                            ExpeditionGroundCover.AddGrass(strip.transform,new Vector2((col-start)*TerritorySpacing,TerritorySpacing),Random.Range(1,1000000),0,true,4,ExcludePlainsGrass);

                    }

                    col++;

                }

            }

        }


    }


    static Vector2 TerritoryCenter(Vector2Int cell)=>new Vector2((cell.x-8)*TerritorySpacing,cell.y*TerritorySpacing);


    public static void EnsureArt()

    {

        if(Square)return;

        var white=new Texture2D(1,1);white.SetPixel(0,0,Color.white);white.Apply();Square=Sprite.Create(white,new Rect(0,0,1,1),new Vector2(.5f,.5f),1);

        var round=new Texture2D(64,64);for(int y=0;y<64;y++)for(int x=0;x<64;x++)round.SetPixel(x,y,Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(32,32))<31?Color.white:Color.clear);round.Apply();

        Circle=Sprite.Create(round,new Rect(0,0,64,64),new Vector2(.5f,.5f),64);Font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    }

    public static GameObject Draw(string name,Vector2 point,Vector2 size,Color color,int order=0,Transform parent=null,bool circle=false,bool plane=true)

    {

        var g=new GameObject(name);if(parent)g.transform.SetParent(parent,false);g.transform.localPosition=plane?Project(point):point;

        if(plane)

        {

            if(!groundMaterial)groundMaterial=new Material(Shader.Find("Sprites/Default"));

            int count=circle?32:4;var vertices=new Vector3[count];var triangles=new int[(count-2)*3];var colors=new Color[count];var uv=new Vector2[count];var groundUV=new Vector2[count];

            Vector2 origin=Unproject(g.transform.position);

            for(int i=0;i<count;i++)

            {

                Vector2 p=circle?new Vector2(Mathf.Cos(i*Mathf.PI*2/count),Mathf.Sin(i*Mathf.PI*2/count))*.5f:new Vector2(i==0||i==3?-.5f:.5f,i<2?-.5f:.5f);

                vertices[i]=Project(Vector2.Scale(p,size));colors[i]=color;uv[i]=p+Vector2.one*.5f;groundUV[i]=origin+Vector2.Scale(p,size);

            }

            for(int i=0;i<count-2;i++){triangles[i*3]=0;triangles[i*3+1]=i+1;triangles[i*3+2]=i+2;}

            var mesh=new Mesh{name=name};mesh.vertices=vertices;mesh.triangles=triangles;mesh.colors=colors;mesh.uv=uv;mesh.uv2=groundUV;mesh.RecalculateBounds();

            bool road=name.Contains("path")||name=="Path connector"||name=="Entrance";

            g.AddComponent<MeshFilter>().sharedMesh=mesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=road?ExpeditionGroundCover.Surface(true):groundMaterial;r.sortingOrder=order;return g;

        }

        g.transform.localScale=new Vector3(size.x,size.y,1);

        var renderer=g.AddComponent<SpriteRenderer>();renderer.sprite=circle?Circle:Square;renderer.color=color;renderer.sortingOrder=order;return g;

    }

    public static TextMesh Label(string text,Vector2 point,float size,Color color,Transform parent=null)

    {

        var g=new GameObject("Label");if(parent)g.transform.SetParent(parent,false);var p=parent?point:Project(point);g.transform.localPosition=new Vector3(p.x,p.y,-.1f);

        var t=g.AddComponent<TextMesh>();t.text=text;t.font=Font;t.fontSize=48;t.characterSize=size;t.anchor=TextAnchor.MiddleCenter;t.color=color;

        var renderer=g.GetComponent<MeshRenderer>();renderer.sharedMaterial=Font.material;renderer.sortingOrder=25;return t;

    }

}

}
