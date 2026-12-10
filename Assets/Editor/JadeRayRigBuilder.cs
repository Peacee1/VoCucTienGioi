using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;

public static class JadeRayRigBuilder
{
    const string Folder = "Assets/MobileDownloadContent/Mounts/Set-VII/NgocHaiDieu/";
    static readonly Vector2[] Anchors = { new(435,423), new(380,422), new(275,435), new(150,476), new(60,545) };

    [MenuItem("Tools/Tu Tien/Build Jade Ray Rig")]
    public static void Build()
    {
        var root = new GameObject("NgocHaiDieu");
        try
        {
            var motion = root.AddComponent<JadeRayFinMotion>();
            AddPart(root, "Duoi", 0);
            motion.leftJoints = MakeFin(root, false);
            motion.rightJoints = MakeFin(root, true);
            motion.mouthJoints = MakeMouth(root);
            AddBubbleTrail(root);
            if (!PrefabUtility.SaveAsPrefabAsset(root, Folder + "NgocHaiDieu.prefab"))
                throw new System.Exception("Could not save Jade Ray prefab.");
        }
        finally { Object.DestroyImmediate(root); }
    }

    static void AddBubbleTrail(GameObject root)
    {
        const string materialPath = Folder + "JadeRayBubble.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (!material)
        {
            material = new Material(AssetDatabase.LoadAssetAtPath<Shader>(Folder + "JadeRayBubble.shader"));
            AssetDatabase.CreateAsset(material, materialPath);
        }
        var emitter = new GameObject("Bubble wake");
        emitter.transform.SetParent(root.transform,false);
        emitter.transform.localPosition = new Vector3(0,.8f,0);
        var particles = emitter.AddComponent<ParticleSystem>();
        particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=particles.main;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.scalingMode=ParticleSystemScalingMode.Shape;
        main.startSize=new ParticleSystem.MinMaxCurve(.18f,.51f);
        main.startLifetime=new ParticleSystem.MinMaxCurve(.65f,1.25f);
        main.startSpeed=0;
        main.startColor=new Color(.63f,.95f,1);
        main.maxParticles=48;
        var emission=particles.emission;
        emission.rateOverTime=0;
        emission.rateOverDistance=4;
        var shape=particles.shape;
        shape.shapeType=ParticleSystemShapeType.Sphere;
        shape.radius=.6f;
        var velocity=particles.velocityOverLifetime;
        velocity.enabled=true;
        velocity.space=ParticleSystemSimulationSpace.World;
        velocity.x=new ParticleSystem.MinMaxCurve(-.16f,.16f);
        velocity.y=new ParticleSystem.MinMaxCurve(.35f,.7f);
        velocity.z=new ParticleSystem.MinMaxCurve(0,0);
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(.85f,0),new GradientAlphaKey(.8f,.5f),new GradientAlphaKey(0,1)});
        var color=particles.colorOverLifetime;
        color.enabled=true;
        color.color=gradient;
        var renderer=particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=material;
        renderer.sortingOrder=-1;
    }

    static SpriteRenderer AddPart(GameObject root, string name, int order)
    {
        var child = new GameObject(name);
        child.transform.SetParent(root.transform, false);
        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + name + ".png");
        renderer.sortingOrder = order;
        return renderer;
    }

    static Transform[] MakeFin(GameObject root, bool right)
    {
        string name = right ? "VayPhai" : "VayTrai";
        var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + name + ".png");
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var data = factory.GetSpriteEditorDataProviderFromObject(importer);
        data.InitSpriteEditorDataProvider();
        var rect = data.GetSpriteRects()[0];
        var bones = new List<SpriteBone>();
        var points = new List<Vector2>();
        foreach (var anchor in Anchors)
        {
            var p = new Vector2(right ? rect.rect.width - anchor.x : anchor.x, anchor.y);
            int i = bones.Count;
            bones.Add(new SpriteBone { name = i == 0 ? "Fixed root" : "Fin joint " + i,
                position = i == 0 ? p : p - points[i-1], parentId = i-1,
                length = 55, rotation = Quaternion.identity });
            points.Add(p);
        }

        // The entire seam lives beyond x=430 and stays bound to the fixed root.
        // Sample only this fin's side of the source canvas.
        const int cols = 18, rows = 8;
        var verts = new List<Vertex2DMetaData>();
        var tris = new List<int>();
        var edges = new List<Vector2Int>();
        for (int y = 0; y <= rows; y++)
        for (int x = 0; x <= cols; x++)
        {
            float px = x * 630f / cols;
            int a = 0;
            while (a < Anchors.Length - 2 && px < Anchors[a+1].x) a++;
            float w = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Anchors[a].x, Anchors[a+1].x, px));
            if (px >= Anchors[0].x) w = 0;
            verts.Add(new Vertex2DMetaData { position = new Vector2(right ? rect.rect.width-px : px, y * rect.rect.height/rows),
                boneWeight = new BoneWeight { boneIndex0=a, boneIndex1=a+1, weight0=1-w, weight1=w } });
            int k = verts.Count-1, top = k+cols+1;
            if (x<cols && (y==0 || y==rows)) edges.Add(new Vector2Int(k,k+1));
            if (y<rows && (x==0 || x==cols)) edges.Add(new Vector2Int(k,top));
            if (x<cols && y<rows) tris.AddRange(right ? new[]{k,k+1,top,k+1,top+1,top} : new[]{k,top,k+1,k+1,top,top+1});
        }
        return Bind(root, name, 1, importer, data, rect, bones, points, verts, tris, edges);
    }

    static Transform[] MakeMouth(GameObject root)
    {
        const string name = "ThanVaBeNgoi";
        var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + name + ".png");
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var data = factory.GetSpriteEditorDataProviderFromObject(importer);
        data.InitSpriteEditorDataProvider();
        var rect = data.GetSpriteRects()[0];
        var points = new List<Vector2> { rect.rect.size * .5f, new(500,214), new(510,123), new(1036,214), new(1026,123) };
        int[] parents = {-1,0,1,0,3};
        string[] names = {"Body","Left mouth base","Left mouth tip","Right mouth base","Right mouth tip"};
        var bones = new List<SpriteBone>();
        for (int i=0;i<points.Count;i++)
            bones.Add(new SpriteBone { name=names[i], parentId=parents[i], length=65, rotation=Quaternion.identity,
                position=i==0 ? points[i] : points[i]-points[parents[i]] });

        // Dense rows only around the curling mouth fins. Eyes, chin and saddle stay on the body.
        float[] xs={0,430,475,515,550,580,610,640,672,768,864,896,926,956,986,1021,1061,1106,1536};
        float[] ys={0,40,70,100,130,155,180,204,225,250,280,420,710,1024};
        var verts=new List<Vertex2DMetaData>();
        var tris=new List<int>();
        var edges=new List<Vector2Int>();
        for(int y=0;y<ys.Length;y++)
        for(int x=0;x<xs.Length;x++)
        {
            float sideX=Mathf.Min(xs[x],1536-xs[x]);
            float outer=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(555,645,sideX));
            float depth=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(139,239,ys[y]));
            float influence=outer*depth;
            float tip=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(77,153,ys[y]));
            int joint=xs[x]<768?1:3;
            verts.Add(new Vertex2DMetaData {position=new Vector2(xs[x],ys[y]),
                boneWeight=new BoneWeight { boneIndex0=0,weight0=1-influence,boneIndex1=joint,
                    weight1=influence*(1-tip),boneIndex2=joint+1,weight2=influence*tip }});
            int k=verts.Count-1, top=k+xs.Length;
            if(x+1<xs.Length && (y==0 || y==ys.Length-1)) edges.Add(new Vector2Int(k,k+1));
            if(y+1<ys.Length && (x==0 || x==xs.Length-1)) edges.Add(new Vector2Int(k,top));
            if(x+1<xs.Length && y+1<ys.Length) tris.AddRange(new[]{k,top,k+1,k+1,top,top+1});
        }
        return Bind(root,name,2,importer,data,rect,bones,points,verts,tris,edges);
    }

    static Transform[] Bind(GameObject root,string name,int order,TextureImporter importer,
        ISpriteEditorDataProvider data,SpriteRect rect,List<SpriteBone> bones,List<Vector2> points,
        List<Vertex2DMetaData> verts,List<int> tris,List<Vector2Int> edges)
    {
        data.GetDataProvider<ISpriteBoneDataProvider>().SetBones(rect.spriteID,bones);
        var mesh = data.GetDataProvider<ISpriteMeshDataProvider>();
        mesh.SetVertices(rect.spriteID,verts.ToArray());
        mesh.SetIndices(rect.spriteID,tris.ToArray());
        mesh.SetEdges(rect.spriteID,edges.ToArray());
        data.Apply();
        importer.SaveAndReimport();

        var renderer = AddPart(root,name,order);
        var joints = new Transform[bones.Count];
        for (int i=0;i<bones.Count;i++)
        {
            joints[i]=new GameObject(bones[i].name).transform;
            joints[i].SetParent(i==0 ? renderer.transform : joints[bones[i].parentId], false);
            Vector2 offset = i==0 ? points[0]-renderer.sprite.pivot : points[i]-points[bones[i].parentId];
            joints[i].localPosition = offset/renderer.sprite.pixelsPerUnit;
        }
        var skin = renderer.gameObject.AddComponent<SpriteSkin>();
        skin.SetRootBone(joints[0]);
        skin.SetBoneTransforms(joints);
        if (renderer.sprite.GetBones().Length != joints.Length) throw new System.Exception("Invalid SpriteSkin on "+name);
        return joints[1..];
    }
}

