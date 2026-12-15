using System;

// Summer landing net. All coordinates in the bowl are measured in fish
// lengths. The hoop and its two continuous sets of knots share a 3D frame.
// The renderer depth-tests every strand against the moving catch.
internal static class LandingGear3D {
    const int Sides=42, Tubes=7, Knots=28, Rows=9;
    const float A=.638f,B=.407f;
    static readonly V3[] pattern=MakePattern();
    static readonly Mesh3 hoop=MakeHoop();
    static readonly Mesh3 shaft=Tube(0x39464d,.36f);
    static readonly Mesh3 foam=Tube(0x272d2e,.055f);
    static readonly Mesh3 lockRing=Tube(0x958465,.48f);
    static readonly Mesh3 yoke=Tube(0x53626a,.45f);
    // Scratch area, reused by the UI thread; no per-frame mesh allocation.
    static readonly V3[] weave=new V3[pattern.Length],course=new V3[Knots+1];
    static V3[] MakePattern(){
        var points=new V3[Knots*Rows];
        for(int j=0;j<Rows;j++){
            float t=j/(float)(Rows-1);
            // The first knots hang almost straight; the last courses draw
            // in under the belly. A half-knot offset forms the diamond weave.
            float rad=(float)Math.Cos(t*1.418);
            float drop=(float)Math.Sin(t*1.39)*.241f;
            for(int i=0;i<Knots;i++){
                double a=(i+.5*(j%2))*(Math.PI*2/Knots);
                float ripple=1+.026f*t*(float)Math.Sin(a*5+t*4);
                points[j*Knots+i]=new V3((float)Math.Cos(a)*A*rad*ripple,
                    drop+(float)Math.Cos(a*3+1)*.008f*t,(float)Math.Sin(a)*B*rad*ripple);
            }
        }
        return points;
    }
    static Mesh3 MakeHoop(){
        var points=new V3[Sides*Tubes];
        var normals=new V3[points.Length];
        var colors=new int[points.Length];
        var indices=new int[points.Length*6];
        int k=0;
        for(int i=0;i<Sides;i++){
            double a=2*Math.PI*i/Sides;
            float x=(float)Math.Cos(a),z=(float)Math.Sin(a);
            var radial=new V3(x/A,0,z/B).Unit;
            var centre=new V3(A*x,0,B*z);
            for(int j=0;j<Tubes;j++){
                double b=2*Math.PI*j/Tubes;
                var normal=radial*(float)Math.Cos(b)+new V3(0,(float)Math.Sin(b),0);
                int p=i*Tubes+j,q=i*Tubes+(j+1)%Tubes;
                int r=(p+Tubes)%points.Length,s=(q+Tubes)%points.Length;
                points[p]=centre+normal*.0095f;normals[p]=normal;
                colors[p]=j==5?0x7d8c8f:j==6?0x536265:j==1?0x19282b:0x273337;
                indices[k++]=p;indices[k++]=q;indices[k++]=s;
                indices[k++]=s;indices[k++]=r;indices[k++]=p;
            }
        }
        return new Mesh3(points,normals,indices,0x263336,.43f,0,colors);
    }
    static Mesh3 Tube(int color,float shininess){
        const int n=10;
        var points=new V3[n*2];var normals=new V3[n*2];var indices=new int[n*6];
        int k=0;
        for(int i=0;i<n;i++){
            double t=Math.PI*2*i/n;
            V3 side=new V3(0,(float)Math.Cos(t),(float)Math.Sin(t));
            points[i]=side;points[i+n]=side+new V3(1,0,0);
            normals[i]=normals[i+n]=side;
            int j=(i+1)%n;
            indices[k++]=i;indices[k++]=j;indices[k++]=i+n;
            indices[k++]=j;indices[k++]=j+n;indices[k++]=i+n;
        }
        return new Mesh3(points,normals,indices,color,shininess);
    }
    static void Rail(View3D v,Mesh3 mesh,V3 a,V3 b,float radius){
        V3 axis=b-a;
        Basis3 basis=Basis3.Along(a,axis,new V3(0,0,-1));
        v.Draw(mesh,new Basis3(a,axis,basis.Y*radius,basis.Z*radius));
    }
    internal static void DrawNet(View3D v,V3 centre,V3 along,float fishLength,float progress){
        if(progress<=.205f||centre.Z<.1f||fishLength<=0)return;
        float t=Math.Min(1,(progress-.205f)/.30f);
        t=t*t*(3-2*t);
        float slide=1-t;
        float size=Math.Min(fishLength,centre.Z*.92f);
        // Keep the handle on the same side of the screen when a fish faces
        // the other way. Only a fraction of its wobble transfers to the hoop.
        float sign=along.X<0?-1:1;
        V3 right=new V3(1,Math.Max(-.10f,Math.Min(.10f,along.Y*sign*.60f)),
            Math.Max(-.33f,Math.Min(.33f,along.Z*sign*.78f))).Unit;
        V3 near=new V3(0,.51f-.24f*slide,-.86f);
        V3 down=V3.Cross(right,near).Unit;
        near=V3.Cross(down,right).Unit;
        V3 origin=centre+new V3(-.68f*slide*centre.Z,(-.055f+.112f*slide)*size+.97f*slide*centre.Z,-.025f*slide*centre.Z);
        var rig=new Basis3(origin,right*size,down*size,near*size);
        v.Draw(hoop,rig);
        // Twin ferrules attach to the same section of the hoop and feed
        // into the same handle. It follows the bowl, never the hook line.
        V3 join=rig.Point(new V3(-.47f,.025f,.357f));
        // The grip stays at a natural arm's length. The rod shares the
        // exact same axis with the left palm for the entire transfer.
        float lift=Math.Max(0,Math.Min(1,(progress-.49f)/.35f));
        lift=lift*lift*(3-2*lift);
        V3 grip=View3D.At(225-192*slide,584+108*(1-lift)+520*slide,Math.Min(.507f,join.Z*.80f));
        V3 axis=(grip-join).Unit;
        float handRadius=.013f;
        V3 gripStart=V3.Lerp(join,grip,.46f);
        V3 heel=grip+axis*Math.Min(.260f,grip.Z*.60f);
        Rail(v,yoke,rig.Point(new V3(-.487f,0,.263f)),join,.015f*size);
        Rail(v,yoke,rig.Point(new V3(-.319f,0,.352f)),join,.015f*size);
        Rail(v,shaft,join,gripStart,Math.Min(.011f,.023f*size));
        Rail(v,yoke,join-axis*(.026f*size),join+axis*(.064f*size),.025f*size);
        Rail(v,lockRing,join+axis*(.060f*size),join+axis*(.076f*size),.026f*size);
        Rail(v,foam,gripStart,heel,handRadius);
        Rail(v,lockRing,gripStart,gripStart+axis*.009f,handRadius*1.07f);
        if(t>.16f){
            Basis3 hold=Basis3.Along(grip,-axis,-grip.Unit);
            FishingHands3D.Draw(v,hold,true,false,false,1f);
        }
        for(int i=0;i<weave.Length;i++)weave[i]=rig.Point(pattern[i]);
        for(int direction=-1;direction<=1;direction+=2){
            for(int i=0;i<Knots;i++){
                for(int j=0;j<Rows;j++){
                    int k=direction>0?i+j/2:i-(j+1)/2;
                    course[j]=weave[j*Knots+(k+Knots)%Knots];
                }
                v.Strand(course,Rows,0x142126,.99f);
            }
        }
        // Cinched bottom cord and closure. Opposite strands finish across
        // the base, rather than terminating on a hole in the net.
        int last=(Rows-1)*Knots;
        for(int i=0;i<=Knots;i++)course[i]=weave[last+i%Knots];
        v.Strand(course,Knots+1,0x142126,.81f);
        for(int i=0;i<Knots/2;i+=2){
            course[0]=weave[last+i];course[1]=weave[last+Knots/2+i];
            v.Strand(course,2,0x142126,.67f);
        }
    }
}
