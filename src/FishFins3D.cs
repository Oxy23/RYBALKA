using System;

internal static partial class FishingWorldModels3D {
    sealed partial class SwimmingFish {
        struct Ray3 {
            internal V3 foot,tip;
            internal float rib;
            internal Ray3(V3 a,V3 b,float stripe){foot=a;tip=b;rib=stripe;}
        }
        // A thin, curved translucent membrane with bony rays on both sides.
        // Each ray has width, crest and spread instead of striped ribbons.
        // Phased joint bends are evaluated when the caught fish is posed.
        void Membrane(FishParts parts,Ray3[] rays,V3 normal,int color,int joint,V3 anchor,bool detail,float thickness){
            var surface=parts.Add(color,detail?.26f:.19f,0,joint,anchor,alpha:detail?(byte)214:(byte)225);
            int steps=detail?3:2;
            int[] near=new int[(steps+1)*rays.Length];
            for(int i=0;i<rays.Length;i++){
                float angle=(float)i/(rays.Length-1),margin=Sin(angle*(float)Math.PI);
                V3 span=rays[i].tip-rays[i].foot;
                for(int j=0;j<=steps;j++){
                    float s=(float)j/steps,round=Sin(s*(float)Math.PI);
                    float wobble=(.005f+.51f*thickness)*margin*round*Cos(angle*Tau);
                    V3 p=rays[i].foot+span*s+normal*wobble;
                    int col=Blend(Blend(color,a.back,.19f*(1-s)+rays[i].rib*.14f),a.belly,.20f*s*s);
                    V3 n=(normal+span.Unit*(.25f*(s-.5f))).Unit;
                    int k=i*(steps+1)+j;
                    near[k]=surface.Vertex(p,n,col,0,s);
                    if(i>0&&j>0){
                        int q=k-steps-1;
                        surface.Q(near[q-1],near[q],near[k],near[k-1]);
                    }
                }
            }
            if(!detail)return;
            // These are curved 3D curves on the membrane, anchored to the
            // same deforming vertices. Coverage-antialiased line rasterization
            // avoids stippling from subpixel fin rays at grazing angles.
            for(int i=1;i<rays.Length-1;i++){
                float margin=Sin((float)Math.PI*i/(rays.Length-1));
                V3 span=rays[i].tip-rays[i].foot;
                if(span.Length<.018f)continue;
                int light=Blend(color,a.belly,.31f+.22f*margin);
                surface.Wire(near[i*(steps+1)+1],steps,light,.41f+.22f*margin);
            }
        }
        void Dorsal(FishParts parts,bool detail,float x0,float x1,float alt,int rayCount,int color,
            float lean=.63f,bool spiny=false,bool sail=false){
            alt*=alt>0?shape.Dorsal:1+(shape.Dorsal-1)*.52f;
            int n=detail?rayCount:Math.Max(5,rayCount*2/3);
            // Duplicate each high-resolution spine tip with two nearby valley
            // points for a natural notched crest, not a row of coarse wedges.
            int divisions=detail&&spiny?n+n/2:n;
            Ray3[] rays=new Ray3[divisions+1];
            float dir=Math.Sign(alt);
            for(int i=0;i<=divisions;i++){
                float t=(float)i/divisions,x=x0+(x1-x0)*t;
                V3 r=Radius(x);
                V3 socket=new V3(x,r.Y-dir*r.X+dir*.0028f,0);
                float rise;
                if(sail)rise=(.16f+.84f*Smooth(t/.24f))*(1-.88f*Smooth((t-.49f)/.51f));
                else{
                    float up=Smooth(t/(spiny?.125f:.235f)),down=1-Smooth((t-(spiny?.215f:.34f))/(spiny?.785f:.66f));
                    rise=.065f+up*down*(spiny?.88f:1f);
                }
                if(spiny&&i%2==0&&detail)rise*=.91f;
                if(!spiny&&i%2==0)rise*=.978f;
                if(i==0||i==divisions)rise=.025f;
                V3 tip=socket+new V3(Math.Abs(alt)*lean*rise,-alt*rise,dir*.012f*Sin(t*Tau*.49f));
                rays[i]=new Ray3(socket,tip,.20f+.39f*(i%2));
            }
            Membrane(parts,rays,new V3(0,0,1),color,2,new V3((x0+x1)*.5f,Radius((x0+x1)*.5f).Y,0),detail,.0039f);
        }
        void Caudal(FishParts parts,bool detail){
            int count=detail?26:16;
            var rays=new Ray3[count+1];
            bool spatulate=Id!=24&&(type==Form.Flat||type==Form.Catfish||type==Form.Burbot||type==Form.Goby||Id==140||Id==142||Id==143||Id==153);
            bool crescent=type==Form.Ocean&&(Id==156||Id==128||Id==135||Id==133);
            bool uneven=type==Form.Sturgeon||type==Form.Shark;
            bool squared=type==Form.Cod;
            float span=type==Form.Eel?.021f:type==Form.Ray?.009f:spatulate?.081f:
                type==Form.Deep?.15f:crescent?.166f:uneven?.15f:type==Form.Pike?.115f:.134f;
            span*=shape.Tail;
            float root=bodyEnd-.021f;
            float cy=Radius(bodyEnd).Y;
            V3 hinge=new V3(root,cy,0);
            for(int j=0;j<=count;j++){
                float u=2f*j/count-1,t=Math.Abs(u);
                float lobes=(float)Math.Pow(t,crescent?.72:1.04);
                float x;
                if(spatulate)x=1-.074f*t*t;
                else if(squared)x=.992f-.024f*shape.Fork*t*t;
                else if(type==Form.Eel)x=1-.021f*t*t;
                else if(type==Form.Ray)x=.997f-.011f*t;
                else if(uneven)x=.875f+(.115f+(u<0?.008f:-.067f))*lobes;
                else x=1-(crescent?.157f:type==Form.Deep?.123f:type==Form.Pike?.079f:.111f)*shape.Fork*(1-lobes)-.022f*t*t*t;
                x=Math.Max(root+.013f,x);
                float y=span*u;
                if(uneven)y*=u<0?1.18f:.72f;
                if(type==Form.Deep&&u>0)y*=1.067f;
                float z=.011f*(1-u*u)+.007f*u;
                V3 foot=new V3(root+.009f*t,cy+Radius(bodyEnd).X*u*.84f,0),tip=new V3(x,cy+y,z);
                rays[j]=new Ray3(foot,tip,(j%2)*.48f);
            }
            Membrane(parts,rays,new V3(0,0,1),a.fin,1,hinge,detail,.0035f);
        }
        void PairedFin(FishParts parts,bool detail,int side,float x,float angle,float reach,float spread,
            float drop,int color,bool pelvic=false){
            V3 anchor=On(x,angle,side),n=Normal(x,angle,side);
            V3 trailing=new V3(.103f,drop,side*spread).Unit;
            V3 cross=V3.Cross(trailing,n).Unit;
            int count=detail?13:8;
            var rays=new Ray3[count+1];
            for(int j=0;j<=count;j++){
                float t=(float)j/count;
                float outline=Sin((.31f+t*2.83f));
                float row=t-.45f;
                V3 foot=On(x+.036f*t,angle+13*t,side,-.0012f);
                V3 tip=anchor+trailing*(reach*(.42f+.66f*outline))+cross*(reach*row*outline*.96f);
                if(pelvic)tip+=new V3(.013f,.001f,0);
                rays[j]=new Ray3(foot,tip,.26f+.36f*(j%3==0?1:0));
            }
            Membrane(parts,rays,n,color,3,anchor,detail,.0035f);
        }
        void RayWings(FishParts parts,bool detail){
            int segments=detail?25:16;
            for(int side=-1;side<=1;side+=2){
                var rays=new Ray3[segments+1];
                for(int i=0;i<=segments;i++){
                    float t=(float)i/segments,x=.079f+t*.515f;
                    var r=Radius(x);
                    float span=.184f*(float)Math.Pow(Math.Max(0,Sin(t*3.13f)),1.15);
                    float sweep=(.114f+.025f*Sin(t*Tau*.5f))*Smooth(t/.5f);
                    V3 foot=new V3(x,r.Y+side*r.X*.75f,-.003f);
                    V3 tip=new V3(x+sweep,r.Y+(r.X*.83f+span)*side,.032f*span+.047f*Sin(t*4.5f));
                    rays[i]=new Ray3(foot,tip,(i%3)*.10f);
                }
                Membrane(parts,rays,new V3(0,0,1),a.fin,2,new V3(.40f,0,0),detail,.0065f);
            }
        }

        void AnatomyFins(FishParts parts,bool detail){
            int dorsal=Blend(a.back,a.flank,.56f),neutral=Blend(a.fin,a.back,.29f);
            Caudal(parts,detail);
            switch(type){
                case Form.Pike:
                    Dorsal(parts,detail,.636f,.775f,.080f,12,Blend(a.fin,a.back,.29f),.92f);
                    Dorsal(parts,detail,.667f,.804f,-.080f,11,neutral,.84f);
                    break;
                case Form.Zander:
                    Dorsal(parts,detail,.259f,.484f,.116f,15,dorsal,.62f,true);
                    Dorsal(parts,detail,.516f,.727f,.084f,15,dorsal,.73f);
                    Dorsal(parts,detail,.521f,.694f,-.061f,11,neutral);
                    break;
                case Form.Perch:
                    Dorsal(parts,detail,.222f,.492f,.124f,15,dorsal,.61f,true);
                    Dorsal(parts,detail,.507f,.708f,.082f,13,dorsal,.74f);
                    Dorsal(parts,detail,.563f,.713f,-.066f,10,neutral);
                    break;
                case Form.Cod:
                    Dorsal(parts,detail,.215f,.365f,.094f,10,dorsal,.72f);
                    Dorsal(parts,detail,.400f,.575f,.073f,11,dorsal,.77f);
                    Dorsal(parts,detail,.619f,.760f,.064f,10,dorsal);
                    Dorsal(parts,detail,.423f,.573f,-.056f,11,neutral);
                    Dorsal(parts,detail,.622f,.763f,-.048f,9,neutral);
                    break;
                case Form.Shark:
                    Dorsal(parts,detail,.326f,.483f,.157f,10,dorsal,.44f);
                    Dorsal(parts,detail,.617f,.733f,.072f,8,dorsal,.54f);
                    if(Id!=144)Dorsal(parts,detail,.643f,.754f,-.043f,7,neutral);
                    break;
                case Form.Grayling:
                    Dorsal(parts,detail,.232f,.608f,.167f,22,Blend(dorsal,a.fin,.31f),.41f,false,true);
                    Dorsal(parts,detail,.571f,.726f,-.059f,10,neutral);
                    break;
                case Form.Trout:
                    Dorsal(parts,detail,.327f,.502f,.087f,11,dorsal,.73f);
                    Dorsal(parts,detail,.679f,.752f,.031f,7,dorsal,.68f);
                    Dorsal(parts,detail,.614f,.754f,-.065f,11,neutral);
                    break;
                case Form.Eel:
                    if(Id==27){
                        Dorsal(parts,detail,.455f,.57f,.039f,9,dorsal,.53f);
                        Dorsal(parts,detail,.645f,.73f,-.029f,8,neutral);
                    }else if(Id==104){
                        Dorsal(parts,detail,.48f,.63f,.030f,9,dorsal);
                        Dorsal(parts,detail,.67f,bodyEnd-.003f,.037f,19,dorsal);
                    }else{
                        Dorsal(parts,detail,.33f,bodyEnd-.003f,.025f,29,dorsal,.40f);
                        Dorsal(parts,detail,.432f,bodyEnd-.002f,-.020f,26,neutral,.38f);
                    }
                    break;
                case Form.Flat:
                    Dorsal(parts,detail,.071f,bodyEnd-.026f,.034f,29,neutral,.64f);
                    Dorsal(parts,detail,.191f,bodyEnd-.027f,-.032f,27,neutral,.60f);
                    break;
                case Form.Sturgeon:
                    Dorsal(parts,detail,.594f,.772f,.069f,11,dorsal,.78f);
                    Dorsal(parts,detail,.651f,.791f,-.057f,11,neutral,.74f);
                    break;
                case Form.Catfish:
                    Dorsal(parts,detail,.261f,.345f,.052f,8,dorsal,.60f);
                    Dorsal(parts,detail,.405f,bodyEnd-.017f,-.037f,25,neutral,.43f);
                    break;
                case Form.Burbot:
                    if(Id!=121&&Id!=118&&Id!=102)Dorsal(parts,detail,.215f,.329f,.063f,8,dorsal,.61f);
                    Dorsal(parts,detail,Id==121||Id==102?.172f:Id==118?.215f:.366f,bodyEnd-.023f,.041f,23,dorsal,.48f);
                    Dorsal(parts,detail,.423f,bodyEnd-.019f,-.039f,21,neutral,.46f);
                    break;
                case Form.Goby:
                    if(Id==24||Id==26||Id==29){
                        Dorsal(parts,detail,.42f,.534f,.048f,9,dorsal);
                        Dorsal(parts,detail,.583f,.682f,-.039f,8,neutral);
                        break;
                    }
                    Dorsal(parts,detail,.225f,.413f,.117f,12,dorsal,.75f,true);
                    Dorsal(parts,detail,.433f,.717f,.060f,13,dorsal,.72f);
                    Dorsal(parts,detail,.499f,.738f,-.055f,13,neutral,.70f);
                    break;
                case Form.Deep:
                    bool longTop=Id==1||Id==32||Id==137;
                    Dorsal(parts,detail,longTop?.323f:.406f,longTop?.686f:.563f,Id==3?.122f:.10f,16,dorsal,Id==3?.91f:.47f,Id==137);
                    Dorsal(parts,detail,Id==3?.465f:.509f,.758f,Id==3?-.073f:-.059f,21,neutral,.55f);
                    break;
                case Form.Carp:
                    Dorsal(parts,detail,.294f,Id==10||Id>=34&&Id<=37?.525f:.682f,.091f,20,dorsal,.48f);
                    Dorsal(parts,detail,.581f,.747f,-.055f,11,neutral,.60f);
                    break;
                case Form.Ocean:
                    Dorsal(parts,detail,.294f,.47f,.099f,10,dorsal,.64f);
                    Dorsal(parts,detail,.545f,.674f,.054f,9,dorsal,.57f);
                    Dorsal(parts,detail,.567f,.694f,-.056f,9,neutral,.62f);
                    if(Id==156||Id==128||Id==135)for(int j=0;j<5;j++){
                        float x=.692f+j*.030f;
                        Dorsal(parts,false,x,x+.019f,.023f-j*.0017f,4,0xab9e66,.58f);
                        Dorsal(parts,false,x+.011f,x+.029f,-.021f+j*.0017f,4,0xab9e66,.58f);
                    }
                    break;
                case Form.Ray:RayWings(parts,detail);return;
                default:
                    if(Id==97)Dorsal(parts,detail,.248f,.402f,.101f,12,dorsal,.58f,true);
                    if(Id==78)for(int j=0;j<3;j++){
                        float xsp=.325f+j*.050f;
                        Dorsal(parts,false,xsp,xsp+.020f,.066f-j*.009f,5,dorsal,.40f,true);
                    }
                    if(Id>=62&&Id<=73)Dorsal(parts,detail,.71f,.771f,.024f,7,dorsal);
                    Dorsal(parts,detail,.336f,.509f,.084f,11,dorsal,.62f);
                    Dorsal(parts,detail,.562f,.729f,-.057f,10,neutral,.74f);
                    break;
            }
            if(Id==104)return; // A lamprey has no paired fins.
            for(int side=-1;side<=1;side+=2){
                if(type==Form.Flat&&(Id==124?side<0:side>0))continue;
                float x=type==Form.Pike?.259f:type==Form.Zander?.248f:type==Form.Eel?.119f:.214f;
                float reach=Id==74?.30f:Id==141?.27f:type==Form.Shark?.218f:type==Form.Goby?.153f:type==Form.Eel?.047f:type==Form.Catfish?.153f:.120f;
                int col=type==Form.Perch?Blend(a.fin,a.back,.64f):Blend(neutral,a.flank,.28f);
                PairedFin(parts,detail,side,x,type==Form.Shark?130:104,reach,
                    type==Form.Shark?.173f:type==Form.Goby?.112f:.058f,.062f,col);
                if((type!=Form.Eel||Id==27)&&type!=Form.Flat&&Id!=74){
                    float pelvis=type==Form.Pike?.421f:type==Form.Deep?.334f:type==Form.Perch||type==Form.Zander?.283f:.377f;
                    PairedFin(parts,detail,side,pelvis,145,.087f,.053f,.057f,a.fin,true);
                }
            }
        }
    }
}
