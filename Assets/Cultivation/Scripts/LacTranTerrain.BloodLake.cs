using System.Collections.Generic;
using UnityEngine;

namespace Cultivation.Expedition
{
    public sealed partial class LacTranTerrain
    {
        private static readonly Vector2 BloodLakeCenter = new(0, 437);
        private static readonly Vector2 BloodLakeRadii = new(24, 16);
        private static readonly Vector2[] BloodLakeShore = CreateBloodLakeShore();
        private readonly List<Mesh> bloodLakeMeshes = new();
        private Material bloodLakeWater;

        private static Vector2[] CreateBloodLakeShore()
        {
            var shore = new Vector2[48];
            for (int i = 0; i < shore.Length; i++)
            {
                float angle = i * 2 * Mathf.PI / shore.Length;
                float shape = 1f + .12f * Mathf.Sin(angle * 3 + .5f) + .08f * Mathf.Sin(angle * 5 - .3f);
                shore[i] = Vector2.Scale(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), BloodLakeRadii) * shape;
            }
            return shore;
        }

        private static bool IsBloodLake(Vector2 point)
        {
            Vector2 offset = point - BloodLakeCenter;
            bool inside = false;
            for (int i = 0, j = BloodLakeShore.Length - 1; i < BloodLakeShore.Length; j = i++)
            {
                Vector2 a = BloodLakeShore[i], b = BloodLakeShore[j];
                if ((a.y > offset.y) != (b.y > offset.y) &&
                    offset.x < (b.x - a.x) * (offset.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        private void BuildBloodLake()
        {
            var shader = GameResources.Load<Shader>(ResourceRoot + "Shaders/ZooWater");
            if (!shader || !shader.isSupported) return;
            bloodLakeWater = new Material(shader) { name = "Lac Tran Blood Lake" };
            bloodLakeWater.SetVector("_LakeHighlight", new Vector4(.12f, .018f, .033f, 0));
            bloodLakeWater.SetFloat("_WaveStrength", .22f);
            var lake = new GameObject("Blood Lake").transform;
            lake.SetParent(transform, false);
            Layer("Stone bank", 1.08f, new Color(.14f,.105f,.11f), -120);
            Layer("Crimson shallows", 1f, new Color(.255f,.035f,.060f), -119);
            Layer("Deep blood water", .83f, new Color(.12f,.012f,.030f), -118);

            void Layer(string name, float scale, Color color, int order)
            {
                var mesh = ExpeditionTerrain.CreateLakeMesh(name, BloodLakeCenter, BloodLakeShore, scale, color);
                bloodLakeMeshes.Add(mesh);
                var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(lake, false);
                part.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = bloodLakeWater;
                renderer.sortingOrder = order;
            }
        }
    }
}
