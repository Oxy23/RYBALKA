using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
partial class Game {
    [StructLayout(LayoutKind.Sequential)]
    struct Dib {
        public int size,width,height;
        public short planes,bits;
        public int compression,bytes,xResolution,yResolution,colors,important;
    }
    [DllImport("gdi32.dll")] static extern int SetDIBitsToDevice(IntPtr dc,int x,int y,int w,int h,int sx,int sy,int first,int rows,IntPtr data,ref Dib info,uint usage);
    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint period);
    [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint period);
    DibSurface rawFrame;
    Bitmap frame;
    Graphics surface;
    bool showFPS;
    double fpsAt,fps;
    int frames;
    void StartBuffer(){
        SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.Opaque|ControlStyles.ResizeRedraw,true);
        // The entire client area, including margins, has a single off-screen buffer.
        timeBeginPeriod(1);
    }
    void ReleaseSurface(){
        if(surface!=null){surface.Dispose();surface=null;}
        if(frame!=null){frame.Dispose();frame=null;}
        if(rawFrame!=null){rawFrame.Dispose();rawFrame=null;}
    }
    void EnsureSurface(int w,int h){
        if(frame!=null&&w==frame.Width&&h==frame.Height)return;
        ReleaseSurface();
        rawFrame=new DibSurface(w,h);
        frame=rawFrame.AsBitmap();
        surface=Graphics.FromImage(frame);
        ratio=Math.Min(w/1280f,h/720f);
        ox=(w-(int)Math.Round(1280*ratio))/2;
        oy=(h-(int)Math.Round(720*ratio))/2;
    }
    protected override void Dispose(bool disposing){
        if(disposing&&!IsDisposed){
            StopLoop();
            ReleaseSurface();
            DisposeScenicAssets();
            TrimThumbnails(0);
            ReleaseBackdrop(ref background,ref scenePixels);
            ReleaseBackdrop(ref dialogBase,ref dialogPixels);
            if(referenceBackdrop!=null)referenceBackdrop.Dispose();
            if(depthMap!=null)depthMap.Dispose();
            foreach(Font f in fonts.Values)f.Dispose();
            timeEndPeriod(1);
        }
        base.Dispose(disposing);
    }
    protected override void OnPaintBackground(PaintEventArgs e){}
    protected override void OnPaint(PaintEventArgs e){
        int w=ClientSize.Width,h=ClientSize.Height;
        if(w<=0||h<=0||WindowState==FormWindowState.Minimized)return;
        EnsureSurface(w,h);
        Render(surface,w,h,ratio,(int)ox,(int)oy);
        double now=watch.Elapsed.TotalSeconds;
        frames++;
        if(now-fpsAt>.65){fps=frames/(now-fpsAt);frames=0;fpsAt=now;}
        if(showFPS){
            Tile(1162,680,113,35,Ink);Txt(Math.Round(fps)+" FPS",1218,697,17,Aqua,true);
        }
        surface.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
        IntPtr dc=e.Graphics.GetHdc();
        try{
            rawFrame.Present(dc,w,h);
        }finally{e.Graphics.ReleaseHdc(dc);}
        if(loopTest)MeasurePresented();
        Cursor=buttons.Exists(b=>b.Item1.Contains(mx,my))?Cursors.Hand:!menu&&OnWater&&!paused&&overlay==0?Cursors.Cross:Cursors.Default;
    }
}
