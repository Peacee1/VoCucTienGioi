using System;
using System.Collections.Generic;
using System.Linq;

public static class CultivationHuntRules
{
    public static bool Eligible(DiscipleState s)=>s!=null&&!s.IsSimulation&&s.realm>=0&&!string.IsNullOrWhiteSpace(s.userId);
    public static readonly int[] RealmPoints={10,30,90,270,810,2430,7290};
    public static int Points(int realm,bool king)=>RealmPoints[Math.Clamp(realm-4,0,RealmPoints.Length-1)]*(king?5:1);
    public static Dictionary<string,long> DividePoints(int points,IReadOnlyDictionary<string,double> damage)
    {
        var entries=damage.Where(p=>p.Value>0).OrderBy(p=>p.Key,StringComparer.Ordinal).ToArray();
        double total=entries.Sum(p=>p.Value);var result=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
        if(total<=0)return result;
        long used=0;
        foreach(var entry in entries){long amount=(long)Math.Floor(points*entry.Value/total);result[entry.Key]=amount;used+=amount;}
        foreach(var entry in entries.OrderByDescending(p=>points*p.Value/total-Math.Floor(points*p.Value/total)).ThenBy(p=>p.Key,StringComparer.Ordinal))
        {if(used>=points)break;result[entry.Key]++;used++;}
        return result;
    }
}
