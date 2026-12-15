using System;
using System.Collections.Generic;

// Reel parts are authored in millimetres, around their actual mechanical axes.
// The right palm is at rig.Origin. X runs to the tip, Y hangs below the blank,
// and the handle protrudes along Z. No frame or image contains a second crank.
internal static class FishingTackle3D {
    const double Rad=Math.PI/180.0;
    const int Carbon=0x293239,Graphite=0x424c54,Steel=0xadb7bd,Titanium=0x798690;
    const int Rubber=0x1d242a,Brass=0xae854a,Gold=0xe6bc72,Cork=0xc19460,Line=0x8c9b57;
    static readonly V3 X=new V3(1,0,0),Y=new V3(0,1,0),Z=new V3(0,0,1),O=new V3(0,0,0);
    static V3 P(float x,float y,float z){return new V3(x*.001f,y*.001f,z*.001f);}
    static readonly V3 SpinHub=P(14,87,0),IceHub=P(62,49,0),FlyHub=P(-81,61,0);
    static readonly V3 BailHinge=P(56,0,0);
    static readonly V3 SpinHandle=P(0,50,75),IceHandle=P(0,22,39),FlyHandle=P(0,31,42);

    // Reusable lathed sections with bevel-sensitive normals, and swept tubes for
    // the frame, bail wire and bent forged crank. Called only at mesh creation.
    sealed class Parts:List<Mesh3> {
        static int[] Join(int rings,int sides,bool rearPole,bool frontPole){
            var t=new List<int>((rings-1)*sides*6);
            for(int j=0;j<rings-1;j++)for(int i=0;i<sides;i++){
                int a=j*sides+i,b=j*sides+(i+1)%sides;
                if(j!=0||!rearPole){t.Add(a);t.Add(b);t.Add(a+sides);}
                if(j!=rings-2||!frontPole){t.Add(b);t.Add(b+sides);t.Add(a+sides);}
            }
            return t.ToArray();
        }
        public void Turn(V3 center,V3 axis,int sides,int color,float shine,byte finish,params float[] profile){
            int rows=profile.Length/2;
            V3 u=Math.Abs(axis.X)>.7f?Y:X,w=V3.Cross(axis,u);
            V3[] p=new V3[rows*sides],n=new V3[rows*sides];
            for(int i=0;i<sides;i++){
                double a=i*(Math.PI*2/sides);
                V3 radial=u*(float)Math.Cos(a)+w*(float)Math.Sin(a);
                for(int row=0;row<rows;row++){
                    int k=2*row,lo=Math.Max(k-2,0),hi=Math.Min(k+2,profile.Length-2);
                    int idx=row*sides+i;
                    p[idx]=center+axis*(profile[k]*.001f)+radial*(profile[k+1]*.001f);
                    float dx=profile[hi]-profile[lo],dr=profile[hi+1]-profile[lo+1];
                    n[idx]=(radial*dx-axis*dr).Unit;
                }
            }
            Add(new Mesh3(p,n,Join(rows,sides,profile[1]==0,profile[profile.Length-1]==0),color,shine,finish));
            if(finish==2)CorkPores(p,sides);
        }
        // Small irregular, recessed-looking grains adhere to the facets as
        // the grip rolls. This is repeatable and never consumes gameplay RNG.
        void CorkPores(V3[] wood,int sides){
            int rows=wood.Length/sides;
            int count=(int)((wood[(rows-1)*sides].X-wood[0].X)*390);
            var p=new V3[count*3];var n=new V3[p.Length];var t=new int[p.Length];
            for(int i=0;i<count;i++){
                int j=(i*17+2)%sides,k=(j+1)%sides;
                float x=wood[0].X+(wood[(rows-1)*sides].X-wood[0].X)*((i+.5f)/count);
                int row=0;
                while(row<rows-2&&wood[(row+1)*sides].X<x)row++;
                int a=j+row*sides,b=k+row*sides;
                float u=(x-wood[a].X)/(wood[a+sides].X-wood[a].X);
                V3 left=V3.Lerp(wood[a],wood[a+sides],u),right=V3.Lerp(wood[b],wood[b+sides],u);
                V3 across=(right-left).Unit,normal=V3.Cross(across,X).Unit;
                V3 c=V3.Lerp(left,right,.31f+.38f*((i*23)%37)/36f)+normal*.00020f;
                float r=.00068f+.00112f*(i%9)/8;
                p[3*i]=c-across*r-X*.00042f;
                p[3*i+1]=c+across*r-X*.00012f;
                p[3*i+2]=c+X*.00078f;
                for(int q=3*i;q<3*i+3;q++){n[q]=normal;t[q]=q;}
            }
            Add(new Mesh3(p,n,t,0x765030,.03f));
        }
        public void Bar(int sides,int color,float shine,float radius,params V3[] path){
            int rows=path.Length;
            V3[] p=new V3[rows*sides],n=new V3[rows*sides];
            V3 d=(path[1]-path[0]).Unit;
            V3 side=V3.Cross(d,Math.Abs(d.X)>.8f?Y:X).Unit;
            for(int row=0;row<rows;row++){
                V3 tangent=(path[Math.Min(row+1,rows-1)]-path[Math.Max(row-1,0)]).Unit;
                V3 up=V3.Cross(tangent,side).Unit;
                side=V3.Cross(up,tangent).Unit;
                for(int i=0;i<sides;i++){
                    int k=row*sides+i;
                    double a=i*(2*Math.PI/sides);
                    n[k]=side*(float)Math.Cos(a)+up*(float)Math.Sin(a);
                    p[k]=path[row]+n[k]*(radius*.001f);
                }
            }
            Add(new Mesh3(p,n,Join(rows,sides,false,false),color,shine));
        }
        public void Show(View3D v,Basis3 b){
            for(int i=0;i<Count;i++)v.Draw(this[i],b);
        }
    }

    static Parts Grip(int type){
        var m=new Parts();
        if(type==3){
            // Short insulated ice rod: flared butt, thin red trim, EVA hood.
            m.Turn(O,X,12,Rubber,.06f,3,-89,14,-82,18,-65,17,-42,15,32,15,52,17,59,13);
            m.Turn(O,X,12,Graphite,.20f,0,-91,0,-91,8,-93,11,-92,14,-89,14);
            m.Turn(O,X,12,0xcf633c,.14f,0,-93,10,-93,11.5f,-92,12);
            m.Turn(O,X,8,Titanium,.34f,0,-92,0,-92,2.4f,-91,3);
            m.Turn(O,X,12,0xcf633c,.14f,0,58,13,61,13);
            m.Turn(O,X,12,Graphite,.24f,0,61,13,68,11,73,6,74,0);
            m.Turn(O,X,12,Titanium,.3f,0,-83,18.3f,-79,18.3f);
            return m;
        }
        bool salt=type==1,fly=type==2;
        int cover=salt?0x3c474d:Cork;
        byte finish=(byte)(salt?3:2);
        int edge=salt?0x7ab5ca:Brass;
        if(!fly){
            // The blank continues straight through the palm and rear fighting butt.
            m.Turn(O,X,12,Rubber,.1f,3,-246,0,-246,14,-240,20,-229,20,-225,18);
            m.Turn(O,X,12,cover,.06f,finish,-225,18,-209,18,-188,16,-91,15,-69,17,-51,14);
            m.Turn(O,X,12,edge,.29f,0,-229,20,-224,20,-223,18);
            m.Turn(O,X,12,Carbon,.16f,0,-56,15,36,15,44,16);
            m.Turn(O,X,12,Titanium,.26f,0,34,16,39,17,45,17);
        }else{
            // Enough rear grip for the supporting palm during a long cast.
            m.Turn(O,X,12,Rubber,.09f,3,-188,0,-187,13,-182,16,-124,15,-117,12);
            m.Turn(O,X,12,Carbon,.15f,0,-121,14,-58,11,-46,13);
            m.Turn(O,X,12,Steel,.33f,0,-115,15,-101,15,-98,11);
        }
        m.Turn(O,X,14,cover,.07f,finish,fly?-51:44,16,55,17,72,16,88,14,99,12);
        // Binding and seat overlap the carbon shaft, never offset from its axis.
        m.Turn(O,X,12,Carbon,.22f,0,98,12,103,12,112,7,114,0);
        m.Turn(O,X,12,edge,.31f,0,96,12.7f,100,12.7f);
        m.Turn(O,X,12,Steel,.29f,0,108,9.6f,110,8.5f);
        return m;
    }

    static Parts MakeFrame(){
        var m=new Parts();
        m.Bar(8,Carbon,.24f,7.3f,P(1,12,0),P(-3,34,0),P(-1,53,0),P(13,72,0));
        m.Bar(5,Titanium,.34f,1.65f,P(1,13,6),P(-3,34,6),P(-1,53,6),P(13,72,6));
        m.Turn(SpinHub,X,12,Carbon,.25f,0,-31,14,-22,19,0,24,17,22,24,18);
        m.Turn(SpinHub,X,12,Titanium,.37f,0,-41,0,-40,8,-36,12,-31,14);
        m.Turn(SpinHub,Z,16,Graphite,.24f,0,9,20,19,22,22,21,24,17,26,12,26,0);
        m.Turn(SpinHub,Z,16,Brass,.39f,0,21,21.8f,22,21.4f,23,19.5f);
        m.Turn(SpinHub,Z,12,Rubber,.09f,0,25,12,30,11,31,0);
        for(int i=0;i<3;i++){
            double a=2*Math.PI*i/3+.26;
            V3 bolt=SpinHub+P((float)Math.Cos(a)*15,(float)Math.Sin(a)*15,0);
            m.Turn(bolt,Z,6,Steel,.33f,0,23,1.8f,26,1.8f,26,0);
        }
        return m;
    }
    static Parts MakeRotor(){
        var m=new Parts();
        m.Turn(O,X,14,Graphite,.23f,0,17,17,21,24,32,30,36,30,37,23);
        m.Turn(O,X,14,Brass,.38f,0,23,26,25,27);
        for(int s=-1;s<=1;s+=2){
            m.Bar(7,Carbon,.22f,5.5f,P(25,s*19,-s*6),P(35,s*29,0),P(55,s*32,0));
            m.Bar(4,Titanium,.38f,1.7f,P(31,s*27,s*2),P(38,s*32,s*4),P(55,s*34,s*4));
            m.Turn(BailHinge,Y*s,8,Graphite,.2f,0,27,6,33,8,38,7,39,0);
            m.Turn(BailHinge,Y*s,6,Steel,.38f,0,38,4,40,4,40,0);
        }
        return m;
    }
    static Parts MakeBail(){
        var m=new Parts();
        var wire=new V3[13];
        for(int i=0;i<wire.Length;i++){
            double a=Math.PI*i/(wire.Length-1);
            float sn=(float)Math.Sin(a);
            wire[i]=P(8*sn,32*(float)Math.Cos(a),38*sn);
        }
        m.Bar(5,0xd1d3cb,.45f,1.3f,wire);
        m.Bar(7,Carbon,.22f,4.2f,P(0,-32,0),P(2,-32,9),P(4,-29,16));
        m.Turn(P(3,-31,13),Y,8,Gold,.43f,0,-6,4,-3,4,0,3,3,4,4,0);
        return m;
    }
    static Parts MakeSpool(){
        var m=new Parts();
        // Non-rotating skirt moves on the main shaft; rotor clears it even
        // at the far end of the reciprocating line lay.
        m.Turn(O,X,16,Carbon,.19f,0,26,21,30,24,48,24,50,21);
        m.Turn(O,X,16,Brass,.36f,0,41,24.3f,47,24.3f,49,21);
        m.Turn(O,X,16,Line,.075f,4,48,21,50,22,69,22,70,21);
        m.Turn(O,X,16,Gold,.41f,0,69,21,69,24.5f,72,25,74,21,74,0);
        m.Turn(O,X,12,Rubber,.17f,0,73,14,78,13,82,9,82,0);
        m.Bar(5,Titanium,.34f,2,P(81,-9,0),P(82,9,0));
        return m;
    }
    static Parts MakeCrank(){
        var m=new Parts();
        m.Turn(O,Z,10,Titanium,.39f,0,29,8,38,8,43,6,44,0);
        m.Bar(7,Graphite,.3f,4.7f,P(0,0,37),P(-3,15,43),P(-4,37,49),P(0,50,56));
        m.Bar(5,Steel,.38f,1.5f,P(-3,3,40),P(-6,15,46),P(-7,37,51),P(-3,50,57));
        V3 post=P(0,50,0);
        m.Turn(post,Z,8,Brass,.33f,0,51,0,52,6,59,6,63,4);
        return m;
    }
    static Parts MakeKnob(bool winter){
        var m=new Parts();
        if(winter){
            m.Turn(O,Z,9,Rubber,.09f,3,-11,5,-8,7,8,7,10,5,10,0);
            m.Turn(O,Z,7,Steel,.33f,0,10,3,11,3,11,0);
        }else{
            m.Turn(O,Z,12,Rubber,.08f,3,-15,4,-13,9,-9,10,0,9,9,11,13,9);
            m.Turn(O,Z,12,Brass,.37f,0,13,9,14,9,15,7);
            m.Turn(O,Z,12,Carbon,.27f,0,15,7,16,6.8f,17,0);
        }
        return m;
    }
    static Parts DirectMount(bool winter){
        var m=new Parts();
        V3 hub=winter?IceHub:FlyHub;
        float r=winter?31:42;
        m.Bar(7,Graphite,.19f,5.5f,hub+P(-14,-r-6,-6),hub+P(0,-r,-11),hub+P(0,-19,-13));
        m.Turn(hub,Z,16,Carbon,.21f,0,-16,0,-16,r-4,-12,r,-7,r,-7,0);
        m.Turn(hub,Z,16,Titanium,.31f,0,-14,r-1,-12,r+.4f,-10,r+.4f);
        m.Turn(hub,Z,16,winter?0x8eabb7:Line,.08f,4,-7,r-6,9,r-6);
        return m;
    }
    static Parts MakeDrum(bool winter){
        var m=new Parts();
        int metal=winter?Graphite:0x816248;
        float r=winter?31:42;
        // An open front arbor: the line is visible between actual spokes.
        m.Turn(O,Z,20,metal,.27f,0,7,r-5,8,r,13,r,16,r-2,16,r-6,8,r-6);
        m.Turn(O,Z,20,winter?Steel:Gold,.31f,0,12,r+.35f,14,r+.35f,15,r-1);
        m.Turn(O,Z,12,Carbon,.22f,0,8,13,15,13,20,10,20,0);
        m.Turn(O,Z,10,winter?0xde7342:Brass,.32f,0,19,9,22,8,22,0);
        m.Turn(O,Z,8,Steel,.37f,0,21,5,23,4,23,0);
        for(int i=0;i<8;i++){
            double a=i*Math.PI*.25;
            float s=(float)Math.Sin(a),c=(float)Math.Cos(a);
            m.Bar(6,metal,.22f,3.8f,P(9*s+2*c,9*c-2*s,14),P((r-5)*s,(r-5)*c,13));
        }
        V3 post=winter?IceHandle:FlyHandle;
        m.Turn(new V3(0,post.Y,0),Z,8,Titanium,.37f,0,9,5,18,5,21,4,31,4);
        return m;
    }
    static readonly Parts Summer=Grip(0),Marine=Grip(1),Fly=Grip(2),Ice=Grip(3);
    static readonly Parts Frame=MakeFrame(),Rotor=MakeRotor(),Bail=MakeBail(),Spool=MakeSpool(),Crank=MakeCrank();
    static readonly Parts Knob=MakeKnob(false),IceKnob=MakeKnob(true);
    static readonly Parts WinterBack=DirectMount(true),FlyBack=DirectMount(false);
    static readonly Parts WinterDrum=MakeDrum(true),FlyDrum=MakeDrum(false);
    static readonly V3[] Winding=Wind(22,0),IceLine=Wind(25,1),FlyLine=Wind(36,1);
    [ThreadStatic] static V3[] windingBuffer;
    static V3[] Wind(float radius,int axis){
        // Helix shares the line pack's 16-sided surface, not the rotor.
        var strand=new V3[16*5+1];
        for(int i=0;i<strand.Length;i++){
            double a=i*(Math.PI/8);
            float c=(float)Math.Cos(a)*(radius+.22f),s=(float)Math.Sin(a)*(radius+.22f);
            strand[i]=axis==0?P(50+.23f*i,c,s):P(c,s,-6+.17f*i);
        }
        return strand;
    }
    static void DrawWinding(View3D v,Basis3 pack,V3[] points,int tint){
        if(windingBuffer==null)windingBuffer=new V3[points.Length];
        for(int i=0;i<points.Length;i++)windingBuffer[i]=pack.Point(points[i]);
        v.Strand(windingBuffer,points.Length,tint,.68f);
    }
    static Basis3 At(Basis3 b,V3 point){return new Basis3(point,b.X,b.Y,b.Z);}
    static Basis3 SideRotation(Basis3 b,double angle){
        float c=(float)Math.Cos(angle),s=(float)Math.Sin(angle);
        return new Basis3(b.Origin,b.X*c+b.Y*s,b.Y*c-b.X*s,b.Z);
    }
    static Basis3 RotorPose(Basis3 hub,double travel){
        // Use continuous travel, not the wrapped crank phase: otherwise a
        // 5.1:1 gear would pop backwards by 36 degrees every revolution.
        double a=travel*Rad*5.1+.68;
        float c=(float)Math.Cos(a),s=(float)Math.Sin(a);
        return new Basis3(hub.Origin,hub.X,hub.Y*c+hub.Z*s,hub.Z*c-hub.Y*s);
    }
    static Basis3 BailPose(Basis3 rotor,double castOpen){
        double a=Math.Max(0,Math.Min(1,castOpen))*1.33;
        float c=(float)Math.Cos(a),s=(float)Math.Sin(a);
        return new Basis3(rotor.Point(BailHinge),rotor.X*c-rotor.Z*s,rotor.Y,rotor.Z*c+rotor.X*s);
    }
    static Basis3 SpoolPose(Basis3 hub,double travel){
        return At(hub,hub.Origin+hub.X*(float)(.0055*Math.Sin(travel*Rad*.39)));
    }
    // A projecting line is attached to the roller until the bail opens.
    public static V3 LineExit(Basis3 rig,bool ice,int method,double travel,double castOpen){
        if(ice)return rig.Point(IceHub+P(3,-25,0));
        if(method==4)return rig.Point(FlyHub+P(3,-36,0));
        Basis3 hub=At(rig,rig.Point(SpinHub)),rotor=RotorPose(hub,travel);
        V3 roller=BailPose(rotor,castOpen).Point(P(3,-31,13));
        V3 lip=SpoolPose(hub,travel).Point(P(73,-24,0));
        return V3.Lerp(roller,lip,(float)Math.Max(0,Math.Min(1,castOpen)));
    }
    public static Basis3 Draw(View3D v,Basis3 rig,bool ice,int method,double crankAngle,double travel,double castOpen){
        bool fly=!ice&&method==4;
        (ice?Ice:fly?Fly:method==9?Marine:Summer).Show(v,rig);
        Basis3 hub=At(rig,rig.Point(ice?IceHub:fly?FlyHub:SpinHub));
        // Use the frame's handedness, never a camera-space component. A
        // sweeping cast can tilt the spindle past the camera plane without
        // changing winding direction or teleporting the crank to its mirror.
        double turn=crankAngle*Rad*(V3.Dot(V3.Cross(rig.X,rig.Y),rig.Z)<0?1:-1);
        Basis3 lever=SideRotation(hub,turn);
        if(ice||fly){
            (ice?WinterBack:FlyBack).Show(v,rig);
            DrawWinding(v,lever,ice?IceLine:FlyLine,ice?0x354956:0x43532b);
            (ice?WinterDrum:FlyDrum).Show(v,lever);
        }else{
            Frame.Show(v,rig);
            Basis3 rotor=RotorPose(hub,travel);
            Basis3 pack=SpoolPose(hub,travel);
            Spool.Show(v,pack);
            DrawWinding(v,pack,Winding,0x43532b);
            Rotor.Show(v,rotor);
            Bail.Show(v,BailPose(rotor,castOpen));
            Crank.Show(v,lever);
        }
        // The knob rides a bearing: its centre orbits, the hand stays upright.
        Basis3 contact=At(rig,lever.Point(ice?IceHandle:fly?FlyHandle:SpinHandle));
        (ice?IceKnob:Knob).Show(v,contact);
        return contact;
    }
}
