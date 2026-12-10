using UnityEngine;

// Shared strip geometry: animate hundreds of vertices, never trace paths per pixel.
public static class MobileSpiritRibbonMesh
{
    static Mesh mesh;
    public static Mesh Shared
    {
        get
        {
            if (mesh) return mesh;
            const int streams = 8, segments = 80;
            int count = streams * (segments + 1) * 2;
            var positions = new Vector3[count];
            var uv = new Vector2[count];
            var ids = new Vector2[count];
            var indices = new int[streams * segments * 6];
            int index = 0;
            for (int stream = 0; stream < streams; stream++)
            for (int n = 0; n <= segments; n++)
            {
                int v = (stream * (segments + 1) + n) * 2;
                uv[v] = new Vector2(n / (float)segments, -1);
                uv[v + 1] = new Vector2(n / (float)segments, 1);
                ids[v] = ids[v + 1] = new Vector2(stream, 0);
                if (n == segments) continue;
                indices[index++] = v; indices[index++] = v + 2; indices[index++] = v + 1;
                indices[index++] = v + 1; indices[index++] = v + 2; indices[index++] = v + 3;
            }
            mesh = new Mesh { name = "Mobile spirit ribbons (shared)", hideFlags = HideFlags.HideAndDontSave };
            mesh.vertices = positions; mesh.uv = uv; mesh.uv2 = ids; mesh.triangles = indices;
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(2, 2, .1f));
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
