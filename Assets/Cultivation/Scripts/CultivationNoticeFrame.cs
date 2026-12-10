using UnityEngine;
using UnityEngine.UI;

public sealed class CultivationNoticeFrame : MaskableGraphic
{
    private static readonly Color Gold = new Color32(219, 182, 105, 255);
    private static readonly Color PaleGold = new Color32(249, 224, 162, 255);

    public bool BloodSect { get; set; }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect box = rectTransform.rect;
        DrawPanel(mesh, new Rect(box.x + 2, box.y - 4, box.width, box.height), 10,
            new Color(0, .03f, .07f, .24f), new Color(0, .03f, .07f, .24f));
        DrawPanel(mesh, box, 10,
            BloodSect ? new Color32(110, 27, 45, 250) : new Color32(14, 60, 66, 250),
            BloodSect ? new Color32(46, 8, 21, 250) : new Color32(5, 29, 45, 250));
        Border(mesh, box, 10, 1.5f, Gold);
        Border(mesh, new Rect(box.x + 5, box.y + 5, box.width - 10, box.height - 10),
            7, .7f, new Color(.76f, .66f, .39f, .48f));

        float middle = box.center.y;
        Vector2 emblem = new Vector2(box.x + 36, middle);
        Vector2 top = emblem + Vector2.up * 24;
        Vector2 right = emblem + Vector2.right * 22;
        Vector2 bottom = emblem + Vector2.down * 24;
        Vector2 left = emblem + Vector2.left * 22;
        Line(mesh, top, right, 1.1f, Gold);
        Line(mesh, right, bottom, 1.1f, Gold);
        Line(mesh, bottom, left, 1.1f, Gold);
        Line(mesh, left, top, 1.1f, Gold);
        // Three flowing cloud curls surround the jade seal.
        Cloud(mesh, emblem + new Vector2(-8, -7), .68f);
        Cloud(mesh, emblem + new Vector2(-7, 3), .55f);
        Cloud(mesh, emblem + new Vector2(-4, 11), .36f);
        Line(mesh, new Vector2(box.x + 64, box.y + 17),
            new Vector2(box.x + 64, box.yMax - 17), .8f, new Color(.85f, .73f, .44f, .5f));

        Corner(mesh, new Vector2(box.x + 11, box.yMax - 11), 1, -1);
        Corner(mesh, new Vector2(box.xMax - 11, box.yMax - 11), -1, -1);
        Corner(mesh, new Vector2(box.x + 11, box.y + 11), 1, 1);
        Corner(mesh, new Vector2(box.xMax - 11, box.y + 11), -1, 1);
    }

    private static Vector2[] Corners(Rect box, float cut)
    {
        return new[] {
            new Vector2(box.x + cut, box.y), new Vector2(box.xMax - cut, box.y),
            new Vector2(box.xMax, box.y + cut), new Vector2(box.xMax, box.yMax - cut),
            new Vector2(box.xMax - cut, box.yMax), new Vector2(box.x + cut, box.yMax),
            new Vector2(box.x, box.yMax - cut), new Vector2(box.x, box.y + cut)
        };
    }

    private static void DrawPanel(VertexHelper mesh, Rect box, float cut, Color top, Color bottom)
    {
        Vector2[] corners = Corners(box, cut);
        int first = mesh.currentVertCount;
        mesh.AddVert(box.center, Color.Lerp(bottom, top, .5f), Vector2.zero);
        foreach (Vector2 point in corners)
            mesh.AddVert(point, Color.Lerp(bottom, top, Mathf.InverseLerp(box.y, box.yMax, point.y)), Vector2.zero);
        for (int i = 0; i < corners.Length; i++)
            mesh.AddTriangle(first, first + 1 + (i + 1) % corners.Length, first + 1 + i);
    }

    private static void Border(VertexHelper mesh, Rect box, float cut, float width, Color color)
    {
        Vector2[] points = Corners(box, cut);
        for (int i = 0; i < points.Length; i++)
            Line(mesh, points[i], points[(i + 1) % points.Length], width, color);
    }

    private static void Corner(VertexHelper mesh, Vector2 point, float x, float y)
    {
        Line(mesh, point, point + new Vector2(14 * x, 0), 1.3f, PaleGold);
        Line(mesh, point, point + new Vector2(0, 12 * y), 1.3f, PaleGold);
        Line(mesh, point + new Vector2(5 * x, 5 * y), point + new Vector2(11 * x, 5 * y), .8f, Gold);
    }

    private static void Cloud(VertexHelper mesh, Vector2 center, float scale)
    {
        Vector2 previous = center + new Vector2(-15, 0) * scale;
        for (int i = 1; i <= 24; i++)
        {
            float t = i / 24f;
            float angle = Mathf.Lerp(-Mathf.PI, Mathf.PI * .9f, t);
            float radius = Mathf.Lerp(15, 3, t) * scale;
            Vector2 point = center + new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * .55f);
            Line(mesh, previous, point, 1.35f, PaleGold);
            previous = point;
        }
    }

    private static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color color)
    {
        Vector2 direction = b - a;
        if (direction.sqrMagnitude < .0001f) return;
        Vector2 normal = new Vector2(-direction.y, direction.x).normalized * width * .5f;
        int start = mesh.currentVertCount;
        mesh.AddVert(a - normal, color, Vector2.zero);
        mesh.AddVert(a + normal, color, Vector2.zero);
        mesh.AddVert(b + normal, color, Vector2.zero);
        mesh.AddVert(b - normal, color, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }
}
