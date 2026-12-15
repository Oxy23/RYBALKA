using System;
using System.Collections.Generic;

// Meshes, not camera cutouts: a continuously deformed tapered rod, lined
// guides and physical tackle that can be inspected from either side.
internal sealed class RodModel3D {
    const int Span=24,Sides=10;
    static readonly float[] crossCos=CrossSection(false),crossSin=CrossSection(true);
    static float[] CrossSection(bool sine){
        var values=new float[Sides];
        for(int i=0;i<Sides;i++){
            double a=2*Math.PI*i/Sides;
            values[i]=(float)(sine?Math.Sin(a):Math.Cos(a));
        }
        return values;
    }
    readonly V3[] blankP=new V3[(Span+1)*Sides],blankN=new V3[(Span+1)*Sides];
    readonly V3[] tipP=new V3[6*Sides],tipN=new V3[6*Sides];
    readonly V3[] ends=new V3[Span+1];
    readonly V3[] lineGuides=new V3[7];
    readonly V3[] throughLine=new V3[8];
    readonly V3[] looseLine=new V3[15];
    readonly Mesh3 carbon,feeder,metal,signal,buff;
    static readonly Mesh3 blankWrap=MakeLathe(new[]{0f,.12f,.88f,1f},new[]{.91f,1f,1f,.91f},10,0x26373b,.31f),
        ferrule=MakeLathe(new[]{0f,.25f,.76f,1f},new[]{.90f,1f,1f,.92f},10,0x687476,.47f),
        foot=MakeLathe(new[]{0f,.12f,.76f,1f},new[]{.39f,1f,.74f,.35f},6,0x677477,.41f);
    static readonly Mesh3 guide=GuideRing(),stem=MakeLathe(new[]{0f,1f},new[]{1f,1f},8,0x67675f,.30f),
        weight=MakeLathe(new[]{-1f,-.70f,.15f,.77f,1f},new[]{.07f,.57f,1f,.55f,.01f},10,0xb08e42,.37f),
        smallDrop=MakeLathe(new[]{-1f,-.55f,.40f,1f},new[]{.08f,.51f,.72f,.03f},10,0x9dabaa,.42f);
    static int[] BlankFinish(int shade,int highlight){
        var profile=new int[(Span+1)*Sides];
        for(int p=0;p<=Span;p++)for(int s=0;s<Sides;s++){
            // A slim axial face catches the light while the far side retains
            // dark lacquer; lighting still follows the curved mesh normals.
            profile[p*Sides+s]=s==1||s==2?highlight:shade;
        }
        return profile;
    }
    public RodModel3D(){
        var lacquer=BlankFinish(0x26383c,0x354d52);
        carbon=new Mesh3(blankP,blankN,Strip(Span,Sides),0x26383c,.36f,0,lacquer);
        feeder=new Mesh3(blankP,blankN,Strip(Span-5,Sides),0x26383c,.36f,0,lacquer);
        metal=new Mesh3(blankP,blankN,Strip(Span-5,Sides),0x415057,.40f,0,BlankFinish(0x415057,0x59676c));
        signal=new Mesh3(tipP,tipN,Strip(5,Sides),0xee713c,.25f);
        buff=new Mesh3(tipP,tipN,Strip(5,Sides),0xc4a95c,.27f);
    }
    static int[] Strip(int span,int sides){
        int[] f=new int[span*sides*6];int w=0;
        for(int p=0;p<span;p++)for(int s=0;s<sides;s++){
            int t=(s+1)%sides,a=p*sides+s,b=p*sides+t,c=a+sides,d=b+sides;
            f[w++]=a;f[w++]=b;f[w++]=c;f[w++]=b;f[w++]=d;f[w++]=c;
        }
        return f;
    }
    static Mesh3 MakeLathe(float[] along,float[] radius,int sides,int color,float shine){
        var p=new V3[along.Length*sides];var n=new V3[p.Length];
        for(int j=0;j<along.Length;j++){
            float r0=radius[Math.Max(0,j-1)],r1=radius[Math.Min(along.Length-1,j+1)];
            float y0=along[Math.Max(0,j-1)],y1=along[Math.Min(along.Length-1,j+1)];
            float ny=-(r1-r0)/Math.Max(.01f,y1-y0);
            for(int i=0;i<sides;i++){
                double a=i*Math.PI*2/sides;float c=(float)Math.Cos(a),d=(float)Math.Sin(a);
                p[j*sides+i]=new V3(radius[j]*c,along[j],radius[j]*d);n[j*sides+i]=new V3(c,ny,d).Unit;
            }
        }
        return new Mesh3(p,n,Strip(along.Length-1,sides),color,shine);
    }
    static Mesh3 GuideRing(){
        const int major=12,minor=5;
        var p=new V3[(major+1)*minor];var n=new V3[p.Length];
        for(int j=0;j<=major;j++)for(int i=0;i<minor;i++){
            double a=2*Math.PI*j/major,b=2*Math.PI*i/minor;
            float y=(float)Math.Cos(a),z=(float)Math.Sin(a),cb=(float)Math.Cos(b),sb=(float)Math.Sin(b);
            p[j*minor+i]=new V3(.18f*sb,(1+.18f*cb)*y,(1+.18f*cb)*z);
            n[j*minor+i]=new V3(sb,y*cb,z*cb);
        }
        return new Mesh3(p,n,Strip(major,minor),0x777e81,.47f);
    }
    static Basis3 Along(V3 point,V3 path,bool winter=false){
        var b=Basis3.Along(point,path,-point.Unit);
        return winter?new Basis3(point,b.X,-b.Y,b.Z):b;
    }
    static float BlankRadius(float t,bool winter,int method){
        float baseRadius=winter?.0042f:method==9?.0067f:.0056f;
        return baseRadius*(1-t)*(1-t*.37f)+(winter?.00137f:.00152f);
    }
    void Wrap(View3D v,int index,float u,float len,float scale,bool winter,int method,Mesh3 mesh){
        V3 tangent=ends[Math.Min(Span,index+1)]-ends[Math.Max(0,index-1)];
        Basis3 at=Along(ends[index],tangent);
        float rad=BlankRadius(u,winter,method)*scale;
        v.Draw(mesh,new Basis3(ends[index]-at.X*(len*.5f),at.Y*rad,at.X*len,at.Z*rad));
    }
    public V3 DrawBlank(View3D v,V3 start,V3 target,bool winter,int method,float load,float side,float recoil){
        V3 axis=target-start;
        for(int j=0;j<=Span;j++){
            float t=j/(float)Span,free=Math.Max(0,(t-.09f)/.91f),e=free*free*free;
            V3 p=start+axis*t;
            float dy=(winter?102:147)*load*e+recoil*29*e+(winter?9:5)*free*free;
            float dx=(side*load+recoil*17)*e;
            p+=new V3(dx*p.Z/759,dy*p.Z/759,0);
            ends[j]=p;
        }
        for(int j=0;j<=Span;j++){
            V3 tangent=ends[Math.Min(Span,j+1)]-ends[Math.Max(0,j-1)];
            Basis3 at=Along(ends[j],tangent);
            float t=j/(float)Span;
            float radius=BlankRadius(t,winter,method);
            for(int i=0;i<Sides;i++){
                V3 n=at.Y*crossCos[i]+at.Z*crossSin[i];
                blankP[j*Sides+i]=ends[j]+n*radius;blankN[j*Sides+i]=n;
            }
        }
        v.Draw(winter?metal:method==1||method==10?feeder:carbon,Basis3.World);
        if(winter||method==1||method==10){
            Array.Copy(blankP,(Span-5)*Sides,tipP,0,tipP.Length);
            Array.Copy(blankN,(Span-5)*Sides,tipN,0,tipN.Length);
            v.Draw(winter?signal:buff,Basis3.World);
        }
        Wrap(v,2,2f/Span,winter?.014f:.023f,1.14f,winter,method,ferrule);
        if(!winter){
            Wrap(v,10,10f/Span,.023f,1.11f,false,method,blankWrap);
            Wrap(v,10,10f/Span,.006f,1.14f,false,method,ferrule);
        }
        int guideCount=winter?4:6;
        for(int j=0;j<guideCount;j++){
            float u=.27f+.73f*j/(guideCount-1);
            int k=Math.Min(Span,(int)Math.Round(u*Span));
            float rad=(winter?.0066f:.0104f)*(1-.66f*u)+.00155f;
            Basis3 at=Along(ends[k],ends[Math.Min(Span,k+1)]-ends[Math.Max(0,k-1)],winter);
            V3 o=ends[k]+at.Y*rad*(k==Span?.64f:1.55f);
            lineGuides[j]=o;
            v.Draw(guide,new Basis3(o,at.X*rad,at.Y*rad,at.Z*rad));
            V3 basePoint=ends[k]+at.Y*BlankRadius(u,winter,method)*.68f;
            V3 joint=o-at.Y*rad*.70f;
            float rake=rad*(k==Span?.9f:1.55f);
            V3 front=basePoint-at.X*rake;
            v.Draw(foot,new Basis3(front,at.X*rad*.17f,joint-front,at.Z*rad*.13f));
            if(k!=Span&&j<guideCount-2){
                V3 rear=basePoint+at.X*rake;
                v.Draw(foot,new Basis3(rear,at.X*rad*.13f,joint-rear,at.Z*rad*.12f));
            }
            if(k<Span)Wrap(v,k,k/(float)Span,rake*1.9f,1.12f,winter,method,blankWrap);
        }
        return lineGuides[guideCount-1];
    }
    public void DrawLine(View3D v,V3 roller,V3 tip,V3 lure,bool winter,float slack){
        int guideCount=winter?4:6;
        throughLine[0]=roller;
        for(int i=0;i<guideCount;i++)throughLine[i+1]=lineGuides[i];
        v.Strand(throughLine,guideCount+1,winter?0xcbdde7:0xc9d2ac,.75f);
        for(int j=0;j<looseLine.Length;j++){
            float t=j/(float)(looseLine.Length-1);
            V3 p=V3.Lerp(tip,lure,t);
            float s=4*t*(1-t)*slack*p.Z/759;
            looseLine[j]=p+new V3(0,s,0);
        }
        v.Strand(looseLine,looseLine.Length,winter?0xe5f2f5:0xe1e7ba,.93f);
    }
    static readonly Mesh3 terminalHook=HookMesh(),terminalEye=GuideRing();
    static Mesh3 HookMesh(){
        V3[] spine={new V3(0,0,0),new V3(0,.27f,0),new V3(0,.61f,0),
            new V3(.09f,.84f,0),new V3(.30f,.98f,0),new V3(.58f,.95f,0),
            new V3(.78f,.77f,0),new V3(.80f,.58f,0),new V3(.72f,.42f,0),new V3(.61f,.31f,0)};
        const int circ=7;
        var pos=new V3[spine.Length*circ];
        var norm=new V3[pos.Length];
        for(int j=0;j<spine.Length;j++){
            V3 t=(spine[Math.Min(j+1,spine.Length-1)]-spine[Math.Max(0,j-1)]).Unit;
            float radius=j<spine.Length-2?.082f:j==spine.Length-2?.048f:.006f;
            for(int i=0;i<circ;i++){
                double a=i*(Math.PI*2/circ);
                V3 n=new V3(-t.Y*(float)Math.Cos(a),t.X*(float)Math.Cos(a),(float)Math.Sin(a));
                pos[j*circ+i]=spine[j]+n*radius;norm[j*circ+i]=n;
            }
        }
        return new Mesh3(pos,norm,Strip(spine.Length-1,circ),0x6e828c,.56f);
    }
    static readonly Mesh3 platform=MakeLathe(new[]{-.16f,0f,.19f},new[]{.82f,1f,.91f},12,0x263344,.16f);
    static readonly Mesh3 boot=MakeLathe(new[]{-.76f,-.41f,.25f,.53f},new[]{.5f,.79f,1f,.92f},9,0x263137,.07f);
    static readonly Mesh3 clothRed=FlagCloth(0xf36042),clothYellow=FlagCloth(0xe4ac49);
    static Mesh3 FlagCloth(int color){
        var pos=new V3[16];var tri=new int[42];
        for(int i=0;i<8;i++){
            pos[i*2]=new V3(i/7f,0,0);pos[i*2+1]=new V3(i/7f,1,0);
            if(i==7)break;
            int k=i*6,j=i*2;
            tri[k]=j;tri[k+1]=j+1;tri[k+2]=j+2;tri[k+3]=j+1;tri[k+4]=j+3;tri[k+5]=j+2;
        }
        return new Mesh3(pos,null,tri,color,.035f,3);
    }
    static readonly Mesh3 restingCork=MakeLathe(new[]{0f,.07f,.80f,1f},new[]{.7f,1f,.91f,.65f},10,0xa77b49,.13f);
    public static void DrawRest(View3D v,V3 seat,V3 tip){
        V3 axis=(tip-seat).Unit;
        Basis3 rig=Along(seat,axis);
        v.Draw(restingCork,new Basis3(seat,rig.Y*.0127f,axis*.181f,rig.Z*.0127f));
        V3 fork=V3.Lerp(seat,tip,.45f);
        V3 ground=fork+new V3(0,.27f,.10f);
        V3 segment=fork-ground;
        v.Draw(stem,new Basis3(ground,rig.X*.0032f,segment,rig.Z*.0032f));
        for(int i=-1;i<=1;i+=2){
            V3 upper=fork+rig.Z*(i*.036f)+new V3(0,-.038f,0);
            v.Draw(stem,new Basis3(fork,rig.X*.0023f,upper-fork,rig.Y*.0023f));
        }
    }
    public static void DrawTipUp(View3D v,V3 surface,float logicalHeight,double breeze,bool strike){
        float units=surface.Z/759;
        V3 x=new V3(1,0,0),y=new V3(0,1,0),z=new V3(0,0,1);
        v.Draw(platform,new Basis3(surface,x*(22*units),y*(5*units),z*(20*units)));
        V3 pole=surface+x*(-3*units);
        v.Draw(stem,new Basis3(pole,x*(1.3f*units),y*(-logicalHeight*units),z*(1.3f*units)));
        V3 flag=pole-y*(logicalHeight*units);
        Mesh3 cloth=strike?clothRed:clothYellow;
        for(int i=0;i<8;i++){
            float s=i/7f;
            float lift=(float)Math.Sin(breeze+s*5.2)*s*.20f,billow=(float)Math.Sin(breeze+s*7.7)*s*.39f;
            cloth.Points[i*2]=new V3(s,lift,billow);
            cloth.Points[i*2+1]=new V3(s,(.97f-.12f*s)+lift,billow-.08f*s);
        }
        v.Draw(cloth,new Basis3(flag,x*(31*units),y*(21*units),z*(24*units)));
        V3 spindle=pole+x*(-7*units)+y*(-10*units);
        v.Draw(platform,new Basis3(spindle,x*(10*units),z*(3.25f*units),y*(10*units)));
    }
    public static void DrawBoots(View3D v,V3 stance,V3 dir,float stride){
        V3 up=new V3(0,1,0);
        V3 forward=new V3(dir.X,0,dir.Z).Unit;
        V3 side=V3.Cross(up,forward).Unit;
        for(int i=-1;i<=1;i+=2){
            float along=i*stride*.048f,lift=Math.Max(0,i*stride)*.022f;
            V3 place=stance+side*(i*.034f)+forward*along-up*(.039f+lift);
            v.Draw(boot,new Basis3(place,side*.033f,up*.052f,forward*.079f));
        }
    }
    public static void DrawTerminal(View3D v,V3 point,float swing,double time,bool light){
        V3 y=new V3(swing,1,.16f).Unit;
        float q=(float)Math.Sin(time*4);
        V3 x=V3.Cross(y,new V3(q*.65f,0,-1)).Unit,z=V3.Cross(x,y).Unit;
        V3 body=point+y*.014f;
        v.Draw(light?smallDrop:weight,new Basis3(body,x*.0088f,y*.0132f,z*.0067f));
        V3 tie=body-y*.0128f;
        v.Draw(terminalEye,new Basis3(tie,z*.0030f,y*.0030f,x*.0030f));
        V3 hook=body+y*.0118f;
        v.Draw(terminalHook,new Basis3(hook,x*.014f,y*.016f,z*.012f));
    }
}
