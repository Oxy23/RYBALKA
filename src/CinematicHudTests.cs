using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

partial class Game {
    // Use real client coordinates and events. Testing the actions alone would
    // miss a moving popover, letterbox offset or an accidental cast through a key.
    void CinematicHudTests(StringBuilder report){
        FormBorderStyle=FormBorderStyle.None;
        foreach(Size size in new[]{new Size(1366,768),new Size(1920,1080)}){
            ClientSize=size;
            using(var image=new Bitmap(size.Width,size.Height))
            using(var dst=Graphics.FromImage(image)){
                var args=new PaintEventArgs(dst,ClientRectangle);
                Func<int,int,MouseEventArgs> input=(x,y)=>new MouseEventArgs(MouseButtons.Left,1,
                    (int)Math.Round(ox+(x+.4f)*ratio),(int)Math.Round(oy+(y+.4f)*ratio),0);
                Action<int,int> hover=(x,y)=>{OnMouseMove(input(x,y));OnPaint(args);};
                Action<int,int> click=(x,y)=>{var e=input(x,y);OnMouseDown(e);OnMouseUp(e);OnPaint(args);};
                season=1;SelectWater(0);StartTrip();SetGear(0);OnPaint(args);
                hover(38,33);Check(hudTray,"hover on lake name");
                click(231,181);Check(hudTrayGear,"gear drawer");
                click(205,265);Check(!hudTrayGear,"back from gear");
                hover(709,458);double x0=ax,y0=ay,d0=depth;
                hover(60,679);Check(hudEquipment&&!hudTray,"hover on bait");
                click(290,GearTop+115);click(290,GearTop+115);
                Check(depth==d0+.5&&state==Play.Ready,"depth feedback keeps repeated clicks on the same button");
                click(100,GearTop+180);Check(feedCount==4&&feedX==x0&&feedY==y0,"panel preserves feed point");
                click(1161,565);Check(rodStationIndex==1&&state==Play.Ready,"F6 label catches clicks above water");
                click(1161,528);Check(rodStationIndex==0&&ax==x0&&ay==y0,"return to F5 keeps cast point");
                click(1220,642);Check(rodStationIndex==2,"F7 rod glyph");Key(Keys.F5);
                hover(633,428);OnMouseDown(input(633,428));Step(.58);
                hover(1158,560);Check(state==Play.Charge&&ax>1155&&ay>557,"aim through rack during charge");
                hover(633,428);OnMouseUp(input(633,428));Step(.7);Check(state==Play.Wait,"HUD launch");
                species=12;Take(1.8);Step(.1);OnPaint(args);
                click(651,658);Check(state==Play.Fight,"strike alert");
                int old=DragSetting(Reel);click(399,620);Check(DragSetting(Reel)==old+1&&!held,"fight drag +");
                click(283,623);Check(DragSetting(Reel)==old,"fight drag -");GoHome();
                season=3;SelectWater(0);StartTrip();SetGear(7);upgrades[4]=0;
                px=ax=642;py=ay=453;feetX=ax;feetY=ay;holes.Add(new Hole(ax,ay));Press();Release();
                Step(.23);OnPaint(args);click(73,686);Check(overlay==3,"unowned sonar opens shop");
                PanelMode(0);upgrades[4]=1;Key(Keys.V);OnPaint(args);
                Check(showStroke,"V expands ice telemetry");click(237,103);Check(!showStroke,"close ice telemetry");
                GoHome();
            }
        }
        report.AppendLine("HUD / WinForms hover, repeated depth, feed point, F5-F7, cast, hook, drag, sonar shop and V at 1366 and 1920 OK");
    }
}
