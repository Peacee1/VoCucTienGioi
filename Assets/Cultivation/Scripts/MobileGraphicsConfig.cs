using System;
using UnityEngine;
using UnityEngine.Rendering;

[CreateAssetMenu(fileName="MobileGraphicsConfig",menuName="Tu Tien Online/Mobile/Cấu hình đồ họa")]
public sealed class MobileGraphicsConfig : ScriptableObject
{
    [Serializable] public sealed class Preset
    {
        public string qualityLevel;
        public RenderPipelineAsset pipeline;
        [Range(15,120)] public int targetFrameRate=60;
        [Range(0,8)] public int spiritStreams=8;
        [Range(0,2)] public int ambientDetail=2;
        [Range(3,16)] public int expeditionSkills=9;
        [Range(4,24)] public int damageLabels=16;
        [Range(3,12)] public int coinPickups=8;
        [Range(1,12)] public int impactSparks=12;
        [Range(1,6)] public int pickupCoins=6;
    }
    [Header("Thấp / Trung / Cao — mở pipeline tương ứng để chỉnh Render Scale")]
    public Preset low=new Preset{qualityLevel="Mobile Low",targetFrameRate=30,spiritStreams=4,ambientDetail=0,expeditionSkills=4,damageLabels=8,coinPickups=3,impactSparks=4,pickupCoins=2};
    public Preset medium=new Preset{qualityLevel="Mobile Medium",targetFrameRate=60,spiritStreams=6,ambientDetail=1,expeditionSkills=6,damageLabels=12,coinPickups=5,impactSparks=8,pickupCoins=4};
    public Preset high=new Preset{qualityLevel="Mobile High",targetFrameRate=60,spiritStreams=8,ambientDetail=2};
    public Preset Get(int level)=>level<=0?low:level==1?medium:high;
}
