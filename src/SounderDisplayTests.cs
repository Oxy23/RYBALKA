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
                int window=EchoRow(Math.Max(0,baseDepth-SounderScale[zoomMode]),0,baseDepth);
                Check((sounderRaster[window*SounderWidth+219]&0xffffff)==0x0abb51,"full-column live window");
                Check((sounderRaster[EchoBed*SounderWidth+80]&0xffffff)==0xffee40,"strong bottom echo");
                capture.Save("tests/ice-sounder-"+requested.Width+".png",ImageFormat.Png);
                SounderMouse(168,263);Check(sensitivity==previousGain+1&&!held,"right key gain");
                SounderMouse(59,263);Check(sensitivity==previousGain&&!held,"left key gain");
                SounderMouse(113,131);Check(zoomMode==(previousZoom+1)%5,"screen zoom");
                for(int i=0;i<4;i++){Key(Keys.Z);OnPaint(args);}
                Check(zoom&&zoomMode==previousZoom,"all sonar zoom steps");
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
        Check((sounderRaster[lureRow*SounderWidth+220]&0xffffff)==SonarLevel(.48),
            "lure above zoom remains visible in full-depth flasher");
        fishLog[1]=-1;returnLog[1]=0;logCount++;
        for(int i=0;i<BottomSlots;i++)bottomGainLog[i][1]=0;
        RefreshSounderFrame();
        Check((sounderRaster[liveRow*SounderWidth+220]&0xffffff)==0x010305,
            "departed fish does not stay on the flasher");
        Check((sounderRaster[zoomRow*SounderWidth+EchoRight-1]&0xffffff)==SonarLevel(1),
            "departed fish remains in the scrolling history");
        log.AppendLine("Ice sounder / live history, portrait LCD, full-column zoom, gain and power at 1366 and 1920 OK");
    }
}
