using System;
using System.Collections.Generic;

// The pose is built in millimetres around a physical point on the handle.
// The camera receives only lit, depth-tested triangles, including the nails,
// turned cuff, folds and the glove. No screen-space hand or crank overlays.
internal static class FishingHands3D {
    static readonly V3 X=new V3(1,0,0),Y=new V3(0,1,0),Z=new V3(0,0,1);
    static readonly V3 gripWrist=new V3(-81,-57,10),pinchWrist=new V3(-123,4,33);
    static readonly Hand summer=new Hand(false,false),ice=new Hand(true,false);
    static readonly Hand crank=new Hand(false,true),iceCrank=new Hand(true,true);
    static readonly Mesh3[] jacket=Sleeve(false),parka=Sleeve(true);

    // Every ring has independent width and thickness axes. Thus the same
    // continuous skin can change from an oval wrist into a broad knuckle row.
    struct Ring {
        public V3 C,U,V;
        public Ring(V3 center,V3 u,V3 v){C=center;U=u;V=v;}
    }
    static int SkinMix(int a,int b,float t){
        int w=(int)(t*256),f=256-w;
        int rb=((a&0xff00ff)*f+(b&0xff00ff)*w)>>8;
        int g=((a&0x00ff00)*f+(b&0x00ff00)*w)>>8;
        return (rb&0xff00ff)|(g&0x00ff00);
    }
    static int LitColor(int c,float light,float warmth=0){
        int r=(int)Math.Min(255,((c>>16)&255)*light+warmth);
        int g=(int)Math.Min(255,((c>>8)&255)*light-warmth*.55f);
        int b=(int)Math.Min(255,(c&255)*light-warmth*.3f);
        return (r<<16)|(g<<8)|b;
    }
    // Local albedo and knuckle displacement are authored on the rest mesh,
    // not in screen coordinates. No per-frame noise or texture generation.
    static Mesh3 Skin(int sides,Ring[] rings,int color,float shine,byte pattern,bool baseCap,bool tipCap,
        bool palm=false,bool winter=false,bool pinch=false){
        int count=rings.Length,n=count*sides;
        V3[] p=new V3[n+(baseCap?1:0)+(tipCap?1:0)],norm=new V3[p.Length];
        int[] tints=palm?new int[p.Length]:null;
        int[] tris=new int[(2*(count-1)+(baseCap?1:0)+(tipCap?1:0))*sides*3];
        int index=0;
        for(int k=0;k<count;k++){
            Ring r=rings[k];
            for(int j=0;j<sides;j++){
                double a=2*Math.PI*j/sides;
                int t=k*sides+j;
                float u=(float)Math.Cos(a),v=(float)Math.Sin(a);
                p[t]=r.C+r.U*u+r.V*v;
                if(palm){
                    float spread=(float)Math.Sin((u+.12f)*10.8f-.18f*k);
                    float ridges=spread*Math.Max(0,v)*(k<2?.21f:k==2?.60f:k==3?1.26f:k==4?2.16f:1.55f);
                    float crease=k==1?-.7f:k==2?.73f:k==3?-1.27f:k==4?1.45f:0;
                    p[t]+=r.V.Unit*(ridges+Math.Max(0,v)*crease);
                    // Square the transition to the proximal joints and cup the outside edge.
                    if(k>2)p[t]+=r.U*(u*.061f*(1-u*u));
                    float occlusion=(k==0?.67f:k==1?.88f:k==2?.98f:k==3?.94f:k==4?1.01f:.89f);
                    occlusion+=ridges*.048f-Math.Max(0,-v)*.19f;
                    if(!pinch)occlusion-=Math.Max(0,-u)*.06f;
                    if(winter)tints[t]=LitColor(v<-.05f?0x39464d:k==3?0x57616a:0x79878e,occlusion);
                    else tints[t]=LitColor(color,occlusion,k>=3?9+spread*5:-1);
                }
                if(k>0){
                    int f=k*sides+(j+1)%sides;
                    tris[index++]=t-sides;tris[index++]=f-sides;tris[index++]=t;
                    tris[index++]=t;tris[index++]=f-sides;tris[index++]=f;
                }
            }
        }
        // Area-independent vertex normals avoid a faceted bend at the joints.
        for(int k=0;k<count;k++){
            for(int j=0;j<sides;j++){
                int t=k*sides+j;
                V3 around=p[k*sides+(j+1)%sides]-p[k*sides+(j+sides-1)%sides];
                V3 along=p[Math.Min(count-1,k+1)*sides+j]-p[Math.Max(0,k-1)*sides+j];
                V3 radial=p[t]-rings[k].C;
                V3 perp=V3.Cross(around,along).Unit;
                if(V3.Dot(perp,radial)<0)perp=-perp;
                norm[t]=(perp+radial.Unit*.19f).Unit;
            }
        }
        for(int end=0;end<2;end++){
            if(end==0?!baseCap:!tipCap)continue;
            int k=end==0?0:count-1;
            p[n]=rings[k].C;
            if(tints!=null)tints[n]=LitColor(color,.76f);
            norm[n]=(rings[k].C-rings[end==0?1:count-2].C).Unit;
            for(int j=0;j<sides;j++){
                tris[index++]=n;tris[index++]=k*sides+j;tris[index++]=k*sides+(j+1)%sides;
            }
            n++;
        }
        for(int i=0;i<p.Length;i++)p[i]=p[i]*.001f;
        return new Mesh3(p,norm,tris,color,shine,pattern,tints);
    }

    // Only the palm and arm are rigid. Each digit has open and wrapped
    // skin positions with matching topology; interpolate them in the moving
    // contact frame, never in screen space. No new buffers during a reach.
    sealed class Hand {
        readonly Mesh3[] wrapped,open,pose;
        float last=-1;
        public Hand(bool winter,bool pinch){
            wrapped=Fingers(winter,pinch,0);
            open=Fingers(winter,pinch,1);
            pose=new Mesh3[wrapped.Length];
            for(int i=0;i<pose.Length;i++){
                Mesh3 m=wrapped[i];
                pose[i]=new Mesh3(new V3[m.Points.Length],new V3[m.Normals.Length],m.Triangles,m.Color,m.Shine,m.Pattern,m.VertexColors);
            }
        }
        public void Render(View3D v,Basis3 frame,float amount){
            Mesh3[] models=amount>=.999f?wrapped:amount<=.001f?open:pose;
            if(models==pose&&last!=amount){
                for(int i=1;i<pose.Length;i++){
                    Mesh3 a=open[i],b=wrapped[i],d=pose[i];
                    for(int j=0;j<d.Points.Length;j++){
                        d.Points[j]=V3.Lerp(a.Points[j],b.Points[j],amount);
                        d.Normals[j]=V3.Lerp(a.Normals[j],b.Normals[j],amount);
                    }
                }
                last=amount;
            }
            v.Draw(wrapped[0],frame);
            for(int i=1;i<models.Length;i++)v.Draw(models[i],frame);
        }
    }
    static Ring PalmBand(float x,float y,float z,float u,float uy,float uz,float vy,float vz){
        return new Ring(new V3(x,y,z),new V3(u,uy,uz),new V3(0,vy,vz));
    }
    static Mesh3 Palm(bool winter,bool pinch,int color,byte surface){
        Ring[] rings=pinch?new[]{
            new Ring(pinchWrist,new V3(2,27,-4),new V3(5,2,18)),
            PalmBand(-104,3,39,4,31,-4,4,18),
            PalmBand(-87,1,33,6,36,-4,5,19),
            PalmBand(-72,-2,28,8,37,-3,6,19),
            PalmBand(-58,-8,22,10,32,1,4,17),
            PalmBand(-49,-14,15,9,24,7,-1,12),
            PalmBand(-45,-20,11,8,15,5,-2,7)
        }:new[]{
            new Ring(gripWrist,new V3(14,-27,4),new V3(5,7,18)),
            PalmBand(-64,-48,16,17,-24,4,8,17),
            PalmBand(-39,-38,20,27,-23,6,9,20),
            PalmBand(-15,-32,16,37,-15,6,13,20),
            PalmBand(-3,-27,9,39,-5,4,13,13),
            PalmBand(0,-24,2,37,-3,2,10,10),
            PalmBand(0,-21,-3,32,-2,1,6,6)
        };
        if(winter)for(int i=0;i<rings.Length;i++){
            rings[i].U=rings[i].U*1.08f;
            rings[i].V=rings[i].V*1.15f;
        }
        return Skin(16,rings,color,winter?.035f:.064f,surface,true,true,true,winter,pinch);
    }
    // A stitched reinforcement hugs the back of the glove. Trace the same
    // ring edges used by the skin; no gaps when the wrist rolls.
    static Mesh3 Thread(Mesh3 skin,int sides,int first,int count,bool across,int color,float width){
        V3[] p=new V3[count*2],n=new V3[count*2];int[] tri=new int[(count-1)*6];
        int step=across?1:sides;
        for(int i=0;i<count;i++){
            int at=first+i*step;
            V3 dir=(skin.Points[i==count-1?at:at+step]-skin.Points[i==0?at:at-step]).Unit;
            V3 norm=skin.Normals[at],cross=V3.Cross(norm,dir).Unit;
            V3 point=skin.Points[at]+norm*.00045f;
            int k=i*2;
            p[k]=point-cross*width;p[k+1]=point+cross*width;
            n[k]=(norm-cross*.35f).Unit;n[k+1]=(norm+cross*.35f).Unit;
            if(i==0)continue;
            int j=(i-1)*6;
            tri[j]=k-2;tri[j+1]=k-1;tri[j+2]=k;
            tri[j+3]=k-1;tri[j+4]=k+1;tri[j+5]=k;
        }
        return new Mesh3(p,n,tri,color,.054f);
    }
    static void Digit(List<Mesh3> result,V3[] c,float[] radius,V3 wide,V3 outside,
        bool winter,int color,int sides,bool nail){
        var rings=new Ring[c.Length];
        for(int k=0;k<c.Length;k++){
            V3 axis=(c[Math.Min(k+1,c.Length-1)]-c[Math.Max(0,k-1)]).Unit;
            V3 side=(wide-axis*V3.Dot(wide,axis)).Unit;
            V3 thickness=V3.Cross(axis,side).Unit;
            float r=radius[k]*(winter?1.13f:1);
            // Taper the joint and allow for the soft finger pad.
            if(k==c.Length-4)r*=.952f;
            if(k==c.Length-3)r*=1.025f;
            rings[k]=new Ring(c[k],side*(r*1.04f),thickness*r);
        }
        Mesh3 raw=Skin(sides,rings,color,winter?.029f:.054f,winter?(byte)3:(byte)0,false,true);
        int[] tints=new int[raw.Points.Length];
        for(int i=0;i<tints.Length;i++){
            int k=Math.Min(c.Length-1,i/sides);
            float dorsal=V3.Dot(raw.Normals[i],outside);
            float joint=k==2?.92f:k==3?1.036f:k==c.Length-4?.85f:k==c.Length-3?1f:.975f;
            float ao=k<2?.98f:k==2?.99f:1;
            float pad=.952f+.062f*dorsal;
            if(winter){
                int panel=k>=c.Length-3?0x48535a:dorsal>-.18f?0x768089:0x515e69;
                tints[i]=LitColor(panel,ao*joint*(.96f+.115f*dorsal));
            }else{
                float flush=k==3||k>=c.Length-3?9:4;
                tints[i]=LitColor(color,ao*joint*pad,flush);
            }
        }
        Mesh3 digit=new Mesh3(raw.Points,raw.Normals,raw.Triangles,color,raw.Shine,raw.Pattern,tints);
        // Blend the root normals into the palm at construction time. This
        // removes a hard ring of shading where the thumb joins the thenar.
        Mesh3 palm=result[0];
        for(int i=0;i<4*sides;i++){
            float best=.00049f;int nearest=-1;
            for(int j=0;j<palm.Points.Length;j++){
                V3 d=palm.Points[j]-digit.Points[i];
                float d2=V3.Dot(d,d);
                if(d2<best){best=d2;nearest=j;}
            }
            if(nearest>=0){
                float weight=Math.Min(1,1.35f-(i/sides)*.235f)*(1-best/.00049f);
                if(!winter)digit.VertexColors[i]=SkinMix(digit.VertexColors[i],palm.VertexColors[nearest],weight*.84f);
                digit.Normals[i]=V3.Lerp(digit.Normals[i],palm.Normals[nearest],weight).Unit;
            }
        }
        result.Add(digit);
        if(winter||!nail)return;
        // Follow the true polygonal pad rather than intersecting a flat
        // nail disk with it. Distal tip and cuticle each have a separate tint.
        int last=c.Length-1;
        V3[] p=new V3[15],n=new V3[15];int[] tri=new int[48],tint=new int[15];
        float[] longitudinal={-.61f,-.32f,.11f,.64f,.78f};
        int[] nailTint={0xbf816c,0xcf9983,0xe1aa96,0xe2b09c,0xe6c6a9};
        for(int k=0;k<5;k++){
            for(int j=0;j<3;j++){
                float angle=(j-1)*(k==0?.34f:k==4?.44f:.57f);
                float y=longitudinal[k]+(j==1?(k==0?-.12f:k==4?.09f:0):0);
                int ring=last-2+(y<0?-1:0);
                int idx=k*3+j;
                V3 lower,upper,normalA,normalB;
                PadPoint(digit,rings,sides,ring,outside,angle,out lower,out normalA);
                PadPoint(digit,rings,sides,ring+1,outside,angle,out upper,out normalB);
                float u=y<0?1+y:y;
                V3 dir=V3.Lerp(normalA,normalB,u).Unit;
                p[idx]=V3.Lerp(lower,upper,u)+dir*(j==1?.00058f:.00027f);
                n[idx]=dir;
                tint[idx]=LitColor(nailTint[k],j==1?1:.925f);
                if(k==0||j==0)continue;
                int q=(2*(k-1)+j-1)*6;
                tri[q]=idx-4;tri[q+1]=idx-3;tri[q+2]=idx;
                tri[q+3]=idx-4;tri[q+4]=idx;tri[q+5]=idx-1;
            }
        }
        result.Add(new Mesh3(p,n,tri,0xd49d88,.126f,0,tint));
        // Two shallow folds follow the interphalangeal joint. Keep these
        // small; the lower fingers are hidden behind the shaft in play.
        if(sides==8){
            for(int fold=0;fold<2;fold++){
                V3[] skin=new V3[8],ns=new V3[8];
                int[] face=new int[18];
                for(int j=0;j<4;j++){
                    V3 lo,hi,loNorm,hiNorm;
                    float a=(j-1.5f)*(fold==0?.45f:.32f);
                    PadPoint(digit,rings,sides,last-3,outside,a,out lo,out loNorm);
                    PadPoint(digit,rings,sides,last-2,outside,a,out hi,out hiNorm);
                    for(int edge=0;edge<2;edge++){
                        float f=.073f+fold*.175f+.052f*edge+a*a*.18f;
                        int k=2*j+edge;
                        ns[k]=V3.Lerp(loNorm,hiNorm,f).Unit;
                        skin[k]=V3.Lerp(lo,hi,f)+ns[k]*.00032f;
                    }
                    if(j==0)continue;
                    int offset=(j-1)*6,cur=j*2;
                    face[offset]=cur-2;face[offset+1]=cur-1;face[offset+2]=cur;
                    face[offset+3]=cur-1;face[offset+4]=cur;face[offset+5]=cur+1;
                }
                result.Add(new Mesh3(skin,ns,face,fold==0?0xab7459:0xb7765e,.05f));
            }
        }
    }
    static void PadPoint(Mesh3 m,Ring[] rings,int sides,int k,V3 outside,float angle,out V3 p,out V3 normal){
        Ring r=rings[k];
        double theta=Math.Atan2(V3.Dot(r.V.Unit,outside),V3.Dot(r.U.Unit,outside))+angle;
        float g=(float)((theta/(2*Math.PI)+2)*sides);
        int i=(int)g; float t=g-i;
        int a=k*sides+i%sides,b=k*sides+(i+1)%sides;
        p=V3.Lerp(m.Points[a],m.Points[b],t);
        normal=V3.Lerp(m.Normals[a],m.Normals[b],t).Unit;
    }
    static Mesh3[] Fingers(bool winter,bool pinch,float opening){
        var result=new List<Mesh3>(11);
        int color=winter?0x67737c:0xc38d6e;
        result.Add(Palm(winter,pinch,color,winter?(byte)3:(byte)0));
        if(pinch)Pinch(result,winter,opening,color);
        else Wrap(result,winter,opening,color);
        if(winter){
            result.Add(Thread(result[0],16,2*16+1,7,true,0x929ca2,.00072f));
            result.Add(Thread(result[0],16,3*16+1,7,true,0x343e45,.00091f));
            result.Add(Thread(result[0],16,4*16+1,7,true,0x949e9f,.00062f));
            result.Add(Thread(result[0],16,16+2,4,false,0x424e55,.00070f));
            result.Add(Thread(result[0],16,16+6,4,false,0x424e55,.00070f));
        }
        return result.ToArray();
    }
    static void Wrap(List<Mesh3> parts,bool winter,float opening,int color){
        // Finger roots spread from index to pinky along the rod. Flexion
        // around the shaft is shorter for the fourth and fifth fingers.
        float[] x={30,9,-11,-29},radius={9.9f,10,9.3f,8.35f};
        float[] angle={-29,3,39,78,117,151,174,191,201};
        float[] taper={1.06f,1,.97f,.935f,.94f,.875f,.88f,.72f,.33f};
        float[] reach={1.06f,1.068f,1.01f,.948f};
        for(int i=0;i<4;i++){
            V3[] c=new V3[angle.Length];
            float[] r=new float[c.Length];
            V3 prev=new V3();
            float spread=winter?1.08f:1;
            for(int k=0;k<c.Length;k++){
                float t=k/(float)(c.Length-1),a=(angle[k]+29)*reach[i]-29;
                double rad=a*Math.PI/180;
                float roll=(winter?15:16)+radius[i]*(winter?1.12f:1);
                float stemGap=(i<2?3.7f:-4.3f)*Math.Min(1,t*1.6f);
                V3 p=new V3(x[i]*spread+(float)Math.Sin(t*Math.PI)*1.8f-t*2+stemGap,
                    -roll*(float)Math.Cos(rad),-roll*(float)Math.Sin(rad));
                r[k]=radius[i]*taper[k];
                if(k==0)c[k]=p;
                else{
                    // Rotating the segment instead of stretching it keeps
                    // each finger the same length as the grasp opens.
                    double turn=-opening*Math.Max(0,k-1)*.233;
                    float co=(float)Math.Cos(turn),si=(float)Math.Sin(turn);
                    V3 step=p-prev;
                    c[k]=c[k-1]+new V3(step.X,step.Y*co-step.Z*si,step.Y*si+step.Z*co);
                }
                prev=p;
            }
            V3 last=c[c.Length-2];
            Digit(parts,c,r,X,new V3(0,last.Y,last.Z).Unit,winter,color,6,true);
        }
        V3[] thumb={
            new V3(-51,-33,22),new V3(-31,-22,27),new V3(-12,-13,28),
            new V3(5,-5,29),new V3(16,1,29),new V3(29,5,26),
            new V3(37,9,24),new V3(41,10,23)
        };
        for(int i=0;i<thumb.Length;i++){
            float t=i/(float)(thumb.Length-1);
            thumb[i]=thumb[i]+new V3(-14,12,33)*(opening*t*t);
        }
        Digit(parts,thumb,new[]{10f,16.8f,16.3f,13.3f,12.1f,11.1f,8,3.8f},Y,Z,winter,color,8,true);
    }
    static void Pinch(List<Mesh3> parts,bool winter,float opening,int color){
        // Thumb opposes the index on the knob. Other fingers curl back into
        // the palm rather than copying the long cylindrical rod grip.
        float gap=winter?-2.75f:1.75f;
        V3[] index={new V3(-79,-21,26),new V3(-57,-29,21),new V3(-35,-32,16),
            new V3(-17,-25,10),new V3(-6,-21-gap,5),new V3(3,-20-gap,1),
            new V3(10,-17-gap,-2),new V3(14,-14-gap,-4)};
        V3[] thumb={new V3(-83,5,28),new V3(-62,13,25),new V3(-39,21,24),
            new V3(-23,21,20),new V3(-9,21+gap,12),new V3(2,21+gap,4),
            new V3(10,18+gap,0),new V3(14,15+gap,-2)};
        for(int k=0;k<index.Length;k++){
            float t=k/(float)(index.Length-1);
            index[k]=index[k]+new V3(4,-19,7)*(opening*t*t);
            thumb[k]=thumb[k]+new V3(-3,18,8)*(opening*t*t);
        }
        Digit(parts,index,new[]{10.7f,10,9.6f,9,9,8.6f,7.2f,3.2f},Z,-Y,winter,color,7,true);
        Digit(parts,thumb,new[]{10f,16.5f,14.4f,12.7f,11,10.6f,8,3.5f},Y,Z,winter,color,8,true);
        for(int j=0;j<3;j++){
            V3 shift=new V3(-j*11,j*8,j*1);
            V3[] c={new V3(-67,-10,23),new V3(-46,-13,9),new V3(-31,-11,-3),
                new V3(-27,-1,-8),new V3(-30,9,-8),new V3(-39,15,-5),
                new V3(-47,15,0),new V3(-51,12,3)};
            float[] r={10.5f,10,9.2f,9,8.9f,8.4f,6.7f,3};
            for(int i=0;i<c.Length;i++){
                float t=i/(float)(c.Length-1);
                c[i]=c[i]+shift+new V3(12,1,1)*(t*t*opening);
                r[i]*=1-j*.081f;
            }
            Digit(parts,c,r,new V3(.53f,-.2f,1),Y,winter,color,6,false);
        }
    }
    static Ring Fold(float distance,float width,float height,float tilt,float offset){
        return new Ring(new V3(distance,offset,0),new V3(tilt,width,0),new V3(-tilt*.53f,0,height));
    }
    static Mesh3[] Sleeve(bool winter){
        int cloth=winter?0x465258:0x575842,hem=winter?0x303943:0x393e2d;
        float scale=winter?1.11f:1;
        Ring[] folds={
            Fold(-14,23,17,0,0),Fold(-11,34,27,1,0),Fold(-8,37,29,1,0),
            Fold(7,38,30,1,0),Fold(10,36,29,1,0),Fold(12,40,33,1,0),
            Fold(35,45,38,3,-1),Fold(44,43,36,4,-1),Fold(63,49,42,-4,2),
            Fold(73,47,39,-5,2),Fold(98,54,49,6,-2),Fold(185,65,58,-11,0),
            Fold(335,74,68,0,0)
        };
        for(int i=0;i<folds.Length;i++){
            folds[i].U=folds[i].U*scale;folds[i].V=folds[i].V*scale;
        }
        // A turned edge, a darker knitted band and a shaped cloth forearm.
        Ring[] cuff=new Ring[5],main=new Ring[folds.Length-4];
        Array.Copy(folds,0,cuff,0,5);Array.Copy(folds,4,main,0,main.Length);
        // The small closure follows the curved sleeve, including its clasp.
        Ring[] tab={Fold(-7,37.5f,30,1,0),Fold(-5,39,31,1,0),
            Fold(5,39,31,1,0),Fold(6,37.8f,30.5f,1,0)};
        for(int i=0;i<tab.Length;i++){tab[i].U*=scale;tab[i].V*=scale;}
        Mesh3 strap=Skin(10,tab,winter?0x627079:0x766e4c,.04f,3,false,false);
        V3 snap=Z*(31*scale);
        Mesh3 clasp=Skin(6,new[]{
            new Ring(snap-Z,X*4,Y*4),new Ring(snap+Z*1.2f,X*3.1f,Y*3.1f)
        },winter?0x869095:0x9d8e6d,.28f,0,false,true);
        Mesh3 sleeve=Skin(10,main,cloth,.035f,3,false,false);
        for(int i=10;i<sleeve.Points.Length-10;i++){
            int ring=i/10;
            float wrinkle=(float)Math.Cos(i*1.74+ring*.64);
            sleeve.Points[i]+=sleeve.Normals[i]*(.002f*wrinkle);
            V3 delta=X*((ring%2==0?1f:-1f)*.35f+.16f*wrinkle);
            sleeve.Normals[i]=(sleeve.Normals[i]+delta).Unit;
        }
        Mesh3 knitted=Skin(10,cuff,hem,.025f,4,true,false);
        return new[]{knitted,sleeve,strap,clasp,
            Thread(sleeve,10,2,main.Length,false,winter?0x33474e:0x424432,.00084f),
            Thread(sleeve,10,4,main.Length,false,winter?0x626f72:0x716c50,.00069f),
            Thread(knitted,10,20,6,true,winter?0x8c979b:0x898167,.00061f)};
    }
    public static void Draw(View3D v,Basis3 contact,bool left,bool winter,bool reeling,float amount=1f){
        Basis3 frame;
        if(reeling){
            // The spindle's depth axis is stable even while the knob orbits.
            // It is the contact centre, never the rotating crank, that drives
            // the hand. A rigidly rotating palm would twist 360° per turn.
            V3 pole=new V3(left?-.28f:.28f,.42f,.34f);
            V3 fore=(contact.Origin-pole).Unit;
            V3 reach=(new V3(left?.39f:-.39f,-.33f,.28f)+fore*.45f-contact.Y*.19f).Unit;
            // The winter crank is on the other side. The angler brings the
            // wrist up from below the drum, leaving the hole to its right.
            if(winter)reach=(contact.Origin-new V3(-.133f,Math.Max(.30f,contact.Origin.Y+.22f),.393f)).Unit;
            Basis3 grip=Basis3.Along(contact.Origin,reach,-contact.Origin);
            frame=new Basis3(contact.Origin,reach,left?-grip.Y:grip.Y,grip.Z);
        }else{
            // Mirror across the grip, not across the whole screen. A summer
            // supporting hand comes from the opposite side of the rod.
            bool flip=left!=winter;
            // Pronate around the rod, not the camera. The four fingertip pads
            // become visible on one side of the reel seat, the thumb on
            // the opposite side, with the stem still between digits 2/3.
            float sine=winter?.335f:flip?-.265f:.480f;
            float cosine=(float)Math.Sqrt(1-sine*sine);
            V3 across=contact.Y*cosine+contact.Z*sine;
            frame=new Basis3(contact.Origin,contact.X,flip?-across:across,contact.Z*cosine-contact.Y*sine);
        }
        V3 wrist=frame.Point((reeling?pinchWrist:gripWrist)*.001f);
        V3 elbow=new V3(left?-.48f:.54f,.355f,.28f);
        if(winter&&reeling)elbow=new V3(-.096f,Math.Max(.275f,wrist.Y+.10f),.30f);
        Basis3 arm=Basis3.Along(wrist,elbow-wrist,new V3(0,0,-1));
        Mesh3[] m=winter?parka:jacket;
        for(int i=0;i<m.Length;i++)v.Draw(m[i],arm);
        Hand hand=reeling?(winter?iceCrank:crank):(winter?ice:summer);
        hand.Render(v,frame,amount);
    }
}
