using System;
using UnityEngine;
using Cultivation.Expedition;

[ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class LongCungTerrain : MonoBehaviour
{
    [Serializable] public struct Room { public float x,y,r; public Vector2 Center => new Vector2(x,y); }
    [Serializable] public struct Link { public int a,b; public float w; }
    [Serializable] private class Layout { public Room[] rooms; public Link[] links; }
    private static Layout layout;
    private static Layout Plan => layout ??= JsonUtility.FromJson<Layout>(GameResources.Load<TextAsset>("Mobile/Expedition/LongCung/Layout").text);
    public static float Clearance(Vector2 p)
    {
        float d = float.MinValue;
        foreach(var room in Plan.rooms) d=Mathf.Max(d,room.r-Vector2.Distance(p,room.Center));
        foreach(var link in Plan.links)
        {
            Vector2 a=Plan.rooms[link.a].Center, line=Plan.rooms[link.b].Center-a;
            float t=Mathf.Clamp01(Vector2.Dot(p-a,line)/line.sqrMagnitude);
            d=Mathf.Max(d,link.w-Vector2.Distance(p,a+t*line));
        }
        return d;
    }
    public static Vector2 Move(Vector2 a,Vector2 b)
    {
        int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)));
        Vector2 step=(b-a)/n;
        for(int i=0;i<n;i++)
        {
            if(Clearance(a+step)>=1)a+=step;
            else if(Clearance(a+Vector2.right*step.x)>=1)a.x+=step.x;
            else if(Clearance(a+Vector2.up*step.y)>=1)a.y+=step.y;
            else break;
        }
        return a;
    }

    Mesh floor;
    void OnEnable()
    {
        const int n=128;
        var verts=new Vector3[(n+1)*(n+1)]; var uv=new Vector2[verts.Length]; var triangles=new int[n*n*6];
        int at=0;
        for(int y=0;y<=n;y++) for(int x=0;x<=n;x++)
        {
            int k=y*(n+1)+x;
            Vector2 p=new Vector2(-288+x*576f/n,-32+y*576f/n);
            verts[k]=p; uv[k]=new Vector2(Clearance(p),0);
            if(x==n || y==n)continue;
            triangles[at++]=k;triangles[at++]=k+n+1;triangles[at++]=k+1;
            triangles[at++]=k+1;triangles[at++]=k+n+1;triangles[at++]=k+n+2;
        }
        floor=new Mesh{name="Đáy biển",hideFlags=HideFlags.DontSave};
        floor.vertices=verts;floor.uv=uv;floor.triangles=triangles;
        GetComponent<MeshFilter>().sharedMesh=floor;
        GetComponent<MeshRenderer>().sortingOrder=-20000;
    }
    void OnDisable(){if(floor){if(Application.isPlaying)Destroy(floor);else DestroyImmediate(floor);}}
}
