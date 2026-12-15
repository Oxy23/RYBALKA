using System;
using System.Collections.Generic;

internal static partial class FishingWorldModels3D {
    sealed partial class SwimmingFish {
        int SkinColor(float x,float angle,int side){
            float top=1-Smooth((angle-12)/88);
            float pale=Smooth((angle-96)/77);
            int tint=Blend(Blend(a.flank,a.back,top),a.belly,pale);
            bool eyed=Id==124?side>0:side<0;
            if(type==Form.Flat&&!eyed)tint=Blend(tint,a.belly,.88f);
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

        void Skin(FishParts parts,bool detail){
            byte scalePattern=(byte)(type==Form.Eel||type==Form.Catfish||type==Form.Burbot||type==Form.Shark?0:4);
            // Flatfish have a pale blind side. Keep it a separate anatomical
            // material, and texture only the side with the two eyes.
            var skin=parts.Add(a.flank,detail?.38f:.28f,scalePattern,skinId:Id);
            var blind=type==Form.Flat?parts.Add(a.belly,.19f,scalePattern):skin;
            var inside=parts.Add(0x39211f,.07f);
            var gum=parts.Add(Blend(a.flank,0xa17963,.52f),.2f);
            int arcs=detail?7:4,steps=detail?30:19;
            var xs=new List<float>(steps+10);
            for(int i=0;i<=steps;i++){
                float t=(float)i/steps;
                xs.Add(bodyEnd*(t*.733f+t*t*.267f));
            }
            xs.Add(jawEnd);
            if(detail)for(int i=1;i<=5;i++)xs.Add(.018f*i);
            xs.Sort();
            int[] previous=new int[arcs+1],current=new int[arcs+1];
            for(int side=-1;side<=1;side+=2)for(int lower=0;lower<2;lower++){
                var half=(Id==124?side<0:side>0)?blind:skin;
                for(int i=0;i<xs.Count;i++){
                    float x=xs[i],a0=lower==0?0:MouthAngle(x),a1=lower==0?MouthAngle(x):180;
                    for(int j=0;j<=arcs;j++){
                        float f=(float)j/arcs,theta=a0+(a1-a0)*f;
                        float jw=lower==0?0:j==0?1-Smooth(x/jawEnd):Math.Max(JawWeight(x,theta),1-Smooth(x/jawEnd));
                        current[j]=half.Vertex(On(x,theta,side),Normal(x,theta,side),SkinColor(x,theta,side),jw,
                            u:x/bodyEnd,v:(1-Cos(theta*Tau/360))*.5f);
                        if(i>0&&j>0)half.Q(previous[j-1],current[j-1],current[j],previous[j]);
                    }
                    var temp=current;current=previous;previous=temp;
                }
            }
            // Upper/lower ends of the snout are connected independently;
            // beneath the lip the dark cavity is real space, not a black line.
            float ma=MouthAngle(0);
            for(int side=-1;side<=1;side+=2)for(int lower=0;lower<2;lower++){
                float a0=lower==0?0:ma,a1=lower==0?ma:180;
                V3 face=new V3(-.0052f,On(0,ma,1).Y+(lower==0?-.0017f:.0038f),0);
                if(type==Form.Pike)face+=new V3(-.0095f,0,0);
                float jw=lower==0?0:1;
                int centre=gum.Vertex(face,new V3(-1,lower==0?-.18f:.22f,0).Unit,SkinColor(0,lower==0?63:137,side),jw);
                int last=-1;
                for(int i=0;i<=arcs;i++){
                    float theta=a0+(a1-a0)*i/arcs;
                    int idx=gum.Vertex(On(0,theta,side),V3.Lerp(Normal(0,theta,side),new V3(-1,0,0),.48f).Unit,
                        SkinColor(0,theta,side),jw);
                    if(i>0)gum.T(centre,last,idx);
                    last=idx;
                }
                // Palate/mouth floor extends to the corner of the jaw.
                int old=-1,oldMid=-1;
                for(int i=0;i<=arcs;i++){
                    float x=jawEnd*i/arcs,jw0=jw*(1-Smooth(x/jawEnd));
                    V3 p=On(x,MouthAngle(x),side);
                    V3 n=new V3(0,lower==0?1:-1,.14f*side).Unit;
                    int k=inside.Vertex(p,n,Blend(0x573330,0x1e1b19,Smooth(x/jawEnd)),jw0);
                    var centreLine=new V3(p.X+.003f,p.Y+(lower==0?-.0045f:.0034f),0);
                    int mid=inside.Vertex(centreLine,n,0x2d1f1f,jw0);
                    if(i>0)inside.Q(old,oldMid,mid,k);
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
            bool barbels=Id==24||Id==26||Id==27||Id==29||Id==138||type==Form.Catfish&&Id!=146||type==Form.Carp&&(Id<34||Id>39)||type==Form.Burbot&&Id!=102&&Id!=121||type==Form.Sturgeon||type==Form.Cod;
            for(int side=-1;side<=1;side+=2){
                float eye=type==Form.Pike?.160f:type==Form.Eel?.066f:type==Form.Catfish?.103f:type==Form.Shark?.097f:.105f;
                float size=type==Form.Catfish?.0133f:type==Form.Eel?.0125f:type==Form.Zander?.0236f:
                    type==Form.Deep?.0158f:type==Form.Pike?.0173f:type==Form.Shark?.0141f:.0205f;
                if(type==Form.Flat){
                    if(Id==124?side>0:side<0){
                        RealEye(eyeSurface,detail,side,.097f,70,.0154f);
                        RealEye(eyeSurface,detail,side,.127f,104,.0145f);
                    }
                }else if(type==Form.Ray&&side<0){
                    RealEye(eyeSurface,detail,side,.102f,69,.0138f);
                    RealEye(eyeSurface,detail,side,.108f,105,.0138f);
                }else if(type!=Form.Ray)RealEye(eyeSurface,detail,side,eye,type==Form.Pike?65:type==Form.Shark?78:Id==35||Id==36?96:73,size*shape.Eye);

                // Curved cheek opening with an overlapping operculum crest.
                int cuts=type==Form.Shark?5:1,segments=detail?12:7;
                if(type==Form.Eel)segments=6;
                for(int c=0;c<cuts;c++){
                    int k0=0,k1=0,k2=0;
                    for(int i=0;i<=segments;i++){
                        float t=(float)i/segments,angle=type==Form.Eel?75+44*t:type==Form.Shark?55+83*t:32+141*t;
                        float x=GillX(angle)+(type==Form.Shark?c*.013f:0),w=(.0011f+.0033f*Sin(t*Tau*.5f))*(type==Form.Eel?.53f:1f);
                        V3 normal=Normal(x,angle,side),p0=On(x-w*2.7f,angle,side,.0030f),p1=On(x,angle,side,.0022f),p2=On(x+w*1.6f,angle,side,.0028f);
                        int brown=Blend(SkinColor(x,angle,side),0x302622,type==Form.Shark?.68f:.61f);
                        int rim=Blend(SkinColor(x,angle,side),a.belly,.43f*Sin(t*Tau*.5f));
                        int q=head.Vertex(p0,normal,rim),r=head.Vertex(p1,normal,brown),s=head.Vertex(p2,normal,SkinColor(x,angle,side));
                        if(i>0){head.Q(k0,q,r,k1);head.Q(k1,r,s,k2);}
                        k0=q;k1=r;k2=s;
                    }
                }
                int lips=detail?13:7;
                for(int lower=0;lower<2;lower++){
                    int a0=0,b0=0;
                    for(int i=0;i<=lips;i++){
                        float x=jawEnd*i/lips,t=MouthAngle(x),jw=lower==0?0:1-Smooth(x/jawEnd);
                        float thick=(type==Form.Carp?.0088f:.0041f)*(1-Smooth(x/jawEnd));
                        V3 n=Normal(x,t,side);
                        V3 edge=On(x,t,side,.0018f),outward=On(x,t+(lower==0?-1:1)*11,side,.0009f);
                        edge+=new V3(-thick*.17f,lower==0?-thick*.20f:thick*.36f,side*thick*.28f);
                        int tint=Blend(SkinColor(x,t,side),type==Form.Carp?0xaa7956:0xa7a289,.27f);
                        int aa=head.Vertex(edge,n,tint,jw),bb=head.Vertex(outward,n,SkinColor(x,t,side),jw);
                        if(i>0)head.Q(a0,aa,bb,b0);
                        a0=aa;b0=bb;
                    }
                }
                if(detail&&(type==Form.Pike||type==Form.Zander||type==Form.Shark||type==Form.Catfish&&Id==146)){
                    int n=type==Form.Pike?13:type==Form.Zander?9:9;
                    for(int i=0;i<n;i++){
                        float t=(i+1f)/(n+2),x=jawEnd*t;
                        bool fang=type==Form.Zander&&Id!=96&&(i==1||i==4);
                        V3 tooth=On(x,MouthAngle(x),side,-.0048f)+new V3(0,-.00015f,0);
                        float tall=(fang?.0123f:.0061f)*(1-.48f*t),wide=tall*.26f;
                        V3 p=tooth+new V3(-wide,0,0),q=tooth+new V3(wide,0,side*.001f),r=tooth+new V3(wide*.64f,tall,-side*.0015f);
                        hard.Tri(p,q,r);hard.Tri(q,tooth+new V3(0,0,-side*wide),r);
                    }
                }
                if(barbels){
                    int count=type==Form.Catfish?3:type==Form.Carp?2:1;
                    for(int i=0;i<count;i++)Barbel(head,detail,side,i);
                }
                if(type==Form.Sturgeon)for(int i=0;i<14;i++){
                    float x=.232f+i*.042f;
                    for(int row=0;row<2;row++){
                        float theta=row==0?42:88;
                        V3 q=On(x,theta,side,.001f),p=q+new V3(.009f,-.004f,.007f*side);
                        bumps.Tri(On(x-.012f,theta,side),On(x+.014f,theta-4,side),p);
                        bumps.Tri(On(x+.014f,theta-4,side),On(x+.016f,theta+5,side),p);
                        bumps.Tri(On(x+.016f,theta+5,side),On(x-.012f,theta,side),p);
                    }
                }
                Markings(parts,side,detail);
            }
        }
        void RealEye(FishSurface m,bool detail,int side,float x,float angle,float radius){
            V3 n=Normal(x,angle,side);
            V3 right=(new V3(1,0,0)-n*n.X).Unit,up=V3.Cross(n,right).Unit*side;
            V3 orig=On(x,angle,side,.0014f);
            int sectors=detail?19:12;
            float[] rho=detail?new[]{.01f,.45f,.56f,.64f,.76f,.87f,1f}:new[]{.01f,.53f,.76f,1f};
            int ring=type==Form.Silver?0xbd6c3e:type==Form.Zander?0xbab68d:0xc2a465;
            int[] shade=detail?new[]{0x101419,0x171a1c,0x262925,0x815e33,ring,Blend(ring,0x2a2a27,.51f),SkinColor(x,angle,side)}:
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
                    int color=i==4?Blend(shade[i],0xe1c592,.19f*Smooth(Sin(13*t+x*373))):shade[i];
                    next[j]=m.Vertex(p,normal,color);
                }
                if(i>0)for(int j=0;j<sectors;j++){int k=(j+1)%sectors;m.Q(last[j],next[j],next[k],last[k]);}
                var temp=next;next=last;last=temp;
            }
        }
        void Barbel(FishSurface m,bool detail,int side,int n){
            bool cat=type==Form.Catfish;
            float reach=cat?n==0?.25f:.105f:type==Form.Sturgeon?.081f:.061f;
            float x=cat?.046f+.008f*n:type==Form.Carp?.032f:.032f;
            V3 basePoint=On(x,cat?99+24*n:163-17*n,side);
            int steps=detail?9:6,facets=detail?5:4;
            int[] last=new int[facets],next=new int[facets];
            for(int i=0;i<=steps;i++){
                float t=(float)i/steps;
                V3 p=basePoint+new V3(reach*(.93f*t*t-.45f*t),(.018f+.032f*n)*t+.059f*t*t-.011f*Sin(t*5),
                   side*reach*(.52f+.12f*n)*Sin(t*2.08f));
                int tint=Blend(a.back,a.belly,.29f+.19f*t);
                float r=(cat?.0046f:.0031f)*(1-.935f*t);
                for(int j=0;j<facets;j++){
                    float angle=Tau*j/facets;
                    V3 vec=new V3(Cos(angle)*.51f,Sin(angle),Cos(angle)*side*.83f).Unit;
                    next[j]=m.Vertex(p+r*vec,vec,tint,(1-Smooth(x/jawEnd))*(1-.63f*t));
                }
                if(i>0)for(int j=0;j<facets;j++){int k=(j+1)%facets;m.Q(last[j],next[j],next[k],last[k]);}
                var temp=last;last=next;next=temp;
            }
        }
        void Markings(FishParts parts,int side,bool detail){
            if(type!=Form.Pike&&type!=Form.Trout&&type!=Form.Cod&&type!=Form.Flat&&type!=Form.Grayling&&type!=Form.Shark)return;
            if(type==Form.Flat&&(Id==124?side<0:side>0))return;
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
