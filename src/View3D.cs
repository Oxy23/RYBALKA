using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// Meter-space camera. Model vertices persist independently of camera/frames;
// the depth test, perspective and lighting are evaluated on every animation.
internal struct V3 {
    public readonly float X,Y,Z;
    public V3(float x,float y,float z){X=x;Y=y;Z=z;}
    public float Length{get{return (float)Math.Sqrt(X*X+Y*Y+Z*Z);}}
    public V3 Unit{
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get{
            float n=Length;
            if(!(n>1e-8f))return new V3(0,0,1);
            float inv=1/n;
            return new V3(X*inv,Y*inv,Z*inv);
        }
    }
    public static V3 operator +(V3 a,V3 b){return new V3(a.X+b.X,a.Y+b.Y,a.Z+b.Z);}
    public static V3 operator -(V3 a,V3 b){return new V3(a.X-b.X,a.Y-b.Y,a.Z-b.Z);}
    public static V3 operator -(V3 a){return new V3(-a.X,-a.Y,-a.Z);}
    public static V3 operator *(V3 a,float f){return new V3(a.X*f,a.Y*f,a.Z*f);}
    public static V3 operator *(float f,V3 a){return a*f;}
    public static V3 operator /(V3 a,float f){return a*(1/f);}
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Dot(V3 a,V3 b){return a.X*b.X+a.Y*b.Y+a.Z*b.Z;}
    public static V3 Cross(V3 a,V3 b){return new V3(a.Y*b.Z-a.Z*b.Y,a.Z*b.X-a.X*b.Z,a.X*b.Y-a.Y*b.X);}
    public static V3 Lerp(V3 a,V3 b,float t){return a+(b-a)*t;}
}
internal struct Basis3 {
    public readonly V3 Origin,X,Y,Z;
    public Basis3(V3 origin,V3 x,V3 y,V3 z){Origin=origin;X=x;Y=y;Z=z;}
    // Keep the original basis order, without the intermediate vectors
    // for every transformed position and normal.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public V3 Direction(V3 local){
        return new V3(X.X*local.X+Y.X*local.Y+Z.X*local.Z,
                      X.Y*local.X+Y.Y*local.Y+Z.Y*local.Z,
                      X.Z*local.X+Y.Z*local.Y+Z.Z*local.Z);
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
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
    public readonly int[] Triangles,VertexColors;
    public readonly PointF[] UV;
    public readonly int SkinIndex;
    internal int ActivePoints=-1,ActiveIndices=-1;
    public readonly int Color;
    public readonly float Shine;
    public readonly byte Pattern,Alpha;
    public Mesh3(V3[] positions,V3[] normals,int[] triangles,int color,float shine=0,byte pattern=0,int[] vertexColors=null,PointF[] uv=null,int skinIndex=-1,byte alpha=255){
        Points=positions;Normals=normals;Triangles=triangles;Color=color;Shine=shine;Pattern=pattern;VertexColors=vertexColors;UV=uv;SkinIndex=skinIndex;Alpha=alpha;
    }
}
internal sealed class View3D:IDisposable {
    const int Width=1280,Height=720;
    const float Focus=759,CenterX=640,CenterY=356;
    readonly int[] layer=new int[Width*Height];
    readonly float[] depth=new float[Width*Height];
    readonly int[] rowStart=new int[Height],rowEnd=new int[Height];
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
        for(int i=0;i<Height;i++){rowStart[i]=Width;rowEnd[i]=-1;}
    }
    struct Vertex {
        public float X,Y,Z,Tone,R,G,B,UZ,VZ;
        public V3 Camera;
    }
    public static V3 At(float x,float y,float z){return new V3((x-CenterX)*z/Focus,(y-CenterY)*z/Focus,z);}
    public static PointF Project(V3 p){float q=Focus/Math.Max(.10f,p.Z);return new PointF(CenterX+p.X*q,CenterY+p.Y*q);}
    public void Begin(float light=.99f){
        if(maxX>=minX&&maxY>=minY){
            for(int y=minY;y<=maxY;y++){
                int start=rowStart[y],span=rowEnd[y]-start+1;
                if(span<=0)continue;
                int off=y*Width+start;
                Array.Clear(layer,off,span);
                Array.Clear(depth,off,span);
                rowStart[y]=Width;rowEnd[y]=-1;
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
    float blendScale;
    int blendLeft,blendWidth;
    int[] blendColumns,blendWeights,blendEmptyEnd;
    void PrepareBlendColumns(float scale,int left,int width){
        if(blendColumns!=null&&blendScale==scale&&blendLeft==left&&blendWidth==width)return;
        blendScale=scale;blendLeft=left;blendWidth=width;
        blendColumns=new int[width];blendWeights=new int[width];
        float inv=1/scale;
        for(int x=0;x<width;x++){
            float s=(x-left+.5f)*inv-.5f;
            int k=Math.Max(0,Math.Min(Width-1,(int)Math.Floor(s)));
            blendColumns[x]=k;
            blendWeights[x]=s<0||k==Width-1?0:Math.Min(255,(int)((s-k)*256));
        }
        // A thin line and a rod can leave most of the span between them
        // untouched. For each output column, cache how far a run of eight
        // transparent source pixels can safely skip, including both taps.
        blendEmptyEnd=new int[width];
        int end=0;
        for(int x=0;x<width;x++){
            while(end+1<width&&blendColumns[end+1]<=blendColumns[x]+6)end++;
            blendEmptyEnd[x]=end;
        }
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static uint MixPixel(uint a,uint b,uint weight){
        uint v=256-weight;
        const uint lanes=0x00ff00ff;
        uint rb=(((a&lanes)*v+(b&lanes)*weight)>>8)&lanes;
        uint ag=((a>>8)&lanes)*v+((b>>8)&lanes)*weight;
        return rb|(ag&0xff00ff00);
    }
    // Called only for the correctly sized, top-down 32-bit DIB frame.
    // Avoid GDI+'s costly scaled SourceOver path on Windows: bilinear
    // filter premultiplied samples and touch only the proven dirty bounds.
    public unsafe void FinishNative(IntPtr p,int width,int height,float scale,int x0,int y0){
        if(p==IntPtr.Zero||scale<=0||width<=0||height<=0||maxX<minX||maxY<minY)return;
        PrepareBlendColumns(scale,x0,width);
        int sx0=Math.Max(0,Math.Max(x0,(int)Math.Floor(x0+(minX-1)*scale)));
        int sx1=Math.Min(width-1,Math.Min(x0+(int)Math.Round(Width*scale)-1,(int)Math.Ceiling(x0+(maxX+1)*scale)));
        int sy0=Math.Max(0,Math.Max(y0,(int)Math.Floor(y0+(minY-1)*scale)));
        int sy1=Math.Min(height-1,Math.Min(y0+(int)Math.Round(Height*scale)-1,(int)Math.Ceiling(y0+(maxY+1)*scale)));
        if(sx0>sx1||sy0>sy1)return;
        float invScale=1/scale;
        var dest=(uint*)p.ToPointer();
        fixed(int* raw=layer){
            uint* from=(uint*)raw;
            for(int y=sy0;y<=sy1;y++){
                float ly=(y-y0+.5f)*invScale-.5f;
                int iy=Math.Max(0,Math.Min(Height-1,(int)Math.Floor(ly)));
                uint wy=(uint)(ly<0||iy==Height-1?0:Math.Min(255,(int)((ly-iy)*256)));
                int down=Math.Min(Height-1,iy+1);
                int left=Math.Min(rowStart[iy],rowStart[down]),right=Math.Max(rowEnd[iy],rowEnd[down]);
                if(left>right)continue;
                int first=Math.Max(sx0,(int)Math.Floor(x0+(left-1)*scale));
                int last=Math.Min(sx1,(int)Math.Ceiling(x0+(right+1)*scale));
                uint* row=from+iy*Width,below=from+down*Width;
                uint* output=dest+y*width;
                for(int x=first;x<=last;x++){
                    int ix=blendColumns[x],next=ix<Width-1?ix+1:ix;
                    uint a=row[ix],b=row[next],c=below[ix],d=below[next];
                    uint union=a|b|c|d;
                    if((union&0xff000000)==0){
                        if(ix<=Width-8&&(row[ix+2]|row[ix+3]|row[ix+4]|row[ix+5]|row[ix+6]|row[ix+7]|
                            below[ix+2]|below[ix+3]|below[ix+4]|below[ix+5]|below[ix+6]|below[ix+7])==0)
                            x=blendEmptyEnd[x];
                        continue;
                    }
                    if(((a&b&c&d)>>24)==255&&(((a^b)|(a^c)|(a^d))&0x00fcfcfc)==0){
                        output[x]=a;continue;
                    }
                    uint wx=(uint)blendWeights[x];
                    uint val=MixPixel(MixPixel(a,b,wx),MixPixel(c,d,wx),wy);
                    uint alpha=val>>24;
                    if(alpha==0)continue;
                    if(alpha==255){output[x]=val;continue;}
                    uint dst=output[x],back=256-alpha;
                    uint rb=(((dst&0x00ff00ff)*back)>>8)&0x00ff00ff;
                    uint green=(((dst&0x0000ff00)*back)>>8)&0x0000ff00;
                    output[x]=0xff000000|((val&0x00ffffff)+rb+green);
                }
            }
        }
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
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static int Channel(int v){return v<0?0:v>255?255:v;}
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    float Tone(V3 norm,V3 point,float shine,byte pattern){
        float direct=V3.Dot(sun,norm),rim=-norm.Z,spec=V3.Dot(half,norm);
        if(direct<0)direct=0;
        if(rim<0)rim=0;
        if(spec<0)spec=0;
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
        int n=model.ActivePoints<0?model.Points.Length:Math.Min(model.Points.Length,model.ActivePoints);
        if(n<3)return;
        if(vertices.Length<n)vertices=new Vertex[n*2];
        bool smooth=model.Normals!=null&&model.Normals.Length>=n;
        bool gradient=model.VertexColors!=null&&model.VertexColors.Length>=n;
        FishSkins3D.Skin texture=model.UV!=null&&model.UV.Length>=n?FishSkins3D.Get(model.SkinIndex):null;
        V3 nx=V3.Cross(transform.Y,transform.Z),ny=V3.Cross(transform.Z,transform.X),nz=V3.Cross(transform.X,transform.Y);
        if(V3.Dot(transform.X,nx)<0){nx=-nx;ny=-ny;nz=-nz;}
        var normalBasis=new Basis3(default(V3),nx,ny,nz);
        for(int i=0;i<n;i++){
            V3 source=model.Points[i],p=transform.Point(source);
            float inv=p.Z>.075f?1/p.Z:0;
            vertices[i].X=CenterX+p.X*Focus*inv;
            vertices[i].Y=CenterY+p.Y*Focus*inv;
            vertices[i].Z=inv;
            if(smooth){
                vertices[i].Tone=Tone(normalBasis.Direction(model.Normals[i]).Unit,source,model.Shine,model.Pattern);
                if(gradient||texture!=null)SetLit(ref vertices[i],gradient?model.VertexColors[i]:model.Color);
            }else vertices[i].Camera=p;
            if(texture!=null){vertices[i].UZ=model.UV[i].X*inv;vertices[i].VZ=model.UV[i].Y*inv;}
        }
        int[] palette=gradient||texture!=null?null:Palette(model.Color);
        int[] indices=model.Triangles;
        int count=model.ActiveIndices<0?indices.Length:Math.Min(indices.Length,model.ActiveIndices);
        for(int i=0;i+2<count;i+=3){
            int a=indices[i],b=indices[i+1],c=indices[i+2];
            if(vertices[a].Z<=0||vertices[b].Z<=0||vertices[c].Z<=0)continue;
            if(!smooth){
                V3 origin=vertices[a].Camera;
                V3 fn=V3.Cross(vertices[b].Camera-origin,vertices[c].Camera-origin).Unit;
                if(V3.Dot(fn,origin)>0)fn=-fn;
                vertices[a].Tone=vertices[b].Tone=vertices[c].Tone=Tone(fn,model.Points[a],model.Shine,model.Pattern);
                if(gradient||texture!=null){
                    SetLit(ref vertices[a],gradient?model.VertexColors[a]:model.Color);
                    SetLit(ref vertices[b],gradient?model.VertexColors[b]:model.Color);
                    SetLit(ref vertices[c],gradient?model.VertexColors[c]:model.Color);
                }
            }
            // Sort indices, not three 48-byte vertices per face. Flat
            // shading above still uses the original winding and point.
            if(vertices[b].Y<vertices[a].Y){int t=a;a=b;b=t;}
            if(vertices[c].Y<vertices[a].Y){int t=a;a=c;c=t;}
            if(vertices[c].Y<vertices[b].Y){int t=b;b=c;c=t;}
            Triangle(ref vertices[a],ref vertices[b],ref vertices[c],palette,texture,model.Alpha);
        }
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void SetLit(ref Vertex v,int c){
        float light=v.Tone/164f;
        v.R=((c>>16)&255)*light;v.G=((c>>8)&255)*light;v.B=(c&255)*light;
    }
    // First/last inclusive pixel centres: clipped ceil(edge - .5) and
    // floor(edge - .5). Reject offscreen end points before truncation.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static int FirstPixel(float coord){
        float edge=coord-.5f;
        int i=(int)edge;
        return i<0?0:edge>i?i+1:i;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static int LastPixel(float coord,int limit){
        float edge=coord-.5f;
        if(edge<0)return -1;
        int i=(int)edge;
        return i>=limit?limit-1:i;
    }
    void Triangle(ref Vertex a,ref Vertex b,ref Vertex c,int[] tone,FishSkins3D.Skin texture,byte opacity){
        float dyb=b.Y-a.Y,dyc=c.Y-a.Y,dybc=c.Y-b.Y,dxb=b.X-a.X,dxc=c.X-a.X;
        float area=dxb*dyc-dxc*dyb;
        if(Math.Abs(area)<.014f)return;
        int startY=FirstPixel(a.Y),endY=LastPixel(c.Y,Height);
        if(startY>endY)return;
        float ac=dxc/(dyc<.0001f?.0001f:dyc);
        float ab=dxb/(dyb<.0001f?.0001f:dyb);
        float bc=(c.X-b.X)/(dybc<.0001f?.0001f:dybc);
        float dzx=((b.Z-a.Z)*dyc-(c.Z-a.Z)*dyb)/area;
        float dzy=(dxb*(c.Z-a.Z)-dxc*(b.Z-a.Z))/area;
        float dtx=((b.Tone-a.Tone)*dyc-(c.Tone-a.Tone)*dyb)/area;
        float dty=(dxb*(c.Tone-a.Tone)-dxc*(b.Tone-a.Tone))/area;
        bool gradient=tone==null;
        float rx=0,ry=0,gx=0,gy=0,bx=0,by=0,ux=0,uy=0,vx=0,vy=0;
        if(gradient){
            float iy=1/area;
            rx=((b.R-a.R)*dyc-(c.R-a.R)*dyb)*iy;ry=(dxb*(c.R-a.R)-dxc*(b.R-a.R))*iy;
            gx=((b.G-a.G)*dyc-(c.G-a.G)*dyb)*iy;gy=(dxb*(c.G-a.G)-dxc*(b.G-a.G))*iy;
            bx=((b.B-a.B)*dyc-(c.B-a.B)*dyb)*iy;by=(dxb*(c.B-a.B)-dxc*(b.B-a.B))*iy;
            if(texture!=null){
                ux=((b.UZ-a.UZ)*dyc-(c.UZ-a.UZ)*dyb)*iy;uy=(dxb*(c.UZ-a.UZ)-dxc*(b.UZ-a.UZ))*iy;
                vx=((b.VZ-a.VZ)*dyc-(c.VZ-a.VZ)*dyb)*iy;vy=(dxb*(c.VZ-a.VZ)-dxc*(b.VZ-a.VZ))*iy;
            }
        }
        // Cache material metadata per triangle; the scanline hot loop no
        // longer dereferences the texture object for each shaded pixel.
        int texWidth=texture==null?0:texture.PixelWidth,texHeight=texture==null?0:texture.PixelHeight;
        int txMax=texWidth-1,tyMax=texHeight-1;
        bool closeSkin=texWidth>FishSkins3D.Width;
        bool directAlbedo=texture!=null&&texture.DirectAlbedo;
        int[] texels=texture==null?null:texture.Texels;
        DrawnTriangles++;
        for(int y=startY;y<=endY;y++){
            float scan=y+.5f;
            float one=a.X+(scan-a.Y)*ac;
            float two=scan<b.Y?a.X+(scan-a.Y)*ab:b.X+(scan-b.Y)*bc;
            if(one>two){float swap=one;one=two;two=swap;}
            int first=FirstPixel(one),last=LastPixel(two,Width);
            if(first>last)continue;
            if(first<minX)minX=first;if(last>maxX)maxX=last;
            if(y<minY)minY=y;if(y>maxY)maxY=y;
            if(first<rowStart[y])rowStart[y]=first;if(last>rowEnd[y])rowEnd[y]=last;
            float dx=first+.5f-a.X,dy=scan-a.Y;
            float z=a.Z+dx*dzx+dy*dzy,m=a.Tone+dx*dtx+dy*dty;
            int idx=y*Width+first,max=y*Width+last;
            if(texture!=null){
                float red=a.R+dx*rx+dy*ry,green=a.G+dx*gx+dy*gy,blue=a.B+dx*bx+dy*by;
                float uow=a.UZ+dx*ux+dy*uy,vow=a.VZ+dx*vx+dy*vy;
                for(;idx<=max;idx++,z+=dzx,red+=rx,green+=gx,blue+=bx,uow+=ux,vow+=vx,m+=dtx){
                    if(z<=depth[idx])continue;
                    depth[idx]=z;
                    float inv=1/(z<.007f?.007f:z),u=uow*inv,v=vow*inv;
                    // Keep the iris and mouth fully geometric. On the snout
                    // use only the micro-detail of an eye-free cheek sample.
                    float mix=closeSkin?.34f+u*2.7f:(u-.14f)*8.8f;
                    if(mix<0)mix=0;else if(mix>.84f)mix=.84f;
                    float sampleU=u;
                    if(directAlbedo)mix=1;
                    else if(u<.20f)sampleU=closeSkin?.20f+(.20f-u)*.39f:.16f+.2f*u;
                    float fx=sampleU*(txMax);
                    float fy=v*(tyMax);
                    if(fx<0)fx=0;else if(fx>txMax)fx=txMax;
                    if(fy<0)fy=0;else if(fy>tyMax)fy=tyMax;
                    int ix=(int)fx,iy=(int)fy,p=iy*texWidth+ix;
                    int q=iy==tyMax?p:p+texWidth,step=ix==txMax?0:1;
                    uint wx=(uint)((fx-ix)*256),wy=(uint)((fy-iy)*256);
                    uint row0=MixPixel((uint)texels[p],(uint)texels[p+step],wx);
                    uint row1=MixPixel((uint)texels[q],(uint)texels[q+step],wx);
                    uint albedo=MixPixel(row0,row1,wy);
                    // The clear mucus layer reflects the sky, not a brighter
                    // version of the pigment. Scale edges locally break up
                    // that glint without screen-space grain or frame noise.
                    float l=m/164f;
                    int rr,gg,bb;
                    if(directAlbedo){
                        // This UV includes eyes, gills and fins. Keep the
                        // original pigment and light the 3D surface over it.
                        l=.31f+.77f*l;
                        float wet=Math.Max(0,l-1.11f)*21;
                        rr=Channel((int)(((albedo>>16)&255)*l+wet));
                        gg=Channel((int)(((albedo>>8)&255)*l+wet));
                        bb=Channel((int)((albedo&255)*l+wet));
                    }else{
                        float bounce=v>.46f?(v-.46f)*.61f:0;
                        l+=bounce;
                        float slope=(int)((row0>>8)&255)-(int)((row1>>8)&255);
                        float peak=l-bounce-1.10f+slope*.0025f;
                        float wet=peak>0?Math.Min(77,peak*peak*245):0;
                        float detail=slope*(.13f-.05f*mix)+bounce*57;
                        rr=Channel((int)(red+(((albedo>>16)&255)*l-red)*mix+detail+wet*.90f));
                        gg=Channel((int)(green+(((albedo>>8)&255)*l-green)*mix+detail+wet));
                        bb=Channel((int)(blue+((albedo&255)*l-blue)*mix+detail+wet*1.10f));
                    }
                    int color=unchecked((int)0xff000000)|(rr<<16)|(gg<<8)|bb;
                    layer[idx]=opacity==255?color:BlendMembrane(layer[idx],color,opacity);
                }
            }else if(gradient){
                float red=a.R+dx*rx+dy*ry,green=a.G+dx*gx+dy*gy,blue=a.B+dx*bx+dy*by;
                for(;idx<=max;idx++,z+=dzx,red+=rx,green+=gx,blue+=bx){
                    if(z<=depth[idx])continue;
                    depth[idx]=z;int color=unchecked((int)0xff000000)|(Channel((int)red)<<16)|(Channel((int)green)<<8)|Channel((int)blue);
                    layer[idx]=opacity==255?color:BlendMembrane(layer[idx],color,opacity);
                }
            }else for(;idx<=max;idx++,z+=dzx,m+=dtx){
                if(z<=depth[idx])continue;
                depth[idx]=z;int color=tone[Channel((int)m)];
                layer[idx]=opacity==255?color:BlendMembrane(layer[idx],color,opacity);
            }
        }
    }
    static int BlendMembrane(int under,int lit,int opacity){
        int remain=255-opacity;
        int a=opacity+((under>>24)&255)*remain/255;
        int r=(((lit>>16)&255)*opacity+((under>>16)&255)*remain)/255;
        int g=(((lit>>8)&255)*opacity+((under>>8)&255)*remain)/255;
        int b=((lit&255)*opacity+(under&255)*remain)/255;
        return (a<<24)|(r<<16)|(g<<8)|b;
    }
    void StrandPixel(int x,int y,float z,float strength,int col){
        if(x<0||x>=Width||y<0||y>=Height||strength<.02f)return;
        int k=y*Width+x;
        if(z+1e-5f<depth[k])return;
        if(x<minX)minX=x;if(x>maxX)maxX=x;if(y<minY)minY=y;if(y>maxY)maxY=y;
        if(x<rowStart[y])rowStart[y]=x;if(x>rowEnd[y])rowEnd[y]=x;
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
