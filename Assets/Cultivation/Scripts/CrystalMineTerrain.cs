using System;
using UnityEngine;

[ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class CrystalMineTerrain : MonoBehaviour
{
    [Serializable] public struct Station { public float x, y, radius; public Vector2 Point => new Vector2(x,y); }
    [Serializable] public struct Production { public int seconds, crystalLevel, jade, amethyst, boss; public float bossRadius, bossX, bossY; }
    [Serializable] sealed class Layout { public Station[] stations; public Production production; }
    static Layout layout;
    static Layout Config => layout ??= JsonUtility.FromJson<Layout>(
        GameResources.Load<TextAsset>("Mobile/Expedition/CrystalMine/Layout").text);
    public static Station[] Stations => Config.stations;
    public static Production OreProduction => Config.production;
    Mesh terrain, tracks;
    public MeshFilter railFilter;

    public static int OreYield(Vector2 position, bool purple)
    {
        var rate = OreProduction;
        if ((position - new Vector2(rate.bossX, rate.bossY)).sqrMagnitude <= rate.bossRadius * rate.bossRadius)
            return rate.boss;
        return purple ? rate.amethyst : rate.jade;
    }

    void Start()
    {
        if (!Application.isPlaying) return;
        foreach (var ore in transform.parent.GetComponentsInChildren<SpriteRenderer>())
        {
            bool purple = ore.sprite && ore.sprite.name.StartsWith("Amethyst", StringComparison.Ordinal);
            bool jade = ore.sprite && ore.sprite.name.StartsWith("Jade", StringComparison.Ordinal);
            if (!purple && !jade) continue;
            Vector2 basePoint = new Vector2(ore.bounds.center.x, ore.bounds.min.y);
            float hourly = OreYield(basePoint, purple) * 3600f / OreProduction.seconds;
            string amount = hourly.ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
            var label = new GameObject("Sản lượng", typeof(TextMesh));
            label.transform.SetParent(ore.transform, false);
            label.transform.position = new Vector3(basePoint.x, ore.bounds.max.y + .3f, ore.transform.position.z);
            var text = label.GetComponent<TextMesh>();
            text.text = amount + " viên/giờ";
            text.anchor = TextAnchor.LowerCenter;
            text.fontSize = 48;
            text.characterSize = .12f / ore.transform.lossyScale.x;
            text.color = new Color(1f,.89f,.62f);
            label.GetComponent<MeshRenderer>().sortingOrder = ore.sortingOrder + 1;
        }
    }
    // Clearance from the lip. A narrow shelf follows the track between the larger chambers.
    public static float Clearance(Vector2 p)
    {
        var route = Stations;
        float inside = float.MinValue;
        for (int i=0; i<route.Length; i++)
        {
            Vector2 a = route[i].Point;
            inside = Mathf.Max(inside, route[i].radius - Vector2.Distance(a,p));
            if (i==0) continue;
            Vector2 start = route[i-1].Point, line = a-start;
            Vector2 closest = start + line * Mathf.Clamp01(Vector2.Dot(p-start,line)/line.sqrMagnitude);
            inside = Mathf.Max(inside, 12f - Vector2.Distance(p,closest));
        }
        return inside + 1.2f*Mathf.Sin(p.x*.13f+p.y*.045f) + .8f*Mathf.Sin(p.y*.19f-p.x*.06f);
    }

    public static Vector2 MoveOnGround(Vector2 from, Vector2 to)
    {
        int steps=Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from,to)));
        Vector2 step=(to-from)/steps, point=from;
        for(int i=0;i<steps;i++)
        {
            if(Clearance(point+step)>=1f) point+=step;
            else if(Clearance(point+new Vector2(step.x,0))>=1f) point.x+=step.x;
            else if(Clearance(point+new Vector2(0,step.y))>=1f) point.y+=step.y;
            else break;
        }
        return point;
    }

    void OnEnable()
    {
        // Store shore distance on a coarse grid; the shader interpolates it across each triangle.
        const int cells=176;
        var vertices=new Vector3[(cells+1)*(cells+1)];
        var uv=new Vector2[vertices.Length];
        var indices=new int[cells*cells*6];
        int n=0;
        for(int y=0;y<=cells;y++) for(int x=0;x<=cells;x++)
        {
            int k=y*(cells+1)+x;
            Vector2 p=new Vector2(-272+x*544f/cells,-17+y*544f/cells);
            vertices[k]=p; uv[k]=new Vector2(Clearance(p),0);
            if(x==cells || y==cells) continue;
            indices[n++]=k; indices[n++]=k+cells+1; indices[n++]=k+1;
            indices[n++]=k+1; indices[n++]=k+cells+1; indices[n++]=k+cells+2;
        }
        terrain=new Mesh{name="Đất và vách vực",hideFlags=HideFlags.DontSave};
        terrain.vertices=vertices; terrain.uv=uv; terrain.triangles=indices;
        GetComponent<MeshFilter>().sharedMesh=terrain;
        if(railFilter) { tracks=BuildRail(); railFilter.sharedMesh=tracks; }
    }

    static Mesh BuildRail()
    {
        var v=new System.Collections.Generic.List<Vector3>();
        var colors=new System.Collections.Generic.List<Color>();
        var triangles=new System.Collections.Generic.List<int>();
        void Strip(Vector2 a,Vector2 b,float width,Color tint)
        {
            Vector2 d=(b-a).normalized; Vector2 edge=new Vector2(-d.y,d.x)*width*.5f;
            int k=v.Count; v.Add(a-edge); v.Add(a+edge); v.Add(b+edge); v.Add(b-edge);
            for(int j=0;j<4;j++) colors.Add(tint);
            triangles.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        for(int i=1;i<Stations.Length;i++)
        {
            Vector2 a=Stations[i-1].Point,b=Stations[i].Point;
            Vector2 d=(b-a).normalized,side=new Vector2(-d.y,d.x);
            for(float t=0;t<Vector2.Distance(a,b);t+=1.28f)
            {
                Vector2 p=a+t*d;
                Strip(p-side*1.32f,p+side*1.32f,.32f,new Color(.27f,.17f,.12f));
            }
            for(int k=-1;k<=1;k+=2)
            {
                Vector2 offset=k*.89f*side;
                Strip(a+offset-.12f*d,b+offset+.12f*d,.19f,new Color(.35f,.32f,.29f));
                Strip(a+offset+side*.04f,b+offset+side*.04f,.055f,new Color(.76f,.68f,.52f));
            }
        }
        var mesh=new Mesh{name="Ray đôi và tà vẹt",hideFlags=HideFlags.DontSave};
        mesh.SetVertices(v);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);return mesh;
    }
    void OnDisable()
    {
        foreach(var mesh in new[]{terrain,tracks}) if(mesh){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}
    }
}
