using UnityEngine;
using UnityEngine.UI;
public sealed class MobileCrystalArrayFx:RawImage
{
 RawImage[] sockets;
 protected override void OnEnable(){base.OnEnable();material=null;raycastTarget=false;sockets=new RawImage[6];for(int i=0;i<6;i++){sockets[i]=transform.parent.Find("Socket "+i+"/Icon").GetComponent<RawImage>();}}
 void Update(){float t=Time.unscaledTime;for(int i=0;i<6;i++){float v=1+.10f*Mathf.Sin((t+i)*Mathf.PI*2/3.8f);sockets[i].color=new Color(v,v,v,1);}SetVerticesDirty();}
 protected override void OnPopulateMesh(VertexHelper mesh){mesh.Clear();var r=rectTransform.rect;float t=Time.unscaledTime;for(int i=0;i<28;i++){float cycle=(Mathf.Sin(t*Mathf.PI/(5+i%7)+i*.73f)+1)*.5f;Vector2 p=new Vector2(r.xMin+r.width*(.07f+Mathf.Repeat(i*.3773f,.86f)),r.yMin+r.height*(.05f+Mathf.Repeat(i*.2341f,.88f)));p+=new Vector2((i%2==0?1:-1)*(8+i%17)*cycle,(12+i%24)*cycle);Color c=i%3==0?new Color(1,.89f,.63f):new Color(.70f,1,.9f);c.a=.2f+.65f*Mathf.Sin(cycle*Mathf.PI);Disc(mesh,p,(2+i%3)*1.8f,c*.6f);Disc(mesh,p,(2+i%3)*.55f,c);}}
 static void Disc(VertexHelper m,Vector2 p,float radius,Color c){int start=m.currentVertCount;m.AddVert(p,c,Vector2.zero);c.a=0;for(int n=0;n<=12;n++){float a=n*Mathf.PI/6;m.AddVert(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,c,Vector2.zero);if(n>0)m.AddTriangle(start,start+n,start+n+1);}}
}
