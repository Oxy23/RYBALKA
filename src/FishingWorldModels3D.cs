using System;
using System.Collections.Generic;
using System.Drawing;

// Meshes seen in the world, not the illustrated species cards in the journal.
// +Y points down. The local fish runs snout to tail along X, with a length of 1.
// The drill is centred at its cutting edge and extends towards -Y.
internal static partial class FishingWorldModels3D {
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
    internal static void WarmFish(char family,int seed){
        if(fish==null||fish.Family!=family||fish.Id!=seed)fish=new SwimmingFish(family,seed);
        fish.Warm();
    }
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
            visible=new Mesh3(points,normals,new int[m.Triangles.Length*2],m.Color,m.Shine,m.Pattern,
                m.VertexColors==null?null:new int[capacity],m.UV==null?null:new PointF[capacity],m.SkinIndex,m.Alpha);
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
            if(source.VertexColors!=null)source.VertexColors.CopyTo(visible.VertexColors,0);
            if(source.UV!=null)source.UV.CopyTo(visible.UV,0);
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
                        if(visible.VertexColors!=null)visible.VertexColors[next]=Blend(source.VertexColors[last],source.VertexColors[current],t);
                        if(visible.UV!=null){
                            PointF ua=source.UV[last],ub=source.UV[current];
                            visible.UV[next]=new PointF(ua.X+(ub.X-ua.X)*t,ua.Y+(ub.Y-ua.Y)*t);
                        }
                        poly[n++]=next++;
                    }
                    if(height[current]<=plane)poly[n++]=current;
                    last=current;
                }
                for(int k=2;k<n;k++){dest[count++]=poly[0];dest[count++]=poly[k-1];dest[count++]=poly[k];}
            }
            waterEdge=next;
            visible.ActivePoints=next;visible.ActiveIndices=count;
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
            else if(family=='m'||id==117||id==118||id==151||id==121||id==102)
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
            else if((family=='d'&&(id<89||id>92))||family=='b'||id==143||id==137)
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
            // Representative colour and morphology, not a player-level
            // palette. The live texture can still contribute its fine detail.
            if(id==4){back=0x303a32;flank=0xa3a27d;belly=0xcfc2a5;fin=0xc75b37;}
            if(id==5){back=0x373f31;flank=0x867f5e;belly=0xd2c6af;fin=0x8f6c4a;}
            if(id==6){back=0x283831;flank=0xa4a897;belly=0xd8d3c3;fin=0x7d826e;}
            if(id==3){back=0x534a3b;flank=0x9d8668;belly=0xc9b69e;fin=0x746150;}
            if(id==101){back=0x344c47;flank=0x889789;belly=0xe6e1ba;fin=0x9a8b61;}
            if(id==146){h*=.84f;w*=1.47f;back=0x443329;flank=0x8c7957;belly=0xe1d1b3;}
            if(id==19||id==132||id==155)h*=.72f;
            if(id==140){h*=1.15f;w*=1.26f;}
            h*=.961f+.078f*((id*221)%163)/162f;
            w*=.955f+.086f*((id*117)%163)/162f;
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
