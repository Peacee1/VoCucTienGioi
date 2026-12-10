using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D.Animation;
using UnityEngine.UI;

public sealed class JadeRayRide : MonoBehaviour
{
    SortingGroup group;
    static GameObject Spawn(Transform parent)
    {
        var art=GameResources.Load<WaterPalaceArt>("Mobile/UI/Mounts/WaterPalaceArt");
        return Instantiate(art.ride,parent,false);
    }

    internal static SpriteRenderer CreateWorld(Transform parent,int order)
    {
        var mount=Spawn(parent);
        var ride=mount.AddComponent<JadeRayRide>();
        ride.group=mount.AddComponent<SortingGroup>();
        ride.group.sortingOrder=order;
        var source=mount.transform.Find("ThanVaBeNgoi").GetComponent<SpriteRenderer>().sprite;
        var anchor=mount.AddComponent<SpriteRenderer>();
        anchor.sprite=source;
        anchor.forceRenderingOff=true;
        mount.transform.localScale=Vector3.one*(ExpeditionPlayerVisual.GhostBoatWidth*source.pixelsPerUnit/source.rect.width);
        mount.transform.localPosition=Vector3.up*.35f;
        return anchor;
    }

    internal static void SetOrder(SpriteRenderer mount,int order)
    {
        if(mount.TryGetComponent<JadeRayRide>(out var ride)) ride.group.sortingOrder=order;
        else mount.sortingOrder=order;
    }

    internal static RectTransform CreatePortrait(Transform parent)
    {
        var frame=(RectTransform)new GameObject("Jade Ray",typeof(RectTransform)).transform;
        frame.SetParent(parent,false);
        var rig=Spawn(frame);
        var wake=rig.GetComponentInChildren<ParticleSystem>();
        if(wake)wake.gameObject.SetActive(false);
        var layers=rig.GetComponentsInChildren<SpriteRenderer>();
        Array.Sort(layers,(a,b)=>a.sortingOrder.CompareTo(b.sortingOrder));
        foreach(var layer in layers)
        {
            layer.forceRenderingOff=true;
            var skin=layer.GetComponent<SpriteSkin>();
            if(skin){skin.alwaysUpdate=true;skin.forceCpuDeformation=true;}
            var rect=(RectTransform)new GameObject(layer.name,typeof(RectTransform),typeof(CanvasRenderer)).transform;
            rect.SetParent(frame,false);
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            if(skin)rect.gameObject.AddComponent<GhostBoatSkinImage>().BindMountPart(layer,skin);
            else {
                var image=rect.gameObject.AddComponent<RawImage>();
                image.texture=layer.sprite.texture;image.raycastTarget=false;
            }
        }
        return frame;
    }

    internal static void PlacePortrait(RectTransform frame,RectTransform rider)
    {
        frame.anchorMin=frame.anchorMax=rider.anchorMin;
        frame.pivot=new Vector2(.5f,.48f);
        float width=Mathf.Max(rider.rect.width,rider.rect.height)*ExpeditionPlayerVisual.GhostBoatWidth/ExpeditionPlayerVisual.RiderSize;
        frame.sizeDelta=new Vector2(width,width*2/3);
        frame.anchoredPosition=rider.anchoredPosition+new Vector2((.5f-rider.pivot.x)*rider.rect.width,-rider.pivot.y*rider.rect.height);
        frame.SetSiblingIndex(rider.GetSiblingIndex()-(frame.GetSiblingIndex()<rider.GetSiblingIndex()?1:0));
    }
}
