using UnityEngine;
using UnityEngine.UI;
// Three individually shaped ribbons, not a rotating sheet of artwork.
public sealed class MobileCrystalQiRibbon:RawImage {
 protected override void OnEnable(){base.OnEnable();material=null;texture=null;raycastTarget=false;}
 void Update(){SetVerticesDirty();}
 Vector2 Flow(float angle,float t,int stream){var r=rectTransform.rect;float wave=Mathf.Sin(angle*3+t*.65f+stream)*.025f+Mathf.Sin(angle*5-t*.43f)*.012f;return r.center+new Vector2(Mathf.Cos(angle)*r.width*(.445f+wave),Mathf.Sin(angle)*r.height*(.435f+wave));}
 protected override void OnPopulateMesh(VertexHelper mesh){mesh.Clear();float t=Time.unscaledTime;for(int stream=0;stream<3;stream++){float age=Mathf.Repeat(t/(8+stream*1.7f)+stream*.337f,1);float envelope=Mathf.SmoothStep(0,1,age/.14f)*(1-Mathf.SmoothStep(0,1,(age-.73f)/.27f));float direction=stream==1?-1:1;float head=direction*t*(.30f+stream*.037f)+stream*2.1f;const int steps=64;
 for(int n=0;n<steps;n++){float u=n/(float)steps,v=(n+1f)/steps;float a=head-direction*u*1.65f,b=head-direction*v*1.65f;Vector2 p=Flow(a,t,stream),q=Flow(b,t,stream);Vector2 tangent=(q-p).normalized,normal=new Vector2(-tangent.y,tangent.x);float strength=Mathf.Sin(u*Mathf.PI)*Mathf.Pow(1-u,.65f)*envelope;float next=Mathf.Sin(v*Mathf.PI)*Mathf.Pow(1-v,.65f)*envelope;float width=(1.3f+2.8f*Mathf.Sin(u*Mathf.PI))*(.8f+.2f*Mathf.Sin(a*4+t));
 Strip(mesh,p,q,normal,width*2,width*2,new Color(.35f,.85f,1,.055f*strength),new Color(.35f,.85f,1,.055f*next));
 Strip(mesh,p,q,normal,width*.55f,width*.55f,new Color(.62f,.97f,1,.34f*strength),new Color(.62f,.97f,1,.34f*next));
 }
 }}
 static void Strip(VertexHelper m,Vector2 p,Vector2 q,Vector2 normal,float w,float w2,Color c,Color d){int start=m.currentVertCount;Color edge=c;edge.a=0;Color end=d;end.a=0;float[] cross={-1,0,1};for(int k=0;k<3;k++){m.AddVert(p+normal*(cross[k]*w),k==1?c:edge,Vector2.zero);m.AddVert(q+normal*(cross[k]*w2),k==1?d:end,Vector2.zero);}for(int k=0;k<2;k++){int j=start+k*2;m.AddTriangle(j,j+1,j+2);m.AddTriangle(j+2,j+1,j+3);}}
}
