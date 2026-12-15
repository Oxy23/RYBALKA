using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;

// The face plate is artwork. The 240 x 320 display is drawn entirely from
// the game's 80 ms acoustic samples. No screenshot or pre-baked fish arcs.
// Reference: https://help.rusonar.ru/about_symbol and /settings_operating
partial class Game {
    const int SounderWidth=240, SounderHeight=320;
    const int EchoLeft=0, EchoRight=202, EchoTop=23, EchoBed=266;
    const int EchoLiveX=207, EchoLiveW=32;
    const int LureAqua=0x65f4ff,LureFaint=0x2bd0e1;
    const float SounderX=1008, SounderY=333, SounderShear=-.123f, SounderTilt=.049f;
    const int CaseX=927,CaseY=309,CaseWidth=393,CaseHeight=376;
    static readonly int[] SounderScale={0,1,2,3,5};
    static readonly Lazy<Bitmap> SounderShell=new Lazy<Bitmap>(LoadSounderShell);
    Bitmap sounderFrame;
    int[] sounderRaster;
    int sounderLogStamp=-1,sounderZoomStamp,sounderGainStamp;
    int sounderFrameVersion,sounderPresentedVersion=-2;
    Bitmap sounderCase,sounderComposite;
    float sounderCaseScale;
    double sounderDepthStamp;

    static Bitmap LoadSounderShell(){
        using(var raw=SceneResource("ice-sounder.png")){
            if(raw==null)return null;
            // Keep the scaled texture above native HD pixel density without
            // resampling a 1.6 MP source every time the game paints a frame.
            Bitmap result=new Bitmap(600,694,PixelFormat.Format32bppPArgb);
            using(Graphics graphics=Graphics.FromImage(result)){
                graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode=PixelOffsetMode.Half;
                graphics.DrawImage(raw,new Rectangle(0,0,result.Width,result.Height),
                    new Rectangle(0,0,raw.Width,raw.Height),GraphicsUnit.Pixel);
            }
            return result;
        }
    }

    static Point SounderPoint(int x,int y){
        return new Point((int)Math.Round(SounderX+x+SounderShear*y),
                         (int)Math.Round(SounderY+y+SounderTilt*x));
    }
    bool SounderControl(int x,int y,int w,int h,Action action){
        Point centerPoint=SounderPoint(x,y);
        int sx=centerPoint.X-w/2,sy=centerPoint.Y-h/2;
        Hit(sx,sy,w,h,action);
        return Over(sx,sy,w,h);
    }
    void PaintSounderCase(){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        // The soft contact on the snow and cable stay in world orientation.
        for(int i=0;i<13;i++)
            Oval(1109+i*.6,635+i*.72,326-9*i,59-3*i,0x0d1b32,12+i,true);
        using(var shadow=new Pen(C(0x1c2a43,90),9))
        using(var cable=new Pen(C(0x101a2b),7))
        using(var gloss=new Pen(C(0x617089,208),1.6f)){
            g.DrawBezier(shadow,1172,560,1246,558,1282,602,1315,638);
            g.DrawBezier(cable,1172,554,1246,552,1282,596,1315,632);
            g.DrawBezier(gloss,1172,552,1246,550,1282,594,1315,630);
        }
        using(var local=new Matrix(1,SounderTilt,SounderShear,1,SounderX,SounderY))
            g.MultiplyTransform(local);
        g.InterpolationMode=InterpolationMode.Bilinear;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        var casing=SounderShell.Value;
        if(casing!=null)g.DrawImage(casing,new Rectangle(-29,-18,300,347),
            new Rectangle(0,0,casing.Width,casing.Height),GraphicsUnit.Pixel);
        else{
            Tile(0,0,230,309,0x192331,255,28);
            for(int j=0;j<3;j++)
                Tile(38+54*j,248,44,31,0x334155,255,7);
            Txt("−",60,263,20,0xffffff,true);Txt("●",114,263,17,0xffffff,true);Txt("+",168,263,20,0xffffff,true);
        }
        Box(39,37,148,187,0x05080d);
    }
    void SounderLayers(float scale){
        if(sounderCase==null||sounderCaseScale!=scale){
            if(sounderCase!=null){
                sounderCase.Dispose();sounderComposite.Dispose();
            }else Disposed+=delegate{sounderCase.Dispose();sounderComposite.Dispose();};
            sounderCaseScale=scale;
            int width=(int)Math.Ceiling(CaseWidth*scale),height=(int)Math.Ceiling(CaseHeight*scale);
            sounderCase=new Bitmap(width,height,PixelFormat.Format32bppPArgb);
            sounderComposite=new Bitmap(width,height,PixelFormat.Format32bppPArgb);
            var original=g;
            using(var target=Graphics.FromImage(sounderCase)){
                try{
                    g=target;
                    g.ScaleTransform(scale,scale);g.TranslateTransform(-CaseX,-CaseY);
                    PaintSounderCase();
                }finally{g=original;}
            }
            sounderPresentedVersion=-2;
        }
        if(!sonarOn)return;
        RefreshSounderFrame();
        if(sounderPresentedVersion==sounderFrameVersion)return;
        // Native-scale case, add the small tilted LCD only on acoustic updates.
        // The normal paint pass then does a single unscaled alpha blit.
        using(var target=Graphics.FromImage(sounderComposite)){
            target.CompositingMode=CompositingMode.SourceCopy;
            target.DrawImageUnscaled(sounderCase,0,0);
            target.CompositingMode=CompositingMode.SourceOver;
            target.ScaleTransform(scale,scale);target.TranslateTransform(-CaseX,-CaseY);
            using(var local=new Matrix(1,SounderTilt,SounderShear,1,SounderX,SounderY))
                target.MultiplyTransform(local);
            target.InterpolationMode=InterpolationMode.Bilinear;
            target.PixelOffsetMode=PixelOffsetMode.Half;
            target.DrawImage(sounderFrame,new Rectangle(39,37,148,187),
                new Rectangle(0,0,SounderWidth,SounderHeight),GraphicsUnit.Pixel);
        }
        sounderPresentedVersion=sounderFrameVersion;
    }
    void DrawIceSounder(){
        // The LCD itself cycles Z; sensitivity and power are physical keys.
        bool displayOver=SounderControl(113,131,150,194,SwitchZoom);
        bool less=SounderControl(59,263,52,39,()=>sensitivity=Math.Max(1,sensitivity-1));
        bool power=SounderControl(113,263,55,39,()=>sonarOn=!sonarOn);
        bool more=SounderControl(168,263,52,39,()=>sensitivity=Math.Min(5,sensitivity+1));
        float[] viewport;
        using(var transform=g.Transform)viewport=transform.Elements;
        SounderLayers(viewport[0]);
        var original=g.Save();
        g.ResetTransform();
        g.DrawImageUnscaled(sonarOn?sounderComposite:sounderCase,
            (int)Math.Round(viewport[4]+CaseX*viewport[0]),(int)Math.Round(viewport[5]+CaseY*viewport[3]));
        g.Restore(original);
        if(less||power||more){
            original=g.Save();
            using(var local=new Matrix(1,SounderTilt,SounderShear,1,SounderX,SounderY))
                g.MultiplyTransform(local);
            Tile((less?59:power?113:168)-22,247,44,31,0xa7ddfb,54,7);
            g.Restore(original);
        }
        // No permanent helper panel obscures the ice. Lure range follows
        // slant distance, not just vertical depth, as in the original game.
        if(displayOver||less||more||power){
            string info=power?(sonarOn?"Выключить эхолот":"Включить эхолот"):
                displayOver?"Z  ·  Сменить масштаб":(more?"Увеличить":"Уменьшить")+" чувствительность";
            int span=Math.Min(353,(int)g.MeasureString(info,Face(15)).Width+32);
            Tile(1110-span/2,290,span,31,0x0b161f,229,8);
            Txt(info,1110,305,15,0xf6faff,true,1,span-16);
        }
    }
    void RefreshSounderFrame(){
        if(sounderFrame==null){
            sounderFrame=new Bitmap(SounderWidth,SounderHeight,PixelFormat.Format32bppPArgb);
            sounderRaster=new int[SounderWidth*SounderHeight];
            Disposed+=delegate{sounderFrame.Dispose();};
        }
        if(sounderLogStamp==logCount&&sounderZoomStamp==zoomMode&&
           sounderGainStamp==sensitivity&&sounderDepthStamp==baseDepth)return;
        sounderFrameVersion++;
        sounderLogStamp=logCount;sounderZoomStamp=zoomMode;
        sounderGainStamp=sensitivity;sounderDepthStamp=baseDepth;
        // Contrast and positions follow the standard winter palette: whole
        // column at right even while the left window zooms in at the bed.
        double bottom=Math.Max(.01,baseDepth);
        double top=zoom?Math.Max(0,bottom-SounderScale[zoomMode]):0;
        for(int n=0;n<sounderRaster.Length;n++)sounderRaster[n]=unchecked((int)0xff010305);
        SounderBed(top);
        int samples=Math.Min(logCount,lureLog.Length);
        for(int i=samples-1;i>=0;i--){
            int k=(logCount-1-i)%lureLog.Length;
            int x=EchoRight-i*(EchoRight-EchoLeft)/(lureLog.Length-1);
            // High gain admits the same low-level noise as the old display.
            if(sensitivity>=4&&k%3==0)
                EchoRect(x,EchoTop+k*71%(EchoBed-EchoTop),2,2,0x264184);
            if(Balance)for(int slot=0;slot<BottomSlots;slot++){
                double gain=bottomGainLog[slot][k]*(.48+sensitivity*.20);
                if(gain>=.12)SounderTrace(bottomRangeLog[slot],k,i,x,top,bottom,gain,2,slot);
            }
            double strength=fishPower[k]*(sensitivity+1);
            if(fishLog[k]>0&&Math.Round(strength)>0)
                SounderTrace(fishLog,k,i,x,top,bottom,strength/4.0,1,0);
        }
        SounderOverlays(top,bottom);
        // Keep the accepted tackle echo distinguishable from the bottom and
        // fish. Plot only actual returns, retaining breaks when it leaves the beam.
        for(int i=samples-1;i>=0;i--){
            int k=(logCount-1-i)%lureLog.Length;
            int x=EchoRight-i*(EchoRight-EchoLeft)/(lureLog.Length-1);
            PlotLureEcho(k,i,x,top,bottom);
            if(biteEcho[k]&&LureEchoInBeam(k,bottom)&&Math.Round(fishPower[k]*(sensitivity+1))>0){
                // Keep both colours readable at true overlap, without offsetting their depth.
                if(lureLog[k]>=top){
                    int y=LureBandRow(lureLog[k],top,bottom);
                    EchoRect(x,y-3,Math.Min(2,EchoRight-x+1),1,0xffcf43);
                    EchoRect(x,y+3,Math.Min(2,EchoRight-x+1),1,0xffcf43);
                }
                if(i==0)EchoRect(EchoLiveX+EchoLiveW-6,LureBandRow(lureLog[k],0,bottom)-1,4,3,0xffcf43);
            }
        }
        var bounds=new Rectangle(0,0,SounderWidth,SounderHeight);
        var bits=sounderFrame.LockBits(bounds,ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
        try{Marshal.Copy(sounderRaster,0,bits.Scan0,sounderRaster.Length);}
        finally{sounderFrame.UnlockBits(bits);}
        using(var lcd=Graphics.FromImage(sounderFrame)){
            var prior=g;
            try{
                g=lcd;
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                SounderLetters(top,bottom);
            }finally{g=prior;}
        }
    }
    void EchoRect(int x,int y,int w,int h,int colour){
        int right=Math.Min(SounderWidth,x+w),bottom=Math.Min(SounderHeight,y+h);
        x=Math.Max(0,x);
        int argb=unchecked((int)0xff000000)|colour;
        for(int j=Math.Max(0,y);j<bottom;j++){
            int pos=j*SounderWidth+x;
            for(int i=x;i<right;i++)sounderRaster[pos++]=argb;
        }
    }
    void SounderBed(double top){
        // Narrow red surface return. Above the zoom interval it only belongs
        // in the full-depth live panel, never in the enlarged history.
        int start=top<=0?0:EchoLiveX;
        EchoRect(start,EchoTop,SounderWidth-start,5,0xb51b08);
        EchoRect(start,EchoTop+5,SounderWidth-start,3,0x5c1507);
        EchoRect(start,EchoTop+8,SounderWidth-start,2,0x281007);
        EchoRect(0,EchoBed,EchoRight+1,3,0xffee40);
        EchoRect(0,EchoBed+3,EchoRight+1,5,0xf6ad08);
        EchoRect(0,EchoBed+8,EchoRight+1,5,0xc55806);
        EchoRect(0,EchoBed+13,EchoRight+1,5,0xab1a37);
        EchoRect(0,EchoBed+18,EchoRight+1,6,0x6a053f);
        EchoRect(0,EchoBed+24,EchoRight+1,5,0x350933);
        EchoRect(0,EchoBed+29,EchoRight+1,2,0x17041d);
        // Fixed speckle is restricted to the bed, never fake fish above it.
        for(int j=0;j<=EchoRight;j++){
            int seed=(j*257+j*j*29)%109;
            EchoRect(j,EchoBed+2+seed%9,1,2,seed<52?0xffdf29:0xe1870a);
            EchoRect(j,EchoBed+11+seed%13,1,2,seed<32?0xe5640b:0x7d1530);
        }
        EchoRect(EchoLiveX,EchoBed,EchoLiveW,5,0xffe627);
        EchoRect(EchoLiveX,EchoBed+6,EchoLiveW,3,0x8c1c12);
        EchoRect(EchoLiveX,EchoBed+10,EchoLiveW,2,0x193bc3);
        EchoRect(EchoLiveX,EchoBed+15,EchoLiveW,3,0x6a0443);
        EchoRect(EchoLiveX,EchoBed+21,EchoLiveW,2,0x25629f);
    }
    static int SonarLevel(double strength){
        return strength<.14?0x344ee6:strength<.26?0x7365ed:strength<.43?0xa489ff:
               strength<.56?0xe1b4ff:strength<.70?0xff9224:strength<.86?0xffce22:0xfffa68;
    }
    static int EchoRow(double z,double top,double bottom){
        return EchoTop+(int)Math.Round((EchoBed-EchoTop)*(z-top)/(bottom-top));
    }
    bool LureEchoInBeam(int k,double bottom){
        return lureLog[k]>0&&lureLog[k]<=bottom+.046&&returnLog[k]>=.095;
    }
    int LureBandRow(double z,double top,double bottom){
        // A 4-pixel mark must not disappear against the surface or the bed.
        return Math.Max(EchoTop+2,Math.Min(EchoBed-2,EchoRow(z,top,bottom)));
    }
    void LureBand(int x,int y,int width,int core){
        EchoRect(x,y-2,width,4,0x236b82);
        EchoRect(x,y-1,width,3,core);
    }
    void PlotLureEcho(int k,int age,int x,double top,double bottom){
        if(!LureEchoInBeam(k,bottom))return;
        double range=lureLog[k];
        double intensity=returnLog[k]*(.46+sensitivity*.18);
        int core=intensity>=.45?LureAqua:LureFaint;
        // Leave the far edge free for a fish returning from the same range.
        if(age==0)LureBand(EchoLiveX+2,LureBandRow(range,0,bottom),EchoLiveW-9,core);
        if(range<top)return; // A bottom magnification must not fake shallow targets.
        int y=LureBandRow(range,top,bottom),x2=x,y2=y;
        if(age>0){
            int next=(k+1)%lureLog.Length;
            if(LureEchoInBeam(next,bottom)&&lureLog[next]>=top){
                int row=LureBandRow(lureLog[next],top,bottom);
                if(Math.Abs(row-y)<80){
                    y2=row;
                    x2=EchoRight-(age-1)*(EchoRight-EchoLeft)/(lureLog.Length-1);
                }
            }
        }
        if(y2==y){
            LureBand(x,y,Math.Min(EchoRight-x+1,x2-x+2),core);
            return;
        }
        int steps=Math.Max(x2-x,Math.Abs(y2-y));
        for(int t=0;t<=steps;t++){
            int xx=x+(x2-x)*t/steps,yy=y+(y2-y)*t/steps;
            LureBand(xx,yy,xx==EchoRight?1:2,core);
        }
    }
    void SounderTrace(double[] log,int k,int age,int x,double top,double bottom,double gain,int kind,int slot){
        double range=log[k];
        if(range<=0||range>bottom+.046)return;
        int colour=SonarLevel(gain);
        int thickness=1+(int)(Math.Min(1.2,gain)*3);
        if(age==0){
            int liveY=EchoRow(range,0,bottom);
            EchoRect(EchoLiveX,liveY-thickness-1,EchoLiveW,2*thickness+3,0x133daf);
            EchoRect(EchoLiveX,liveY-thickness,EchoLiveW,2*thickness,colour);
            if(gain>.6)EchoRect(EchoLiveX,liveY+thickness,EchoLiveW,2,0xb31520);
        }
        if(range<top)return;
        int y=EchoRow(range,top,bottom);
        if(kind==2&&y>=EchoBed-6){
            int bump=1+(int)(Math.Min(gain,1.1)*7);
            EchoRect(x,EchoBed-bump,Math.Min(2,EchoRight-x+1),bump,colour);
            return;
        }
        int x2=x,y2=y;
        if(age>0){
            int next=(k+1)%log.Length;
            double near=log[next];
            bool join=kind==1?Math.Round((sensitivity+1)*fishPower[next])>0:
                bottomGainLog[slot][next]*(.48+sensitivity*.20)>=.12;
            if(join&&near>0&&near>=top&&near<=bottom+.046){
                int r=EchoRow(near,top,bottom);
                if(Math.Abs(r-y)<(kind==2?8:80)){
                    y2=r;
                    x2=EchoRight-(age-1)*(EchoRight-EchoLeft)/(log.Length-1);
                }
            }
        }
        // Bridge samples but do not draw through a missing or lost return.
        int steps=Math.Max(1,Math.Max(x2-x,Math.Abs(y2-y)));
        int rim=gain>.56?0xb21626:0x153bc2;
        for(int t=0;t<=steps;t++){
            int xx=x+(x2-x)*t/steps,yy=y+(y2-y)*t/steps;
            if(yy>EchoBed||yy<EchoTop)continue;
            int width=xx==EchoRight?1:2;
            EchoRect(xx,yy-thickness-1,width,thickness*2+2,0x1420a1);
            EchoRect(xx,yy+thickness-1,width,2,rim);
            EchoRect(xx,yy-thickness,width,Math.Max(1,thickness*2-1),colour);
        }
    }
    void SounderOverlays(double top,double bottom){
        EchoRect(204,EchoTop,1,276,0xb6b82c);
        int surface=EchoTop;
        for(int k=0;k<11;k++)EchoRect(211+k,surface+k,23-k*2,1,0x169537);
        if(zoom){
            int window=EchoRow(top,0,bottom);
            EchoRect(205,window,35,3,0x0abb51);
            EchoRect(205,window,3,EchoBed-window+3,0x0abb51);
            EchoRect(237,window,3,EchoBed-window+3,0x0abb51);
            EchoRect(205,EchoBed+1,35,3,0x0abb51);
        }
        const int baseY=234,unit=18;
        EchoRect(0,baseY-unit*5,7,unit*5,0x505227);
        EchoRect(0,baseY-unit*sensitivity,7,unit*sensitivity,0xade443);
        for(int i=0;i<=5;i++)EchoRect(7,baseY-i*unit,6,1,0x999848);
    }
    void SounderLetters(double top,double bottom){
        // Only implemented modes are shown. No invented user settings,
        // fake battery percentage, digital fish ID or decorative echograms.
        using(var battery=new Pen(C(0xdede21),1.6f))g.DrawRectangle(battery,10,7,20,9);
        Box(31,9,2,5,0xdede21);Box(12,9,15,5,0xdede21);
        // Beam and winter-mode glyphs are drawn as lines, not private-use fonts.
        using(var fan=new Pen(C(0xd6e3ef),1.7f)){
            g.DrawArc(fan,61,-4,30,22,47,86);
            g.DrawArc(fan,67,0,18,14,47,86);
            Line(76,3,63,15,0xeee664,1.2f);Line(76,3,89,15,0xeee664,1.2f);
        }
        for(int j=0;j<6;j++){
            double a=j*Math.PI/3,dx=Math.Sin(a),dy=Math.Cos(a);
            Line(145,11,145+dx*9,11+dy*9,0xc5efff,1.4f);
            Line(145+dx*4,11+dy*4,145+dx*6+dy*2,11+dy*6-dx*2,0xc5efff,1.1f);
            Line(145+dx*4,11+dy*4,145+dx*6-dy*2,11+dy*6+dx*2,0xc5efff,1.1f);
        }
        Txt("A",177,10,19,0xc0e2ff,true,1);
        if(zoom)Txt(SounderScale[zoomMode]+"м",216,10,18,0x5ee350,true,1);
        string metres=bottom.ToString("0.0",CultureInfo.InvariantCulture);
        // Keep a dark edge around depth digits where a return runs behind them.
        Txt(metres,9,61,40,0x000000,false,0);
        Txt(metres,8,59,40,0xb7e33d,false,0);
        Txt(sensitivity.ToString(),9,247,16,0x64bfff,true);
        int k=logCount>0?(logCount-1)%lureLog.Length:0;
        string lure=logCount<=0?"—":!LureEchoInBeam(k,bottom)?"Вне луча":N(lureLog[k])+" м";
        Txt("Зум · Z",6,308,16,0xeab036,false,1,85);
        Box(117,307,11,3,LureAqua);
        Txt(lure,134,308,17,LureAqua,false,1,104);
    }
}
