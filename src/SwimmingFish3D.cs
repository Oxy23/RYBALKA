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
        readonly float bodyEnd,jawStart,jawEnd,opening;
        readonly V3[] profile=new V3[16]; // vertical radius, centre height, lateral radius
        static readonly float[] station={0,.018f,.044f,.078f,.119f,.167f,.223f,.29f,.37f,.46f,.55f,.644f,.716f,.768f,.813f,.84f};
        static readonly float[] height={.124f,.226f,.365f,.49f,.65f,.784f,.891f,.96f,1,.98f,.90f,.718f,.489f,.34f,.275f,.27f};
        static readonly float[] width={.144f,.29f,.439f,.587f,.743f,.876f,.96f,1,.99f,.917f,.775f,.56f,.385f,.265f,.21f,.164f};
        const int Bones=40;
        readonly Basis3[] spine=new Basis3[Bones+1];
        readonly float[] ripples=new float[Bones+1];
        FishPart[] low,high,current,catalogParts;
        FishCatalogModels3D.Model catalog;
        bool catalogChecked;
        FishParts staging;
        int warmStage;
        double phase;
        float energy,gape;
        internal SwimmingFish(char family,int id){
            Id=id;Family=family;a=new Anatomy(family,id);type=a.type;shape=SpeciesProfiles3D.Get(id);
            bodyEnd=Id==27?.887f:type==Form.Eel?.98f:type==Form.Ray?.82f:type==Form.Burbot||type==Form.Catfish?.881f:.84f;
            // The mouth of a paddlefish opens under the BASE of the rostrum.
            // Keep the rostrum rigid, and move both lip seams and the hook.
            jawStart=Id==85?.217f:type==Form.Sturgeon?.065f*shape.Snout:type==Form.Shark?.040f:0;
            jawEnd=Id==85?.341f:jawStart+shape.Snout*(type==Form.Pike?.222f:type==Form.Catfish?.162f:type==Form.Zander?.127f:type==Form.Shark?.097f:
               type==Form.Perch?.107f:type==Form.Trout||type==Form.Goby?.098f:type==Form.Sturgeon?.047f:type==Form.Deep?.061f:.078f);
            opening=shape.Gape*(Id==104?.0027f:type==Form.Pike?.013f:type==Form.Catfish||type==Form.Zander?.022f:type==Form.Shark?.012f:.011f);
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
                    h*=.93f+.10f*Sin((x+.07f)*5);
                    y=a.h*(.075f-.20f*h)+.006f*(1-Smooth(x/.18f));break;
                case Form.Zander:
                    h*=1.08f-.08f*Smooth(x/.22f);
                    y=-.006f*Smooth(x/.4f);break;
                case Form.Pike:
                    // Tapered bill, raised orbital vault, broad gill arch, then
                    // a long muscular shoulder rather than two parallel jaws.
                    h=.154f+.19f*Smooth((x+.014f)/.078f)+.43f*Smooth((x-.045f)/.115f)+
                        .23f*Smooth((x-.148f)/.16f)-.166f*Smooth((x-.438f)/.239f)-
                        .583f*Smooth((x-.598f)/.222f)+.025f*Smooth((x-.803f)/.037f);
                    w=.374f+.243f*Smooth(x/.057f)+.47f*Smooth((x-.055f)/.156f)-
                        .91f*Smooth((x-.311f)/.52f);
                    y=.018f+.003f*Smooth(x/.08f)-.021f*Smooth((x-.045f)/.155f);
                    if(Id==132){h*=.53f;w*=.70f;y+=.009f*(1-Smooth(x/.17f));}
                    break;
                case Form.Sturgeon:
                    h=x<.2f?.13f+.59f*Smooth(x/.2f):h;
                    w=x<.20f?.21f+.55f*Smooth(x/.2f):w;
                    y=.026f*(1-Smooth(x/.27f));
                    if(Id==85&&x<.37f){
                        // Flattened blade widening at the tip, pinched neck
                        // and much taller filter-feeding head behind it.
                        h=.082f+.602f*Smooth((x-.14f)/.108f)+.316f*Smooth((x-.22f)/.128f);
                        w=.19f+.51f*Smooth(x/.048f)-.36f*Smooth((x-.077f)/.080f)
                            +.66f*Smooth((x-.145f)/.112f);
                        y=-.015f*(1-Smooth((x-.133f)/.097f));
                    }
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
                    // A loach has a muscular tail stock and a distinct fin.
                    // The other three taper continuously into a fin fold.
                    float nose=Id==104?.42f:Id==147?.36f:.25f;
                    float taper=nose+(.69f-nose)*Smooth(x/.069f)+.31f*Smooth((x-.049f)/.128f);
                    if(Id==27)taper-=.59f*Smooth((x-.421f)/.39f);
                    else taper-=(Id==147?.87f:.84f)*Smooth((x-.312f)/.578f);
                    h=taper;w=taper*(.90f+.10f*Smooth(x/.55f))*(1-.39f*Smooth((x-.55f)/.29f));break;
                case Form.Shark:
                    y=(Id==157?.014f:.023f)*(1-Smooth(x/.21f));
                    h*=1.08f*(.67f+.33f*Smooth(x/.13f));
                    w=.13f+.87f*Smooth((x+.017f)/.226f)-.86f*Smooth((x-.29f)/.55f);
                    break;
                case Form.Ocean:
                    if(Id==156||Id==135){h*=.80f+.28f*Smooth(x/.36f);w*=1.22f;}
                    break;
            }
            if(type==Form.Deep||type==Form.Perch||type==Form.Zander||type==Form.Carp){
                // Full cheeks and a defined, steep forehead. Width increases
                // more quickly than height just behind the rounded snout.
                float wedge=1-Smooth((x-.061f)/.17f);
                h*=1+.105f*wedge;
                w*=1+.22f*wedge;
                if(type==Form.Perch||type==Form.Deep)y+=.007f*wedge;
                if(type==Form.Perch)h*=1-.085f*wedge;
            }
            float head=1-Smooth((x-.055f)/.22f), peduncle=Smooth((x-.62f)/.20f);
            float neck=1+(shape.Head-1)*head, stock=1+(shape.Peduncle-1)*peduncle;
            if(type==Form.Sturgeon||type==Form.Shark){
                // Taper into the upper lobe instead of ending in a cut-off
                // cylinder. The end cap is enclosed by the cambered keel.
                float tuck=Smooth((x-.794f)/.046f);
                stock*=1-.76f*tuck;
                y-=.006f*tuck;
            }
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
                float square=(1-Smooth((x-.028f)/.185f))*(type==Form.Pike?.32f:.44f);
                s=Math.Sign(s)*((1-square)*Math.Abs(s)+square*(float)Math.Sqrt(Math.Abs(s)));
                c=Math.Sign(c)*((1-square)*Math.Abs(c)+square*(float)Math.Sqrt(Math.Abs(c)));
            }
            // The broad opercular plane becomes a real, softly recessed fold.
            float cx=Id==85?x-.151f:x;
            float cheek=.0074f*Smooth((cx-(Id==85?.046f:jawEnd*.4f))/.077f)*(1-Smooth((cx-.158f)/.094f));
            float gill=Id==104?0:1-Smooth(Math.Abs(x-GillX(angle))/.014f);
            float lift=raise+(cheek-.0059f*gill)*Smooth((angle-34)/39)*(1-Smooth((angle-109)/52));
            // Broad loin, narrower ventral keel and a slight groove where
            // the lateral-line canals sit, all tied to the same section.
            if(type!=Form.Flat&&type!=Form.Ray&&type!=Form.Eel){
                float muscle=Smooth((x-.137f)/.145f)*(1-Smooth((x-.559f)/.20f));
                float shoulder=(1-Smooth(Math.Abs(angle-65)/51))*.107f;
                s*=1+muscle*(shoulder-.034f*(1-Smooth(Math.Abs(angle-97)/9)));
            }
            float asym=type==Form.Flat?(EyeSide(side)?1.04f:.93f):1;
            // Rounded lower mandible extends past the upper lip; the
            // bridge of the snout narrows underneath the orbital arch.
            float tip=x;
            if(type==Form.Pike){
                tip-=(1-Smooth(x/.061f))*(.012f*Smooth((angle-78)/54)+.0065f*(1-Math.Abs(s)));
                lift+=.0034f*(1-Smooth(Math.Abs(x-.151f)/.055f))*
                    (1-Smooth(Math.Abs(angle-62)/37));
            }
            return new V3(tip,r.Y-r.X*c,side*(asym*r.Z*s+lift));
        }
        V3 Normal(float x,float angle,int side){
            V3 radial=On(x,angle+.62f,side)-On(x,angle-.62f,side);
            V3 axial=On(Math.Min(bodyEnd,x+.002f),angle,side)-On(Math.Max(0,x-.002f),angle,side);
            return V3.Cross(axial,radial).Unit*side;
        }
        float GillX(float angle){
            float t=Smooth((angle-31)/145);
            if(type==Form.Flat)return .137f+.086f*Sin(t*2.83f);
            return (Id==85?.347f:type==Form.Pike?.246f:type==Form.Catfish?.228f:type==Form.Eel?.131f:.194f)+
                .041f*Sin(t*2.9)+(type==Form.Zander?.027f:0);
        }
        bool EyeSide(int side){return Id==124?side>0:side<0;}
        float JawFraction(float x){return (x-jawStart)/(jawEnd-jawStart);}
        float LipMotion(float x){
            if(Id==104)return 0;
            float u=JawFraction(x);
            return (1-Smooth(u))*(jawStart>0?Smooth(u/.23f):1);
        }
        float MouthAngle(float x){
            float t=Smooth(JawFraction(x));
            if(type==Form.Pike)return 100+2*Sin(t*Tau*.5f)-5*t;
            if(jawStart>0)return 169-(Id==85?58:type==Form.Shark?47:35)*Smooth(JawFraction(x)/.72f);
            return (type==Form.Deep||Id==90||Id==91||Id==92?127:113)-18*t;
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
        bool UseCatalog(){
            if(!catalogChecked){
                catalogChecked=true;
                catalog=FishCatalogModels3D.Get(Id);
                if(catalog!=null){
                    catalogParts=new FishPart[catalog.Parts.Length];
                    for(int i=0;i<catalogParts.Length;i++){
                        Mesh3 m=catalog.Parts[i];
                        // Original texture meshes have no cut jaw. The same
                        // bend and roll animation still moves the whole fish.
                        catalogParts[i]=new FishPart(m,new float[m.Points.Length],
                            new float[m.Points.Length],0,new V3(),new FinRay[0]);
                    }
                }
            }
            return catalogParts!=null;
        }
        internal void Warm(){
            if(UseCatalog())return;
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
        readonly V3[] rayPoints=new V3[8];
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
            bool baked=UseCatalog();
            if(baked)current=catalogParts;
            else{
                float pixels=759*basis.X.Length/Math.Max(.075f,basis.Origin.Z);
                // Hysteresis prevents changing LOD at every small bob of the rod.
                bool close=current==high&&high!=null;
                bool detailed=pixels>=(close?199:219)&&
                    (float.IsInfinity(waterY)||Math.Abs(basis.X.Y)>basis.X.Length*.29f||pixels>=(close?265:292));
                if(detailed){if(high==null)high=Make(true);current=high;}
                else{if(low==null)low=Make(false);current=low;}
            }
            gape=opening*(.32f+(.2f+.45f*energy)*(.5f+.5f*Sin(phase*.83)));
            float wave=type==Form.Eel?9.8f:type==Form.Ocean?4.8f:5.7f;
            V3 at=new V3(-.5f,-.024f*energy*Sin(phase*.56),0);
            V3 previous=new V3();
            for(int i=0;i<=Bones;i++){
                float s=i/(float)Bones;
                double cycle=phase-s*wave;
                float gain=type==Form.Eel?1.12f*s:type==Form.Ocean||type==Form.Shark?1.18f*s*s*s:.98f*s*s;
                // A stiff caudal keel banks as a unit. Avoid stacking the
                // full body yaw and fin flutter on these large swept fins.
                if(type==Form.Shark||type==Form.Sturgeon)gain*=1-.38f*Smooth((s-.63f)/.37f);
                float yaw=energy*(.074f+gain)*Sin(cycle);
                float pitch=energy*(.073f+.16f*s*s)*Sin(cycle+.84);
                float roll=.064f+energy*.285f*Cos(phase*.64-s*1.63);
                float c=Cos(yaw),d=Sin(yaw),q=Cos(pitch),p=Sin(pitch);
                V3 axis=new V3(c*q,p,d*q),lateral=new V3(-d,0,c);
                V3 down=V3.Cross(lateral,axis);
                if(i!=0)at+=(previous+axis)*(.5f/Bones);
                float b=Cos(roll),f=Sin(roll);
                spine[i]=new Basis3(at-axis*s,axis,down*b+lateral*f,lateral*b-down*f);
                ripples[i]=basis.Y.Y*(.006f*Sin(29*s+phase*.91)+.004f*Sin(19*s-phase*.62));
                previous=axis;
            }
            V3 jaw;
            if(baked){
                V3 anchor=catalog.Mouth;
                int bone=Math.Max(0,Math.Min(Bones,(int)(anchor.X*Bones+.5f)));
                jaw=spine[bone].Point(anchor);
            }else{
                V3 mouth=On(0,MouthAngle(0),1);
                jaw=spine[0].Point(new V3(type==Form.Pike?-.0145f:-.0052f,mouth.Y-.0017f,0));
                if(Id==104)jaw=spine[0].Point(new V3(-.011f,.006f,0));
                if(jawStart>0){
                    float x=jawStart+.18f*(jawEnd-jawStart);
                    V3 p=On(x,MouthAngle(x),1);
                    jaw=spine[(int)(x*Bones+.5f)].Point(new V3(x,p.Y,0));
                }
            }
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
                if(part.joint==1&&(type==Form.Sturgeon||type==Form.Shark))flap*=.50f;
                // Membranes are translucent and lit from both faces; orient
                // the normal to the visible side as the fish rolls.
                V3 facing=new V3(basis.X.Z,basis.Y.Z,basis.Z.Z);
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
                    V3 posedNormal=V3.Lerp(b.Direction(normal),next.Direction(normal),mix);
                    to.Normals[j]=part.joint!=0&&V3.Dot(posedNormal,facing)>0?-posedNormal:posedNormal;
                }
                if(immersed)part.surface.DrawCatch(v,basis,up,level,ripples);else v.Draw(to,basis);
                if(part.rays.Length>0)DrawFinRays(v,part,basis,immersed,up,level);
            }
            return basis.Point(jaw);
        }
    }
}
