using UnityEngine;
using UnityEngine.Rendering;

namespace Cultivation.Expedition
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed partial class LacTranTerrain : MonoBehaviour
    {
        public const float Width = 510f;
        public const float Length = 510f;
        private const int Columns = 240;
        private const int Rows = 240;
        private const string ResourceRoot = "Mobile/Expedition/Map/";
        private Mesh ground;
        private Material groundMaterial;
        private Material ridgeMaterial;
        private readonly System.Collections.Generic.List<Mesh> ridgeMeshes = new();

        void Awake()
        {
            if (Application.isPlaying) ExpeditionTerrain.ConfigurePlayCamera(Camera.main);
            var shader = GameResources.Load<Shader>(ResourceRoot + "LacTran/LacTranGround");
            if (!shader || !shader.isSupported)
            {
                Debug.LogError("Lac Tran ground shader is unavailable.", this);
                return;
            }

            groundMaterial = new Material(shader) { name = "Lac Tran Terrain" };
            groundMaterial.SetTexture("_Forest", GameResources.Load<Texture2D>(ResourceRoot + "LacTran/Forest"));
            groundMaterial.SetTexture("_Trail", GameResources.Load<Texture2D>(ResourceRoot + "LacTran/Trail"));
            groundMaterial.SetTexture("_Paving", GameResources.Load<Texture2D>(ResourceRoot + "LacTran/Paving"));
            groundMaterial.SetTexture("_Grass", GameResources.Load<Texture2D>(ResourceRoot + "LacTran/Meadow"));
            groundMaterial.SetTexture("_Scree", GameResources.Load<Texture2D>(ResourceRoot + "LacTran/Scree"));
            ground = BuildGround();
            GetComponent<MeshFilter>().sharedMesh = ground;
            var groundRenderer = GetComponent<MeshRenderer>();
            groundRenderer.sharedMaterial = groundMaterial;
            groundRenderer.sortingOrder = -200;
            BuildBorderRidges();
            BuildSwordgrass();
            BuildBloodLake();
        }

        void OnDestroy()
        {
            if (ground) Destroy(ground);
            if (groundMaterial) Destroy(groundMaterial);
            foreach (var mesh in ridgeMeshes) if (mesh) Destroy(mesh);
            if (ridgeMaterial) Destroy(ridgeMaterial);
            foreach (var mesh in swordgrassMeshes) if (mesh) Destroy(mesh);
            if (swordgrassMaterial) Destroy(swordgrassMaterial);
            foreach (var mesh in bloodLakeMeshes) if (mesh) Destroy(mesh);
            if (bloodLakeWater) Destroy(bloodLakeWater);
        }

        private void BuildBorderRidges()
        {
            const float width = 42;
            const float overlap = 1.5f;
            const float west = -Width / 2 + overlap, east = Width / 2 - overlap;
            const float south = overlap, north = Length - overlap;
            var shader = Shader.Find("Sprites/Default");
            if (!shader) return;
            ridgeMaterial = new Material(shader) { name = "Lac Tran border ridges" };
            var border = new GameObject("Mountain Border").transform;
            border.SetParent(transform, false);

            Add("West Ridge", north - south, .95f, (outward, along) => new Vector2(west - outward, south + along));
            Add("East Ridge", north - south, .90f, (outward, along) => new Vector2(east + outward, south + along));
            Add("South Ridge", east - west, .65f, (outward, along) => new Vector2(west + along, south - outward));
            Add("North Ridge", east - west, .90f, (outward, along) => new Vector2(west + along, north + outward));
            Add("Southwest Corner", width, .70f, (outward, along) => new Vector2(west - outward, south - along));
            Add("Southeast Corner", width, .70f, (outward, along) => new Vector2(east + outward, south - along));
            Add("Northwest Corner", width, .85f, (outward, along) => new Vector2(west - outward, north + along));
            Add("Northeast Corner", width, .85f, (outward, along) => new Vector2(east + outward, north + along));

            void Add(string name, float length, float height, System.Func<float,float,Vector2> project)
            {
                var mesh = ExpeditionTerrain.CreateMountainRangeMesh(name, width, length, height, false, project);
                ridgeMeshes.Add(mesh);
                var ridge = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                ridge.transform.SetParent(border, false);
                ridge.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = ridge.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = ridgeMaterial;
                renderer.sortingOrder = -100;
            }
        }

        private static float TrailCenter(float y) =>
            18f * Mathf.Sin(y * .0265f) - 12f * Mathf.Sin(y * .01425f);

        private static Mesh BuildGround()
        {
            int stride = Columns + 1;
            var vertices = new Vector3[stride * (Rows + 1)];
            var coordinates = new Vector2[vertices.Length];
            var weights = new Color[vertices.Length];
            var triangles = new int[Columns * Rows * 6];
            for (int row = 0; row <= Rows; row++)
            for (int column = 0; column <= Columns; column++)
            {
                int i = row * stride + column;
                float x = Width * (column / (float)Columns - .5f);
                float y = Length * row / Rows;
                vertices[i] = new Vector3(x, y, 0);
                coordinates[i] = new Vector2(x, y);
                weights[i] = SurfaceWeights(x, y);
            }

            for (int row = 0; row < Rows; row++)
            for (int column = 0; column < Columns; column++)
            {
                int i = row * stride + column;
                int t = (row * Columns + column) * 6;
                triangles[t] = i;
                triangles[t + 1] = i + stride;
                triangles[t + 2] = i + 1;
                triangles[t + 3] = i + 1;
                triangles[t + 4] = i + stride;
                triangles[t + 5] = i + stride + 1;
            }

            var mesh = new Mesh { name = "Lac Tran ground mesh", vertices = vertices, uv2 = coordinates,
                                  colors = weights, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Color SurfaceWeights(float x, float y)
        {
            float scatter = Mathf.PerlinNoise(x * .17f + 39, y * .18f + 54) - .5f;
            float warpX = (Mathf.PerlinNoise(x * .013f + 18, y * .013f + 24) - .5f) * 36;
            float warpY = (Mathf.PerlinNoise(x * .013f + 84, y * .013f + 57) - .5f) * 36;
            float broad = Mathf.PerlinNoise((x + warpX) * .025f + 65, (y + warpY) * .025f + 13);
            float detail = Mathf.PerlinNoise(x * .065f + 22, y * .065f + 59);
            float meadow = Smooth(.35f, .65f, broad * .83f + detail * .17f);
            x *= 256f / Width;
            y *= 384f / Length;
            float distance = Mathf.Abs(x - TrailCenter(y));
            float path = 1 - Smooth(5.5f, 9, distance + scatter * 5);
            path = Mathf.Max(path, SideTrail(x, y, 48, 161, -58), SideTrail(x, y, 150, 272, 62),
                             SideTrail(x, y, 232, 318, -53));
            float court = 1 - Smooth(.75f, 1.04f,
                new Vector2(x / 55, (y - 329) / 32).magnitude + scatter * .15f);
            float scree = 1 - Smooth(.55f, 1.02f,
                new Vector2((x - 54) / 57, (y - 219) / 71).magnitude + scatter * .55f);
            scree = Mathf.Max(scree, 1 - Smooth(.62f, 1.02f,
                new Vector2((x - 65) / 31, (y - 49) / 36).magnitude + scatter * .4f));
            float remaining = (1 - court) * (1 - path);
            return new Color(path * (1 - court), meadow * (1 - scree) * remaining,
                             scree * remaining, court);
        }

        private static float SideTrail(float x, float y, float start, float end, float offset)
        {
            if (y < start || y > end) return 0;
            float bend = Mathf.Sin(Mathf.PI * (y - start) / (end - start));
            return 1 - Smooth(3, 7, Mathf.Abs(x - TrailCenter(y) - offset * bend));
        }

        internal static bool IsScene(UnityEngine.SceneManagement.Scene scene) =>
            scene.path == MobileExpeditionMapPicker.LacTranScene;

        internal static Color MinimapColor(Vector2 position)
        {
            if (IsBloodLake(position)) return new Color(.60f,.12f,.21f);
            var weights = SurfaceWeights(position.x, position.y);
            var color = Color.Lerp(new Color(.18f,.32f,.25f), new Color(.40f,.55f,.29f), weights.g);
            color = Color.Lerp(color, new Color(.60f,.49f,.34f), weights.r);
            color = Color.Lerp(color, new Color(.35f,.38f,.37f), weights.b);
            return Color.Lerp(color, new Color(.41f,.53f,.57f), weights.a);
        }

        internal static bool IsOpenGround(float x, float y)
        {
            var weights = SurfaceWeights(x, y);
            return weights.r > .22f || weights.a > .28f;
        }

        private static float Smooth(float min, float max, float value) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(min, max, value));
    }
}
