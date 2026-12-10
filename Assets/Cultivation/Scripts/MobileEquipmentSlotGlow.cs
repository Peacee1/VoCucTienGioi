using UnityEngine;
using UnityEngine.UI;

// Authored on the existing slot overlay. Uses the standard UI material.
public sealed class MobileEquipmentSlotGlow : RawImage
{
 [SerializeField, Range(0,10)] int enhancementLevel=1;
 public void SetEnhancementLevel(int level){level=Mathf.Clamp(level,0,10);if(enhancementLevel==level)return;enhancementLevel=level;SetVerticesDirty();}
 protected override void OnEnable(){base.OnEnable();material=null;raycastTarget=false;}
 void Update(){SetVerticesDirty();}
 protected override void OnPopulateMesh(VertexHelper mesh)
 {
  mesh.Clear();var r=rectTransform.rect;float half=Mathf.Min(r.width,r.height)*.42f;
  int count=Mathf.Clamp(enhancementLevel,0,10);
  for(int light=0;light<count;light++)
  for(int n=9;n>=0;n--){float phase=Mathf.Repeat(Time.unscaledTime*.32f+(float)light/count-n*.004f,1)*4;Vector2 p;
   if(phase<1)p=new Vector2(Mathf.Lerp(-half,half,phase),half);
   else if(phase<2)p=new Vector2(half,Mathf.Lerp(half,-half,phase-1));
   else if(phase<3)p=new Vector2(Mathf.Lerp(half,-half,phase-2),-half);
   else p=new Vector2(-half,Mathf.Lerp(-half,half,phase-3));
   p+=r.center;float strength=1-n/10f;
   Disc(mesh,p,n==0?5:3.5f,new Color(1,.66f,.12f,strength*.65f));
   Disc(mesh,p,n==0?2.2f:1.3f,new Color(1,.97f,.65f,strength));
  }
 }
 static void Disc(VertexHelper mesh,Vector2 p,float radius,Color tint)
 {
  int start=mesh.currentVertCount;mesh.AddVert(p,tint,Vector2.zero);Color edge=tint;edge.a=0;
  for(int i=0;i<=12;i++){float angle=i*Mathf.PI/6;mesh.AddVert(p+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius,edge,Vector2.zero);if(i>0)mesh.AddTriangle(start,start+i,start+i+1);}
 }
}
