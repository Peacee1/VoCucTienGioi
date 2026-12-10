using System;
using System.Collections.Generic;

// Equipment values are shared with SectWebsite/equipment_stats.py.
public static class CultivationEquipment
{
    private static readonly double[][] GemValues={
        new double[]{10,30,90,.01,.015,.022,.032,.045,.06,.08},
        new double[]{120,360,1080,.01,.015,.022,.032,.045,.06,.08},
        new double[]{.1,.2,.3,.005,.007,.01,.014,.018,.024,.03},
        new double[]{.5,1,1.5,.02,.03,.04,.055,.07,.085,.1},
        new double[]{.1,.2,.3,.003,.005,.007,.009,.012,.016,.02},
        new double[]{.1,.2,.3,.005,.007,.01,.014,.018,.024,.03}};
    private static double GemBonus(DiscipleState s,int kind,bool flat=false)
    {
        int tier=s.gemEquipped!=null&&kind<s.gemEquipped.Length?s.gemEquipped[kind]:0;
        if(tier<1||tier>10)return 0;
        if(kind<2&&flat!=(tier<=3))return 0;
        double value=GemValues[kind][tier-1]*2;
        return kind>=2&&tier<=3?value/100:value;
    }
    private static readonly double[] ArmorBase={0,10,30,90,11,16,23,32,44,60,80};
    private static readonly double[] ArmorAtk={0,.1,.1,.2,.6,1};
    private static readonly double[] ArmorHp={.7,1,.8,.5,.2,0};
    public static double ArmorBonus(DiscipleState s,bool health,bool flat=false)
    {
        double value=GemBonus(s,health?1:0,flat);
        for(int i=0;i<6;i++){
            int tier=s.armorEquipped!=null&&i<s.armorEquipped.Length?s.armorEquipped[i]:0;
            int index=i*10+tier-1;
            if(tier<1||tier>10||s.armorInventory==null||index>=s.armorInventory.Length||s.armorInventory[index]<=0)continue;
            if(flat ? tier>3 : tier<=3)continue;
            double enhancement=1+.1*(s.armorEnhancements!=null&&i<s.armorEnhancements.Length?Math.Max(0,s.armorEnhancements[i]):0);
            if(tier==10)
            {
                int stars=s.armor10Stars!=null&&i<s.armor10Stars.Length?s.armor10Stars[i]:i==5?s.weapon10Stars:1;
                enhancement*=1+.1*(Math.Clamp(stars,1,10)-1);
            }
            value+=enhancement*ArmorBase[tier]*(health?ArmorHp[i]:ArmorAtk[i])*(flat?(health?12:1):.01);
        }
        return value;
    }
    private static readonly int[] AttackBonuses = {3,0,2,3,0,2,0,3,0,0,3,0,0,3,0,3};
    private static readonly int[] HealthBonuses = {3,3,0,0,4,0,3,0,4,0,0,3,3,0,2,0};
    public static int RelicStars(DiscipleState s, int i)
    {
        int count = s.arenaRelics != null && i < s.arenaRelics.Length ? Math.Clamp(s.arenaRelics[i],0,5) : 0;
        return Math.Max(count, s.relicStyles != null && Array.IndexOf(s.relicStyles,i)>=0 ? 1 : 0);
    }
    private static double RelicValue(DiscipleState s, int kind)
    {
        double value=0;var seen=new HashSet<int>();
        if(s.relicStyles==null)return 0;
        for(int n=0;n<Math.Min(4,s.relicStyles.Length);n++)
        {
            int i=s.relicStyles[n];if(i<0||i>=30||!seen.Add(i))continue;
            int rank=(i*17+11)%30,total=6+rank,atk=2+(i*7)%(total-3),stars=RelicStars(s,i);
            int perStar=kind==0?atk:kind==1?total-atk:rank<24?0:
                kind==2?(rank>=28?4:2):kind==3?(rank>=28?15:8):(rank>=28?3:1);
            value+=perStar*stars*.01;
        }
        return value;
    }
    public static double AttackBonus(DiscipleState s){double x=RelicValue(s,0)+ArmorBonus(s,false);for(int i=0;i<16;i++)x+=s.ExtraMountStars(i)*AttackBonuses[i]*.01;return x;}
    public static double HealthBonus(DiscipleState s){double x=RelicValue(s,1)+ArmorBonus(s,true);for(int i=0;i<16;i++)x+=s.ExtraMountStars(i)*HealthBonuses[i]*.01;return x;}
    public static double CriticalChance(DiscipleState s)=>Math.Min(.8,RelicValue(s,2)+GemBonus(s,2)+s.EquippedOutfitBonus.crit*.01);
    public static double CriticalMultiplier(DiscipleState s)=>1.5+RelicValue(s,3)+GemBonus(s,3)+(s.HasArenaChampionTitle?.05:0)+s.EquippedOutfitBonus.critDamage*.01;
    public static double Reduction(DiscipleState s)=>1-(1-Math.Min(.8,GemBonus(s,4)+RelicValue(s,4)+.02*s.ExtraMountStars(1)+(s.position==SectPosition.SectMaster?.05:0)))*(1-s.EquippedOutfitBonus.reduction*.01);
    public static double SkillReduction(DiscipleState s)=>.02*s.ExtraMountStars(5);
    public static double SpeedBonus(DiscipleState s)=>GemBonus(s,5)+.02*(s.ExtraMountStars(2)+s.ExtraMountStars(9))+.01*s.ExtraMountStars(13);
    public static double UltimateBonus(DiscipleState s)=>.03*s.ExtraMountStars(3)+(s.HasBeastChampionTitle?.05:0)+s.EquippedOutfitBonus.ultimate*.01;
    public static double SplashBonus(DiscipleState s)=>.02*(s.ExtraMountStars(9)+s.ExtraMountStars(14));
    public static double OpeningShield(DiscipleState s)=>.02*s.ExtraMountStars(4)+s.EquippedOutfitBonus.shield*.01;
    public static double EmergencyShield(DiscipleState s)=>.02*s.ExtraMountStars(8);
    public static double HealingMultiplier(DiscipleState s)=>1+.02*s.ExtraMountStars(12);
    public static double EffectiveAttack(DiscipleState s,double attack)=>attack*(1+SpeedBonus(s))*(1+CriticalChance(s)*(CriticalMultiplier(s)-1))*(1+s.EquippedOutfitBonus.ultimate*.005)/(1-s.EquippedOutfitBonus.cooldownReduction*.005);
    public static double EffectiveHealth(DiscipleState s,double health)=>health*(1+OpeningShield(s))/((1-Reduction(s))*(1-s.EquippedOutfitBonus.criticalReduction*.0015));
    public sealed class Effects
    {
        public double shield,criticalProgress,nextHeal;
        public bool emergencyUsed;
        public void Reset(DiscipleState s,double health,double now){shield=health*OpeningShield(s);criticalProgress=0;nextHeal=now+10;emergencyUsed=false;}
    }
    public static void Heal(DiscipleState s,ref double hp,double maxHp,double fraction)
    {if(hp>0)hp=Math.Min(maxHp,hp+maxHp*fraction*HealingMultiplier(s));}
    public static void Tick(DiscipleState s,Effects fx,ref double hp,double maxHp,double now)
    {
        if(hp<=0)return;
        while(now>=fx.nextHeal){Heal(s,ref hp,maxHp,.01*s.ExtraMountStars(6));fx.nextHeal+=10;}
    }
    public static double Outgoing(DiscipleState s,Effects fx,double raw,bool skill,double targetHealthRatio)
    {
        double bonus=skill?UltimateBonus(s):.02*s.ExtraMountStars(7)+
            (targetHealthRatio>.5?.02*s.ExtraMountStars(10):0)+(targetHealthRatio<.3?.02*s.ExtraMountStars(15):0);
        double damage=raw*(1+bonus);
        fx.criticalProgress+=CriticalChance(s);
        if(fx.criticalProgress>=1-1e-10){fx.criticalProgress-=1;damage*=CriticalMultiplier(s);}
        return damage;
    }
    public static double Receive(DiscipleState s,Effects fx,ref double hp,double maxHp,double raw,bool skill)
    {
        if(hp<=0)return 0;
        double damage=raw*(1-Math.Min(.9,Reduction(s)+(skill?SkillReduction(s):0)));
        double previous=hp,blocked=Math.Min(fx.shield,damage);fx.shield-=blocked;damage-=blocked;
        hp=Math.Max(0,hp-damage);
        if(hp>0&&hp<maxHp*.3&&!fx.emergencyUsed){fx.emergencyUsed=true;fx.shield+=maxHp*EmergencyShield(s);}
        return previous-hp;
    }
    public static void AfterUltimate(DiscipleState s,ref double hp,double maxHp)=>Heal(s,ref hp,maxHp,.01*s.ExtraMountStars(11));
}
