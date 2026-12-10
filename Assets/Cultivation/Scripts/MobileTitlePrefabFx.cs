using UnityEngine;
using UnityEngine.UI;
[ExecuteAlways]
public sealed class MobileTitlePrefabFx : MonoBehaviour
{
 public string titleId;
 public float speed=1f,opacity=.8f,shake=.6f;
 public RawImage badge;
 public RawImage[] effects;
 Vector2[] starts;float[] born,life,spin;Vector2 origin;
 void OnEnable(){origin=badge?badge.rectTransform.anchoredPosition:Vector2.zero;int n=effects?.Length??0;starts=new Vector2[n];born=new float[n];life=new float[n];spin=new float[n];for(int i=0;i<n;i++)Reset(i,true);}
 void Reset(int i,bool stagger){starts[i]=new Vector2(Random.Range(-125,125),Random.Range(30,52));life[i]=Random.Range(3.8f,6.8f);born[i]=(float)Time.realtimeSinceStartupAsDouble-(stagger?Random.Range(0,life[i]):0);spin[i]=Random.Range(-360,360);}
 void Update()
 {
  if(!badge||effects==null)return;
  float now=(float)Time.realtimeSinceStartupAsDouble*speed;badge.rectTransform.anchoredPosition=origin;
  for(int i=0;i<effects.Length;i++)
  {
   var fx=effects[i];if(!fx)continue;
   if(titleId=="thien-duyen-hoi-tu"){
    fx.rectTransform.sizeDelta=Vector2.one*11f;
    float t=((float)Time.realtimeSinceStartupAsDouble-born[i])/life[i];if(t>=1){Reset(i,false);t=0;}fx.rectTransform.anchoredPosition=starts[i]+new Vector2(45*t+Mathf.Sin(t*9+i)*12,-95*t);fx.rectTransform.localRotation=Quaternion.Euler(0,0,spin[i]*t);fx.rectTransform.localScale=new Vector3(.4f+.6f*Mathf.Abs(Mathf.Cos(t*6+i)),1,1);fx.color=new Color(1,1,1,opacity*Mathf.Clamp01(Mathf.Min(t*9,(1-t)*5)));
   }else if(titleId=="kim-duyen-chi-ton"){
    float cycle=Mathf.Repeat(now*.32f+i/(float)effects.Length,1);
    float t=Mathf.Clamp01(cycle/.74f);
    float side=i%2==0?-1:1;
    fx.rectTransform.anchoredPosition=origin+new Vector2(side*(92+i%3*13+12*t)+Mathf.Sin(t*6+i)*7,52-113*t*t);
    fx.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*6+i)*24);
    fx.color=new Color(1,1,1,opacity*Mathf.Clamp01(Mathf.Min(t*9,(1-t)*5)));
   }else if(titleId=="dia-mach-chi-ton"){
    float phase=Mathf.Repeat(now*.48f+i*.37f,1);
    float pulse=Mathf.Sin(phase*Mathf.PI);
    float side=i%2==0?-1:1;
    fx.rectTransform.anchoredPosition=origin+new Vector2(side*(104+8*phase),i<2?4+10*phase:-6+7*phase);
    fx.rectTransform.localScale=Vector3.one*(.65f+.7f*pulse);
    fx.color=new Color(.84f,.54f,1f,opacity*pulse*pulse);
   }else if(titleId=="van-thu-chi-ton"){
    float phase=Mathf.Repeat(now-i*.16f,4);float t=Mathf.Clamp01(phase/.9f);fx.rectTransform.localScale=Vector3.one*Mathf.Lerp(.5f,1.8f,t);fx.color=new Color(1,.78f,.42f,phase<.9f?(1-t)*opacity:0);if(phase<.5f)badge.rectTransform.anchoredPosition=origin+Random.insideUnitCircle*shake;
   }else{
    float phase=Mathf.Repeat(now+i*.19f,3.6f);bool flash=phase<.16f;fx.color=new Color(1,1,1,flash?opacity:0);if(!flash&&phase>.18f&&phase<.23f){fx.rectTransform.anchoredPosition=new Vector2(Random.Range(-105,105),Random.Range(-23,23));fx.rectTransform.localRotation=Quaternion.Euler(0,0,Random.Range(-30,30));}
   }
  }
 }
 void OnDisable(){if(badge)badge.rectTransform.anchoredPosition=origin;}
}
