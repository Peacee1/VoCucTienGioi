using System.Collections.Generic;
using UnityEngine;

namespace Cultivation.Expedition
{
    public sealed partial class LacTranTerrain
    {
        private readonly List<Mesh> swordgrassMeshes = new();
        private Material swordgrassMaterial;

        private void BuildSwordgrass()
        {
            var shader = GameResources.Load<Shader>(ResourceRoot + "LacTran/LacTranSwordgrass");
            var texture = GameResources.Load<Texture2D>(ResourceRoot + "LacTran/Swordgrass");
            if (!shader || !shader.isSupported || !texture) return;
            swordgrassMaterial = new Material(shader) { name = "Lac Tran Swordgrass", mainTexture = texture };
            const int cells = 10;
            float cellWidth = Width / cells, cellLength = Length / cells;
            var root = new GameObject("Swordgrass Clusters").transform;
            root.SetParent(transform, false);
            var random = new System.Random(52931);
            float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

            for (int row = 0; row < cells; row++)
            for (int column = 0; column < cells; column++)
            {
                var vertices = new List<Vector3>(224);
                var uv = new List<Vector2>(224);
                var colors = new List<Color>(224);
                var indices = new List<int>(336);
                float minX = -Width / 2 + column * cellWidth;
                float minY = row * cellLength;

                for (int cluster = 0; cluster < 9; cluster++)
                {
                    float cx = minX + Range(3, cellWidth - 3);
                    float cy = minY + Range(3, cellLength - 3);
                    var surface = SurfaceWeights(cx, cy);
                    if (surface.r > .15f || surface.a > .12f || surface.b > .75f) continue;
                    int count = random.Next(4, 10);
                    for (int tuft = 0; tuft < count; tuft++)
                    {
                        float x = cx + Range(-3.6f, 3.6f), y = cy + Range(-3.1f, 3.1f);
                        if (IsOpenGround(x, y) || Mathf.Abs(x) > Width / 2 - 1 || y < 1 || y > Length - 2) continue;
                        AddTuft(x, y, Range(.75f, 1.7f));
                    }
                }

                for (float y = minY + 3; y < minY + cellLength; y += 5)
                {
                    if (y >= Length * .77f) break;
                    float center = y < 20 ? 0 : TrailCenter(y * 384f / Length) * Width / 256f;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int tuft = 0; tuft < 3; tuft++)
                        {
                            float x = center + side * Range(3.8f, 6.7f);
                            if (x < minX || x >= minX + cellWidth) continue;
                            AddTuft(x, y + Range(-1.2f, 1.2f), Range(1.05f, 1.85f));
                        }
                    }
                }

                if (vertices.Count == 0) continue;
                var mesh = new Mesh { name = "Swordgrass tile" };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
                var bounds = mesh.bounds;
                bounds.Expand(.4f);
                mesh.bounds = bounds;
                swordgrassMeshes.Add(mesh);
                var tile = new GameObject($"Swordgrass {column}-{row}", typeof(MeshFilter), typeof(MeshRenderer));
                tile.transform.SetParent(root, false);
                tile.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = tile.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = swordgrassMaterial;
                renderer.sortingOrder = -80;

                void AddTuft(float x, float y, float height)
                {
                float width = height * Range(.82f, 1.17f);
                float tint = Range(.88f, 1), alpha = Range(.93f, 1);
                int i = vertices.Count;
                float left = x - width / 2, right = x + width / 2;
                vertices.Add(new Vector3(left, y, -.01f));
                vertices.Add(new Vector3(right, y, -.01f));
                vertices.Add(new Vector3(left, y + height, -.01f));
                vertices.Add(new Vector3(right, y + height, -.01f));
                int side = random.Next(2);
                uv.Add(new Vector2(side, 0));
                uv.Add(new Vector2(1 - side, 0));
                uv.Add(new Vector2(side, 1));
                uv.Add(new Vector2(1 - side, 1));
                for (int corner = 0; corner < 4; corner++) colors.Add(new Color(tint, tint, tint, alpha));
                indices.Add(i);
                indices.Add(i + 2);
                indices.Add(i + 1);
                indices.Add(i + 1);
                indices.Add(i + 2);
                indices.Add(i + 3);
                }
            }
        }
    }
}
