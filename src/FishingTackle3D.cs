using System;
using System.Collections.Generic;

// Reel parts are authored in millimetres, around their actual mechanical axes.
// The right palm is at rig.Origin. X runs to the tip, Y hangs below the blank,
// and the handle protrudes along Z. No frame or image contains a second crank.
internal static class FishingTackle3D {
    const double Rad=Math.PI/180.0;
    const int Carbon=0x232b30,Graphite=0x404c57,Steel=0xb9c3c6,Titanium=0x788897;
    const int Rubber=0x192024,Brass=0xa77b41,Gold=0xdab775,Cork=0xb28b60,Line=0x828e53;
    const int Shadow=0x10171c,Nickel=0xe5e3d6,Edge=0x5f727e;
    static readonly V3 X=new V3(1,0,0),Y=new V3(0,1,0),Z=new V3(0,0,1),O=new V3(0,0,0);
    static V3 P(float x,float y,float z){return new V3(x*.001f,y*.001f,z*.001f);}
    static readonly V3 SpinHub=P(14,87,0),IceHub=P(62,49,0),FlyHub=P(-81,61,0);
    static readonly V3 BailHinge=P(56,0,0);
    static readonly V3 SpinHandle=P(0,50,75),IceHandle=P(0,22,39),FlyHandle=P(0,31,42);
    struct Band {
        internal float Axial,Radius;
        internal int Color;
    }
    static Band R(float x,float r,int rgb){return new Band{Axial=x,Radius=r,Color=rgb};}
    static int Tint(int rgb,float gain){
        int r=Math.Min(255,(int)(((rgb>>16)&255)*gain));
        int g=Math.Min(255,(int)(((rgb>>8)&255)*gain));
        return (r<<16)|(g<<8)|Math.Min(255,(int)((rgb&255)*gain));
    }

    // Reusable lathed sections with bevel-sensitive normals, and swept tubes for
    // the frame, bail wire and bent forged crank. Called only at mesh creation.
    sealed class Parts:List<Mesh3> {
        // Every member uses a rigid orthonormal transform. Precompute face
        // planes once; a local eye test works for either handedness and avoids
        // rasterising the invisible half of each small turned assembly.
        struct FacePlane {
            public float X,Y,Z,D;
            public int A,B,C;
        }
        readonly List<FacePlane[]> planes=new List<FacePlane[]>();
        void Piece(Mesh3 model,int openStart=0,int openEnd=0){
            int[] t=model.Triangles;
            var f=new FacePlane[t.Length/3];
            for(int j=0;j<f.Length;j++){
                int a=t[3*j],b=t[3*j+1],c=t[3*j+2];
                V3 p=model.Points[a],d=V3.Cross(model.Points[b]-p,model.Points[c]-p).Unit;
                if(V3.Dot(d,model.Normals[a]+model.Normals[b]+model.Normals[c])<0)d=-d;
                // Open sockets and swept ends have a visible rear lip.
                bool lip=Math.Min(a,Math.Min(b,c))<openStart||
                    Math.Max(a,Math.Max(b,c))>=model.Points.Length-openEnd;
                f[j]=new FacePlane{X=d.X,Y=d.Y,Z=d.Z,D=lip?float.NegativeInfinity:V3.Dot(d,p)-.00002f,A=a,B=b,C=c};
            }
            planes.Add(f);
            Add(model);
        }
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
            Lathe(center,axis,sides,color,shine,finish,profile,null);
        }
        // A single turned part can have a polished lip, undercuts and a
        // coated body. Bake those changes into the same shared rings instead
        // of superimposing cylinders that flicker against each other.
        public void Turned(V3 center,V3 axis,int sides,float shine,byte finish,params Band[] bands){
            float[] profile=new float[bands.Length*2];
            for(int j=0;j<bands.Length;j++){
                profile[2*j]=bands[j].Axial;profile[2*j+1]=bands[j].Radius;
            }
            Lathe(center,axis,sides,bands[0].Color,shine,finish,profile,bands);
        }
        void Lathe(V3 center,V3 axis,int sides,int color,float shine,byte finish,float[] profile,Band[] bands){
            int rows=profile.Length/2;
            V3 u=Math.Abs(axis.X)>.7f?Y:X,w=V3.Cross(axis,u);
            V3[] p=new V3[rows*sides],n=new V3[rows*sides];
            int[] tint=bands==null?null:new int[p.Length];
            for(int i=0;i<sides;i++){
                double a=i*(Math.PI*2/sides);
                V3 radial=u*(float)Math.Cos(a)+w*(float)Math.Sin(a);
                for(int row=0;row<rows;row++){
                    int k=2*row,lo=Math.Max(k-2,0),hi=Math.Min(k+2,profile.Length-2);
                    int idx=row*sides+i;
                    p[idx]=center+axis*(profile[k]*.001f)+radial*(profile[k+1]*.001f);
                    float dx=profile[hi]-profile[lo],dr=profile[hi+1]-profile[lo+1];
                    n[idx]=(radial*dx-axis*dr).Unit;
                    if(tint!=null){
                        int rgb=bands[row].Color;
                        if(finish==2)rgb=Tint(rgb,.90f+.19f*((i*73+row*37+i*row*31)%53)/52);
                        tint[idx]=rgb;
                    }
                }
            }
            bool rear=profile[1]==0,front=profile[profile.Length-1]==0;
            Piece(new Mesh3(p,n,Join(rows,sides,rear,front),color,shine,finish,tint),rear?0:sides,front?0:sides);
            if(finish==2)CorkPores(p,sides);
        }
        // Small irregular, recessed-looking grains adhere to the facets as
        // the grip rolls. This is repeatable and never consumes gameplay RNG.
        void CorkPores(V3[] wood,int sides){
            int rows=wood.Length/sides;
            int count=(int)((wood[(rows-1)*sides].X-wood[0].X)*1230);
            var p=new V3[count*3];var n=new V3[p.Length];var t=new int[p.Length];var shade=new int[p.Length];
            for(int i=0;i<count;i++){
                int j=((i*43+i*i*11)%337)%sides,k=(j+1)%sides;
                float x=wood[0].X+(wood[(rows-1)*sides].X-wood[0].X)*((i+.5f)/count);
                int row=0;
                while(row<rows-2&&wood[(row+1)*sides].X<x)row++;
                int a=j+row*sides,b=k+row*sides;
                float u=(x-wood[a].X)/(wood[a+sides].X-wood[a].X);
                V3 left=V3.Lerp(wood[a],wood[a+sides],u),right=V3.Lerp(wood[b],wood[b+sides],u);
                V3 across=(right-left).Unit,normal=V3.Cross(across,X).Unit;
                V3 c=V3.Lerp(left,right,.31f+.38f*((i*23)%37)/36f)+normal*.00020f;
                float r=.00055f+.00186f*(i%11)/10;
                p[3*i]=c-across*r-X*.00048f;
                p[3*i+1]=c+across*r-X*.00031f;
                p[3*i+2]=c+X*.00073f;
                int grain=i%5==1?0xd4b986:i%3==1?0x6a462b:0x906739;
                for(int q=3*i;q<3*i+3;q++){n[q]=normal;t[q]=q;shade[q]=grain;}
            }
            Piece(new Mesh3(p,n,t,0x765030,.03f,0,shade));
        }
        // Forged web, with a wide face, rolled edge and thin polished bevel.
        // The variable section allows a wider crank boss without a second arm.
        public void Web(V3[] path,float[] halfWidth,float thickness,int face,int bevel){
            int sides=8;
            var p=new V3[path.Length*sides];var n=new V3[p.Length];var tint=new int[p.Length];
            for(int k=0;k<path.Length;k++){
                V3 tangent=(path[Math.Min(k+1,path.Length-1)]-path[Math.Max(k-1,0)]).Unit;
                V3 right=V3.Cross(tangent,Z).Unit,up=V3.Cross(right,tangent).Unit;
                for(int j=0;j<sides;j++){
                    double a=j*Math.PI*.25;
                    float h=(float)Math.Sin(a),v=(float)Math.Cos(a);
                    int idx=k*sides+j;
                    p[idx]=path[k]+right*(h*halfWidth[k]*.001f)+up*(v*thickness*.001f);
                    n[idx]=(up*v+right*(h*.74f)).Unit;
                    tint[idx]=j==1?bevel:j==0?face:j==7?Edge:Shadow;
                }
            }
            Piece(new Mesh3(p,n,Join(path.Length,sides,false,false),face,.41f,0,tint),sides,sides);
        }
        // Machined vents on the spool skirt. The chamfer follows the cylinder;
        // its recessed inner wall and shadow rotate with the material.
        public void Ports(){
            const int count=10;
            V3[] p=new V3[count*8],n=new V3[p.Length];int[] tint=new int[p.Length];
            var indices=new List<int>(count*30);
            for(int j=0;j<count;j++){
                for(int i=0;i<8;i++){
                    int k=j*8+i;bool outer=i<4,front=i%4>=2;
                    double angle=j*Math.PI*.2+((i%4==0||i%4==3)?-1:1)*(outer?.174:.129)+(front?.045:0);
                    V3 dir=Y*(float)Math.Cos(angle)+Z*(float)Math.Sin(angle);
                    float offset=outer?4.6f:3.72f;
                    p[k]=P(37+(front?offset:-offset),0,0)+dir*(outer?.0249f:.02452f);
                    n[k]=(dir+X*((front?-1:1)*(outer?.67f:.10f))).Unit;
                    tint[k]=outer?(front?Titanium:Graphite):0x0f171c;
                }
                for(int i=0;i<4;i++){
                    int a=j*8+i,b=j*8+(i+1)%4;
                    indices.Add(a);indices.Add(b);indices.Add(a+4);
                    indices.Add(a+4);indices.Add(b);indices.Add(b+4);
                }
                int start=j*8+4;
                indices.Add(start);indices.Add(start+1);indices.Add(start+2);
                indices.Add(start);indices.Add(start+2);indices.Add(start+3);
            }
            Piece(new Mesh3(p,n,indices.ToArray(),Shadow,.18f,0,tint));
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
            Piece(new Mesh3(p,n,Join(rows,sides,false,false),color,shine),sides,sides);
        }
        public void Show(View3D v,Basis3 b){
            float x=-V3.Dot(b.Origin,b.X),y=-V3.Dot(b.Origin,b.Y),z=-V3.Dot(b.Origin,b.Z);
            for(int i=0;i<Count;i++){
                FacePlane[] f=planes[i];
                Mesh3 m=this[i];
                int[] t=m.Triangles;
                int len=0;
                for(int j=0;j<f.Length;j++){
                    if(x*f[j].X+y*f[j].Y+z*f[j].Z<f[j].D)continue;
                    t[len++]=f[j].A;t[len++]=f[j].B;t[len++]=f[j].C;
                }
                m.ActiveIndices=len;
                if(len>0)v.Draw(m,b);
            }
        }
    }

    static Parts Grip(int type){
        var m=new Parts();
        if(type==3){
            // Insulated EVA, a resilient lip and the red anodised tip socket.
            m.Turned(O,X,14,.08f,3,R(-88,15,Rubber),R(-82,18,Graphite),R(-76,18,Rubber),
                R(-63,17,0x354049),R(-45,15,0x283039),R(-32,15,Shadow),
                R(29,15,Rubber),R(43,15.8f,Graphite),R(51,17,0x364049),R(58,14,Shadow));
            m.Turned(O,X,14,.39f,0,R(-92,0,Graphite),R(-92,7,Rubber),R(-93.5f,9,Steel),
                R(-93.5f,11,0xd66a39),R(-92,12,Carbon),R(-90,15,Rubber),R(-87,16,Graphite));
            m.Turn(O,X,8,Titanium,.34f,0,-93,0,-93,2.4f,-92,3);
            m.Turned(O,X,14,.38f,0,R(55,15,Carbon),R(58,15,Edge),R(59,15,Nickel),
                R(60,14,0xb63b23),R(63,14,0xe06e37),R(64,13,Shadow),R(69,11,Graphite),
                R(72,7.5f,Steel),R(76,6,Carbon),R(77,0,Shadow));
            m.Turn(O,X,14,Titanium,.3f,0,-82,18.35f,-80,18.35f);
            return m;
        }
        bool salt=type==1,fly=type==2;
        int edge=salt?0x7ab5ca:Brass;
        if(!fly){
            // The blank continues straight through the palm and rear fighting butt.
            m.Turned(O,X,12,.12f,3,R(-246,0,Carbon),R(-246,14,Shadow),R(-240,20,Rubber),R(-229,20,Graphite),
                R(-227,20,edge),R(-225,18,Shadow));
            if(salt){
                m.Turned(O,X,12,.07f,3,R(-225,18,Carbon),R(-209,18,Graphite),R(-185,16,0x313d44),
                    R(-129,15,Rubber),R(-101,15,Carbon),R(-69,17,Graphite),R(-51,14,Shadow));
            }else{
                // A stack of pressed cork rings. Subtle dark joins and grain
                // follow material space, including on the rear casting grip.
                m.Turned(O,X,12,.052f,2,R(-225,18,0x84613e),R(-209,18,Cork),R(-185,16,0xaa8459),
                    R(-161,15.7f,0xbf9969),R(-160,15.65f,0x8c6947),R(-158,15.7f,Cork),
                    R(-133,15.5f,0xc59f6f),R(-132,15.46f,0x96714a),R(-130,15.5f,Cork),
                    R(-105,15.5f,0xb69165),R(-104,15.5f,0x826440),R(-102,15.6f,0xba956a),
                    R(-81,16.3f,0xc19d6b),R(-69,17,Cork),R(-57,15.5f,0x8c683e));
            }
            m.Turned(O,X,12,.33f,0,R(-58,15.7f,Shadow),R(-55,16.6f,Titanium),R(-53,16.6f,edge),
                R(-52,16.6f,Nickel),R(-49,15.6f,Carbon),R(-41,15,Graphite),R(-38,15,Shadow),
                R(32,15,Carbon),R(36,16,Edge),R(39,17,Steel),R(45,17,Carbon));
        }else{
            // Enough rear grip for the supporting palm during a long cast.
            m.Turn(O,X,12,Rubber,.09f,3,-188,0,-187,13,-182,16,-124,15,-117,12);
            m.Turn(O,X,12,Carbon,.15f,0,-121,14,-58,11,-46,13);
            m.Turn(O,X,12,Steel,.33f,0,-115,15,-101,15,-98,11);
        }
        if(salt)m.Turned(O,X,14,.095f,3,R(44,16,Shadow),R(55,17,Graphite),R(72,16,Carbon),
            R(85,14,0x3b474f),R(97,12,Shadow));
        else m.Turned(O,X,14,.054f,2,R(fly?-51:44,16,0x836142),R(55,17,Cork),R(63,16.7f,0xb8996c),
            R(64,16.5f,0x91714d),R(66,16.5f,0xba9869),R(80,15,0xc8a470),
            R(81,14.95f,0x916b44),R(83,14.8f,Cork),R(94,13,0xbe9560),R(97,12,0x7b5636));
        // The socket shares its centreline with the first 9% of the blank.
        m.Turned(O,X,14,.37f,0,R(96,12.6f,Shadow),R(98,13,edge),R(99,13,Nickel),
            R(101,12.8f,Carbon),R(106,11.6f,Graphite),R(109,9.4f,Titanium),R(110,9.4f,Steel),
            R(112,8.8f,Shadow),R(118,7.5f,Graphite),R(119,0,Carbon));
        return m;
    }

    static Parts MakeFrame(){
        var m=new Parts();
        m.Web(new[]{P(1,11,0),P(0,20,0),P(-4,34,0),P(-3,46,0),P(2,56,0),P(13,72,0)},
            new[]{17f,9,6.1f,6.5f,8,15},6.6f,Carbon,Steel);
        m.Turned(SpinHub,X,14,.33f,0,R(-43,0,Shadow),R(-42,6,Carbon),R(-39,9,Edge),
            R(-36,11,Titanium),R(-35,12,Steel),R(-33,13,Shadow),R(-30,15,Graphite),
            R(-22,19,0x2a3640),R(-6,24,Carbon),R(16,22,Graphite),R(24,18,Shadow));
        m.Turned(SpinHub,Z,16,.39f,0,R(9,20,Shadow),R(19,22.2f,Edge),R(20,22.2f,Gold),R(22,21.5f,Brass),
            R(23,19,Shadow),R(24,17,Graphite),R(24,13,Carbon),R(25,11,Titanium),
            R(28,11,Edge),R(29,11,Shadow),R(30,8,Rubber),R(30,0,Rubber));
        for(int i=0;i<3;i++){
            double a=2*Math.PI*i/3+.26;
            V3 bolt=SpinHub+P((float)Math.Cos(a)*15,(float)Math.Sin(a)*15,0);
            m.Turned(bolt,Z,6,.34f,0,R(23,2.1f,Shadow),R(25,1.9f,Titanium),R(25.5f,1.5f,Nickel),R(25.5f,0,Shadow));
        }
        return m;
    }
    static Parts MakeRotor(){
        var m=new Parts();
        m.Turned(O,X,16,.33f,0,R(17,17,Shadow),R(19,22,Carbon),R(22,25,Titanium),
            R(23,26,Gold),R(24,26,Brass),R(27,28,Carbon),R(33,29,Graphite),R(35,29,Edge),R(36,24,Shadow));
        for(int s=-1;s<=1;s+=2){
            m.Web(new[]{P(23,s*19,-s*5),P(32,s*28,-s*2),P(42,s*31,0),P(55,s*32,0)},
                new[]{9f,6,3.8f,6},6,Graphite,Titanium);
            m.Turn(BailHinge,Y*s,8,Graphite,.2f,0,27,6,33,8,38,7,39,0);
            m.Turn(BailHinge,Y*s,6,Steel,.38f,0,38,4,40,4,40,0);
        }
        return m;
    }
    static Parts MakeBail(){
        var m=new Parts();
        var wire=new V3[17];
        for(int i=0;i<wire.Length;i++){
            double a=Math.PI*i/(wire.Length-1);
            float sn=(float)Math.Sin(a);
            wire[i]=P(17*sn*sn,32*(float)Math.Cos(a),37*sn);
        }
        m.Bar(5,0xc0c9cd,.44f,1.18f,wire);
        m.Bar(6,Carbon,.22f,3.9f,P(0,-32,0),P(2,-32,9),P(4,-29,16));
        m.Turned(P(3,-31,13),Y,8,.45f,0,R(-6,4,Graphite),R(-4,5,Steel),R(-3,4,Gold),
            R(0,3,Brass),R(3,4,Gold),R(4,4,Graphite),R(5,0,Carbon));
        return m;
    }
    static Parts MakeSpool(){
        var m=new Parts();
        // Non-rotating skirt moves on the main shaft; rotor clears it even
        // at the far end of the reciprocating line lay.
        m.Turned(O,X,20,.36f,0,R(26,21,Shadow),R(30,24,Graphite),R(42,24,Edge),R(44,24,Brass),
            R(45,24.6f,Gold),R(47,24.6f,Brass),R(48,24.5f,Nickel),R(49,21,Shadow));
        m.Ports();
        m.Turned(O,X,16,.07f,4,R(48,20,0x353c27),R(50,22,0x616d3e),R(57,22,Line),R(66,22,0x929963),R(70,21,0x475432));
        m.Turned(O,X,20,.46f,0,R(69,21,Shadow),R(69,24,Brass),R(70,25,Gold),R(72,25,Nickel),
            R(73,24,Brass),R(74,21,Graphite),R(74,15,Shadow),R(73,0,Shadow));
        m.Turned(O,X,12,.27f,0,R(73,14,Carbon),R(76,15,Graphite),R(77,14,Gold),
            R(78,13,Shadow),R(82,11,Carbon),R(83,0,Graphite));
        m.Web(new[]{P(81,-10,0),P(84,-6,0),P(85,6,0),P(81,10,0)},
            new[]{1.6f,3,3,1.6f},2.4f,Graphite,Steel);
        return m;
    }
    static Parts MakeCrank(){
        var m=new Parts();
        m.Turned(O,Z,12,.42f,0,R(29,8,Carbon),R(33,9,Titanium),R(34,9,Gold),
            R(36,8,Brass),R(38,8,Graphite),R(43,6,Edge),R(44,0,Carbon));
        m.Web(new[]{P(0,0,37),P(0,7,40),P(-3,17,43),P(-5,31,46),P(-3,44,51),P(0,51,55)},
            new[]{7f,6.6f,4.8f,3.4f,4.2f,5.5f},3.85f,Graphite,Nickel);
        V3 post=P(0,50,0);
        m.Turn(post,Z,8,Brass,.33f,0,51,0,52,6,59,6,63,4);
        return m;
    }
    static Parts MakeKnob(bool winter){
        var m=new Parts();
        if(winter){
            m.Turned(O,Z,10,.12f,3,R(-11,5,Shadow),R(-8,7,Graphite),R(-3,6,Rubber),
                R(5,7,Carbon),R(8,7.6f,Edge),R(10,6,Rubber),R(10,0,Shadow));
            m.Turn(O,Z,7,Steel,.33f,0,10,3,11,3,11,0);
        }else{
            m.Turned(O,Z,12,.08f,3,R(-15,4,Shadow),R(-13,9,Carbon),R(-9,10,Rubber),
                R(0,8.6f,0x242c2f),R(9,11,Carbon),R(12,10,Rubber),R(13,9,Shadow));
            m.Turned(O,Z,12,.38f,0,R(13,9,Brass),R(14,9,Gold),R(15,7,Shadow),
                R(16,6.8f,Graphite),R(16.5f,3.5f,Carbon),R(16.8f,0,Edge));
        }
        return m;
    }
    static Parts DirectMount(bool winter){
        var m=new Parts();
        V3 hub=winter?IceHub:FlyHub;
        float r=winter?31:42;
        m.Web(new[]{hub+P(-16,-r-11,-4),hub+P(-7,-r-5,-10),hub+P(0,-r,-11),hub+P(0,-19,-13)},
            new[]{11f,8,6,5},5,Carbon,Titanium);
        m.Turn(hub,Z,16,Carbon,.21f,0,-16,0,-16,r-4,-12,r,-7,r,-7,0);
        m.Turn(hub,Z,16,Titanium,.31f,0,-14,r-1,-12,r+.4f,-10,r+.4f);
        m.Turned(hub,Z,16,.08f,4,R(-7,r-6,Edge),R(1,r-6,winter?0x8eabb7:Line),
            R(8,r-6,winter?0x6f8692:0x5d683e),R(8,0,Shadow));
        return m;
    }
    static Parts MakeDrum(bool winter){
        var m=new Parts();
        int metal=winter?Graphite:0x745139;
        float r=winter?31:42;
        // Swept webs leave actual openings through to the line pack.
        m.Turned(O,Z,24,.35f,0,R(7,r-5,Shadow),R(8,r,metal),R(11,r,Graphite),
            R(13,r+.4f,winter?Steel:Gold),R(14,r,metal),R(16,r-2,Edge),R(16,r-5,Carbon),R(8,r-5,Shadow));
        m.Turned(O,Z,12,.29f,0,R(8,13,Shadow),R(14,14,metal),R(17,12,Graphite),
            R(18,10,winter?0xc36338:Brass),R(20,9,Carbon),R(21,8,Edge),R(21,0,Shadow));
        m.Turned(O,Z,10,.42f,0,R(21,5,Carbon),R(22,4.6f,Steel),R(22,3,Nickel),R(21.3f,0,Graphite));
        int spokes=winter?6:8;
        for(int i=0;i<spokes;i++){
            double a=i*Math.PI*2/spokes;
            V3 axis=new V3((float)Math.Sin(a),(float)Math.Cos(a),0),side=V3.Cross(Z,axis);
            m.Web(new[]{axis*.009f+side*.0045f+Z*.013f,axis*(r*.00062f)+side*.0048f+Z*.0127f,
                axis*((r-3)*.001f)+Z*.0125f},new[]{6.3f,3.6f,4.8f},3.0f,metal,winter?Titanium:Gold);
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
        var strand=new V3[16*8+1];
        for(int i=0;i<strand.Length;i++){
            double a=i*(Math.PI/8);
            float c=(float)Math.Cos(a)*(radius+.22f),s=(float)Math.Sin(a)*(radius+.22f);
            strand[i]=axis==0?P(50+.140f*i,c,s):P(c,s,-6+.104f*i);
        }
        return strand;
    }
    static void DrawWinding(View3D v,Basis3 pack,V3[] points,int tint){
        if(windingBuffer==null)windingBuffer=new V3[points.Length];
        for(int i=0;i<points.Length;i++)windingBuffer[i]=pack.Point(points[i]);
        v.Strand(windingBuffer,points.Length,tint,.61f);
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
            Basis3 bail=BailPose(rotor,castOpen);
            Bail.Show(v,bail);
            // A short, tangential strand from the translating line pack to
            // the roller; it leaves the roller as the bail opens for a cast.
            if(castOpen<.74){
                windingBuffer[0]=pack.Origin+rotor.Direction(P(58,-6.84f,20.91f));
                windingBuffer[1]=bail.Point(P(3,-31,13));
                v.Strand(windingBuffer,2,0xd1d7b6,(float)(.74-castOpen));
            }
            Crank.Show(v,lever);
        }
        // The knob rides a bearing: its centre orbits, the hand stays upright.
        Basis3 contact=At(rig,lever.Point(ice?IceHandle:fly?FlyHandle:SpinHandle));
        (ice?IceKnob:Knob).Show(v,contact);
        return contact;
    }
}
