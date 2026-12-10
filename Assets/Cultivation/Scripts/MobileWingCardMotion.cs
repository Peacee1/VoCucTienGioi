using UnityEngine;
using UnityEngine.UI;
[ExecuteAlways,DisallowMultipleComponent]
public sealed class MobileWingCardMotion:MonoBehaviour
{
    public float amplitude=30f,period=2.8f,phase;
    RawImage source,left,right;
    void OnEnable(){Bind();}
    void Bind(){source=GetComponent<RawImage>();var l=transform.Find("Wing Left");var rr=transform.Find("Wing Right");left=l?l.GetComponent<RawImage>():null;right=rr?rr.GetComponent<RawImage>():null;}
    void LateUpdate()
    {
        if(!source||!left||!right)Bind();
        if(!source||!left||!right)return;
        source.enabled=false;
        left.texture=right.texture=source.texture;
        left.color=right.color=source.color;
        left.material=right.material=source.material;
        left.enabled=right.enabled=source.texture!=null;
        Rect uv=source.uvRect;
        left.uvRect=new Rect(uv.x,uv.y,uv.width*.5f,uv.height);
        right.uvRect=new Rect(uv.x+uv.width*.5f,uv.y,uv.width*.5f,uv.height);
        float angle=Application.isPlaying?MobileWorldWingRig.UiFlapAngle(Time.unscaledTime,phase,amplitude,period):0;
        left.rectTransform.localRotation=Quaternion.Euler(0,angle,0);
        right.rectTransform.localRotation=Quaternion.Euler(0,-angle,0);
    }
}
