using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

public sealed class NganSuongBodySkin : Image
{
    float clock;
    float display;

    public void Pose(float time, float flourish)
    {
        clock = time;
        display = flourish;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        if (!activeSpriteForMesh)
        {
            base.OnPopulateMesh(mesh);
            return;
        }

        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        Vector4 uv = DataUtility.GetOuterUV(activeSpriteForMesh);
        const int columns = 20, rows = 40;
        float breath = Mathf.Sin(clock);
        float twitch = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(clock)), 8f);
        for (int y = 0; y <= rows; y++)
        {
            float v = y / (float)rows;
            float earHeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.805f, .965f, v));
            for (int x = 0; x <= columns; x++)
            {
                float u = x / (float)columns;
                float nearEar = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.30f, .37f, u));
                float earSway = Mathf.Lerp(-.009f * Mathf.Sin(clock + .8f), .013f * breath + .006f * twitch, nearEar);
                float chestRadius = new Vector2((u - .19f) / .34f, (v - .49f) / .17f).magnitude;
                float chest = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(chestRadius));
                float furWave = Mathf.Sin(clock + (v - .49f) * 5f);
                float dx = earHeight * earSway * (1f + .25f * display) - chest * .009f * furWave;
                float dy = chest * .005f * breath;
                mesh.AddVert(new Vector3(rect.xMin + (u + dx) * rect.width, rect.yMin + (v + dy) * rect.height), color,
                    new Vector2(Mathf.Lerp(uv.x, uv.z, u), Mathf.Lerp(uv.y, uv.w, v)));
                if (x == 0 || y == 0) continue;
                int i = y * (columns + 1) + x;
                mesh.AddTriangle(i - columns - 2, i - 1, i);
                mesh.AddTriangle(i - columns - 2, i, i - columns - 1);
            }
        }
    }

    Sprite activeSpriteForMesh => overrideSprite ? overrideSprite : sprite;
}