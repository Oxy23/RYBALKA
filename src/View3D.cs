using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Meter-space camera. Model vertices persist independently of camera/frames;
// the depth test, perspective and lighting are evaluated on every animation.
internal struct V3 {
    public readonly float X,Y,Z;
    public V3(float x,float y,float z){X=x;Y=y;Z=z;}
    public float Length{get{return (float)Math.Sqrt(X*X+Y*Y+Z*Z);}}
    public V3 Unit{get{float n=Length;return n>1e-8f?this/n:new V3(0,0,1);}}
    public static V3 operator +(V3 a,V3 b){return new V3(a.X+b.X,a.Y+b.Y,a.Z+b.Z);}
    public static V3 operator -(V3 a,V3 b){return new V3(a.X-b.X,a.Y-b.Y,a.Z-b.Z);}
    public static V3 operator -(V3 a){return new V3(-a.X,-a.Y,-a.Z);}
    public static V3 operator *(V3 a,float f){return new V3(a.X*f,a.Y*f,a.Z*f);}
    public static V3 operator *(float f,V3 a){return a*f;}
    public static V3 operator /(V3 a,float f){return a*(1/f);}
    public static float Dot(V3 a,V3 b){return a.X*b.X+a.Y*b.Y+a.Z*b.Z;}
    public static V3 Cross(V3 a,V3 b){return new V3(a.Y*b.Z-a.Z*b.Y,a.Z*b.X-a.X*b.Z,a.X*b.Y-a.Y*b.X);}
    public static V3 Lerp(V3 a,V3 b,float t){return a+(b-a)*t;}
}
internal struct Basis3 {
    public readonly V3 Origin,X,Y,Z;
    public Basis3(V3 origin,V3 x,V3 y,V3 z){Origin=origin;X=x;Y=y;Z=z;}
    public V3 Direction(V3 local){return X*local.X+Y*local.Y+Z*local.Z;}
    public V3 Point(V3 local){return Origin+Direction(local);}
    public static Basis3 Along(V3 origin,V3 axis,V3 towardsCamera){
        V3 x=axis.Unit;
        V3 cross=V3.Cross(towardsCamera,x);
        V3 y=cross.Length>.002f?cross.Unit:V3.Cross(new V3(0,1,0),x).Unit;
        return new Basis3(origin,x,y,V3.Cross(x,y).Unit);
    }
    public static Basis3 World{get{return new Basis3(new V3(0,0,0),new V3(1,0,0),new V3(0,1,0),new V3(0,0,1));}}
}
internal sealed class Mesh3 {
    public readonly V3[] Points,Normals;
    public readonly int[] Triangles;
    public readonly int Color;
    public readonly float Shine;
    public readonly byte Pattern;
    public Mesh3(V3[] positions,V3[] normals,int[] triangles,int color,float shine=0,byte pattern=0){
        Points=positions;Normals=normals;Triangles=triangles;Color=color;Shine=shine;Pattern=pattern;
    }
}
internal sealed class View3D:IDisposable {
    const int Width=1280,Height=720;
    const float Focus=759,CenterX=640,CenterY=356;
    readonly int[] layer=new int[Width*Height];
    readonly float[] depth=new float[Width*Height];
    readonly Dictionary<int,int[]> palettes=new Dictionary<int,int[]>();
    readonly GCHandle pin;
    readonly Bitmap bitmap;
    readonly V3 sun=new V3(-.57f,-.74f,-.45f).Unit;
    readonly V3 half=new V3(-.30f,-.40f,-.86f).Unit;
    Vertex[] vertices=new Vertex[2048];
    int minX=Width,minY=Height,maxX=-1,maxY=-1;
    float exposure=.99f;
    bool closed;
    internal int DrawnTriangles{get;private set;}
    internal float DepthAt(int x,int y){return x>=0&&x<Width&&y>=0&&y<Height?depth[y*Width+x]:0;}
    internal int PixelAt(int x,int y){return x>=0&&x<Width&&y>=0&&y<Height?layer[y*Width+x]:0;}
    internal View3D(){
        pin=GCHandle.Alloc(layer,GCHandleType.Pinned);
        bitmap=new Bitmap(Width,Height,Width*4,PixelFormat.Format32bppPArgb,pin.AddrOfPinnedObject());
    }
    struct Vertex {
        public float X,Y,Z,Tone;
        public V3 Camera;
    }
    public static V3 At(float x,float y,float z){return new V3((x-CenterX)*z/Focus,(y-CenterY)*z/Focus,z);}
    public static PointF Project(V3 p){float q=Focus/Math.Max(.10f,p.Z);return new PointF(CenterX+p.X*q,CenterY+p.Y*q);}
    public void Begin(float light=.99f){
        if(maxX>=minX&&maxY>=minY){
            int span=maxX-minX+1;
            for(int y=minY;y<=maxY;y++){
                Array.Clear(layer,y*Width+minX,span);
                Array.Clear(depth,y*Width+minX,span);
            }
        }
        minX=Width;minY=Height;maxX=maxY=-1;DrawnTriangles=0;
        exposure=Math.Max(.56f,Math.Min(1.13f,light));
    }
    public void Finish(Graphics g){
        if(maxX<minX||maxY<minY)return;
        var mode=g.InterpolationMode;
        var d=new Rectangle(minX,minY,maxX-minX+1,maxY-minY+1);
        g.InterpolationMode=InterpolationMode.Bilinear;
        g.DrawImage(bitmap,d,d,GraphicsUnit.Pixel);
        g.InterpolationMode=mode;
    }
    int[] Palette(int tint){
        int[] p;
        if(!palettes.TryGetValue(tint,out p)){
            if(palettes.Count>=96)palettes.Clear();
            int r=(tint>>16)&255,g=(tint>>8)&255,b=tint&255;
            p=new int[256];
            for(int i=0;i<256;i++){
                float lum=i/164f;
                int a=(int)Math.Min(255,r*lum),c=(int)Math.Min(255,g*lum),d=(int)Math.Min(255,b*lum);
                p[i]=unchecked((int)0xff000000)|(a<<16)|(c<<8)|d;
            }
            palettes.Add(tint,p);
        }
        return p;
    }
    static int Channel(int v){return v<0?0:v>255?255:v;}
    float Tone(V3 norm,V3 point,float shine,byte pattern){
        float direct=Math.Max(0,V3.Dot(sun,norm));
        float rim=Math.Max(0,-norm.Z);
        float spec=Math.Max(0,V3.Dot(half,norm));
        spec*=spec;spec*=spec;spec*=spec;
        float varied=0;
        if(pattern==2){
            float n=(float)Math.Sin((point.X*465+point.Y*772+point.Z*657)*2.1);
            varied=n*.07f;
        }else if(pattern==3){
            varied=(float)Math.Sin(point.X*819+point.Y*389-point.Z*372)*.035f;
        }else if(pattern==4){
            varied=(float)Math.Cos(point.X*1470+point.Y*981)*.037f;
        }
        return (.49f+direct*.61f+rim*.09f+spec*shine+varied)*exposure*164f;
    }
    public void Draw(Mesh3 model,Basis3 transform){
        if(model==null||model.Points==null||model.Triangles==null)return;
        int n=model.Points.Length;
        if(vertices.Length<n)vertices=new Vertex[n*2];
        bool smooth=model.Normals!=null&&model.Normals.Length==n;
        V3 nx=V3.Cross(transform.Y,transform.Z),ny=V3.Cross(transform.Z,transform.X),nz=V3.Cross(transform.X,transform.Y);
        if(V3.Dot(transform.X,nx)<0){nx=-nx;ny=-ny;nz=-nz;}
        for(int i=0;i<n;i++){
            V3 source=model.Points[i],p=transform.Point(source);
            float inv=p.Z>.075f?1/p.Z:0;
            vertices[i]=new Vertex{Camera=p,X=CenterX+p.X*Focus*inv,Y=CenterY+p.Y*Focus*inv,Z=inv,
                Tone=smooth?Tone((nx*model.Normals[i].X+ny*model.Normals[i].Y+nz*model.Normals[i].Z).Unit,source,model.Shine,model.Pattern):0};
        }
        int[] palette=Palette(model.Color);
        int[] indices=model.Triangles;
        for(int i=0;i+2<indices.Length;i+=3){
            Vertex a=vertices[indices[i]],b=vertices[indices[i+1]],c=vertices[indices[i+2]];
            if(a.Z<=0||b.Z<=0||c.Z<=0)continue;
            if(!smooth){
                V3 fn=V3.Cross(b.Camera-a.Camera,c.Camera-a.Camera).Unit;
                if(V3.Dot(fn,a.Camera)>0)fn=-fn;
                a.Tone=b.Tone=c.Tone=Tone(fn,model.Points[indices[i]],model.Shine,model.Pattern);
            }
            Triangle(a,b,c,palette);
        }
    }
    void Triangle(Vertex a,Vertex b,Vertex c,int[] tone){
        if(b.Y<a.Y){Vertex t=a;a=b;b=t;}
        if(c.Y<a.Y){Vertex t=a;a=c;c=t;}
        if(c.Y<b.Y){Vertex t=b;b=c;c=t;}
        float area=(b.X-a.X)*(c.Y-a.Y)-(c.X-a.X)*(b.Y-a.Y);
        if(Math.Abs(area)<.014f)return;
        int startY=Math.Max(0,(int)Math.Ceiling(a.Y-.5f)),endY=Math.Min(Height-1,(int)Math.Floor(c.Y-.5f));
        if(startY>endY)return;
        float ac=(c.X-a.X)/Math.Max(.0001f,c.Y-a.Y),ab=(b.X-a.X)/Math.Max(.0001f,b.Y-a.Y),bc=(c.X-b.X)/Math.Max(.0001f,c.Y-b.Y);
        float dzx=((b.Z-a.Z)*(c.Y-a.Y)-(c.Z-a.Z)*(b.Y-a.Y))/area;
        float dzy=((b.X-a.X)*(c.Z-a.Z)-(c.X-a.X)*(b.Z-a.Z))/area;
        float dtx=((b.Tone-a.Tone)*(c.Y-a.Y)-(c.Tone-a.Tone)*(b.Y-a.Y))/area;
        float dty=((b.X-a.X)*(c.Tone-a.Tone)-(c.X-a.X)*(b.Tone-a.Tone))/area;
        DrawnTriangles++;
        for(int y=startY;y<=endY;y++){
            float scan=y+.5f;
            float one=a.X+(scan-a.Y)*ac;
            float two=scan<b.Y?a.X+(scan-a.Y)*ab:b.X+(scan-b.Y)*bc;
            int first=Math.Max(0,(int)Math.Ceiling(Math.Min(one,two)-.5f));
            int last=Math.Min(Width-1,(int)Math.Floor(Math.Max(one,two)-.5f));
            if(first>last)continue;
            if(first<minX)minX=first;if(last>maxX)maxX=last;
            if(y<minY)minY=y;if(y>maxY)maxY=y;
            float dx=first+.5f-a.X,dy=scan-a.Y;
            float z=a.Z+dx*dzx+dy*dzy,m=a.Tone+dx*dtx+dy*dty;
            int idx=y*Width+first,max=y*Width+last;
            for(;idx<=max;idx++,z+=dzx,m+=dtx){
                if(z<=depth[idx])continue;
                depth[idx]=z;layer[idx]=tone[Channel((int)m)];
            }
        }
    }
    void StrandPixel(int x,int y,float z,float strength,int col){
        if(x<0||x>=Width||y<0||y>=Height||strength<.02f)return;
        int k=y*Width+x;
        if(z+1e-5f<depth[k])return;
        if(x<minX)minX=x;if(x>maxX)maxX=x;if(y<minY)minY=y;if(y>maxY)maxY=y;
        int a=Channel((int)(220*strength));
        int back=layer[k],r1=(col>>16)&255,g1=(col>>8)&255,b1=col&255;
        int r2=(back>>16)&255,g2=(back>>8)&255,b2=back&255;
        int a2=(back>>24)&255,inv=255-a;
        layer[k]=((a+a2*inv/255)<<24)|((r1*a/255+r2*inv/255)<<16)|((g1*a/255+g2*inv/255)<<8)|(b1*a/255+b2*inv/255);
    }
    public void Strand(V3[] nodes,int count,int color,float strength){
        for(int i=1;i<count;i++){
            if(nodes[i].Z<=.08f||nodes[i-1].Z<=.08f)continue;
            PointF a=Project(nodes[i-1]),b=Project(nodes[i]);
            float dx=b.X-a.X,dy=b.Y-a.Y;
            int n=Math.Max(1,(int)Math.Ceiling(Math.Max(Math.Abs(dx),Math.Abs(dy))));
            float v=1/nodes[i-1].Z,dz=(1/nodes[i].Z-v)/n,x=a.X,y=a.Y;
            dx/=n;dy/=n;
            for(int j=0;j<n;j++,x+=dx,y+=dy,v+=dz){
                int ix=(int)Math.Floor(x),iy=(int)Math.Floor(y);
                float wx=x-ix,wy=y-iy;
                StrandPixel(ix,iy,v,(1-wx)*(1-wy)*strength,color);
                StrandPixel(ix+1,iy,v,wx*(1-wy)*strength,color);
                StrandPixel(ix,iy+1,v,(1-wx)*wy*strength,color);
                StrandPixel(ix+1,iy+1,v,wx*wy*strength,color);
            }
        }
    }
    public void Dispose(){
        if(closed)return;closed=true;bitmap.Dispose();pin.Free();
    }
}
