using System;
using System.Collections.Generic;
using System.Drawing;

internal static partial class FishingWorldModels3D {
    sealed partial class SwimmingFish {
        internal readonly char Family;
        internal readonly int Id;
        readonly Anatomy a;
        readonly Form type;
        readonly SpeciesShape3 shape;
        readonly float bodyEnd,jawEnd,opening;
        readonly V3[] profile=new V3[16]; // vertical radius, centre height, lateral radius
        static readonly float[] station={0,.018f,.044f,.078f,.119f,.167f,.223f,.29f,.37f,.46f,.55f,.644f,.716f,.768f,.813f,.84f};
        static readonly float[] height={.124f,.226f,.365f,.49f,.65f,.784f,.891f,.96f,1,.98f,.90f,.718f,.489f,.34f,.275f,.27f};
        static readonly float[] width={.144f,.29f,.439f,.587f,.743f,.876f,.96f,1,.99f,.917f,.775f,.56f,.385f,.265f,.21f,.164f};
        const int Bones=40;
        readonly Basis3[] spine=new Basis3[Bones+1];
        readonly float[] ripples=new float[Bones+1];
        FishPart[] low,high,current;
        FishParts staging;
        int warmStage;
        double phase;
        float energy,gape;
        internal SwimmingFish(char family,int id){
            Id=id;Family=family;a=new Anatomy(family,id);type=a.type;shape=SpeciesProfiles3D.Get(id);
            bodyEnd=type==Form.Eel?.98f:type==Form.Ray?.82f:type==Form.Burbot||type==Form.Catfish?.881f:.84f;
            jawEnd=shape.Snout*(type==Form.Pike?.181f:type==Form.Catfish?.162f:type==Form.Zander?.127f:type==Form.Shark?.115f:
               type==Form.Trout||type==Form.Goby?.098f:type==Form.Sturgeon?.065f:type==Form.Deep?.061f:.078f);
            opening=shape.Gape*(type==Form.Pike?.030f:type==Form.Catfish||type==Form.Zander?.022f:type==Form.Shark?.012f:.011f);
            for(int i=0;i<profile.Length;i++)profile[i]=Section(i);
        }
        float X(int i){float x=station[i];return (x+shape.Shoulder*Smooth(x/.22f)*(1-Smooth((x-.46f)/.34f)))*bodyEnd/.84f;}
        V3 Section(int i){
            float h=height[i],w=width[i],x=station[i],y=0;
            switch(type){
                case Form.Deep:
                    // Small downturned head, steep forehead, thin high shoulder.
                    h*=.86f+.14f*Smooth((x-.10f)/.22f);
                    y=a.h*(.165f-.32f*h)+.025f*(1-Smooth(x/.16f));break;
                case Form.Carp:
                    y=a.h*(.265f-.36f*h)+.015f*(1-Smooth(x/.13f));
                    if(Id==34||Id==37){h*=.81f;w*=1.08f;}
                    if(Id==10){h*=.78f;w*=1.06f;}
                    break;
                case Form.Perch:
                    h*=.95f+.07f*Sin(x*5);
                    y=a.h*(.10f-.235f*h)+.012f*(1-Smooth(x/.18f));break;
                case Form.Zander:
                    h*=.84f+.17f*Smooth(x/.22f);
                    y=-.006f*Smooth(x/.4f);break;
                case Form.Pike:
                    h=x<.245f?.23f+.52f*Smooth((x-.116f)/.14f):.752f+.215f*Smooth((x-.245f)/.133f);
                    if(x>.56f)h*=1-.715f*Smooth((x-.56f)/.28f);
                    w=x<.275f?.60f+.43f*Smooth(x/.27f):1.03f-.82f*Smooth((x-.287f)/.553f);
                    w*=.84f+.16f*Smooth(x/.07f);
                    y=.024f*(1-Smooth(x/.28f));
                    if(Id==132){h*=.53f;w*=.70f;y+=.009f*(1-Smooth(x/.17f));}
                    break;
                case Form.Sturgeon:
                    h=x<.2f?.13f+.59f*Smooth(x/.2f):h;
                    w=x<.20f?.21f+.55f*Smooth(x/.2f):w;
                    y=.026f*(1-Smooth(x/.27f));
                    if(Id==85&&x<.14f){h*=.3f;w=.69f-.5f*Smooth(x/.14f);}
                    break;
                case Form.Catfish:
                    h=x<.15f?.42f+.48f*Smooth(x/.15f):.90f-.69f*Smooth((x-.25f)/.59f);
                    w=x<.17f?.85f+.28f*Smooth(x/.17f):1.13f-.955f*Smooth((x-.26f)/.58f);
                    y=.012f*Smooth(x/.4f);
                    break;
                case Form.Burbot:case Form.Goby:
                    h=(float)Math.Sqrt(h)*(1.09f-.42f*x);
                    w=(float)Math.Sqrt(w)*Math.Max(.27f,1.26f-1.11f*x);
                    y=.014f*x;break;
                case Form.Flat:
                    h*=1.12f-.44f*Math.Max(0,x-.36f);
                    w*=1.20f-.5f*x;
                    y=.025f*Sin(x*3)-.009f;
                    if(Id==125)h*=.63f;
                    break;
                case Form.Ray:
                    h=(x<.18f?.52f+.83f*Smooth(x/.18f):1.35f-.93f*Smooth((x-.37f)/.25f));
                    if(x>.56f)h*=.045f+.955f*(1-Smooth((x-.56f)/.11f));
                    w=(.65f+.35f*Smooth(x/.15f))*(1-.89f*Smooth((x-.35f)/.42f));break;
                case Form.Eel:
                    float taper=x<.16f?.49f+.44f*Smooth(x/.16f):1-.93f*Smooth((x-.27f)/.57f);
                    h=taper;w=taper*(.90f+.10f*Smooth(x/.55f));break;
                case Form.Shark:
                    y=.043f*(1-Smooth(x/.22f));
                    h*=1.08f;
                    h*=.62f+.38f*Smooth(x/.19f);
                    w=.24f+.76f*Smooth(x/.22f)-.86f*Smooth((x-.29f)/.55f);
                    break;
                case Form.Ocean:
                    if(Id==156||Id==135){h*=.80f+.28f*Smooth(x/.36f);w*=1.22f;}
                    break;
            }
            float head=1-Smooth((x-.055f)/.22f), peduncle=Smooth((x-.62f)/.20f);
            float neck=1+(shape.Head-1)*head, stock=1+(shape.Peduncle-1)*peduncle;
            return new V3(a.h*h*shape.Height*neck*stock,y*shape.Height,a.w*w*shape.Girth*neck*stock);
        }
        static float Smooth(float x){x=Math.Max(0,Math.Min(1,x));return x*x*(3-2*x);}
        static V3 Hermite(V3 p,V3 q,V3 dp,V3 dq,float t){
            float s=t*t,w=s*t;
            return p*(2*w-3*s+1)+dp*(w-2*s+t)+q*(-2*w+3*s)+dq*(w-s);
        }
        V3 Radius(float x){
            int i=1;
            while(i<profile.Length-1&&X(i)<x)i++;
            int pp=Math.Max(0,i-2),qq=Math.Min(profile.Length-1,i+1);
            float length=X(i)-X(i-1);
            V3 dp=(profile[i]-profile[pp])*(length/(X(i)-X(pp)));
            V3 dq=(profile[qq]-profile[i-1])*(length/(X(qq)-X(i-1)));
            return Hermite(profile[i-1],profile[i],dp,dq,Math.Max(0,Math.Min(1,(x-X(i-1))/length)));
        }
        // Zero is dorsal. The side's contour has an empirical shoulder,
        // cheek swell and a pinched tail stock rather than a simple tube.
        V3 On(float x,float angle,int side,float raise=0){
            var r=Radius(x);float s=Sin(angle*Tau/360),c=Cos(angle*Tau/360);
            if(type==Form.Pike||type==Form.Catfish||type==Form.Sturgeon){
                float square=(1-Smooth((x-.028f)/.185f))*(type==Form.Pike?.63f:.44f);
                s=Math.Sign(s)*((1-square)*Math.Abs(s)+square*(float)Math.Sqrt(Math.Abs(s)));
                c=Math.Sign(c)*((1-square)*Math.Abs(c)+square*(float)Math.Sqrt(Math.Abs(c)));
            }
            // The broad opercular plane becomes a real, softly recessed fold.
            float cheek=.0054f*Smooth((x-jawEnd*.4f)/.077f)*(1-Smooth((x-.158f)/.094f));
            float gill=1-Smooth(Math.Abs(x-GillX(angle))/.014f);
            float lift=raise+(cheek-.0051f*gill)*Smooth((angle-40)/40)*(1-Smooth((angle-104)/53));
            float asym=type==Form.Flat?(side<0?.93f:1.04f):1;
            return new V3(x,r.Y-r.X*c,side*(asym*r.Z*s+lift));
        }
        V3 Normal(float x,float angle,int side){
            V3 radial=On(x,angle+.62f,side)-On(x,angle-.62f,side);
            V3 axial=On(Math.Min(bodyEnd,x+.002f),angle,side)-On(Math.Max(0,x-.002f),angle,side);
            return V3.Cross(axial,radial).Unit*side;
        }
        float GillX(float angle){
            float t=Smooth((angle-31)/145);
            return (type==Form.Pike?.246f:type==Form.Catfish?.228f:type==Form.Eel?.131f:.194f)+
                .041f*Sin(t*2.9)+(type==Form.Zander?.027f:0);
        }
        float MouthAngle(float x){
            float t=Smooth(x/jawEnd);
            return (type==Form.Deep||Id==90||Id==91||Id==92?127:type==Form.Sturgeon||type==Form.Shark?140:type==Form.Pike?103:113)-18*t;
        }
        float JawWeight(float x,float theta){
            return (1-Smooth(x/jawEnd))*Smooth((theta-MouthAngle(x)+.4f)/26);
        }

        struct FinRay {
            internal int offset,count,color;
            internal float opacity;
            internal FinRay(int first,int length,int rgb,float strength){
                offset=first;count=length;color=rgb;opacity=strength;
            }
        }
        sealed class FishPart {
            internal readonly Mesh3 rest,posed;
            internal readonly PlaneCut surface;
            internal readonly float[] jaw;
            internal readonly int[] index;
            internal readonly float[] mix,hinge;
            internal readonly int joint;
            internal readonly V3 anchor;
            internal readonly FinRay[] rays;
            internal FishPart(Mesh3 m,float[] w,float[] flaps,int jointId,V3 pivot,FinRay[] wires){
                rest=m;jaw=w;hinge=flaps;joint=jointId;anchor=pivot;
                rays=wires;
                posed=new Mesh3(new V3[m.Points.Length],m.Normals==null?null:new V3[m.Normals.Length],
                    m.Triangles,m.Color,m.Shine,m.Pattern,m.VertexColors,m.UV,m.SkinIndex,m.Alpha);
                surface=new PlaneCut(posed);
                index=new int[w.Length];mix=new float[w.Length];
                for(int i=0;i<w.Length;i++){
                    float t=Math.Max(0,Math.Min(Bones-.0001f,m.Points[i].X*Bones));
                    index[i]=(int)t;mix[i]=t-index[i];
                }
            }
        }
        sealed class FishSurface {
            readonly int tint,joint,skinIndex;
            readonly V3 anchor;
            readonly float gloss;
            readonly byte pattern,alpha;
            readonly List<V3> points=new List<V3>(),normals=new List<V3>();
            readonly List<int> triangles=new List<int>(),color=new List<int>();
            readonly List<float> jaw=new List<float>(),hinge=new List<float>();
            readonly List<FinRay> rays=new List<FinRay>();
            readonly List<PointF> uv;
            internal FishSurface(int rgb,float shine,byte texture,int jointId,V3 pivot,int skinId,byte opacity){
                tint=rgb;gloss=shine;pattern=texture;joint=jointId;anchor=pivot;skinIndex=skinId;alpha=opacity;
                if(skinId>=0)uv=new List<PointF>();
            }
            internal int Vertex(V3 p,V3 n,int rgb=-1,float lower=0,float ray=0,float u=0,float v=0){
                int k=points.Count;points.Add(p);normals.Add(n);color.Add(rgb<0?tint:rgb);jaw.Add(lower);hinge.Add(ray);
                if(uv!=null)uv.Add(new PointF(u,v));
                return k;
            }
            internal void T(int a,int b,int c){triangles.Add(a);triangles.Add(b);triangles.Add(c);}
            internal void Q(int a,int b,int c,int d){T(a,b,c);T(a,c,d);}
            internal void Wire(int first,int count,int col,float strength){rays.Add(new FinRay(first,count,col,strength));}
            internal void Tri(V3 a,V3 b,V3 c,int rgb=-1,float lower=0){
                V3 n=V3.Cross(b-a,c-a).Unit;
                T(Vertex(a,n,rgb,lower),Vertex(b,n,rgb,lower),Vertex(c,n,rgb,lower));
            }
            internal FishPart Bake(){
                return triangles.Count==0?null:new FishPart(new Mesh3(points.ToArray(),normals.ToArray(),
                    triangles.ToArray(),tint,gloss,pattern,color.ToArray(),uv==null?null:uv.ToArray(),skinIndex,alpha),
                    jaw.ToArray(),hinge.ToArray(),joint,anchor,rays.ToArray());
            }
        }
        sealed class FishParts {
            readonly List<FishSurface> models=new List<FishSurface>();
            internal FishSurface Add(int rgb,float gloss=.1f,byte pattern=0,int joint=0,V3 anchor=new V3(),int skinId=-1,byte alpha=255){
                var m=new FishSurface(rgb,gloss,pattern,joint,anchor,skinId,alpha);models.Add(m);return m;
            }
            internal FishPart[] Bake(){
                var result=new List<FishPart>();
                foreach(var m in models){var part=m.Bake();if(part!=null)result.Add(part);}
                return result.ToArray();
            }
        }
        FishPart[] Make(bool detail){
            var m=new FishParts();
            Skin(m,detail);
            AnatomyFins(m,detail);
            AnatomyHead(m,detail);
            return m.Bake();
        }
        internal void Warm(){
            // Spread construction over approach frames. No catch-state event,
            // assets, or allocation happens at the detail switch itself.
            if(warmStage==10)return;
            int stage=warmStage++;
            if(stage==0){FishSkins3D.Get(Id);return;}
            bool detail=stage>=5;
            if(detail?high!=null:low!=null){staging=null;warmStage=detail?10:5;return;}
            switch(detail?stage-4:stage){
                case 1:staging=new FishParts();Skin(staging,detail);break;
                case 2:AnatomyFins(staging,detail);break;
                case 3:AnatomyHead(staging,detail);break;
                case 4:
                    if(detail)high=staging.Bake();else low=staging.Bake();
                    staging=null;
                    if(detail)warmStage=10;
                    break;
            }
        }
        readonly V3[] rayPoints=new V3[6];
        void DrawFinRays(View3D v,FishPart part,Basis3 basis,bool immersed,V3 up,float level){
            foreach(var ray in part.rays){
                int count=0;
                V3 prev=new V3();float previousH=0;
                for(int i=0;i<ray.count;i++){
                    V3 p=part.posed.Points[ray.offset+i];
                    float h=immersed?V3.Dot(up,p)-level:-1;
                    if(i>0&&(h>0)!=(previousH>0))
                        rayPoints[count++]=FinRayPoint(basis,V3.Lerp(prev,p,previousH/(previousH-h)));
                    if(h<=0)rayPoints[count++]=FinRayPoint(basis,p);
                    else if(count>0){
                        if(count>1)v.Strand(rayPoints,count,ray.color,ray.opacity);
                        count=0;
                    }
                    prev=p;previousH=h;
                }
                if(count>1)v.Strand(rayPoints,count,ray.color,ray.opacity);
            }
        }
        static V3 FinRayPoint(Basis3 basis,V3 p){
            V3 q=basis.Point(p);
            return q+new V3(0,0,-.0024f*basis.X.Length);
        }

        internal V3 Draw(View3D v,Basis3 basis,double time,float strength,float waterY){
            phase=time;
            energy=.275f+.725f*strength;
            float pixels=759*basis.X.Length/Math.Max(.075f,basis.Origin.Z);
            // Hysteresis prevents changing LOD at every small bob of the rod.
            bool detailed=pixels>=(current==high&&high!=null?199:219)&&Math.Abs(basis.X.Y)>basis.X.Length*.36f;
            if(detailed){if(high==null)high=Make(true);current=high;}
            else{if(low==null)low=Make(false);current=low;}
            gape=opening*(.32f+(.2f+.45f*energy)*(.5f+.5f*Sin(phase*.83)));
            float wave=type==Form.Eel?9.8f:type==Form.Ocean?4.8f:5.7f;
            V3 at=new V3(-.5f,-.024f*energy*Sin(phase*.56),0);
            V3 previous=new V3();
            for(int i=0;i<=Bones;i++){
                float s=i/(float)Bones;
                double cycle=phase-s*wave;
                float gain=type==Form.Eel?1.12f*s:type==Form.Ocean||type==Form.Shark?1.18f*s*s*s:.98f*s*s;
                float yaw=energy*(.074f+gain)*Sin(cycle);
                float pitch=energy*(.073f+.16f*s*s)*Sin(cycle+.84);
                float roll=.18f+energy*.32f*Cos(phase*.64-s*1.63);
                float c=Cos(yaw),d=Sin(yaw),q=Cos(pitch),p=Sin(pitch);
                V3 axis=new V3(c*q,p,d*q),lateral=new V3(-d,0,c);
                V3 down=V3.Cross(lateral,axis);
                if(i!=0)at+=(previous+axis)*(.5f/Bones);
                float b=Cos(roll),f=Sin(roll);
                spine[i]=new Basis3(at-axis*s,axis,down*b+lateral*f,lateral*b-down*f);
                ripples[i]=basis.Y.Y*(.006f*Sin(29*s+phase*.91)+.004f*Sin(19*s-phase*.62));
                previous=axis;
            }
            V3 mouth=On(0,MouthAngle(0),1);
            V3 jaw=spine[0].Point(new V3(type==Form.Pike?-.0145f:-.0052f,mouth.Y-.0017f,0));
            bool immersed=!float.IsInfinity(waterY);
            float tilt=immersed?.65f*waterY/Math.Max(.075f,basis.Origin.Z):0;
            V3 up=new V3(basis.X.Y-tilt*basis.X.Z,basis.Y.Y-tilt*basis.Y.Z,basis.Z.Y-tilt*basis.Z.Z);
            float level=Math.Max(waterY-basis.Origin.Y,V3.Dot(up,jaw)+.015f*basis.Y.Y);
            // Once it is entirely out of water, skip the per-vertex plane
            // evaluation. The maximum pose radius is less than .69 lengths.
            if(immersed&&level>.69f*up.Length)immersed=false;
            foreach(var part in current){
                var from=part.rest;var to=part.posed;
                float flap=part.joint==0?0:Sin(phase*.88-part.anchor.X*14+part.joint*.52)*(.13f+.34f*energy);
                for(int j=0;j<from.Points.Length;j++){
                    V3 p=from.Points[j],normal=from.Normals[j];
                    float w=part.jaw[j];
                    if(w>0)p+=new V3(-gape*w*.09f,gape*w,0);
                    if(part.joint!=0&&part.hinge[j]>0){
                        float t=flap*part.hinge[j];
                        float c=1-.5f*t*t,d=t*(1-.16667f*t*t);
                        V3 q=p-part.anchor;
                        if(part.joint==1){
                            p=part.anchor+new V3(q.X*c-q.Z*d,q.Y,q.Z*c+q.X*d);
                            normal=new V3(normal.X*c-normal.Z*d,normal.Y,normal.Z*c+normal.X*d);
                        }else{
                            p=part.anchor+new V3(q.X,q.Y*c-q.Z*d,q.Z*c+q.Y*d);
                            normal=new V3(normal.X,normal.Y*c-normal.Z*d,normal.Z*c+normal.Y*d);
                        }
                    }
                    int i=part.index[j];float mix=part.mix[j];
                    Basis3 b=spine[i],next=spine[i+1];
                    to.Points[j]=V3.Lerp(b.Point(p),next.Point(p),mix);
                    to.Normals[j]=V3.Lerp(b.Direction(normal),next.Direction(normal),mix);
                }
                if(immersed)part.surface.DrawCatch(v,basis,up,level,ripples);else v.Draw(to,basis);
                if(part.rays.Length>0)DrawFinRays(v,part,basis,immersed,up,level);
            }
            return basis.Point(jaw);
        }
    }
}
