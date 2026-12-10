using System.Collections.Generic;

using UnityEngine;


namespace Cultivation.Expedition

{

public static class ExpeditionGroundCover

{

    static Material grass,paving,blades,plains,plainsBlades;

    public static Material Surface(bool road)

    {

        ref Material material=ref (road?ref paving:ref grass);

        if(!material)

        {

            var shader=GameResources.Load<Shader>(road?"Mobile/Expedition/Map/Shaders/ZooGround":"Mobile/Expedition/Map/Shaders/ZooPaintedSurface");

            material=new Material(shader);material.name=road?"Zoo Paving Bricks":"Zoo Grass Ground";

            if(road)material.SetFloat("_Surface",1);

            else {material.mainTexture=GameResources.Load<Texture2D>("Mobile/Expedition/Map/Terrain/ImmortalGrass");material.SetFloat("_GroundUV",1);material.SetFloat("_Tiling",.08f);}

        }

        return material;

    }

    public static Material Plains

    {

        get

        {

            if(plains)return plains;

            var texture=GameResources.Load<Texture2D>("Mobile/Expedition/Map/Terrain/ImmortalGrass");

            texture.wrapMode=TextureWrapMode.Repeat;

            plains=new Material(GameResources.Load<Shader>("Mobile/Expedition/Map/Shaders/ZooPaintedSurface")){name="Plains Grass",mainTexture=texture};

            plains.SetFloat("_GroundUV",1);

            plains.SetFloat("_Tiling",.08f);

            return plains;

        }

    }

    sealed class GrassBatch

    {

        public readonly List<Vector3> vertices=new();

        public readonly List<Color> colors=new();

        public readonly List<Vector2> uv=new();

        public readonly List<int> triangles=new();

        public float nearestY=float.PositiveInfinity;

    }


    public static void AddGrass(Transform parent,Vector2 size,int seed,int sortingOrder=-90,bool tall=false,int plantStyle=0,System.Predicate<Vector2> exclude=null)

    {

        if(!blades)blades=new Material(GameResources.Load<Shader>("Mobile/Expedition/Map/Shaders/ZooGrass")){name="Zoo Wind Grass"};

        if(tall&&!plainsBlades)

        {

            plainsBlades=new Material(blades){name="Plains Tall Grass"};

            plainsBlades.SetFloat("_Wind",.12f);

            plainsBlades.SetFloat("_Gust",1);

        }

        var random=new System.Random(seed);

        var batches=new Dictionary<int,GrassBatch>();

        // One batched mesh per meadow strip; no GameObject per blade.

        bool reed=plantStyle==4;

        bool meadow=tall&&size.y>=10f;

        Vector2 origin=parent.position;

        Vector2 gridOrigin=ExpeditionTerrain.Unproject(origin);

        int count=Mathf.RoundToInt(size.x*size.y*(reed?2.6f:tall?1.05f:1.5f));

        for(int i=0;i<count;i++)

        {

            float x=((float)random.NextDouble()-.5f)*(size.x-.35f),y=((float)random.NextDouble()-.5f)*(size.y-.35f);

            // Reserve walkways and enclosure plots so blades never penetrate them.

            if(exclude!=null&&exclude(gridOrigin+new Vector2(x,y)))continue;

            if(meadow)

            {

                Vector2 cell=gridOrigin+new Vector2(x,y);

                float patch=Mathf.PerlinNoise(cell.x*.16f+(reed?37f:0f),cell.y*.16f+(reed?19f:0f));

                float density=Mathf.SmoothStep(.04f,1f,Mathf.InverseLerp(.40f,.68f,patch));

                if(random.NextDouble()>density)continue;

            }

            if(!tall&&(Mathf.Abs(x)<2.2f || Mathf.Abs(y-3.3f)<.9f))continue;

            if(!tall&&Mathf.Abs(x)<10.8f&&Mathf.Abs(y)<2.95f)continue;

            Vector2 p=ExpeditionTerrain.Project(new Vector2(x,y));

            float nearestY=parent.TransformPoint(p).y;

            int band=tall?Mathf.FloorToInt(nearestY*2f):0;

            if(!batches.TryGetValue(band,out var batch))batches.Add(band,batch=new GrassBatch());

            batch.nearestY=Mathf.Min(batch.nearestY,nearestY);

            var vertices=batch.vertices;

            var colors=batch.colors;

            var uv=batch.uv;

            var triangles=batch.triangles;

            Color tint=Color.Lerp(new Color(.18f,.46f,.36f),new Color(.46f,.72f,.60f),(float)random.NextDouble());

            if(plantStyle==1)tint=Color.Lerp(tint,new Color(.25f,.51f,.43f),.45f);

            if(plantStyle==2)tint=Color.Lerp(tint,new Color(.48f,.68f,.55f),.70f);

            if(plantStyle==3)tint=Color.Lerp(tint,new Color(.17f,.43f,.39f),.65f);

            // Three broad rounded leaves instead of dense needle-like triangles.

            for(int leaf=0;leaf<(reed?2:3);leaf++)

            {

                float height=.14f+(float)random.NextDouble()*.14f,width=.045f+(float)random.NextDouble()*.025f;

                if(tall){height*=reed?7.2f:3.6f;width*=reed?.65f:1.7f;}

                float lean=(leaf-1)*.09f;int index=vertices.Count;

                vertices.Add(p);colors.Add(tint*.88f);uv.Add(Vector2.zero);

                const int segments=8;

                for(int k=0;k<=segments;k++)

                {

                    float angle=k*Mathf.PI*2/segments;

                    float t=(Mathf.Sin(angle)+1)*.5f;

                    vertices.Add(p+new Vector2(Mathf.Cos(angle)*width+lean*t,t*height));

                    colors.Add(reed?Color.Lerp(tint,new Color(.94f,.86f,.60f),Mathf.SmoothStep(0,1,Mathf.InverseLerp(.70f,.86f,t))):tint);uv.Add(new Vector2(k/(float)segments,t));

                }

                for(int k=0;k<segments;k++){triangles.Add(index);triangles.Add(index+k+1);triangles.Add(index+k+2);}

            }

        }

        foreach(var batch in batches.Values)

        {

            var mesh=new Mesh{name="Batched raised grass"};mesh.SetVertices(batch.vertices);mesh.SetTriangles(batch.triangles,0);mesh.SetColors(batch.colors);mesh.SetUVs(0,batch.uv);mesh.RecalculateBounds();

            var bounds=mesh.bounds;bounds.Expand(reed?3f:tall?2f:.4f);mesh.bounds=bounds;

            var g=new GameObject("Wind grass cover");g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;

            var renderer=g.AddComponent<MeshRenderer>();renderer.sharedMaterial=tall?plainsBlades:blades;renderer.sortingOrder=tall?ExpeditionTerrain.DepthOrder(batch.nearestY):sortingOrder;

            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;

        }

    }

}

}
