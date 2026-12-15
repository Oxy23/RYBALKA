using System;
using System.Collections.Generic;

// Meshes seen in the world, not the illustrated species cards in the journal.
// +Y points down. The local fish runs snout to tail along X, with a length of 1.
// The drill is centred at its cutting edge and extends towards -Y.
internal static class FishingWorldModels3D {
    const float Tau=6.28318530718f;
    static float Sin(double a){return (float)Math.Sin(a);}
    static float Cos(double a){return (float)Math.Cos(a);}
    static int Blend(int a,int b,float f){
        int r=(int)((a>>16)*(1-f)+(b>>16)*f);
        int g=(int)(((a>>8)&255)*(1-f)+((b>>8)&255)*f);
        int d=(int)((a&255)*(1-f)+(b&255)*f);
        return (r<<16)|(g<<8)|d;
    }

    // Only the active catch needs vertex storage. No per-frame construction
    // of meshes, images or random data; animation never touches the catch RNG.
    static SwimmingFish fish;
    static Mesh3[] drill;
    static PlaneCut[] drillCuts;
    internal static V3 DrawFish(View3D v,Basis3 origin,char family,int seed,float length,double phase,float strength,float waterY=float.PositiveInfinity){
        if(fish==null||fish.Family!=family||fish.Id!=seed)fish=new SwimmingFish(family,seed);
        var basis=new Basis3(origin.Origin,origin.X*length,origin.Y*length,origin.Z*length);
        return fish.Draw(v,basis,phase,Math.Max(0,Math.Min(1,strength)),waterY);
    }
    internal static void DrawAuger(View3D v,Basis3 origin,float length,double turn,float drilled=0){
        if(drill==null){
            drill=MakeAuger();
            drillCuts=new PlaneCut[drill.Length];
            for(int i=0;i<drill.Length;i++)drillCuts[i]=new PlaneCut(drill[i]);
        }
        float c=Cos(turn)*length,s=Sin(turn)*length;
        var spin=new Basis3(origin.Origin,origin.X*c+origin.Z*s,origin.Y*length,origin.Z*c-origin.X*s);
        float surface=-.13f*Math.Max(0,Math.Min(1,drilled))/Math.Max(.001f,length);
        foreach(var cut in drillCuts)v.Draw(cut.Above(surface),spin);
    }

    // Triangle/plane clipping with reusable storage for both the moving screw
    // and the live fish. Each partially visible triangle becomes 1 or 2 faces.
    sealed class PlaneCut {
        readonly Mesh3 source,visible;
        readonly float[] height;
        readonly int[] poly=new int[4];
        readonly V3[] segment=new V3[2];
        int waterEdge;
        internal PlaneCut(Mesh3 m){
            source=m;
            height=new float[m.Points.Length];
            for(int i=0;i<height.Length;i++)height[i]=m.Points[i].Y;
            int capacity=m.Points.Length+2*(m.Triangles.Length/3);
            V3[] points=new V3[capacity];
            V3[] normals=m.Normals==null?null:new V3[capacity];
            visible=new Mesh3(points,normals,new int[m.Triangles.Length*2],m.Color,m.Shine,m.Pattern);
        }
        internal void DrawCatch(View3D v,Basis3 basis,V3 up,float level,float[] ripples){
            for(int i=0;i<height.Length;i++){
                V3 p=source.Points[i];
                int bone=Math.Max(0,Math.Min(ripples.Length-1,(int)(p.X*(ripples.Length-1)+.5f)));
                height[i]=V3.Dot(up,p)-ripples[bone];
            }
            Mesh3 dry=Above(level);
            if(dry==null)return;
            v.Draw(dry,basis);
            // Depth-tested specular slivers where wet skin breaks the surface.
            if(dry!=visible||source.Pattern!=4)return;
            for(int i=height.Length;i<waterEdge;i+=2){
                segment[0]=basis.Point(visible.Points[i]);
                segment[1]=basis.Point(visible.Points[i+1]);
                v.Strand(segment,2,0xaed4dd,.53f);
            }
        }
        internal Mesh3 Above(float plane){
            int inside=0;
            for(int i=0;i<height.Length;i++)if(height[i]<=plane)inside++;
            if(inside==0)return null;
            if(inside==height.Length)return source;
            source.Points.CopyTo(visible.Points,0);
            if(source.Normals!=null)source.Normals.CopyTo(visible.Normals,0);
            int next=source.Points.Length,count=0;
            int[] src=source.Triangles,dest=visible.Triangles;
            for(int i=0;i<src.Length;i+=3){
                int last=src[i+2],n=0;
                for(int k=0;k<3;k++){
                    int current=src[i+k];
                    var a=source.Points[last];var b=source.Points[current];
                    if((height[last]<=plane)!=(height[current]<=plane)){
                        float t=(plane-height[last])/(height[current]-height[last]);
                        visible.Points[next]=V3.Lerp(a,b,t);
                        if(visible.Normals!=null)visible.Normals[next]=V3.Lerp(source.Normals[last],source.Normals[current],t).Unit;
                        poly[n++]=next++;
                    }
                    if(height[current]<=plane)poly[n++]=current;
                    last=current;
                }
                for(int k=2;k<n;k++){dest[count++]=poly[0];dest[count++]=poly[k-1];dest[count++]=poly[k];}
            }
            waterEdge=next;
            Array.Clear(dest,count,dest.Length-count);
            return visible;
        }
    }

    sealed class Surface {
        readonly List<V3> p=new List<V3>(),n=new List<V3>();
        readonly List<int> indices=new List<int>();
        readonly int color;
        readonly float shine;
        readonly byte texture;
        internal Surface(int tint,float gloss,byte pattern){color=tint;shine=gloss;texture=pattern;}
        internal int Vertex(V3 point,V3 normal){
            n.Add(normal);p.Add(point);return p.Count-1;
        }
        internal void Face(int a,int b,int c){
            indices.Add(a);indices.Add(b);indices.Add(c);
        }
        internal void Quad(int a,int b,int c,int d){Face(a,b,c);Face(a,c,d);}
        internal void Tri(V3 a,V3 b,V3 c){
            Face(p.Count,p.Count+1,p.Count+2);p.Add(a);p.Add(b);p.Add(c);
        }
        internal void Quad(V3 a,V3 b,V3 c,V3 d){
            Quad(p.Count,p.Count+1,p.Count+2,p.Count+3);p.Add(a);p.Add(b);p.Add(c);p.Add(d);
        }
        internal Mesh3 Mesh(){
            if(p.Count==0)return null;
            return new Mesh3(p.ToArray(),n.Count==p.Count?n.ToArray():null,indices.ToArray(),color,shine,texture);
        }
    }
    sealed class Parts {
        readonly List<Surface> items=new List<Surface>();
        internal Surface Add(int color,float shine=.1f,byte pattern=0){
            var surface=new Surface(color,shine,pattern);items.Add(surface);return surface;
        }
        internal Mesh3[] Bake(){
            var meshes=new List<Mesh3>();
            foreach(var part in items){var m=part.Mesh();if(m!=null)meshes.Add(m);}
            return meshes.ToArray();
        }
    }

    // The catalog's letters represent feeding habits, not strictly body shape.
    // Stable species indices disambiguate e.g. burbot/eel and cod/halibut.
    enum Form { Silver,Deep,Carp,Perch,Pike,Zander,Trout,Grayling,Catfish,Burbot,
                Eel,Sturgeon,Flat,Cod,Ocean,Shark,Goby,Ray }
    sealed class Anatomy {
        internal Form type;
        internal float h,w;
        internal int back,flank,belly,fin;
        void Set(Form t,float tall,float wide,int dark,int side,int underside,int fins){
            type=t;h=tall;w=wide;back=dark;flank=side;belly=underside;fin=fins;
        }
        internal Anatomy(char family,int id){
            if(id==28||id==104||id==147||id==27)
                Set(Form.Eel,.041f,.039f,0x243b35,0x73774c,0xe2d9a8,0x565c48);
            else if(id==105||(id>=122&&id<=127)||id==158)
                Set(Form.Flat,id==124?.256f:.195f,.032f,0x534d37,0x998258,0xc3ac78,0x8e7449);
            else if(id==145)
                Set(Form.Ray,.225f,.039f,0x594d42,0x97795d,0xc8b697,0x867058);
            else if(id==144||id==157)
                Set(Form.Shark,.094f,.085f,0x284456,0x75939d,0xe0e4de,0x465f71);
            else if(family=='u'||id==85)
                Set(Form.Sturgeon,.081f,.078f,0x313d44,0x79878a,0xdedbc8,0x6a726c);
            else if(id==5||id==101||id==132)
                Set(Form.Pike,.081f,.055f,0x273c2c,0x70834a,0xeee4bd,0xb67e43);
            else if(family=='j'||id==111||id==146)
                Set(Form.Catfish,.107f,.118f,0x243732,0x566857,0xdbd6b9,0x4c5d53);
            else if(family=='m'||id==118||id==151||id==121||id==102)
                Set(Form.Burbot,.085f,.078f,0x39402f,0x7d7546,0xe0d4a0,0x68603c);
            else if(family=='q'||id==154||id==152||id==41)
                Set(Form.Goby,.096f,.096f,0x443d32,0x86734e,0xd6c5a1,0x8c704a);
            else if(family=='g')
                Set(Form.Zander,.104f,.069f,0x30443b,0xa7b393,0xeeeada,0x78876f);
            else if(family=='e'||id==44||id==120||id==159)
                Set(Form.Perch,id==43||id==98?.19f:.147f,.072f,0x243f30,0xa9b54b,0xe8dcac,0xe76429);
            else if(family=='o'||family=='i'||id==54)
                Set(Form.Trout,.103f,.068f,0x29433c,0x9caea1,0xf2e5ce,0xbd7961);
            else if(family=='n')
                Set(Form.Grayling,.11f,.062f,0x29494d,0x94b2b3,0xe4ddca,0x965e54);
            else if(family=='d'||family=='b'||id==143||id==137)
                Set(Form.Deep,id==3||id==143?.197f:.167f,.063f,0x514b36,0xc3a96d,0xe9dcad,0x787462);
            else if(family=='h'||family=='k'||family=='r')
                Set(Form.Carp,.159f,.101f,0x493c27,0xd2994c,0xf4deaa,0xac542e);
            else if(family=='w'||id==113||id==116||id==119)
                Set(Form.Cod,.104f,.076f,0x394839,0x8f946c,0xe4dfc6,0x6a7359);
            else if(family=='x')
                Set(Form.Ocean,id==156?.14f:.091f,.081f,0x173b58,0x77a4b7,0xe1e6e8,0x425979);
            else Set(Form.Silver,family=='t'||family=='c'?.084f:.128f,.066f,
                     0x314e51,0xb6c4c0,0xf0f0d8,family=='a'||family=='l'?0xd4512c:0x708482);
            if(id==32||id==17||id==18||id==35||id==36){back=0x465851;flank=0xb9c5b5;belly=0xe7e6d9;fin=0x6a7c7c;}
            if(id==120||id==159){back=0x842f22;flank=0xec874d;belly=0xffdb9c;fin=0xbe4931;}
            if(id==10){back=0x293d25;flank=0x81843b;fin=0x6c572e;}
            h*=.964f+.012f*(id%7);
            w*=.97f+.015f*(id%5);
        }
    }

    sealed class SwimmingFish {
        internal readonly char Family;
        internal readonly int Id;
        readonly Anatomy a;
        readonly Form type;
        readonly Mesh3[] rest,posed;
        readonly PlaneCut[] waterCut;
        readonly float[] ripples=new float[Bones+1];
        const int Bones=32;
        readonly Basis3[] spine=new Basis3[Bones+1];
        // Nonuniform cross sections place additional rings on the head and tail stock.
        static readonly float[] station={0,.032f,.070f,.113f,.16f,.219f,.29f,.37f,.46f,.55f,.644f,.716f,.768f,.813f,.84f};
        static readonly float[] height={.124f,.285f,.434f,.58f,.72f,.85f,.96f,1,.98f,.90f,.718f,.489f,.34f,.275f,.27f};
        static readonly float[] width={.144f,.367f,.554f,.716f,.856f,.96f,1,.988f,.917f,.775f,.56f,.385f,.265f,.21f,.164f};
        readonly V3[] ring=new V3[station.Length]; // half height, vertical centre, half width
        readonly float bodyEnd;
        internal SwimmingFish(char family,int id){
            Id=id;Family=family;a=new Anatomy(family,id);type=a.type;
            bodyEnd=type==Form.Eel?.98f:type==Form.Ray?.68f:type==Form.Burbot||type==Form.Catfish?.881f:.84f;
            for(int i=0;i<ring.Length;i++)ring[i]=Section(i);
            var parts=new Parts();
            Skin(parts);
            Fins(parts);
            Markings(parts);
            rest=parts.Bake();
            posed=new Mesh3[rest.Length];waterCut=new PlaneCut[rest.Length];
            for(int i=0;i<rest.Length;i++){
                var m=rest[i];
                posed[i]=new Mesh3(new V3[m.Points.Length],m.Normals==null?null:new V3[m.Normals.Length],
                                   m.Triangles,m.Color,m.Shine,m.Pattern);
                waterCut[i]=new PlaneCut(posed[i]);
            }
        }

        V3 Section(int i){
            float h=height[i],w=width[i],x=station[i],y=0;
            switch(type){
                case Form.Deep:case Form.Carp:
                    y=a.h*(.165f-.29f*h);break;
                case Form.Pike:case Form.Sturgeon:
                    if(i<6){h*=.47f+.12f*Math.Max(0,i-1);w*=1.08f;}
                    y=.0075f*(1-h);break;
                case Form.Catfish:case Form.Goby:case Form.Burbot:
                    h=(float)Math.Sqrt(h)*(1.08f-.36f*x);
                    w=(float)Math.Sqrt(w)*Math.Max(.25f,1.24f-1.15f*x);break;
                case Form.Flat:case Form.Ray:
                    h*=1.1f-.42f*Math.Max(0,x-.36f);break;
                case Form.Eel:
                    h=w=(float)Math.Pow(Math.Sin(.13+x*3.47),.42);
                    if(i==ring.Length-1)h=w=.12f;break;
            }
            return new V3(a.h*h,y,a.w*w);
        }
        float X(int i){return station[i]*bodyEnd/.84f;}
        V3 Radius(float x){
            int i=1;
            while(i<ring.Length-1&&X(i)<x)i++;
            return V3.Lerp(ring[i-1],ring[i],Math.Min(1,Math.Max(0,(x-X(i-1))/(X(i)-X(i-1)))));
        }
        // angle zero is dorsal; 90 degrees points laterally towards the flank.
        V3 On(float x,float angle,int side,float lift=0){
            var r=Radius(x);float t=angle*Tau/360;
            return new V3(x,r.Y-r.X*Cos(t),side*(r.Z*Sin(t)+lift));
        }
        int SkinVertex(Surface m,int i,int j,int side){
            float x=X(i),angle=j*30;
            V3 along=On(X(Math.Min(ring.Length-1,i+1)),angle,side)-On(X(Math.Max(0,i-1)),angle,side);
            V3 around=On(x,angle+1,side)-On(x,angle-1,side);
            return m.Vertex(On(x,angle,side),V3.Cross(along,around).Unit*side);
        }
        void Skin(Parts parts){
            int[] colors={a.back,Blend(a.back,a.flank,.5f),a.flank,Blend(a.flank,a.belly,.32f),a.belly,a.belly};
            if(type==Form.Trout)colors[3]=Blend(0xe5847b,a.flank,Id==8?.19f:.69f);
            for(int j=0;j<6;j++){
                Surface m=parts.Add(colors[j],j<4?.27f:.15f,4);
                for(int s=-1;s<=1;s+=2){
                    int lastA=SkinVertex(m,0,j,s),lastB=SkinVertex(m,0,j+1,s);
                    for(int i=1;i<ring.Length;i++){
                        int nextA=SkinVertex(m,i,j,s),nextB=SkinVertex(m,i,j+1,s);
                        m.Quad(lastA,nextA,nextB,lastB);lastA=nextA;lastB=nextB;
                    }
                }
            }
            var lips=parts.Add(Blend(a.back,a.fin,.46f));
            for(int s=-1;s<=1;s+=2)for(int j=0;j<6;j++){
                lips.Tri(new V3(0,ring[0].Y,0),On(0,30*j,s),On(0,30*j+30,s));
                lips.Tri(new V3(bodyEnd,ring[ring.Length-1].Y,0),On(bodyEnd,30*j,s),On(bodyEnd,30*j+30,s));
            }
        }

        // Continuous, forked caudal membrane with a different planform for
        // rounded tails, deeply forked pelagic tails and the longer upper lobe.
        void Tail(Surface fin,Surface shade){
            float root=bodyEnd-.035f;
            bool rounded=type==Form.Catfish||type==Form.Goby||type==Form.Burbot||type==Form.Eel||type==Form.Flat;
            bool swept=type==Form.Shark||type==Form.Sturgeon;
            float span=type==Form.Eel?.026f:type==Form.Ray?.009f:rounded?.086f:type==Form.Ocean?.169f:.132f;
            V3 prev=new V3(),last=new V3();
            for(int i=-8;i<=8;i++){
                float u=i/8f,t=Math.Abs(u);
                float edge=rounded?1-.055f*t*t:1-(type==Form.Ocean?.127f:.086f)*(1-t)-.009f*t*t;
                if(swept&&u>0)edge-=.061f*u;
                if(type==Form.Ray)edge=1-.036f*t;
                var start=new V3(root+.016f*t,a.h*.205f*u,0);
                var end=new V3(edge,span*u*(swept&&u<0?1.32f:1),.012f*(1-t*t));
                if(i>-8)(i%3==0?shade:fin).Quad(prev,start,end,last);
                prev=start;last=end;
            }
        }
        void Ridge(Surface fin,Surface ray,float left,float right,float height,int count,bool spike=false){
            V3 prev=new V3(),last=new V3();
            for(int i=0;i<=count;i++){
                float t=(float)i/count,x=left+(right-left)*t;
                var r=Radius(x);
                float rim=r.Y-Math.Sign(height)*r.X;
                float arch=spike?(i%2==0?.72f:1)*(1-.42f*t):Sin(t*2.7+.23)*.59f+.38f;
                if(i==0||i==count)arch=.08f;
                float sail=Math.Min(.071f,Math.Abs(height)*.72f);
                V3 start=new V3(x,rim+.006f*Math.Sign(height),0);
                V3 end=new V3(x+sail*arch,rim-height*arch,.009f*Sin(t*3));
                if(i!=0)(i%3==0?ray:fin).Quad(prev,start,end,last);
                prev=start;last=end;
            }
        }
        void Fins(Parts parts){
            var fin=parts.Add(a.fin,.17f);
            var ray=parts.Add(Blend(a.fin,a.back,.40f),.12f);
            var dorsal=parts.Add(Blend(a.back,a.flank,.47f),.11f);
            var crest=parts.Add(Blend(a.back,a.flank,.14f));
            Tail(fin,ray);
            switch(type){
                case Form.Pike:case Form.Sturgeon:
                    Ridge(dorsal,ray,.59f,.78f,.081f,8);break;
                case Form.Perch:case Form.Zander:case Form.Goby:
                    Ridge(dorsal,crest,.204f,.506f,.124f,15,true);
                    Ridge(dorsal,crest,.508f,.704f,.063f,9);break;
                case Form.Cod:
                    Ridge(dorsal,crest,.214f,.392f,.084f,7);
                    Ridge(dorsal,crest,.397f,.577f,.07f,7);
                    Ridge(dorsal,crest,.58f,.748f,.056f,6);break;
                case Form.Grayling:
                    Ridge(dorsal,ray,.197f,.624f,.155f,14);break;
                case Form.Trout:
                    Ridge(dorsal,crest,.326f,.501f,.095f,8);
                    Ridge(dorsal,crest,.663f,.735f,.025f,5);break;
                case Form.Eel:case Form.Flat:case Form.Burbot:
                    Ridge(dorsal,ray,type==Form.Flat?.11f:.26f,bodyEnd-.036f,.036f,17);break;
                case Form.Catfish:Ridge(dorsal,crest,.246f,.34f,.06f,6);break;
                case Form.Ray:break;
                default:
                    Ridge(dorsal,crest,type==Form.Carp?.25f:.31f,type==Form.Carp?.69f:.517f,type==Form.Shark?.163f:.101f,9);break;
            }
            if(type==Form.Ray||type==Form.Flat||type==Form.Eel||type==Form.Catfish||type==Form.Burbot){
                if(type!=Form.Ray)Ridge(fin,ray,type==Form.Flat?.16f:.365f,bodyEnd-.016f,-.041f,15);
            }else Ridge(fin,ray,type==Form.Deep?.47f:.593f,.758f,-.061f,8);
            for(int side=-1;side<=1;side+=2){
                if(type==Form.Ray){
                    V3 wing=new V3(.39f,side*.389f,0);
                    for(int i=0;i<10;i++)fin.Tri(On(.08f+i*.054f,side<0?0:180,1),On(.134f+i*.054f,side<0?0:180,1),wing);
                    continue;
                }
                float x=(type==Form.Pike?.281f:type==Form.Eel?.109f:.223f);
                V3 b=On(x,98,side);
                V3 tip=b+new V3(.143f,.081f,side*(type==Form.Shark?.19f:.05f));
                V3 mid=b+new V3(.121f,.033f,side*.054f);
                V3 low=On(x+.036f,126,side);
                fin.Quad(b,mid,tip,low);
                ray.Tri(b,mid,b+new V3(.091f,.011f,side*.038f));
                if(type!=Form.Eel&&type!=Form.Flat&&type!=Form.Catfish){
                    V3 start=On(.383f,153,side);
                    fin.Tri(start,On(.482f,171,side),start+new V3(.108f,.08f,.041f*side));
                }
            }
        }

        void Eye(Surface iris,Surface pupil,Surface glint,int side,float x,float angle,float radius){
            V3 centre=On(x,angle,side,.007f);
            V3 axis=new V3(0,0,side);
            V3 outer=new V3(),inner=new V3();
            for(int i=0;i<=10;i++){
                V3 radial=new V3(Cos(i*Tau/10),Sin(i*Tau/10),0)*radius;
                V3 edge=centre+radial;
                V3 shade=centre+radial*.615f+axis*.003f;
                if(i>0){
                    iris.Quad(outer,edge,shade,inner);
                    pupil.Tri(inner,shade,centre+axis*.005f);
                }
                outer=edge;inner=shade;
            }
            V3 p=centre+axis*.007f;
            glint.Tri(p+new V3(-radius*.53f,-radius*.34f,0),p+new V3(-radius*.19f,-radius*.58f,0),p);
        }
        void Markings(Parts parts){
            var black=parts.Add(0x101b19);
            var gold=parts.Add(type==Form.Silver?0xe19036:0xf7d882,.27f);
            var silver=parts.Add(0xfafbe7,.30f);
            var dark=parts.Add(Blend(a.back,0x151b15,.30f));
            var spot=parts.Add(type==Form.Pike?0xd8d17e:type==Form.Flat?0xc37840:Blend(a.back,a.belly,.70f),.14f);
            bool barbels=type==Form.Catfish||type==Form.Carp||type==Form.Burbot||type==Form.Sturgeon;
            for(int s=-1;s<=1;s+=2){
                float ex=type==Form.Pike?.173f:type==Form.Eel?.066f:.113f;
                float r=type==Form.Eel?.011f:type==Form.Catfish||type==Form.Pike?.017f:.024f;
                if(type==Form.Flat){
                    if(s<0){Eye(gold,black,silver,s,.109f,73,.017f);Eye(gold,black,silver,s,.129f,95,.017f);}
                }else Eye(gold,black,silver,s,ex,65,r);
                for(int j=0;j<5;j++){
                    float t=j/5f,u=(j+1)/5f;
                    float x=ex+.057f+.036f*Sin(t*3),next=ex+.057f+.036f*Sin(u*3);
                    dark.Quad(On(x,43+96*t,s,.002f),On(x+.007f,43+96*t,s,.002f),
                              On(next+.007f,43+96*u,s,.002f),On(next,43+96*u,s,.002f));
                }
                float jaw=type==Form.Pike?.16f:type==Form.Catfish?.115f:.075f;
                for(int j=0;j<3;j++){
                    float x=j*jaw/3,n=(j+1)*jaw/3;
                    dark.Quad(On(x,91+j*7,s,.002f),On(x,99+j*7,s,.002f),On(n,106+j*7,s,.002f),On(n,98+j*7,s,.002f));
                }
                if(type==Form.Perch||type==Form.Zander||type==Form.Ocean){
                    int bands=type==Form.Ocean?11:type==Form.Zander?8:6;
                    for(int i=0;i<bands;i++){
                        float x=.254f+i*.484f/bands;
                        float width=(.31f+.086f*Cos(3*i))*.484f/bands;
                        float reach=(type==Form.Perch?113:type==Form.Zander?92:69)-11*Cos(i*3);
                        for(int j=0;j<4;j++){
                            float t=j*.25f,u=t+.25f;
                            float x0=x+.017f*Sin(4*t+i),x1=x+.017f*Sin(4*u+i);
                            dark.Quad(On(x0,reach*t,s,.002f),On(x0+width*(1-.83f*t),reach*t,s,.002f),
                                      On(x1+width*(1-.83f*u),reach*u,s,.002f),On(x1,reach*u,s,.002f));
                        }
                    }
                }
                if(type==Form.Pike||type==Form.Trout||type==Form.Burbot||type==Form.Flat||type==Form.Cod){
                    for(int j=0;j<26;j++){
                        float x=.238f+(j%9)*.055f+.017f*Sin(j*2.6);
                        float angle=33+32*(j/9)+11*Cos(j*1.72);
                        float d=type==Form.Pike?.016f:.009f;
                        var mark=type==Form.Pike||type==Form.Flat||j%4==0?spot:dark;
                        mark.Quad(On(x-d,angle,s,.003f),On(x,angle-6,s,.003f),On(x+d,angle,s,.003f),On(x,angle+6,s,.003f));
                    }
                }
                if(type==Form.Sturgeon)for(int j=0;j<14;j++){
                    float x=.244f+.038f*j;
                    spot.Tri(On(x-.019f,82,s,.003f),On(x,73,s,.008f),On(x+.013f,88,s,.002f));
                }
                if(barbels){
                    int count=type==Form.Catfish?3:1;
                    for(int k=0;k<count;k++){
                        V3 start=On(.044f,105+22*k,s);
                        float reach=type==Form.Catfish?(k==0?.291f:.147f):.072f;
                        V3 prev=start;
                        for(int j=1;j<=6;j++){
                            float t=j/6f;
                            V3 tip=start+new V3(reach*(t*t*1.3f-.44f*t),(.055f+.033f*k)*t*t-.022f*Sin(t*4),
                                                s*reach*(.42f+.08f*k)*Sin(2*t));
                            dark.Quad(prev,prev+new V3(0,.01f*(1.1f-t),0),tip+new V3(0,.01f*(1.04f-t),0),tip);
                            prev=tip;
                        }
                    }
                }
            }
        }

        // Integrate unit tangents instead of translating a rigid cutout. The
        // tail wave travels away from the jaw; every fin and eye shares its
        // socket with the skin. A change in the fight load varies the stroke.
        internal V3 Draw(View3D v,Basis3 basis,double phase,float strength,float waterY){
            float energy=.275f+.725f*strength;
            float wave=type==Form.Eel?9.8f:5.7f;
            V3 at=new V3(-.5f,-.024f*energy*Sin(phase*.56),0);
            V3 previous=new V3();
            for(int i=0;i<=Bones;i++){
                float s=i/(float)Bones;
                double cycle=phase-s*wave;
                float yaw=energy*(.074f+(type==Form.Eel?1.12f*s:.98f*s*s))*Sin(cycle);
                float pitch=energy*(.073f+.16f*s*s)*Sin(cycle+.84);
                float roll=.18f+energy*.37f*Cos(phase*.64-s*1.63);
                float c=Cos(yaw),d=Sin(yaw),q=Cos(pitch),p=Sin(pitch);
                V3 axis=new V3(c*q,p,d*q),lateral=new V3(-d,0,c);
                V3 down=V3.Cross(lateral,axis);
                if(i!=0)at+=(previous+axis)*(.5f/Bones);
                float b=Cos(roll),f=Sin(roll);
                spine[i]=new Basis3(at-axis*s,axis,down*b+lateral*f,lateral*b-down*f);
                ripples[i]=basis.Y.Y*(.006f*Sin(29*s+phase*.91)+.004f*Sin(19*s-phase*.62));
                previous=axis;
            }
            V3 jaw=spine[0].Point(new V3(0,ring[0].Y,0));
            bool immersed=!float.IsInfinity(waterY);
            // Express the camera-space surface in local coordinates; allow a
            // small tilt to match the downward sight line over the ice hole.
            float tilt=immersed?.65f*waterY/Math.Max(.075f,basis.Origin.Z):0;
            V3 up=new V3(basis.X.Y-tilt*basis.X.Z,basis.Y.Y-tilt*basis.Y.Z,basis.Z.Y-tilt*basis.Z.Z);
            float level=Math.Max(waterY-basis.Origin.Y,V3.Dot(up,jaw)+.015f*basis.Y.Y);
            for(int i=0;i<rest.Length;i++){
                var from=rest[i];var to=posed[i];
                for(int j=0;j<from.Points.Length;j++){
                    V3 p=from.Points[j];
                    Basis3 bone=spine[Math.Max(0,Math.Min(Bones,(int)(p.X*Bones+.5f)))];
                    to.Points[j]=bone.Point(p);
                    if(from.Normals!=null)to.Normals[j]=bone.Direction(from.Normals[j]);
                }
                if(immersed)waterCut[i].DrawCatch(v,basis,up,level,ripples);else v.Draw(to,basis);
            }
            return basis.Point(jaw);
        }
    }

    // Round lathed pieces of the drill. Capping is needed only on exposed ends.
    static void Tube(Surface m,V3 from,V3 to,float r,float end,int sides=8,bool caps=false){
        V3 axis=(to-from).Unit;
        V3 x=V3.Cross(axis,new V3(0,0,1)).Unit,z=V3.Cross(axis,x).Unit;
        int first=-1;
        for(int i=0;i<sides;i++){
            V3 radius=x*Cos(Tau*i/sides)+z*Sin(Tau*i/sides);
            int k=m.Vertex(from+radius*r,radius);
            m.Vertex(to+radius*end,radius);
            if(i==0)first=k;
        }
        int a=caps?m.Vertex(from,-axis):0,b=caps?m.Vertex(to,axis):0;
        for(int i=0;i<sides;i++){
            int u=first+2*i,w=first+2*((i+1)%sides);
            m.Quad(u,w,w+1,u+1);
            if(caps){m.Face(a,w,u);m.Face(b,u+1,w+1);}
        }
    }
    static void Grip(Surface rubber,Surface accent,float x,float top){
        Tube(rubber,new V3(x,top,0),new V3(x,top+.128f,0),.026f,.024f,10,true);
        Tube(accent,new V3(x,top+.007f,0),new V3(x,top+.026f,0),.029f,.029f,10);
        Tube(accent,new V3(x,top+.108f,0),new V3(x,top+.127f,0),.027f,.027f,10);
        Tube(rubber,new V3(x,top+.044f,0),new V3(x,top+.087f,0),.027f,.026f,10);
    }
    static Mesh3[] MakeAuger(){
        var parts=new Parts();
        Surface steel=parts.Add(0xb2cbd8,.39f),enamel=parts.Add(0x168889,.28f);
        Surface edge=parts.Add(0x92e1d8,.3f),under=parts.Add(0x06565e,.16f);
        Surface accent=parts.Add(0xf47731,.14f),rubber=parts.Add(0x263645,.06f,2);
        Tube(enamel,new V3(0,0,0),new V3(0,-.617f,0),.018f,.018f,12);
        Tube(steel,new V3(0,-.584f,0),new V3(0,-.708f,0),.014f,.014f,10);
        Tube(rubber,new V3(0,-.598f,0),new V3(0,-.654f,0),.024f,.024f,10);
        Tube(accent,new V3(0,-.619f,0),new V3(0,-.631f,0),.025f,.025f,10);
        // A single continuous steel helix, with a bright chamfer and dark
        // underside. The crank and cutter rotate about the same column.
        V3 prevRoot=new V3(),prevRim=new V3(),prevBottom=new V3();
        const int steps=64;
        for(int j=0;j<=steps;j++){
            float t=(float)j/steps,angle=t*Tau*3.77f;
            V3 radial=new V3(Cos(angle),0,Sin(angle));
            V3 axis=new V3(0,-.022f-.506f*t,0);
            V3 root=axis+radial*.015f;
            V3 rim=axis+radial*(.099f-.032f*Math.Max(0,1-18*(1-t)))+new V3(0,-.012f,0);
            V3 bottom=rim+new V3(0,.011f,0);
            if(j>0){
                enamel.Quad(prevRoot,prevRim,rim,root);
                edge.Quad(prevRim,prevBottom,bottom,rim);
                under.Quad(prevRoot,root,bottom,prevBottom);
            }
            prevRoot=root;prevRim=rim;prevBottom=bottom;
        }
        var cutters=parts.Add(0xb2cbd8,.39f);var lipSteel=parts.Add(0x263645);
        for(int side=-1;side<=1;side+=2){
            float s=side;
            V3 a=new V3(.009f*s,-.026f,-.014f*s),b=new V3(.094f*s,-.04f,-.032f*s);
            V3 c=new V3(.098f*s,-.003f,.023f*s),d=new V3(.01f*s,0,.018f*s);
            cutters.Quad(a,b,c,d);
            V3 lip=new V3(0,.003f,-.012f*s);
            lipSteel.Quad(d,c,c+lip,d+lip);
        }
        V3 elbow=new V3(.163f,-.701f,0),knee=new V3(.163f,-.846f,0);
        V3 top=new V3(-.131f,-.87f,0);
        Tube(steel,new V3(-.011f,-.698f,0),elbow,.012f,.012f);
        Tube(steel,elbow,knee,.012f,.012f);
        Tube(steel,knee,top,.012f,.012f);
        Tube(steel,top,new V3(-.131f,-.985f,0),.012f,.012f);
        Grip(rubber,accent,.163f,-.837f);
        Grip(rubber,accent,-.131f,-1);
        return parts.Bake();
    }
}
