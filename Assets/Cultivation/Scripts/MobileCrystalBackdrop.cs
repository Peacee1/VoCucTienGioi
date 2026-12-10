using UnityEngine;
using UnityEngine.UI;

public sealed class MobileCrystalBackdrop : RawImage
{
    private string portraitPath, tabletPath;
    private Vector2 lastSize;
    private string activeArtPath;

    internal void Configure(string portraitArt,string tabletArt)
    {
        portraitPath = portraitArt;
        tabletPath = tabletArt;
        activeArtPath = null;
        lastSize = Vector2.zero;
        RefreshCover();
    }

    private void LateUpdate() => RefreshCover();

    private void RefreshCover()
    {
        Vector2 size = rectTransform.rect.size;
        if (size.x <= 0 || size.y <= 0 || size == lastSize) return;
        lastSize = size;
        float aspect = size.x / size.y;
        bool wide = aspect >= .65f;
        string artPath = wide ? tabletPath : portraitPath;
        if (artPath != activeArtPath)
        {
            activeArtPath = artPath;
            texture = GameResources.Load<Texture2D>(artPath);
            if (!texture) texture = GameResources.Load<Texture2D>(wide ? portraitPath : tabletPath);
            color = texture ? new Color(.79f,.88f,.92f) : new Color(.025f,.072f,.10f);
        }
        if (!texture) return;
        float artAspect = (float)texture.width / texture.height;
        float width = Mathf.Min(1,aspect / artAspect);
        float height = Mathf.Min(1,artAspect / aspect);
        uvRect = new Rect((1-width)*.5f,(1-height)*.5f,width,height);
    }
}
