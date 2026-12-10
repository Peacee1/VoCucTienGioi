using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Matches website title sprites, burst timing, petals and roar shockwaves.
public class CultivationTitleFx : MonoBehaviour
{
    string title;
    RawImage badge;
    readonly List<RawImage> effects=new List<RawImage>();
    readonly Vector2[] starts=new Vector2[18];
    readonly Vector2[] travel=new Vector2[18];
    readonly float[] duration=new float[18],born=new float[18],spin=new float[18];
    float nextBurst,burst;
    int count;
    static readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
    static Texture2D Load(string name){if(!textures.TryGetValue(name,out var t)){t=GameResources.Load<Texture2D>("Shared/Cultivation/"+name);textures[name]=t;}return t;}
    RawImage Add(string asset)
    {
        var im=new GameObject(asset,typeof(RawImage)).GetComponent<RawImage>();im.transform.SetParent(transform,false);im.texture=Load(asset);im.raycastTarget=false;effects.Add(im);return im;
    }
    public void SetTitle(string id)
    {
        if(title==id)return;
        title=id;badge=GetComponent<RawImage>();
        foreach(var fx in effects)if(fx)Destroy(fx.gameObject);effects.Clear();
        string art=id=="dia-mach-chi-ton"?"Title-DiaMachChiTon":id=="thien-duyen-hoi-tu"?"Title-ThienDuyenHoiTu":id=="loi-dai-vo-song"?"Title-LoiDaiVoSong":id=="kim-duyen-chi-ton"?"Title-KimDuyenChiTon":"Title-VanThuChiTon";
        badge.texture=Load(art);if(badge.texture)badge.rectTransform.sizeDelta=new Vector2(230,230f*badge.texture.height/badge.texture.width);
        badge.transform.localScale=Vector3.one;nextBurst=0;
        if(id=="thien-duyen-hoi-tu")for(int i=0;i<18;i++){Add("Peach-Petal");ResetPetal(i);born[i]-=UnityEngine.Random.Range(0,duration[i]);}
        else if(id=="loi-dai-vo-song")for(int i=0;i<5;i++)Add("Title-Violet-Lightning");
        else if(id=="van-thu-chi-ton"){for(int i=0;i<2;i++)Add("Title-Beast-Mist");for(int i=0;i<6;i++)Add("Title-Beast-Shockwave");}
    }
    void ResetPetal(int i)
    {
        float size=UnityEngine.Random.Range(4.5f,9.5f);effects[i].rectTransform.sizeDelta=new Vector2(size,size);
        starts[i]=new Vector2(UnityEngine.Random.Range(-150,150),40);travel[i]=new Vector2(UnityEngine.Random.Range(20,75),-UnityEngine.Random.Range(60,110));duration[i]=UnityEngine.Random.Range(4,8);born[i]=Time.unscaledTime;spin[i]=UnityEngine.Random.Range(240,960)*(UnityEngine.Random.value<.5?-1:1);
    }
    void OnDisable(){foreach(var fx in effects)if(fx)fx.gameObject.SetActive(false);}
    void Update()
    {
        if(!badge)return;foreach(var fx in effects)fx.gameObject.SetActive(true);
        float now=Time.unscaledTime;
        badge.rectTransform.anchoredPosition=new Vector2(0,54);
        badge.transform.localRotation=Quaternion.identity;badge.transform.localScale=Vector3.one;
        if(title=="thien-duyen-hoi-tu")
        {
            for(int i=0;i<effects.Count;i++){
                float t=(now-born[i])/duration[i];if(t>=1){ResetPetal(i);t=0;}
                var fx=effects[i];fx.rectTransform.anchoredPosition=starts[i]+travel[i]*t+new Vector2(Mathf.Sin(t*Mathf.PI*4)*12,0);
                fx.rectTransform.localRotation=Quaternion.Euler(0,0,spin[i]*t);fx.rectTransform.localScale=new Vector3(.35f+.65f*Mathf.Abs(Mathf.Cos(t*6)),1,1);fx.color=new Color(1,1,1,Mathf.Clamp01(Mathf.Min(t*12,(1-t)*6)));
            }return;
        }
        if(title=="loi-dai-vo-song")
        {
            if(now>=nextBurst){burst=now;count=UnityEngine.Random.Range(1,6);nextBurst=now+3.4f;foreach(var fx in effects){float a=UnityEngine.Random.Range(0,Mathf.PI*2);fx.rectTransform.anchoredPosition=new Vector2(104*Mathf.Cos(a),26*Mathf.Sin(a));}}
            for(int i=0;i<effects.Count;i++){float t=(now-burst-i*.13f)/.44f;var fx=effects[i];fx.rectTransform.sizeDelta=new Vector2(54,29);fx.uvRect=new Rect(0,0,1,1);fx.color=new Color(1,1,1,i>=count||t<0||t>1?0:t<.65f?1:1-(t-.65f)/.35f);}
            return;
        }
        if(title=="kim-duyen-chi-ton")return;
        float phase=now%4;
        if(phase<.85f){float fade=1-phase/.85f;badge.rectTransform.anchoredPosition+=new Vector2(Mathf.Sin(phase*75)*1,Mathf.Cos(phase*75)*.5f)*fade;badge.transform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(phase*75)*.2f*fade);}
        for(int i=0;i<2;i++){
            var fx=effects[i];float t=(now-i*2.5f)*Mathf.PI*2/5;fx.rectTransform.sizeDelta=badge.rectTransform.sizeDelta*1.06f;fx.rectTransform.anchoredPosition=new Vector2(Mathf.Sin(t)*4,Mathf.Sin(t)*2);fx.rectTransform.localRotation=Quaternion.Euler(0,0,i*180);fx.color=new Color(1,1,1,.15f+.25f*(.5f+.5f*Mathf.Sin(t)));
        }
        for(int i=0;i<6;i++){
            float t=(phase-.15f-(i%3)*.18f)/1.3f;var fx=effects[i+2];float scale=Mathf.Lerp(.15f,2.7f,1-Mathf.Pow(1-Mathf.Clamp01(t),2));fx.rectTransform.anchoredPosition=new Vector2(i<3?-85:85,0);fx.rectTransform.sizeDelta=new Vector2(69,62)*scale;fx.color=new Color(1,1,1,t<0||t>1?0:Mathf.Clamp01(Mathf.Min(t/.12f,(1-t)/.4f))*.95f);
        }
    }
}
