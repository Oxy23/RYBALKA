using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using System.Windows.Forms;
partial class Game {
    void SounderMouse(int x,int y){
        var pt=SounderPoint(x,y);
        var evt=new MouseEventArgs(MouseButtons.Left,1,
            (int)(ox+pt.X*ratio),(int)(oy+pt.Y*ratio),0);
        OnMouseDown(evt);OnMouseUp(evt);
    }
    void SounderDisplayTests(StringBuilder log){
        Check(SounderShell.Value!=null&&SounderShell.Value.GetPixel(0,0).A<8,"transparent ice sounder shell in EXE");
        Check(!zoom&&zoomMode==0,"fresh sounder shows the entire water column");
        BalanceEchoFixture(124,true);
        hour=8.2;weather=0;
        Twitch();for(int i=0;i<96;i++)Step(1.0/60);
        Check(state==Play.Wait&&logCount>=145,"sounder fixture fills the sample ring");
        int count=logCount;
        int previousGain=sensitivity,previousZoom=zoomMode;
        var original=Bounds;
        FormBorderStyle=FormBorderStyle.None;
        foreach(Size requested in new[]{new Size(1366,768),new Size(1920,1080)}){
            ClientSize=requested;
            using(Bitmap capture=new Bitmap(requested.Width,requested.Height,PixelFormat.Format32bppRgb))
            using(Graphics dst=Graphics.FromImage(capture)){
                mx=640;my=510;
                var args=new PaintEventArgs(dst,ClientRectangle);
                OnPaint(args);dst.Flush();
                Check(sounderFrame!=null&&sounderFrame.Width==240&&sounderFrame.Height==320,"portrait LCD");
                Check(sounderLogStamp==logCount&&sounderGainStamp==sensitivity,"sounder sampled real ring");
                Check((sounderRaster[EchoBed*SounderWidth+80]&0xffffff)==0xffee40,"strong bottom echo");
                capture.Save("tests/ice-sounder-"+requested.Width+".png",ImageFormat.Png);
                SounderMouse(168,263);Check(sensitivity==previousGain+1&&!held,"right key gain");
                SounderMouse(59,263);Check(sensitivity==previousGain&&!held,"left key gain");
                SounderMouse(113,131);Check(zoomMode==(previousZoom+1)%5,"screen zoom");
                OnPaint(args);
                int window=EchoRow(Math.Max(0,baseDepth-SounderScale[zoomMode]),0,baseDepth);
                Check((sounderRaster[window*SounderWidth+215]&0xffffff)==0x0abb51,"full-column live window");
                for(int i=0;i<4;i++){Key(Keys.Z);OnPaint(args);}
                Check(!zoom&&zoomMode==previousZoom,"all sonar zoom steps");
                SounderMouse(113,263);Check(!sonarOn&&!held,"physical power off");
                OnPaint(args);SounderMouse(113,263);Check(sonarOn,"physical power on");
                Check(logCount==count&&state==Play.Wait,"operating the sounder does not reel or reroll a fish");
            }
        }
        FormBorderStyle=FormBorderStyle.Sizable;Bounds=original;
        // A known acoustic fixture makes the four chart regions testable
        // without relying on what species happened to enter a particular hole.
        baseDepth=8;zoom=true;zoomMode=2;logCount=1;sensitivity=3;
        for(int i=0;i<BottomSlots;i++)bottomGainLog[i][0]=0;
        lureLog[0]=4;returnLog[0]=1;fishLog[0]=7;fishPower[0]=1;
        RefreshSounderFrame();
        int zoomRow=EchoRow(7,6,8),liveRow=EchoRow(7,0,8),lureRow=EchoRow(4,0,8);
        Check((sounderRaster[zoomRow*SounderWidth+EchoRight]&0xffffff)==SonarLevel(1),
            "bottom zoom shows the history at its own scale");
        Check((sounderRaster[liveRow*SounderWidth+220]&0xffffff)==SonarLevel(1),
            "flasher still shows the whole water column");
        Check((sounderRaster[lureRow*SounderWidth+220]&0xffffff)==LureAqua,
            "lure above zoom remains visible in full-depth flasher");
        fishLog[1]=-1;returnLog[1]=0;logCount++;
        for(int i=0;i<BottomSlots;i++)bottomGainLog[i][1]=0;
        RefreshSounderFrame();
        Check((sounderRaster[liveRow*SounderWidth+220]&0xffffff)==0x010305,
            "departed fish does not stay on the flasher");
        Check((sounderRaster[zoomRow*SounderWidth+EchoRight-1]&0xffffff)==SonarLevel(1),
            "departed fish remains in the scrolling history");
        // A return beside the beam is not replaced by a synthetic lure trace.
        lureLog[1]=5;returnLog[1]=.004;sounderLogStamp=-1;
        RefreshSounderFrame();
        Check((sounderRaster[EchoRow(5,0,8)*SounderWidth+220]&0xffffff)==0x010305,
            "no invented echo outside the beam");
        IceLureStripeTests();
        log.AppendLine("Ice sounder / live history, portrait LCD, full-column zoom, gain and power at 1366 and 1920 OK");
        log.AppendLine("Ice lure / visible at descent, before and after rod lift in real output at 1366 and 1920; jig, balancer and winter spoon; gain 1 and bottom zoom OK");
    }
    bool HasLureStripe(Bitmap capture,int x,int row){
        // Sample actual presented pixels, not just the unscaled LCD bitmap.
        var pt=SounderPoint(39+(int)Math.Round(148*(x+.5)/SounderWidth),37+(int)Math.Round(187*(row+.5)/SounderHeight));
        int xx=(int)Math.Round(ox+pt.X*ratio),yy=(int)Math.Round(oy+pt.Y*ratio);
        for(int dy=-2;dy<=2;dy++)for(int dx=-1;dx<=1;dx++){
            Color c=capture.GetPixel(xx+dx,yy+dy);
            if(c.G>=145&&c.B>=160&&c.G-c.R>=52&&c.B-c.R>=57)return true;
        }
        return false;
    }
    int LatestLureRow(){
        return LureBandRow(lureLog[(logCount-1)%lureLog.Length],0,baseDepth);
    }
    void IceLureStripeTests(){
        var original=Bounds;
        FormBorderStyle=FormBorderStyle.None;
        foreach(Size requested in new[]{new Size(1366,768),new Size(1920,1080)}){
            ClientSize=requested;
            using(Bitmap capture=new Bitmap(requested.Width,requested.Height,PixelFormat.Format32bppRgb))
            using(Graphics dst=Graphics.FromImage(capture)){
                var args=new PaintEventArgs(dst,ClientRectangle);
                foreach(int m in new[]{6,7,11}){
                    ResetRod();season=3;SelectWater(4);StartTrip();SetGear(m);
                    sonarOn=true;upgrades[4]=1;sensitivity=1;zoom=false;zoomMode=0;
                    px=m==6?981:760;py=m==6?481:408;SnapToWater(ref px,ref py);
                    ax=feetX=px;ay=feetY=py;holes.Add(new Hole(px,py));
                    mx=640;my=510;handX=mx;handY=my;
                    Press();Release();threshold=999999;
                    for(int i=0;i<24;i++)Step(1.0/60);
                    Check(state==Play.Wait&&logCount>=3&&lureDepth>0&&lureDepth<baseDepth-.12,"fresh descent samples "+m);
                    OnPaint(args);dst.Flush();
                    Check(HasLureStripe(capture,202,LatestLureRow())&&HasLureStripe(capture,220,LatestLureRow()),
                        "real descent stripe "+requested.Width+" / "+m);
                    for(int i=0;i<620;i++)Step(1.0/60);
                    OnPaint(args);dst.Flush();
                    int oldRow=LatestLureRow();
                    Check(HasLureStripe(capture,193,oldRow),"real resting stripe "+requested.Width+" / "+m);
                    if(m==7)capture.Save("tests/lure-stripe-before-"+requested.Width+".png",ImageFormat.Png);
                    OnMouseMove(new MouseEventArgs(MouseButtons.None,0,(int)(ox+640*ratio),(int)(oy+178*ratio),0));
                    for(int i=0;i<168;i++)Step(1.0/60);
                    OnPaint(args);dst.Flush();
                    int newRow=LatestLureRow();
                    Check(newRow<oldRow-11&&HasLureStripe(capture,193,newRow)&&!HasLureStripe(capture,193,oldRow),
                        "rendered stripe follows the rod "+requested.Width+" / "+m+" / "+oldRow+"→"+newRow);
                    if(m==7)capture.Save("tests/lure-stripe-after-"+requested.Width+".png",ImageFormat.Png);
                    Key(Keys.Z);OnPaint(args);dst.Flush();
                    Check(HasLureStripe(capture,220,newRow),"real full-column flasher is visible through bottom zoom "+requested.Width+" / "+m);
                    int drawnStamp=sounderLogStamp;
                    OnPaint(args);
                    Check(sounderLogStamp==drawnStamp,"repeat paints reuse sampled screen");
                }
            }
        }
        FormBorderStyle=FormBorderStyle.Sizable;Bounds=original;
    }
}
