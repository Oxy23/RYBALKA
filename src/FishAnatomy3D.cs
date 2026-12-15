using System;
using System.Collections.Generic;

internal static partial class FishingWorldModels3D {
    sealed partial class SwimmingFish {
        int SkinColor(float x,float angle,int side){
            float top=1-Smooth((angle-12)/88);
            float pale=Smooth((angle-96)/77);
            int tint=Blend(Blend(a.flank,a.back,top),a.belly,pale);
            bool eyed=EyeSide(side);
            if(type==Form.Flat&&!eyed){
                // Bone-white underside with darker fin roots, a faint
                // opercular flush and a cool midline. No second pair of eyes.
                float margin=Smooth((Math.Abs(angle-90)-44)/43);
                float line=1-Smooth(Math.Abs(angle-(88-15*Sin(x*6.4f)))/14);
                float flush=(1-Smooth(Math.Abs(x-.178f)/.14f))*Smooth((angle-73)/68);
                float rib=.5f+.5f*Cos(x*106+Math.Abs(angle-90)*.17f);
                int pearl=Id==158?0x9ca5a1:0xe6e1d3;
                tint=Blend(Blend(pearl,0x899698,.08f+.19f*line+.09f*rib),0xb48d79,.35f*flush);
                tint=Blend(tint,Blend(a.back,0xafa38c,.65f),margin*.46f);
            }
            if(Id==85){
                int rostrum=Blend(0x515663,0xd4bcb2,Smooth((angle-30)/116));
                tint=Blend(rostrum,0x8e6980,.19f*Smooth(x/.22f));
            }
            if(type==Form.Sturgeon&&Id!=85){
                int slate=Id==80||Id==83||Id==84?0x797380:0x847465;
                tint=Blend(tint,Blend(slate,0xd7c9b0,pale),.42f);
            }
            if(type==Form.Eel){
                int baseColor=Id==27?0x876944:Id==28?0x626046:Id==104?0x848286:0x656271;
                int crown=Id==27?0x47372d:Id==28?0x2d3b31:0x333944;
                tint=Blend(Blend(baseColor,crown,top),Id==27||Id==28?0xd4bd94:0xd9d3ca,pale);
                if(Id==27)tint=Blend(tint,crown,.71f*(1-Smooth(Math.Abs(angle-94)/15)));
            }
            if(Id==144)tint=Blend(tint,Blend(0x756870,0xcac1b6,pale),.65f);
            if(type==Form.Trout){
                float blush=(1-Smooth(Math.Abs(angle-105)/38))*Smooth((x-.095f)/.22f)*(1-Smooth((x-.64f)/.18f));
                if(Id==8)tint=Blend(tint,0xc97976,blush*.55f);
                if(Id==51)tint=Blend(tint,0x972d2d,blush*.74f);
            }
            if(type==Form.Perch||type==Form.Zander||type==Form.Ocean&&Id!=156){
                int n=type==Form.Perch?6:type==Form.Zander?8:11;
                float waves=type==Form.Perch?.017f:type==Form.Zander?.012f:.022f;
                float lane=(x-.236f-waves*Sin(angle*.055f+x*10))*n/.527f;
                float k=(float)Math.Round(lane);
                float reach=(type==Form.Perch?119:type==Form.Zander?108:70)+12*Sin(k*1.35);
                float band=(1-Smooth((Math.Abs(k-lane)-.12f)/.22f))*(1-Smooth((angle-reach)/26));
                float shoulder=Smooth((x-.16f)/.09f)*(1-Smooth((x-.729f)/.101f));
                tint=Blend(tint,Blend(a.back,0x252928,.36f),band*shoulder*.81f);
            }
            if(type==Form.Catfish||type==Form.Cod||type==Form.Burbot||type==Form.Goby||type==Form.Flat&&eyed){
                float f=.5f+.5f*Sin(77*x+angle*.18f+2.3f*Sin(46*x-angle*.155f));
                float m=.095f+.147f*Smooth(f);
                tint=Blend(tint,a.back,m*(1-Smooth((angle-100)/65)));
            }
            // Bony cheeks are washed silver at the head; only bodies carry
            // the strongest stripe/scales, and the gill lip stays separate.
            if(type==Form.Perch||type==Form.Zander||type==Form.Pike||type==Form.Deep){
                float cheek=Smooth((x-.028f)/.063f)*(1-Smooth((x-.151f)/.137f))*
                    Smooth((angle-48)/27)*(1-Smooth((angle-115)/46));
                tint=Blend(tint,Blend(a.belly,a.flank,.46f),cheek*(type==Form.Perch?.58f:.44f));
                float blush=(1-Smooth(Math.Abs(x-GillX(angle)+.035f)/.046f))*Smooth((angle-101)/32)*.14f;
                tint=Blend(tint,0xaa7768,blush);
            }
            float scales=(.5f+.5f*Sin(129*x+29*Sin(angle*.16f)+Id*.316f))*.075f;
            return Blend(tint,(Id%3==0)?a.back:a.belly,scales);
        }

        float SkinV(float theta){
            float v=(1-Cos(theta*Tau/360))*.5f;
            // These flatfish tiles include a large pectoral fin baked into
            // the lower cheek. Continue the mottled upper flank underneath
            // the moving real fin instead of stretching that extra image.
            return (Id==124||Id==122)&&v>.45f?.45f-.80f*(v-.45f):v;
        }

        void Skin(FishParts parts,bool detail){
            byte scalePattern=(byte)(type==Form.Eel||type==Form.Catfish||type==Form.Burbot||type==Form.Shark?0:4);
            // Flatfish have a pale blind side. Keep it a separate anatomical
            // material, and texture only the side with the two eyes.
            var skin=parts.Add(a.flank,detail?.38f:.28f,scalePattern,skinId:Id);
            var blind=type==Form.Flat?parts.Add(a.belly,.31f,scalePattern):skin;
            // The broad paddle would stretch the atlas's painted eye into
            // the flank. End the hand-shaded head at the cheek instead.
            var paddle=Id==85?parts.Add(a.flank,.32f):skin;
            var inside=parts.Add(0x39211f,.07f);
            int arcs=detail?7:4,steps=detail?30:19;
            var xs=new List<float>(steps+10);
            for(int i=0;i<=steps;i++){
                float t=(float)i/steps;
                xs.Add(bodyEnd*(t*.733f+t*t*.267f));
            }
            xs.Add(jawEnd);
            if(jawStart>0){
                xs.Add(jawStart);
                xs.Add(jawStart+(jawEnd-jawStart)*.23f);
                xs.Add(jawStart+(jawEnd-jawStart)*.52f);
            }
            if(detail)for(int i=1;i<=5;i++)xs.Add(.018f*i);
            xs.Sort();
            int[] previous=new int[arcs+1],current=new int[arcs+1];
            for(int side=-1;side<=1;side+=2)for(int lower=0;lower<2;lower++){
                var half=EyeSide(side)?skin:blind;
                if(Id==85)half=paddle;
                for(int i=0;i<xs.Count;i++){
                    float x=xs[i],a0=lower==0?0:MouthAngle(x),a1=lower==0?MouthAngle(x):180;
                    float u=Id==85?.562f+.438f*(x-jawEnd)/(bodyEnd-jawEnd):x/bodyEnd;
                    float motion=lower==0?0:LipMotion(x);
                    for(int j=0;j<=arcs;j++){
                        float f=(float)j/arcs,theta=a0+(a1-a0)*f;
                        current[j]=half.Vertex(On(x,theta,side),Normal(x,theta,side),SkinColor(x,theta,side),motion,
                            u:u,v:SkinV(theta));
                        if(i>0&&j>0)half.Q(previous[j-1],current[j-1],current[j],previous[j]);
                    }
                    var temp=current;current=previous;previous=temp;
                    if(Id==85&&x==jawEnd){
                        half=skin;
                        for(int j=0;j<=arcs;j++){
                            float theta=a0+(a1-a0)*((float)j/arcs);
                            previous[j]=skin.Vertex(On(x,theta,side),Normal(x,theta,side),SkinColor(x,theta,side),
                                u:u,v:SkinV(theta));
                        }
                    }
                }
            }
            // Upper/lower ends of the snout are connected independently;
            // beneath the lip the dark cavity is real space, not a black line.
            float ma=MouthAngle(0);
            for(int side=-1;side<=1;side+=2)for(int lower=0;lower<2;lower++){
                float a0=lower==0?0:ma,a1=lower==0?ma:180;
                V3 face=new V3(-.0052f,On(0,ma,1).Y+(lower==0?-.0017f:.0038f),0);
                if(type==Form.Pike)face+=new V3(lower==0?-.0095f:-.0183f,0,0);
                if(jawStart>0||Id==104)face=new V3(Id==104?.001f:-.0052f,Radius(0).Y,0);
                float jw=lower==0?0:LipMotion(0);
                var gum=Id==85?paddle:EyeSide(side)?skin:blind;
                int centre=gum.Vertex(face,new V3(-1,lower==0?-.28f:.34f,0).Unit,
                    SkinColor(0,lower==0?63:137,side),jw,u:0,v:lower==0?.33f:.74f);
                int last=-1;
                for(int i=0;i<=arcs;i++){
                    float theta=a0+(a1-a0)*i/arcs;
                    int idx=gum.Vertex(On(0,theta,side),Normal(0,theta,side),
                        SkinColor(0,theta,side),jw,u:0,v:(1-Cos(theta*Tau/360))*.5f);
                    if(i>0)gum.T(centre,last,idx);
                    last=idx;
                }
                // Palate/mouth floor extends to the corner of the jaw.
                if(Id==104)continue;
                if(jawStart>0)face=new V3(jawStart,On(jawStart,MouthAngle(jawStart),1).Y,0);
                int old=-1,oldMid=inside.Vertex(face,new V3(-1,0,0),0x6a483d,jw);
                for(int i=0;i<=arcs;i++){
                    float x=jawStart+(jawEnd-jawStart)*i/arcs,jw0=lower==0?0:LipMotion(x);
                    V3 p=On(x,MouthAngle(x),side);
                    V3 n=new V3(0,lower==0?1:-1,.14f*side).Unit;
                    int k=inside.Vertex(p,n,Blend(0x573330,0x1e1b19,Smooth(JawFraction(x))),jw0);
                    var centreLine=new V3(p.X+.003f,p.Y+(lower==0?-.0045f:jawStart>0?-.0014f:.0034f),0);
                    int mid=inside.Vertex(centreLine,n,0x2d1f1f,jw0);
                    if(i>0)inside.Q(old,oldMid,mid,k);else inside.T(oldMid,mid,k);
                    old=k;oldMid=mid;
                }
            }
            var tail=parts.Add(Blend(a.flank,a.fin,.38f),.14f);
            int tailC=tail.Vertex(new V3(bodyEnd,Radius(bodyEnd).Y,0),new V3(1,0,0),SkinColor(bodyEnd,91,1));
            for(int side=-1;side<=1;side+=2){
                int last=-1;
                for(int i=0;i<=arcs;i++){
                    float theta=180f*i/arcs;
                    int k=tail.Vertex(On(bodyEnd,theta,side),new V3(1,0,0),SkinColor(bodyEnd,theta,side));
                    if(i>0)tail.T(tailC,last,k);
                    last=k;
                }
            }
        }

        void AnatomyHead(FishParts parts,bool detail){
            var head=parts.Add(a.flank,.24f);
            var eyeSurface=parts.Add(0x211c14,.45f);
            var hard=parts.Add(Blend(a.belly,0xf4eee2,.45f),.24f);
            var bumps=parts.Add(Blend(a.back,a.belly,.45f),.16f);
            if(Id==104)LampreyDisc(head,detail);
            bool barbels=Id==24||Id==26||Id==27||Id==29||Id==138||type==Form.Catfish&&Id!=146||type==Form.Carp&&(Id<34||Id>39)||type==Form.Burbot&&Id!=102&&Id!=121||type==Form.Sturgeon&&Id!=85||type==Form.Cod;
            for(int side=-1;side<=1;side+=2){
                float eye=type==Form.Pike?.149f:type==Form.Perch?.107f:type==Form.Eel?.066f:type==Form.Catfish?.103f:type==Form.Shark?.097f:.105f;
                float size=type==Form.Catfish?.0133f:type==Form.Eel?.0125f:type==Form.Zander?.0226f:
                    type==Form.Deep?.0158f:type==Form.Pike?.0167f:type==Form.Shark?.0141f:.0186f;
                if(type==Form.Sturgeon){
                    eye=Id==85?.289f:.124f+.051f*(shape.Snout-1);
                    size=Id==85?.022f:.0152f;
                }
                if(type==Form.Flat){
                    if(EyeSide(side)){
                        RealEye(eyeSurface,detail,side,.094f,81,.0177f*shape.Eye);
                        RealEye(eyeSurface,detail,side,.131f,Id==124?66:60,.0168f*shape.Eye);
                    }
                }else if(type==Form.Ray&&side<0){
                    RealEye(eyeSurface,detail,side,.102f,69,.0138f);
                    RealEye(eyeSurface,detail,side,.108f,105,.0138f);
                }else if(type!=Form.Ray){
                    float orbital=type==Form.Pike?68:type==Form.Perch?83:type==Form.Shark?78:Id==85?83:Id==35||Id==36?96:74;
                    RealEye(eyeSurface,detail,side,eye,orbital,size*shape.Eye);
                    if(detail&&type!=Form.Shark&&type!=Form.Eel&&type!=Form.Sturgeon)
                        CheekSculpt(head,side,eye,orbital,size*shape.Eye);
                }

                // Curved cheek opening with an overlapping operculum crest.
                int cuts=type==Form.Shark?5:Id==104?0:1,segments=detail?12:7;
                if(Id==104)LampreyPores(head,side,detail);
                if(type==Form.Eel)segments=6;
                for(int c=0;c<cuts;c++){
                    int k0=0,k1=0,k2=0;
                    for(int i=0;i<=segments;i++){
                        float t=(float)i/segments,angle=type==Form.Eel?75+44*t:type==Form.Shark?55+83*t:type==Form.Flat?50+111*t:32+141*t;
                        float x=GillX(angle)+(type==Form.Shark?c*.013f:0),w=(.0011f+.0033f*Sin(t*Tau*.5f))*(type==Form.Eel?.53f:1f);
                        float arch=Sin(t*Tau*.5f);
                        V3 normal=Normal(x,angle,side),p0=On(x-w*1.7f,angle,side,.0021f+.0068f*arch),
                            p1=On(x,angle,side,.0022f+.0042f*arch),p2=On(x+w*1.6f,angle,side,.0022f+.0017f*arch);
                        int brown=Blend(SkinColor(x,angle,side),0x341e1c,type==Form.Shark?.68f:.88f);
                        int rim=Blend(SkinColor(x,angle,side),a.belly,.76f*arch);
                        V3 bevel=(normal-new V3(.41f*arch,.16f*arch,0)).Unit;
                        int q=head.Vertex(p0,bevel,rim),r=head.Vertex(p1,normal,brown),s=head.Vertex(p2,normal,SkinColor(x,angle,side));
                        if(i>0){head.Q(k0,q,r,k1);head.Q(k1,r,s,k2);}
                        k0=q;k1=r;k2=s;
                    }
                }
                if(Id==104)continue;
                int lips=detail?13:7;
                for(int lower=0;lower<2;lower++){
                    int a0=0,b0=0;
                    for(int i=0;i<=lips;i++){
                        float x=jawStart+(jawEnd-jawStart)*i/lips,t=MouthAngle(x),jw=lower==0?0:LipMotion(x);
                        float thick=(type==Form.Carp?.0088f:.0041f)*LipMotion(x);
                        V3 n=Normal(x,t,side);
                        float taper=(1-Smooth((JawFraction(x)-.55f)/.45f))*(jawStart>0?Smooth(JawFraction(x)/.2f):1);
                        V3 edge=On(x,t,side,.0033f*taper),outward=On(x,t+(lower==0?-1:1)*9*taper,side,.0013f*taper);
                        edge+=new V3(-thick*.45f,lower==0?-thick*.20f:thick*.33f,side*thick*.32f);
                        int tint=Blend(SkinColor(x,t,side),lower==0?0x503830:0xd9bf90,.74f*taper);
                        int aa=head.Vertex(edge,(n+new V3(0,lower==0?.4f:-.48f,0)).Unit,tint,jw),bb=head.Vertex(outward,n,SkinColor(x,t,side),jw);
                        if(i>0)head.Q(a0,aa,bb,b0);
                        a0=aa;b0=bb;
                    }
                }
                if(detail&&(type==Form.Pike||type==Form.Zander||type==Form.Shark||type==Form.Catfish&&Id==146)){
                    int n=type==Form.Pike?13:type==Form.Zander?9:9;
                    for(int i=0;i<n;i++){
                        float t=(i+1f)/(n+2),x=jawStart+(jawEnd-jawStart)*t;
                        bool fang=type==Form.Zander&&Id!=96&&(i==1||i==4);
                        V3 tooth=On(x,MouthAngle(x),side,-.0048f)+new V3(0,-.00015f,0);
                        float tall=(fang?.0123f:.0061f)*(1-.48f*t),wide=tall*.26f;
                        V3 p=tooth+new V3(-wide,0,0),q=tooth+new V3(wide,0,side*.001f),r=tooth+new V3(wide*.64f,tall,-side*.0015f);
                        hard.Tri(p,q,r);hard.Tri(q,tooth+new V3(0,0,-side*wide),r);
                    }
                }
                if(barbels){
                    int count=type==Form.Catfish||Id==27?3:type==Form.Carp||type==Form.Sturgeon?2:1;
                    for(int i=0;i<count;i++)Barbel(head,detail,side,i);
                }
                if(type==Form.Sturgeon&&Id!=85)Scutes(bumps,side,detail);
                Markings(parts,side,detail);
            }
        }
        void Scutes(FishSurface m,int side,bool detail){
            // The broad lateral row is already on the atlas. Model the
            // dorsal crest and two small abdominal rows as raised shields,
            // not flat, dark triangles that float above the skin.
            int rows=detail?2:1;
            for(int row=0;row<rows;row++){
                bool crown=row==0;
                if(crown&&side>0)continue;
                int count=crown?10:12;
                for(int i=0;i<count;i++){
                    float t=(float)i/(count-1),x=crown?.209f+.387f*t:.253f+.404f*t;
                    float theta=crown?0:119;
                    float radius=(crown?.015f:.009f)*(1-.26f*t);
                    V3 n=crown?new V3(0,-1,0):Normal(x,theta,side);
                    V3 p=On(x,theta,side)+n*(.53f*radius)+new V3(.004f,0,0);
                    int baseColor=Blend(a.flank,a.belly,crown?.32f:.48f);
                    int centre=m.Vertex(p,(n+new V3(.26f,0,0)).Unit,
                        Blend(baseColor,a.belly,crown?.67f:.32f));
                    int last=0;
                    for(int j=0;j<=4;j++){
                        float a0=Tau*j/4,u=x+radius*Cos(a0),angle=theta+Sin(a0)*(crown?10:6);
                        int s=angle<0?-side:side;
                        V3 q=On(u,Math.Abs(angle),s)-n*.0006f;
                        int corner=m.Vertex(q,(n+(q-p).Unit*.48f).Unit,Blend(baseColor,a.back,.21f+.13f*Cos(a0)));
                        if(j!=0)m.T(centre,last,corner);
                        last=corner;
                    }
                }
            }
        }
        void LampreyDisc(FishSurface m,bool detail){
            // One circular, ventrally tilted sucker in place of hinged jaws.
            int n=detail?18:10;
            int[] last=new int[n],row=new int[n];
            int center=m.Vertex(new V3(-.002f,.003f,0),new V3(-1,0,0),0x241914);
            for(int i=0;i<3;i++){
                float x=i==0?-.008f:i==1?-.012f:.006f;
                float r=i==0?.009f:i==1?.0175f:.015f;
                for(int j=0;j<n;j++){
                    float a0=Tau*j/n,c=Cos(a0),s=Sin(a0);
                    var q=new V3(x+.0034f*c,.003f+r*c,r*s);
                    float tilt=i==0?-.7f:i==1?.22f:1;
                    V3 normal=new V3(-.64f,c*tilt,s*tilt).Unit;
                    int color=i==0?0x553832:i==1?0xa38c7f:0x62584f;
                    row[j]=m.Vertex(q,normal,color,i==1?Math.Max(0,c):0);
                }
                for(int j=0;j<n;j++){
                    int k=(j+1)%n;
                    if(i==0)m.T(center,row[j],row[k]);
                    else m.Q(last[j],last[k],row[k],row[j]);
                }
                int[] tmp=last;last=row;row=tmp;
            }
        }
        void LampreyPores(FishSurface head,int side,bool detail){
            // A lamprey has seven round gill pores, not an operculum.
            int sides=detail?8:5;
            for(int i=0;i<7;i++){
                float x=.110f+i*.018f,theta=91+4*Sin(i*.81f);
                V3 n=Normal(x,theta,side),c=On(x,theta,side,.0025f);
                V3 down=V3.Cross(n,new V3(1,0,0)).Unit*side;
                int center=head.Vertex(c,n,0x120f0e),last=0;
                for(int j=0;j<=sides;j++){
                    float angle=Tau*j/sides;
                    V3 p=c+new V3(.0051f*Cos(angle),0,0)+down*(.0063f*Sin(angle));
                    int rim=head.Vertex(p,n,Blend(0x322423,a.belly,.13f+.13f*Sin(angle)));
                    if(j!=0)head.T(center,last,rim);
                    last=rim;
                }
            }
        }
        void RealEye(FishSurface m,bool detail,int side,float x,float angle,float radius){
            V3 n=Normal(x,angle,side);
            V3 right=(new V3(1,0,0)-n*n.X).Unit,up=V3.Cross(n,right).Unit*side;
            V3 orig=On(x,angle,side,.0017f);
            int sectors=detail?19:12;
            float[] rho=detail?new[]{.01f,.38f,.51f,.57f,.72f,.87f,1f}:new[]{.01f,.53f,.76f,1f};
            int ring=type==Form.Silver?0xbd6c3e:type==Form.Zander?0xbab68d:0xc2a465;
            int[] shade=detail?new[]{0x040608,0x0b1014,0x1d2121,0x956735,ring,Blend(ring,0x2a2a27,.68f),SkinColor(x,angle,side)}:
                new[]{0x101419,0x171a1c,ring,SkinColor(x,angle,side)};
            int[] last=new int[sectors],next=new int[sectors];
            for(int i=0;i<rho.Length;i++){
                float r=rho[i];
                for(int j=0;j<sectors;j++){
                    float t=Tau*j/sectors;
                    V3 d=right*Cos(t)+up*Sin(t);
                    float swell=radius*(.54f*(float)Math.Sqrt(1-r*r)-.021f);
                    V3 p=orig+d*(r*radius)+n*swell;
                    V3 normal=(n*(.53f+.47f*(1-r))+d*(r*.69f)).Unit;
                    int color=shade[i];
                    if(detail){
                        if(i==4)color=Blend(color,0xf6d88c,.45f*Smooth(Sin(13*t+x*373)));
                        if(i==1||i==2)color=Blend(color,0x88afbe,.32f*Smooth(-Sin(t)));
                    }
                    next[j]=m.Vertex(p,normal,color);
                }
                if(i>0)for(int j=0;j<sectors;j++){int k=(j+1)%sectors;m.Q(last[j],next[j],next[k],last[k]);}
                var temp=next;next=last;last=temp;
            }
            if(!detail)return;
            V3 shine=orig+(n*.533f-right*.195f-up*.23f)*radius;
            int center=m.Vertex(shine,n,0xffffff),lastDot=0;
            for(int j=0;j<=7;j++){
                float angle0=Tau*j/7;
                int dot=m.Vertex(shine+(right*(.155f*Cos(angle0))+up*(.116f*Sin(angle0)))*radius,n,0xb6d1de);
                if(j>0)m.T(center,lastDot,dot);
                lastDot=dot;
            }
        }
        // Skull landmarks follow the actual species section, not the plane
        // of a side portrait. Each bevel catches light as the fish turns.
        void CheekSculpt(FishSurface m,int side,float eye,float angle,float radius){
            bool pike=type==Form.Pike;
            V3 n=Normal(eye,angle,side),along=(new V3(1,0,0)-n*n.X).Unit;
            V3 down=V3.Cross(n,along).Unit*side;
            V3 socket=On(eye,angle,side,.0013f);
            int i0=0,i1=0,i2=0;
            // Thin recessed orbital ring with the raised bony brow above it.
            for(int j=0;j<=20;j++){
                float t=Tau*j/20,arch=.5f-.5f*Sin(t);
                V3 radial=along*Cos(t)+down*Sin(t);
                int tint=SkinColor(eye,angle+17*Sin(t),side);
                int inner=m.Vertex(socket+(radial*.875f+n*.125f)*radius,
                    (n-radial*.3f).Unit,Blend(a.back,0x211c14,.71f));
                int brow=m.Vertex(socket+(radial*1.05f+n*(.065f+.198f*arch))*radius,
                    (n+radial*.14f).Unit,Blend(tint,a.belly,.16f+.20f*arch));
                int outer=m.Vertex(socket+(radial*(1.20f+.27f*arch)-n*.47f)*radius,
                    (n+radial*.57f).Unit,Blend(tint,a.back,.18f+.36f*arch));
                if(j>0){m.Q(i0,inner,brow,i1);m.Q(i1,brow,outer,i2);}
                i0=inner;i1=brow;i2=outer;
            }
            // Preopercle sits in front of the main gill slit and folds
            // forward at its ventral end. A separate cheekbone sweeps
            // from below the eye towards the joint of the lower jaw.
            for(int arc=0;arc<2;arc++){
                for(int j=0;j<=12;j++){
                    float t=(float)j/12,k=Sin(t*Tau*.5f);
                    float theta=arc==0?49+98*t:angle+19+41*t;
                    float x=arc==0?GillX(theta)-.034f-.034f*Smooth((t-.38f)/.62f):
                        eye-.010f+(pike?.064f:.052f)*t-.009f*Sin(t*Tau);
                    float w=.0003f+(arc==0?.0030f:.0023f)*k;
                    V3 normal=Normal(x,theta,side);
                    int pigment=SkinColor(x,theta,side);
                    int root=m.Vertex(On(x-w*2,theta,side,.0006f),normal,pigment);
                    int crest=m.Vertex(On(x,theta,side,.0012f+.0033f*k),
                        (normal-new V3(.27f,.10f,0)*k).Unit,Blend(pigment,a.belly,.55f*k));
                    int lip=m.Vertex(On(x+w,theta,side,.0028f),
                        (normal+new V3(.56f,0,0)*k).Unit,Blend(pigment,0x46382a,.73f*k));
                    if(j>0){m.Q(i0,root,crest,i1);m.Q(i1,crest,lip,i2);}
                    i0=root;i1=crest;i2=lip;
                }
            }
            // The nasal aperture sits above the upper lip; a broad bill
            // carries a second small pit and a shallow nasal ridge.
            for(int pit=0;pit<(pike?2:1);pit++){
                float x=(pike?.054f:.046f)+pit*.013f,theta=58+5*pit;
                float r=pit==0?.0034f:.0022f;
                V3 normal=Normal(x,theta,side);
                V3 c=On(x,theta,side,.0020f),dx=(along-normal*V3.Dot(along,normal)).Unit;
                V3 dy=V3.Cross(normal,dx).Unit*side;
                int hole=m.Vertex(c,normal,0x291e17);
                for(int j=0;j<=8;j++){
                    float t=Tau*j/8;
                    int lip=m.Vertex(c+(dx*(1.35f*Cos(t))+dy*(.81f*Sin(t))+normal*.32f)*r,
                        normal,Blend(a.back,a.belly,.35f+.29f*Sin(t)));
                    if(j>0)m.T(hole,i0,lip);
                    i0=lip;
                }
            }
            if(!pike)return;
            for(int j=0;j<=14;j++){
                float t=(float)j/14,k=Sin(t*Tau*.5f);
                float x=.003f+.138f*t,theta=71+7*k;
                V3 normal=Normal(x,theta,side);
                int pigment=SkinColor(x,theta,side);
                int top=m.Vertex(On(x,theta-13*k,side,.0011f),normal,pigment);
                int line=m.Vertex(On(x,theta,side,.0014f+.0033f*k),
                    (normal-new V3(0,.39f*k,0)).Unit,Blend(pigment,a.belly,.75f*k));
                int fold=m.Vertex(On(x,theta+5*k,side,.0024f),
                    (normal+new V3(0,.32f*k,0)).Unit,Blend(pigment,a.back,.73f*k));
                if(j>0){m.Q(i0,top,line,i1);m.Q(i1,line,fold,i2);}
                i0=top;i1=line;i2=fold;
            }
        }
        void Barbel(FishSurface m,bool detail,int side,int n){
            bool cat=type==Form.Catfish;
            float reach=cat?n==0?.25f:.105f:type==Form.Sturgeon?.081f:.061f;
            float x=cat?.046f+.008f*n:type==Form.Sturgeon?jawStart*.69f:Id==27?.008f+.008f*n:.032f;
            V3 basePoint=On(x,cat?99+24*n:163-17*n,side);
            int steps=detail?9:6,facets=detail?5:4;
            int[] last=new int[facets],next=new int[facets];
            for(int i=0;i<=steps;i++){
                float t=(float)i/steps;
                V3 sweep=new V3(reach*(.93f*t*t-.45f*t),(.018f+.032f*n)*t+.059f*t*t-.011f*Sin(t*5),
                   side*reach*(.52f+.12f*n)*Sin(t*2.08f));
                if(type==Form.Sturgeon)sweep=new V3(.018f*t*t-.009f*t,(.042f+.009f*n)*t,side*(.004f+.008f*n)*t);
                if(Id==27)sweep=new V3((.020f*n-.026f)*t,(.038f-.006f*n)*t,side*.017f*t);
                V3 p=basePoint+sweep;
                int tint=Blend(a.back,a.belly,.29f+.19f*t);
                float r=(cat?.0046f:type==Form.Sturgeon?.0039f:.0031f)*(1-.935f*t);
                for(int j=0;j<facets;j++){
                    float angle=Tau*j/facets;
                    V3 vec=new V3(Cos(angle)*.51f,Sin(angle),Cos(angle)*side*.83f).Unit;
                    if(type==Form.Sturgeon||Id==27)vec=new V3(Cos(angle),0,Sin(angle));
                    next[j]=m.Vertex(p+r*vec,vec,tint,LipMotion(x)*(1-.63f*t));
                }
                if(i>0)for(int j=0;j<facets;j++){int k=(j+1)%facets;m.Q(last[j],next[j],next[k],last[k]);}
                var temp=last;last=next;next=temp;
            }
        }
        void Markings(FishParts parts,int side,bool detail){
            if(type!=Form.Pike&&type!=Form.Trout&&type!=Form.Cod&&type!=Form.Flat&&type!=Form.Grayling&&type!=Form.Shark)return;
            if(type==Form.Flat&&(!EyeSide(side)||Id!=123&&Id!=105))return;
            // The pike atlas already includes natural rosettes. Adding a
            // second grid of raised spots over it looks like glued scales.
            if(type==Form.Pike&&FishSkins3D.Get(Id)!=null)return;
            var patch=parts.Add(a.flank,.19f);
            int cells=detail?40:19,around=detail?9:6;
            for(int k=0;k<cells;k++){
                float rand=.5f+.5f*Sin(k*78.23f+Id*.311f),jitter=Sin(k*41.11f+Id);
                float x=.214f+(k%11)*.047f+.021f*jitter;
                float angle=29+30*(k/11)+12*Sin(k*38.38f);
                float radius=(type==Form.Pike?.0103f:type==Form.Flat?.0082f:.0053f)*(.66f+.76f*rand);
                int center=type==Form.Pike?Blend(a.flank,0xd4cc95,.73f):
                type==Form.Flat?0xa45d34:type==Form.Trout&&k%7==0&&Id!=8?0x9a4540:Blend(a.back,0x192327,.37f);
                if(type==Form.Shark)center=Blend(a.flank,a.belly,.47f);
                V3 p=On(x,angle,side,.0009f);
                int q=patch.Vertex(p,Normal(x,angle,side),center);
                int last=0;
                for(int i=0;i<=around;i++){
                    float t=Tau*i/around,f=1+.16f*Sin(t*3+k*1.7f);
                    float u=x+Cos(t)*radius*(type==Form.Pike?1.48f:1.04f)*f;
                    float aroundBody=angle+Sin(t)*radius*510*f;
                    int r=patch.Vertex(On(u,aroundBody,side,.0011f),Normal(u,aroundBody,side),SkinColor(u,aroundBody,side));
                    if(i>0)patch.T(q,last,r);
                    last=r;
                }
            }
        }
    }
}
