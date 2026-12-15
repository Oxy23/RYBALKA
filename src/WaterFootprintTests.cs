using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

partial class Game {
    void WaterFootprintTests(StringBuilder log){
        savePath=System.IO.Path.GetFullPath("tests/surface-check.txt");
        int options=0,minArea=int.MaxValue,baikalArea=0;
        for(int w=0;w<10;w++)for(int s=0;s<5;s++)for(int ice=0;ice<=(w<9?1:0);ice++){
            season=ice==1?3:1;place=w;waterSector=s;
            WaterFootprint f=LakeSurface;
            int area=0;
            for(int x=0;x<1280;x++){
                int a=f.Top[x],b=f.Bottom[x];
                Check(a>180&&b<720&&b-a>24,"nonempty shoreline");
                Check(!f.Contains(x,a-1)&&f.Contains(x,a)&&f.Contains(x,b)&&!f.Contains(x,b+1),"shore pixel hit limits");
                if(ice==1)Check(b==719,"open foreground ice");
                area+=b-a+1;
            }
            Check(!f.Contains(-1,470)&&!f.Contains(1280,470),"exclude letterbox");
            Check(f.Contains(640,570),"entry point stays playable");
            Check(area>1063*207,"actual playable area grew");
            minArea=Math.Min(minArea,area);
            if(w==7&&s==3&&ice==1)baikalArea=area;
            foreach(var mark in SectorDepthMarks(w,s))Check(f.Contains(mark.x,mark.y),"survey mark is on water");
            var range=SectorDepthRange(w,s);
            for(int x=0;x<1280;x+=27){
                for(int y=f.Top[x];y<=f.Bottom[x];y+=9){
                    double depthHere=LakeDepth(x,y);
                    Check(depthHere>=.46&&depthHere<=range[1]+.09,"finite depth on new margins");
                    Check(Math.Abs(depthHere-LakeDepth(x+1,y))<.35&&Math.Abs(depthHere-LakeDepth(x,y+1))<.86,"seamless extended bed");
                }
            }
            options++;
        }
        Check(baikalArea>530000,"Baikal full surface");
        log.AppendLine("Surface: "+options+" shoreline projections / minimum "+minArea+" / Baikal ice "+baikalArea+" vs 220041 logical cells");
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
                Action<Keys> tap=k=>{OnKeyDown(new KeyEventArgs(k));OnKeyUp(new KeyEventArgs(k));OnPaint(args);};
                Action<int,int> drill=(x,y)=>{
                    hover(x,y);
                    Check(OnWater&&Math.Abs(ax-x)<=1&&Math.Abs(ay-y)<=1,"aim at remote ice");
                    click(x,y);
                    for(int i=0;i<380&&state==Play.Walk;i++){
                        Step(.025);
                        Check(LakeSurface.Contains(feetX,feetY),"walking stays on ice");
                    }
                    Check(state==Play.Ready&&Math.Abs(feetX-x)<=1&&Math.Abs(feetY-y)<=1,"walk to off-centre point");
                    OnPaint(args);
                    var e=input(x,y);OnMouseDown(e);
                    Check(state==Play.Drill,"start drill on new ice");
                    for(int i=0;i<800&&state==Play.Drill;i++){
                        if(held&&heat>.78)OnMouseUp(e);
                        if(!held&&heat<.15)OnMouseDown(e);
                        Step(.03);
                    }
                    OnMouseUp(e);OnPaint(args);
                    Check(state==Play.Ready&&Near(x,y)!=null,"finished remote hole");
                };
                season=3;SelectWater(7);waterSector=3;StartTrip();SetGear(7);bathymetry=false;
                OnPaint(args);
                hover(315,219);click(315,219);Check(state==Play.Ready&&!OnWater&&holes.Count==0,"reject mountain");
                drill(62,672);
                tap(Keys.G);
                Check(bathymetry&&depthMap!=null,"real G chart");
                drill(1229,324);
                drill(633,666);
                hover(65,336);
                for(int x=0;x<1280;x+=11){
                    int y=LakeSurface.Top[x]-chartSurface.Horizon;
                    if(y>0)Check(depthMap.GetPixel(x,y-1).A==0,"no colour above ice");
                    Check(depthMap.GetPixel(x,y).A>0&&depthMap.GetPixel(x,depthMap.Height-1).A>0,"chart reaches ice limits");
                }
                Check(Math.Abs(LakeDepth(620,590)-LakeDepth(620,666))>.15,"near bank is not a flat clamp");
                Step(4);OnPaint(args);
                image.Save("tests/baikal-full-ice-"+size.Width+".png",System.Drawing.Imaging.ImageFormat.Png);
                SetGear(8);click(633,666);
                Check(TrapCount==1&&Trap(1)==Near(633,666),"set trap at front");
                TravelSector(1);VisitTrap(Trap(1));
                Check(waterSector==3&&Near(633,666)!=null,"return to a foreground trap");
                SetGear(7);click(1229,324);
                for(int i=0;i<380&&state==Play.Walk;i++)Step(.025);
                OnPaint(args);click(1229,324);
                Check(CloseIce&&state==Play.Wait&&Math.Abs(baseDepth-LakeDepth(px,py))<.001,"sonar reads the actual remote hole");
                tap(Keys.R);
                OnKeyDown(new KeyEventArgs(Keys.D));OnKeyDown(new KeyEventArgs(Keys.S));
                for(int i=0;i<100;i++)Step(.05);
                OnKeyUp(new KeyEventArgs(Keys.D));OnKeyUp(new KeyEventArgs(Keys.S));
                Check(feetX>=1278&&feetY>=718,"WASD reaches bottom-right");
                GoHome();
                season=1;SelectWater(7);waterSector=3;StartTrip();SetGear(1);wind=0;OnPaint(args);
                Check(chartSurface==LakeSurface,"season invalidates cached shoreline");
                hover(1194,637);Check(OnWater&&ax>1171&&ay>572,"G reaches behind normal rack");
                if(size.Width==1920)image.Save("tests/baikal-full-water-1920.png",System.Drawing.Imaging.ImageFormat.Png);
                OnMouseDown(input(1194,637));Step(Goal/1.03);OnMouseUp(input(1194,637));Step(.68);Step(.1);
                Check(state==Play.Wait&&px>1171&&py>572&&LakeSurface.Contains(px,py),"cast stays beyond old clamps");
                species=12;Take(1.8);Step(.10);
                Check(state==Play.Bite&&px>1171&&py>572&&LakeSurface.Contains(px,py),"edge bite does not jump into the old rectangle");
                tap(Keys.R);tap(Keys.G);
                hover(72,329);OnMouseDown(input(72,329));Step(Goal/1.03);OnMouseUp(input(72,329));Step(.68);Step(.1);
                Check(state==Play.Wait&&px<109&&py<366,"cast to upper left without G");
                GoHome();
                log.AppendLine("Surface: "+size.Width+" client / G off and on / walk, drill, traps, sonar, WASD, both edge casts OK");
            }
        }
    }
}
