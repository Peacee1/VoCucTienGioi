using UnityEngine;
[ExecuteAlways]
public sealed class MobilePortraitMotion : MonoBehaviour
{
 public float floatHeight=4f,floatSpeed=1.5f,ringSpeed=5f;
 [Header("Gentle 3D wing flap")] public float wingFlapDegrees=16f,wingFlapPeriod=2.4f;
 RectTransform[] parts;Vector2[] origins;Quaternion[] rotations;Vector3[] scales;double started;
 RectTransform rider, mount;
 Vector2 seatOffset;
 internal void FollowRider(RectTransform riderRect, RectTransform mountRect)
 {
  rider=riderRect;
  mount=mountRect;
  seatOffset=mount.anchoredPosition-rider.anchoredPosition;
 }
 void LateUpdate()
 {
  if(Application.isPlaying && mount && rider && mount.gameObject.activeSelf)
   mount.anchoredPosition=rider.anchoredPosition+seatOffset;
 }
 void OnEnable(){Cache();}
 void Cache(){var list=new System.Collections.Generic.List<RectTransform>();foreach(Transform child in transform)if(child.name=="Body"||child.name.StartsWith("Wing ")||child.name=="Equipped Title"||child.name.StartsWith("Law Ring "))list.Add((RectTransform)child);parts=list.ToArray();origins=new Vector2[parts.Length];rotations=new Quaternion[parts.Length];scales=new Vector3[parts.Length];for(int i=0;i<parts.Length;i++){origins[i]=parts[i].anchoredPosition;rotations[i]=parts[i].localRotation;scales[i]=parts[i].localScale;}started=Time.realtimeSinceStartupAsDouble;}
 void Update(){if(parts==null)Cache();if(!Application.isPlaying)return;float t=(float)(Time.realtimeSinceStartupAsDouble-started);for(int i=0;i<parts.Length;i++){if(!parts[i])continue;parts[i].anchoredPosition=origins[i]+Vector2.up*(Mathf.Sin(t*floatSpeed)*floatHeight);if(parts[i].name.StartsWith("Wing ")){float flap=MobileWorldWingRig.UiFlapAngle(t,0,wingFlapDegrees,wingFlapPeriod);float side=parts[i].name=="Wing Left"?1:-1;parts[i].localScale=scales[i];parts[i].localRotation=rotations[i]*Quaternion.Euler(0,side*flap,0);}if(parts[i].name.StartsWith("Law Ring "))parts[i].localRotation=rotations[i]*Quaternion.Euler(0,0,t*ringSpeed*(i%2==0?1:-1));}}
 void OnDisable(){if(parts==null)return;for(int i=0;i<parts.Length;i++)if(parts[i]){parts[i].anchoredPosition=origins[i];parts[i].localRotation=rotations[i];parts[i].localScale=scales[i];}}
}
