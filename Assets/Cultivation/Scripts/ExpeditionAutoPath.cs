using System;
using System.Collections.Generic;
using UnityEngine;

// Ground-plane A* for the maps whose walkable area contains holes.
// The grid is lazy: only terrain edges visited by a search are sampled.
internal sealed class ExpeditionAutoPath
{
    const int Step = 5;
    const int Side = 103; // -255..255 horizontally and 0..510 vertically
    const int Count = Side * Side;
    static readonly int[] DX = {1,1,0,-1,-1,-1,0,1};
    static readonly int[] DY = {0,1,1,1,0,-1,-1,-1};
    readonly Func<Vector2,float> clearance;
    readonly byte[] checkedEdges = new byte[Count], openEdges = new byte[Count];
    readonly float[] costs = new float[Count];
    readonly int[] parents = new int[Count], version = new int[Count];
    readonly SortedSet<(float score,int node)> frontier = new();
    readonly List<Vector2> route = new();
    Vector2 lastGoal, nextPoint, lastPosition, circleCenter;
    float lastRange, circleRadiusSquared;
    int search;
    double nextCheck;

    public ExpeditionAutoPath(Func<Vector2,float> clearance) { this.clearance = clearance; }

    static Vector2 Position(int index) => new Vector2(index%Side*Step-255, index/Side*Step);
    static bool InGrid(int x,int y) => x>=0 && x<Side && y>=0 && y<Side;
    bool Allowed(Vector2 p) => (p-circleCenter).sqrMagnitude <= circleRadiusSquared;

    bool CanWalk(Vector2 a,Vector2 b)
    {
        Vector2 delta=b-a;
        float length=delta.magnitude;
        float margin=Mathf.Clamp(clearance(a),1f,2f);
        if (clearance(b)<margin) return false;
        if (length<.01f) return true;
        Vector2 direction=delta/length;
        // The terrain mover also samples at intervals of at most one unit near a lip.
        for(float distance=0;distance<length;)
        {
            float inside=clearance(a+direction*distance);
            if(inside<margin) return false;
            distance+=Mathf.Clamp((inside-1f)*.5f,.45f,6f);
        }
        return true;
    }

    bool OpenEdge(int node,int neighbor,int dir)
    {
        int bit=1<<dir;
        if((checkedEdges[node]&bit)==0)
        {
            int reverse=1<<((dir+4)%8);
            checkedEdges[node]|=(byte)bit;
            checkedEdges[neighbor]|=(byte)reverse;
            if(CanWalk(Position(node),Position(neighbor)))
            {
                openEdges[node]|=(byte)bit;
                openEdges[neighbor]|=(byte)reverse;
            }
        }
        return (openEdges[node]&bit)!=0;
    }

    static Vector2 Approach(Vector2 from,Vector2 goal,float range)
        => Vector2.MoveTowards(goal,from,range);

    void Visit(int node,int parent,float cost,Vector2 goal,float range)
    {
        float estimate=Mathf.Max(0,Vector2.Distance(Position(node),goal)-range);
        if(version[node]==search)
        {
            if(cost>=costs[node]) return;
            frontier.Remove((costs[node]+estimate,node));
        }
        version[node]=search;
        costs[node]=cost;
        parents[node]=parent;
        frontier.Add((cost+estimate,node));
    }

    bool Plan(Vector2 start,Vector2 goal,float range)
    {
        route.Clear();
        Vector2 end=Approach(start,goal,range);
        if(Allowed(end) && CanWalk(start,end)) {route.Add(end);return true;}
        frontier.Clear();
        search++;
        int sx=Mathf.RoundToInt((start.x+255)/Step), sy=Mathf.RoundToInt(start.y/Step);
        for(int dy=-1;dy<=1;dy++)
        for(int dx=-1;dx<=1;dx++)
        {
            int x=sx+dx,y=sy+dy;
            if(!InGrid(x,y)) continue;
            int node=y*Side+x;
            Vector2 p=Position(node);
            if(Allowed(p) && CanWalk(start,p)) Visit(node,-1,Vector2.Distance(start,p),goal,range);
        }
        while(frontier.Count>0)
        {
            var current=frontier.Min;
            frontier.Remove(current);
            int node=current.node;
            Vector2 p=Position(node);
            if(Vector2.Distance(p,goal)<=range+Step*2)
            {
                end=Approach(p,goal,range);
                if(Allowed(end) && CanWalk(p,end))
                {
                    route.Add(end);
                    for(int n=node;n>=0;n=parents[n]) route.Add(Position(n));
                    return true; // Reverse order: the last point is the next waypoint.
                }
            }
            for(int d=0;d<8;d++)
            {
                int x=node%Side+DX[d],y=node/Side+DY[d];
                if(!InGrid(x,y)) continue;
                int next=y*Side+x;
                if(!Allowed(Position(next)) || !OpenEdge(node,next,d)) continue;
                Visit(next,node,costs[node]+(d%2==0?Step:Step*1.41421356f),goal,range);
            }
        }
        return false;
    }

    public bool Direction(Vector2 start,Vector2 goal,float range,Vector2 center,float radiusSquared,double now,out Vector2 direction)
    {
        direction=Vector2.zero;
        bool changed=(goal-lastGoal).sqrMagnitude>1 || (start-lastPosition).sqrMagnitude>9
            || range!=lastRange || center!=circleCenter || radiusSquared!=circleRadiusSquared;
        lastPosition=start;
        circleCenter=center;
        circleRadiusSquared=radiusSquared;
        if(changed || route.Count==0 || (now>=nextCheck && !CanWalk(start,nextPoint)))
        {
            lastGoal=goal;
            lastRange=range;
            if(!Plan(start,goal,range)) return false;
            nextCheck=0;
        }
        if(now>=nextCheck || (nextPoint-start).sqrMagnitude<.64f)
        {
            while(route.Count>1 && (route[route.Count-1]-start).sqrMagnitude<1f) route.RemoveAt(route.Count-1);
            // Skip intermediate grid corners only when the whole shortcut is on ground.
            int last=route.Count-1;
            for(int i=Mathf.Max(0,last-5);i<last;i++)
                if(CanWalk(start,route[i])) {route.RemoveRange(i+1,last-i);break;}
            nextPoint=route[route.Count-1];
            nextCheck=now+.3;
        }
        direction=(nextPoint-start).normalized;
        return true;
    }
}
