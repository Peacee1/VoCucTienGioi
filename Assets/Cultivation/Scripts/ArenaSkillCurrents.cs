using UnityEngine;
using UnityEngine.UI;

// The live duel's five energy ribbons, projected onto the mobile combat canvas.
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class ArenaSkillCurrents : MaskableGraphic
{
    const int Segments=30;
    sealed class Strand {
        public bool enabled;
        public Color startColor,endColor;
        public float widthMultiplier;
        public readonly Vector3[] points=new Vector3[Segments];
    }
    readonly Strand[] strands={new(),new(),new(),new(),new()};
    readonly Vector3[] points=new Vector3[Segments];
    public float Unit {get;set;}
    static Vector2 Project(Vector3 p)=>new Vector2(p.x,p.y+.38f*p.z);
    protected override void OnPopulateMesh(VertexHelper mesh){
        mesh.Clear();
        foreach(var strand in strands){
            if(!strand.enabled)continue;
            for(int i=0;i<Segments;i++){
                float t=i/(Segments-1f);
                Vector2 point=Project(strand.points[i])*Unit;
                Vector2 tangent=Project(strand.points[Mathf.Min(i+1,Segments-1)]-strand.points[Mathf.Max(0,i-1)]).normalized;
                Vector2 edge=Vector2.Perpendicular(tangent)*(Unit*strand.widthMultiplier*.5f*Mathf.Sin(t*Mathf.PI));
                Color tint=Color.Lerp(strand.startColor,strand.endColor,t);
                int index=mesh.currentVertCount;
                mesh.AddVert(point-edge,tint,Vector2.zero);
                mesh.AddVert(point+edge,tint,Vector2.zero);
                if(i==0)continue;
                mesh.AddTriangle(index-2,index-1,index);
                mesh.AddTriangle(index,index-1,index+1);
            }
        }
    }
    public void Flow(Vector3 tail,Vector3 tip,float time,float radius,bool fire,float opacity,bool converge=false){
        SetVerticesDirty();
        Vector3 axis=(tip-tail).normalized;
        Vector3 second=Vector3.Cross(axis,Vector3.forward).normalized;
        Vector3 third=Vector3.Cross(axis,second);
        for(int n=0;n<strands.Length;n++){
            var line=strands[n];
            line.enabled=opacity>.01f;
            if(!line.enabled)continue;
            Color color=fire?Color.Lerp(new Color(1,.16f,.035f),new Color(1,.85f,.24f),n*.2f)
                            :Color.Lerp(new Color(.20f,.91f,.78f),new Color(.87f,1,.94f),n*.2f);
            color.a=opacity;
            line.startColor=line.endColor=color;
            line.widthMultiplier=fire?.17f:.24f;
            for(int j=0;j<Segments;j++){
                float u=j/(float)(Segments-1);
                float angle=u*(fire?4:6.4f)+n*2*Mathf.PI/strands.Length-time*(fire?5:7);
                float spread=radius*(converge?1-u:fire?Mathf.Lerp(.25f,1,u):(.68f+.32f*Mathf.Sin(u*Mathf.PI)));
                points[j]=Vector3.Lerp(tail,tip,u)+spread*(second*Mathf.Cos(angle)+third*Mathf.Sin(angle));
            }
            System.Array.Copy(points,line.points,Segments);
        }
    }

    public void GatherViolet(Vector3 center,float phase){
        SetVerticesDirty();
        for(int n=0;n<strands.Length;n++){
            var line=strands[n];
            float head=Mathf.Clamp01(phase*1.65f-n*.055f);
            float tail=Mathf.Clamp01((phase-.37f)*1.72f-n*.03f);
            line.enabled=head>tail;
            if(!line.enabled)continue;
            line.startColor=new Color(.53f,.17f,1,.66f);
            line.endColor=new Color(.95f,.79f,1,1);
            line.widthMultiplier=.18f;
            for(int j=0;j<Segments;j++){
                float u=Mathf.Lerp(tail,head,j/(float)(Segments-1));
                float a=n*2*Mathf.PI/strands.Length+u*2.8f+phase*.42f;
                float radius=(1-u)*(2.7f+.35f*Mathf.Sin(n*2.4f));
                points[j]=center+radius*new Vector3(Mathf.Cos(a),Mathf.Sin(a)*.45f,Mathf.Sin(a))
                    +Vector3.up*((1-u)*Mathf.Sin(n*2f+u*3)*.85f);
            }
            System.Array.Copy(points,line.points,Segments);
        }
    }

    public void DrawPalm(Vector3 palm,float phase){
        SetVerticesDirty();
        float opacity=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.76f,1,phase));
        for(int n=0;n<strands.Length;n++){
            float finger=(n-2)*.43f;
            var line=strands[n];
            float head=Mathf.Clamp01(phase*1.65f-.045f*n);
            line.enabled=head>.01f && opacity>.001f;
            if(!line.enabled)continue;
            line.startColor=new Color(.63f,.018f,.08f,.65f*opacity);
            line.endColor=new Color(1,.22f,.27f,opacity);
            line.widthMultiplier=.15f;
            for(int j=0;j<Segments;j++){
                float u=head*j/(Segments-1);
                float spiral=n*1.257f+u*5.5f+phase;
                float coil=(1-u)*(1-u)*1.65f;
                float fan=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1,u));
                points[j]=palm+Vector3.right*(coil*Mathf.Cos(spiral)+finger*fan)
                    +Vector3.up*(coil*Mathf.Sin(spiral)-.68f+u*(1.61f-.4f*Mathf.Abs(finger)))
                    +Vector3.forward*(.35f*Mathf.Sin(spiral)*(1-u));
            }
            System.Array.Copy(points,line.points,Segments);
        }
    }

    public void PalmTrail(Vector3 origin,Vector3 target,float drop){
        // A single tapered streak follows the most recent portion of the palm's cubic descent.
        for(int n=1;n<strands.Length;n++)strands[n].enabled=false;
        var trail=strands[0];
        trail.enabled=drop>.01f;
        trail.widthMultiplier=.32f;
        trail.startColor=new Color(.68f,.015f,.045f,0);
        trail.endColor=new Color(1,.09f,.12f,.92f);
        float tail=Mathf.Max(0,drop-.32f);
        for(int j=0;j<Segments;j++){
            float sample=Mathf.Lerp(tail,drop,j/(Segments-1f));
            points[j]=Vector3.Lerp(origin,target,sample*sample*sample);
        }
        System.Array.Copy(points,trail.points,Segments);
        SetVerticesDirty();
    }

    public void Blast(Vector3 center,float age,bool violet=false,bool blood=false){
        SetVerticesDirty();
        float u=Mathf.Clamp01(age/(violet?1.1f:.55f));
        for(int n=0;n<strands.Length;n++){
            var line=strands[n];line.enabled=u<1;
            Color c=blood?Color.Lerp(new Color(1,.32f,.30f),new Color(.68f,.015f,.07f),u)
                :violet?Color.Lerp(new Color(1,.84f,1),new Color(.53f,.19f,1),u)
                :Color.Lerp(new Color(1,.85f,.21f),new Color(1,.23f,.025f),u);
            c.a=1-u;
            line.widthMultiplier=.2f*(1-u);line.startColor=line.endColor=c;
            for(int j=0;j<Segments;j++){
                float k=j/(float)(Segments-1),a=(n+k*.96f)*2*Mathf.PI/strands.Length;
                points[j]=center+new Vector3(Mathf.Cos(a),.16f*Mathf.Sin(3*a)+u*.23f,Mathf.Sin(a))*(.45f+(violet?3.5f:2f)*u);
            }
            System.Array.Copy(points,line.points,Segments);
        }
    }
    public void Hide(){foreach(var line in strands)line.enabled=false;SetVerticesDirty();}
    public void ImpactSpray(Vector3 center,Vector3 axis,float age,Color tint,float radius){
        SetVerticesDirty();
        float phase=Mathf.Clamp01(age/.58f);
        
        for(int n=0;n<strands.Length;n++){
            var line=strands[n];
            line.enabled=phase<1;
            if(!line.enabled)continue;
            float angle=n*2.4f+.35f;
            Vector3 outward=(Vector3.right*Mathf.Cos(angle)+Vector3.up*Mathf.Sin(angle)+axis*.55f).normalized;
            line.startColor=new Color(tint.r,tint.g,tint.b,(1-phase)*.7f);
            line.endColor=Color.Lerp(line.startColor,new Color(1,1,1,1-phase),.55f);
            line.widthMultiplier=.22f*(1-phase);
            for(int j=0;j<Segments;j++){
                float u=Mathf.Lerp(Mathf.Max(0,phase-.32f),phase,j/(Segments-1f));
                points[j]=center+outward*(radius*(1-(1-u)*(1-u)))+Vector3.up*(radius*(.38f*u-.7f*u*u));
            }
            System.Array.Copy(points,line.points,Segments);
        }
    }
}
