using System;

// Optional winter landing tool. Geometry is shared by all fish; the jaw is
// the moving anchor, so neither the support nor the palm lags a tail kick.
internal static class WinterGaff3D {
    const int Steel=0x9eafb8,Trim=0x42515d,Cork=0xbf915a;
    const float Nose=.119f;
    static readonly V3 root=new V3(-3.40f,-.21f,3.8f);
    static readonly Mesh3 handle=Grip(),shaft=Shaft(),curve=Hook();

    // Connected cross-sections, including the end bevels. The same topology
    // is used for the turned grip and the curved steel shoe.
    static int[] Join(int rings,int sides){
        int[] ix=new int[(rings-1)*sides*6];int k=0;
        for(int i=1;i<rings;i++)for(int j=0;j<sides;j++){
            int a=(i-1)*sides+j,b=(i-1)*sides+(j+1)%sides;
            ix[k++]=a;ix[k++]=b;ix[k++]=a+sides;
            ix[k++]=b;ix[k++]=b+sides;ix[k++]=a+sides;
        }
        return ix;
    }
    static Mesh3 Grip(){
        const int n=10;
        // Station and radius, in local mm. The centre of the palm is at x=0.
        float[] x={-90,-89,-87,-81,-80,-79,-60,-35,32,63,78,79,80,85,86,97,102,104,108,111,118,119};
        float[] r={0,14,16,16,15,15,14,13,13,14,15,15,15,15,14,14,12,10,9,8,7,5};
        int[] tint={Trim,Trim,0x24303a,0x273440,0xccb485,Cork,0xad814d,Cork,Cork,0xb08351,
            Cork,0x917047,0x40372c,0x43372a,Cork,0xc79962,0x987044,Trim,Trim,Steel,Trim,Trim};
        V3[] p=new V3[x.Length*n],normal=new V3[p.Length];int[] colors=new int[p.Length];
        for(int i=0;i<x.Length;i++){
            int lo=Math.Max(i-1,0),hi=Math.Min(x.Length-1,i+1);
            float slope=(r[lo]-r[hi])/(x[hi]-x[lo]);
            for(int j=0;j<n;j++){
                double a=j*2*Math.PI/n;
                V3 radial=new V3(0,(float)Math.Cos(a),(float)Math.Sin(a));
                int k=i*n+j;
                p[k]=(new V3(x[i],0,0)+radial*r[i])*.001f;
                normal[k]=(radial+new V3(slope,0,0)).Unit;
                colors[k]=tint[i];
            }
        }
        return new Mesh3(p,normal,Join(x.Length,n),Cork,.11f,2,colors);
    }
    static Mesh3 Shaft(){
        const int n=9;
        V3[] p=new V3[2*n],normal=new V3[p.Length];int[] colors=new int[p.Length];
        for(int j=0;j<n;j++){
            double a=2*Math.PI*j/n;
            V3 side=new V3(0,(float)Math.Cos(a),(float)Math.Sin(a));
            p[j]=side;p[j+n]=new V3(1,0,0)+side*.70f;
            normal[j]=normal[j+n]=side;
            colors[j]=colors[j+n]=j==2?0xe2ebee:j==3?0x758890:j==1?0x404c57:Steel;
        }
        return new Mesh3(p,normal,Join(2,n),Steel,.63f,0,colors);
    }
    static Mesh3 Hook(){
        // Local camera-facing plane with a small return in depth. The last
        // rounded section rests against the jaw instead of crossing the head.
        const int n=7;
        V3[] path={root,new V3(-2.89f,-.26f,3.73f),new V3(-2.53f,-.17f,3.72f),
            new V3(-2.34f,.09f,3.71f),new V3(-2.21f,.54f,3.70f),
            new V3(-2.00f,.90f,3.65f),new V3(-1.66f,1.06f,3.52f),
            new V3(-1.23f,1.06f,3.39f),new V3(-.89f,.88f,3.24f),
            new V3(-.63f,.57f,3.13f),new V3(-.42f,.27f,2.77f),
            new V3(-.20f,.12f,1.94f),new V3(0,0,0)};
        V3[] p=new V3[path.Length*n],normal=new V3[p.Length];
        for(int i=0;i<path.Length;i++){
            V3 axis=path[Math.Min(i+1,path.Length-1)]-path[Math.Max(i-1,0)];
            Basis3 frame=Basis3.Along(path[i],axis,new V3(0,0,-1));
            float radius=i==path.Length-1?.04f:.20f-.006f*i;
            for(int j=0;j<n;j++){
                double a=j*2*Math.PI/n;
                V3 radial=frame.Y*(float)Math.Cos(a)+frame.Z*(float)Math.Sin(a);
                p[i*n+j]=path[i]+radial*radius;normal[i*n+j]=radial;
            }
        }
        return new Mesh3(p,normal,Join(path.Length,n),Steel,.57f);
    }

    internal static void Draw(View3D v,V3 mouth,float progress){
        if(progress<=0||mouth.Z<.1f)return;
        float reach=Math.Min(1,progress/.36f);
        float slide=1-reach*reach*(3-2*reach);
        var jaw=View3D.Project(mouth);
        // The gloved hand sweeps in from the left, then raises the tool.
        // Settle into a shallower angle than the fish's vertical movement.
        V3 grip=View3D.At(207-525*slide,290+.31f*(jaw.Y-154)+139*slide,
            Math.Min(.568f,mouth.Z*.77f));
        V3 contact=View3D.At(jaw.X-778*slide,jaw.Y+85*slide,
            mouth.Z*(1-.15f*slide));
        V3 eye=-contact.Unit;
        // Keep the curved end nearly level when the shaft inclines upwards.
        // This leaves the eye and gill plate visible on a turned catch.
        V3 tangent=new V3(1,(jaw.Y-318)*.0004f,0);
        Basis3 rim=Basis3.Along(contact,tangent-eye*V3.Dot(eye,tangent),eye);
        float size=.018f*contact.Z;
        Basis3 tip=new Basis3(contact,rim.X*size,-rim.Y*size,rim.Z*size);
        V3 socket=tip.Point(root);
        Basis3 hold=Basis3.Along(grip,socket-grip,-grip.Unit);
        V3 start=grip+hold.X*(Nose-.001f);
        V3 end=socket+hold.X*.002f;
        v.Draw(handle,hold);
        v.Draw(shaft,new Basis3(start,end-start,hold.Y*.0047f,hold.Z*.0047f));
        v.Draw(curve,tip);
        if(reach>.18f){
            // Roll the knuckles over the grip, then settle the wrist as
            // the hand takes the load. Rotation stays around the shaft.
            float roll=-.71f-.22f*slide;
            float s=(float)Math.Sin(roll),c=(float)Math.Cos(roll);
            Basis3 palm=new Basis3(grip,hold.X,-hold.Y*c+hold.Z*s,hold.Z*c+hold.Y*s);
            FishingHands3D.Draw(v,palm,true,true,false,1f);
        }
    }
}
