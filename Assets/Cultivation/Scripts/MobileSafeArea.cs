using UnityEngine;

/// <summary>Insets an authored UI container into the current device safe rectangle.</summary>
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
[DefaultExecutionOrder(-1000)]
public sealed class MobileSafeArea : MonoBehaviour
{
    RectTransform target;
    RectTransform lastParent;
    Rect lastParentRect, lastSafeArea;
    Vector2 lastScreenSize;
    Matrix4x4 lastParentMatrix;
    bool dirty = true;

    void OnEnable() { dirty = true; Apply(); }
    void OnTransformParentChanged() { dirty = true; }
    void OnRectTransformDimensionsChange() { dirty = true; }
    void LateUpdate() { Apply(); }

    public void Apply()
    {
        if (!target) target = transform as RectTransform;
        var parent = target ? target.parent as RectTransform : null;
        if (!parent) return;
        var canvas = target.GetComponent<Canvas>();
        // Unity owns the rectangle of a root Canvas. Attach this to its authored child.
        if (canvas && canvas.isRootCanvas) return;

        var screenSize = new Vector2(UnityEngine.Device.Screen.width, UnityEngine.Device.Screen.height);
        var safeArea = UnityEngine.Device.Screen.safeArea;
        if (!dirty && lastParent == parent && lastParentRect == parent.rect &&
            lastScreenSize == screenSize && lastSafeArea == safeArea &&
            lastParentMatrix == parent.localToWorldMatrix) return;

        Rect bounds = GetSafeRect(parent);
        if (!MobileSafeAreaMath.IsValid(bounds) || !MobileSafeAreaMath.IsValid(parent.rect)) return;
        target.anchorMin = new Vector2(
            (bounds.xMin - parent.rect.xMin) / parent.rect.width,
            (bounds.yMin - parent.rect.yMin) / parent.rect.height);
        target.anchorMax = new Vector2(
            (bounds.xMax - parent.rect.xMin) / parent.rect.width,
            (bounds.yMax - parent.rect.yMin) / parent.rect.height);
        target.offsetMin = target.offsetMax = Vector2.zero;

        lastParent = parent;
        lastParentRect = parent.rect;
        lastParentMatrix = parent.localToWorldMatrix;
        lastScreenSize = screenSize;
        lastSafeArea = safeArea;
        dirty = false;
    }

    /// <summary>Returns the device safe rectangle intersected with the parent, in parent local units.</summary>
    public static Rect GetSafeRect(RectTransform parent)
    {
        if (!parent) return default;
        Rect parentRect = parent.rect;
        var canvas = parent.GetComponentInParent<Canvas>();
        var root = canvas ? canvas.rootCanvas : null;
        // An isolated prefab has no screen projection. Preserve its authored editor bounds.
        if (!canvas || !root || !parent.gameObject.scene.IsValid()) return parentRect;
        if (root.renderMode != RenderMode.ScreenSpaceOverlay && !root.worldCamera && !Application.isPlaying)
            return parentRect;
        int width = UnityEngine.Device.Screen.width;
        int height = UnityEngine.Device.Screen.height;
        Rect deviceSafeArea = UnityEngine.Device.Screen.safeArea;
        // Screen dimensions can be unavailable during editor/prefab initialization.
        if (width <= 0 || height <= 0 || !MobileSafeAreaMath.IsValid(deviceSafeArea)) return parentRect;
        if (!MobileSafeAreaMath.TryIntersect(deviceSafeArea, new Rect(0, 0, width, height), out var safe))
            return parentRect;

        Camera camera = root && root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.min, camera, out var first) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.max, camera, out var second))
            return parentRect;
        Rect projected = Rect.MinMaxRect(Mathf.Min(first.x, second.x), Mathf.Min(first.y, second.y),
            Mathf.Max(first.x, second.x), Mathf.Max(first.y, second.y));
        MobileSafeAreaMath.TryIntersect(parentRect, projected, out var intersection);
        return intersection;
    }

    /// <summary>Fits a fixed design rectangle without changing its authored anchors, size or pivot.</summary>
    public static void Fit(RectTransform rect, Vector2 designSize, float padding = 0, bool alignTop = false)
    {
        var parent = rect ? rect.parent as RectTransform : null;
        if (!parent) return;
        var parentRect = parent.rect;
        var anchorReference = parentRect.min + Vector2.Scale(parentRect.size,
            rect.anchorMin + Vector2.Scale(rect.anchorMax - rect.anchorMin, rect.pivot));
        var safe = GetSafeRect(parent);
        if (!MobileSafeAreaMath.TryFit(safe, designSize, rect.rect.size,
            rect.pivot, anchorReference, padding, out var scale, out var position)) return;
        if (alignTop)
            position.y = safe.yMax - Mathf.Max(0, padding) - (1 - rect.pivot.y) * rect.rect.height * scale - anchorReference.y;
        var desiredScale = new Vector3(scale, scale, 1);
        if (rect.localScale != desiredScale) rect.localScale = desiredScale;
        if (rect.anchoredPosition != position) rect.anchoredPosition = position;
    }
}

/// <summary>Pure geometry used by the device controller and layout fitting.</summary>
public static class MobileSafeAreaMath
{
    static bool Finite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }
    public static bool IsValid(Rect rect)
    {
        return Finite(rect.x) && Finite(rect.y) && Finite(rect.width) && Finite(rect.height) &&
            rect.width > 0 && rect.height > 0;
    }

    public static bool TryIntersect(Rect first, Rect second, out Rect intersection)
    {
        intersection = default;
        if (!IsValid(first) || !IsValid(second)) return false;
        float left = Mathf.Max(first.xMin, second.xMin), bottom = Mathf.Max(first.yMin, second.yMin);
        float right = Mathf.Min(first.xMax, second.xMax), top = Mathf.Min(first.yMax, second.yMax);
        if (right <= left || top <= bottom) return false;
        intersection = Rect.MinMaxRect(left, bottom, right, top);
        return true;
    }

    public static bool TryFit(Rect available, Vector2 designSize, Vector2 contentSize,
        Vector2 pivot, Vector2 anchorReference, float padding, out float scale, out Vector2 position)
    {
        scale = 1;
        position = Vector2.zero;
        if (!IsValid(available) || !Finite(designSize.x) || !Finite(designSize.y) ||
            designSize.x <= 0 || designSize.y <= 0 || !Finite(padding)) return false;
        padding = Mathf.Max(0, padding);
        float width = available.width - padding * 2, height = available.height - padding * 2;
        if (width <= 0 || height <= 0) return false;
        scale = Mathf.Min(width / designSize.x, height / designSize.y);
        // anchoredPosition locates the pivot; center the content even for a noncentral pivot.
        position = available.center + Vector2.Scale(pivot - new Vector2(.5f, .5f), contentSize) * scale
            - anchorReference;
        return Finite(scale) && Finite(position.x) && Finite(position.y);
    }
}
