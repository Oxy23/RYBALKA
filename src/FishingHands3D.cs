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
    static Mesh3 Skin(int sides,Ring[] rings,int color,float shine,byte pattern,bool baseCap,bool tipCap){
        int count=rings.Length,n=count*sides;
        V3[] p=new V3[n+(baseCap?1:0)+(tipCap?1:0)],norm=new V3[p.Length];
        int[] tris=new int[(2*(count-1)+(baseCap?1:0)+(tipCap?1:0))*sides*3];
        int index=0;
        for(int k=0;k<count;k++){
            Ring r=rings[k];
            for(int j=0;j<sides;j++){
                double a=2*Math.PI*j/sides;
                int t=k*sides+j;
                p[t]=r.C+r.U*(float)Math.Cos(a)+r.V*(float)Math.Sin(a);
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
            norm[n]=(rings[k].C-rings[end==0?1:count-2].C).Unit;
            for(int j=0;j<sides;j++){
                tris[index++]=n;tris[index++]=k*sides+j;tris[index++]=k*sides+(j+1)%sides;
            }
            n++;
        }
        for(int i=0;i<p.Length;i++)p[i]=p[i]*.001f;
        return new Mesh3(p,norm,tris,color,shine,pattern);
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
                pose[i]=new Mesh3(new V3[m.Points.Length],new V3[m.Normals.Length],m.Triangles,m.Color,m.Shine,m.Pattern);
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
            PalmBand(-64,-48,16,19,-26,4,8,19),
            PalmBand(-38,-37,20,28,-22,5,11,21),
            PalmBand(-15,-32,17,38,-13,6,14,20),
            PalmBand(-3,-27,9,39,-5,4,13,13),
            PalmBand(0,-24,2,37,-3,2,10,10),
            PalmBand(0,-21,-3,32,-2,1,6,6)
        };
        if(winter)for(int i=0;i<rings.Length;i++){
            rings[i].U=rings[i].U*1.08f;
            rings[i].V=rings[i].V*1.15f;
        }
        Mesh3 palm=Skin(10,rings,color,winter?.04f:.105f,surface,true,true);
        // Long, very shallow ridges lead into the back of each knuckle.
        // Adjust the same surface rather than placing a layer on top of it.
        for(int i=10;i<60;i++){
            int u=i%10,k=i/10;
            if(u>5)continue;
            float lift=(u%2==0?1f:-.3f)*(k<=1?.36f:k>=4?1.95f:1.05f);
            V3 dir=palm.Normals[i];
            palm.Points[i]+=dir*(lift*.001f);
            palm.Normals[i]=(dir+(pinch?Y:X)*(lift*.093f)).Unit;
        }
        return palm;
    }
    static void Digit(List<Mesh3> result,V3[] c,float[] radius,V3 wide,V3 outside,
        bool winter,int color,int sides,bool nail){
        var rings=new Ring[c.Length];
        for(int k=0;k<c.Length;k++){
            V3 axis=(c[Math.Min(k+1,c.Length-1)]-c[Math.Max(0,k-1)]).Unit;
            V3 side=(wide-axis*V3.Dot(wide,axis)).Unit;
            V3 thickness=V3.Cross(axis,side).Unit;
            float r=radius[k]*(winter?1.13f:1);
            rings[k]=new Ring(c[k],side*(r*1.04f),thickness*r);
        }
        Mesh3 digit=Skin(sides,rings,color,winter?.035f:.098f,winter?(byte)3:(byte)0,false,true);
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
                float weight=Math.Min(1,1.3f-(i/sides)*.20f)*(1-best/.00049f);
                digit.Normals[i]=V3.Lerp(digit.Normals[i],palm.Normals[nearest],weight).Unit;
            }
        }
        result.Add(digit);
        if(winter||!nail)return;
        // An arced plate attached to the distal phalanx, not a dot painted
        // over its projection. It is hidden on the far side of the grip.
        int last=c.Length-1;
        V3 tangent=(c[last]-c[last-2]).Unit;
        V3 normal=(outside-tangent*V3.Dot(tangent,outside)).Unit;
        V3 width=V3.Cross(tangent,normal).Unit;
        float r0=radius[last-2];
        V3 centre=c[last-2]+tangent*(r0*.19f)+normal*(r0*1.025f);
        V3[] p=new V3[9],n=new V3[9];int[] tri=new int[24];
        p[8]=centre*.001f;n[8]=normal;
        for(int j=0;j<8;j++){
            float a=(float)Math.Sin(j*Math.PI/4),b=(float)Math.Cos(j*Math.PI/4);
            p[j]=(centre+width*(a*r0*.59f)+tangent*(b*r0*.61f)-normal*((a*a*.17f+Math.Max(0,b)*.16f)*r0))*.001f;
            n[j]=(normal+width*(a*.45f)+tangent*(b*.18f)).Unit;
            tri[j*3]=8;tri[j*3+1]=j;tri[j*3+2]=(j+1)%8;
        }
        result.Add(new Mesh3(p,n,tri,0xdbaa92,.145f));
    }
    static Mesh3[] Fingers(bool winter,bool pinch,float opening){
        var result=new List<Mesh3>(11);
        int color=winter?0x55606c:0xd19774;
        result.Add(Palm(winter,pinch,color,winter?(byte)3:(byte)0));
        if(pinch)Pinch(result,winter,opening,color);
        else Wrap(result,winter,opening,color);
        return result.ToArray();
    }
    static void Wrap(List<Mesh3> parts,bool winter,float opening,int color){
        // Finger roots spread from index to pinky along the rod. Flexion
        // around the shaft is shorter for the fourth and fifth fingers.
        float[] x={30,9,-11,-29},radius={9.9f,10,9.3f,8.35f};
        float[] angle={-29,3,39,78,117,155,182,203,214};
        float[] taper={1.06f,1,.97f,.935f,.94f,.875f,.88f,.72f,.33f};
        float[] reach={.973f,1,.95f,.856f};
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
            new V3(-49,-35,23),new V3(-30,-18,31),new V3(-12,-9,30),
            new V3(6,-4,30),new V3(19,-1,28),new V3(32,1,26),
            new V3(40,1,26),new V3(44,0,27)
        };
        for(int i=0;i<thumb.Length;i++){
            float t=i/(float)(thumb.Length-1);
            thumb[i]=thumb[i]+new V3(-14,12,33)*(opening*t*t);
        }
        Digit(parts,thumb,new[]{10f,16.8f,17,14.4f,11.5f,11.1f,8,3.8f},Y,Z,winter,color,8,true);
    }
    static void Pinch(List<Mesh3> parts,bool winter,float opening,int color){
        // Thumb opposes the index on the knob. Other fingers curl back into
        // the palm rather than copying the long cylindrical rod grip.
        float gap=winter?-2.45f:1.55f;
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
        int cloth=winter?0x4b595f:0x5d5b44,hem=winter?0x303943:0x403f2d;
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
        Mesh3 strap=Skin(8,tab,winter?0x627079:0x766e4c,.04f,3,false,false);
        V3 snap=Z*(31*scale);
        Mesh3 clasp=Skin(6,new[]{
            new Ring(snap-Z,X*4,Y*4),new Ring(snap+Z*1.2f,X*3.1f,Y*3.1f)
        },winter?0x869095:0x9d8e6d,.28f,0,false,true);
        Mesh3 sleeve=Skin(8,main,cloth,.035f,3,false,false);
        for(int i=8;i<sleeve.Points.Length-8;i++){
            int ring=i/8;
            V3 delta=X*((ring%2==0?1f:-1f)*.38f);
            sleeve.Normals[i]=(sleeve.Normals[i]+delta).Unit;
        }
        return new[]{Skin(8,cuff,hem,.025f,4,true,false),sleeve,strap,clasp};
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
            frame=new Basis3(contact.Origin,contact.X,flip?-contact.Y:contact.Y,contact.Z);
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
