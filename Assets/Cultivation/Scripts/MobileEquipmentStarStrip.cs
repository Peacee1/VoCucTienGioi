using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
[RequireComponent(typeof(Text))]
public sealed class MobileEquipmentStarStrip:BaseMeshEffect {
 protected override void OnEnable(){base.OnEnable();var label=GetComponent<Text>();label.supportRichText=true;label.horizontalOverflow=HorizontalWrapMode.Overflow;if(transform.parent&&transform.parent.name.StartsWith("Gear ")){var r=label.rectTransform;r.anchorMin=new Vector2(0,0);r.anchorMax=new Vector2(1,0);r.pivot=new Vector2(.5f,0);r.anchoredPosition=new Vector2(0,2);r.sizeDelta=new Vector2(0,13);label.alignment=TextAnchor.MiddleCenter;label.resizeTextForBestFit=false;}}
 public override void ModifyMesh(VertexHelper mesh){
  if(!IsActive()||mesh.currentVertCount==0)return;
  var vertices=new List<UIVertex>();mesh.GetUIVertexStream(vertices);
  var starts=new List<int>();var centers=new List<float>();float glyphWidth=0;
  for(int i=0;i+5<vertices.Count;i+=6){float lo=float.PositiveInfinity,hi=float.NegativeInfinity;for(int j=0;j<6;j++){lo=Mathf.Min(lo,vertices[i+j].position.x);hi=Mathf.Max(hi,vertices[i+j].position.x);}if(hi-lo<.01f)continue;starts.Add(i);centers.Add((lo+hi)*.5f);glyphWidth=Mathf.Max(glyphWidth,hi-lo);}
  if(starts.Count==0)return;var rect=((RectTransform)transform).rect;
  float step=starts.Count>1?Mathf.Max(0,rect.width-2-glyphWidth)/(starts.Count-1):0;float scale=1;
  for(int n=0;n<starts.Count;n++){int i=starts[n];float center=rect.center.x+(n-(starts.Count-1)*.5f)*step*scale;float bottom=float.PositiveInfinity;for(int j=0;j<6;j++)bottom=Mathf.Min(bottom,vertices[i+j].position.y);for(int j=0;j<6;j++){var v=vertices[i+j];v.position=new Vector3(center+(v.position.x-centers[n])*scale,bottom+(v.position.y-bottom)*scale,v.position.z);vertices[i+j]=v;}}
  mesh.Clear();mesh.AddUIVertexTriangleStream(vertices);
 }
}
