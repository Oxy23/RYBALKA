using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Text;
partial class Game {
    bool loopTest;
    readonly string[] trialNames={"Sonar","Fight","Wind + rain","5 traps","Depth","Menu","Journal","Shop","Waters","Night sonar","Bag","Dawn chart","3D Retrieve","3D Drill","3D Fish","3D parked rods","3D Landing","3D Catch UI","3D Net","Shop Lures","Shop Bait","Shop Scroll"};
    readonly System.Collections.Generic.List<double> intervals=new System.Collections.Generic.List<double>();
    readonly StringBuilder trialLog=new StringBuilder();
    double trialStart,lastPresentation,nextShopWheel;
    int trialIndex,deliveredMoves;
    void QueueTrialInput(double now){
        int x=(int)((640+190*Math.Sin(now*4))*ratio+ox);
        int y=(int)((380+130*Math.Cos(now*5))*ratio+oy);
        BeginInvoke((MethodInvoker)delegate{
            OnMouseMove(new MouseEventArgs(MouseButtons.None,0,x,y,0));
            if(trialIndex==21&&now>=nextShopWheel){
                nextShopWheel=now+.10;
                OnMouseWheel(new MouseEventArgs(MouseButtons.None,0,1100,760,now-trialStart<1.6?-120:120));
            }
            deliveredMoves++;
        });
    }
    void BeginTrial(){
        bathymetry=false;cachedPanel=0;
        if(trialIndex==0||trialIndex==9){
            season=3;SelectWater(4);StartTrip();SetGear(7);upgrades[4]=1;
            px=760;py=408;BeginWait();
            for(int i=0;i<650;i++)Step(.01);
            threshold=1e6;
            if(trialIndex==9)hour=23;
        }else if(trialIndex==1){
            season=2;SelectWater(0);StartTrip();SetGear(2);TrialFight(4100,16);turnIn=.09;
        }else if(trialIndex==12){
            season=1;SelectWater(0);StartTrip();SetGear(2);
            px=670;py=445;BeginWait();threshold=1e6;Press();
            for(int i=0;i<38;i++)Step(.01);
        }else if(trialIndex==13){
            season=3;SelectWater(0);StartTrip();SetGear(7);
            px=650;py=495;state=Play.Drill;drilled=.32;heat=.23;held=true;
        }else if(trialIndex==14){
            season=1;SelectWater(0);StartTrip();SetGear(2);TrialFight(2900,16);
            distance=4.2;held=true;turnIn=2.8;weather=2;wind=3;
        }else if(trialIndex==15){
            season=1;SelectWater(0);StartTrip();SetGear(1);
            px=670;py=445;BeginWait();threshold=1e6;
            SelectRodStation(1);px=841;py=463;BeginWait();threshold=1e6;
            SelectRodStation(2);px=532;py=460;BeginWait();threshold=1e6;
        }else if(trialIndex==16||trialIndex==17){
            season=3;SelectWater(0);StartTrip();SetGear(7);upgrades[4]=1;
            px=710;py=445;BeginWait();species=6;grams=2480;Land();
            if(trialIndex==17)SkipLanding();else gaffRequested=true;
        }else if(trialIndex==18){
            season=1;SelectWater(0);StartTrip();SetGear(2);
            px=710;py=445;BeginWait();species=5;grams=4650;
            fishX=690;fishY=455;Land();
        }else if(trialIndex>=19){
            season=1;SelectWater(0);StartTrip();menu=true;PanelMode(3);
            if(trialIndex==19||trialIndex==20)ShopOpenBaits(trialIndex==20);
            else ShopChooseScope(1);
        }else if(trialIndex==3){
            season=3;SelectWater(0);StartTrip();SetGear(8);hour=23;
            for(int j=0;j<5;j++)holes.Add(new Hole(360+j*146,398+j%2*104){number=j+1,flag=j==1?0:50});
        }else{
            season=1;SelectWater(0);StartTrip();bathymetry=trialIndex==4;menu=trialIndex==5||trialIndex==8;
            if(trialIndex==2){weather=2;wind=4;hour=12;}
            if(trialIndex==6)PanelMode(1);
            if(trialIndex==7)PanelMode(3);
            if(trialIndex==8)PanelMode(4);
            if(trialIndex==10)PanelMode(5);
            if(trialIndex==11){bathymetry=true;hour=Sunrise;weather=2;wind=4;}
        }
        trialStart=previous=watch.Elapsed.TotalSeconds;
        lastPresentation=0;nextShopWheel=trialStart;deliveredMoves=0;intervals.Clear();
    }
    void MeasurePresented(){
        double t=watch.Elapsed.TotalSeconds;
        if(t-trialStart<.5)return;
        if(lastPresentation>0)intervals.Add((t-lastPresentation)*1000);
        lastPresentation=t;
    }
    bool AdvanceTrial(double now){
        if(now-trialStart<3){
            if((trialIndex==16||trialIndex==18)&&!LandingActive)landingStart=clock;
            return true;
        }
        double total=0;int slow=0;
        foreach(double duration in intervals){total+=duration;if(duration>1000.0/60)slow++;}
        intervals.Sort();
        int n=intervals.Count;
        if(n==0||deliveredMoves<n/2){Environment.ExitCode=1;Close();return false;}
        trialLog.AppendFormat("{0}: {1} frames / {2:F2}s = {3:F1} FPS, p95 {4:F2}ms, >16.67ms {5}\n",
            trialNames[trialIndex],n,total/1000,n*1000/total,intervals[(int)(n*.95)],slow);
        File.WriteAllText("tests/frame-rate.txt",trialLog.ToString());
        if(++trialIndex>=trialNames.Length){Close();return false;}
        BeginTrial();return true;
    }
    protected override bool ShowWithoutActivation {get{return loopTest;}}
    void PrepareTrial(){
        Directory.CreateDirectory("tests");
        savePath=Path.GetFullPath("tests/benchmark-profile.txt");
        FormBorderStyle=FormBorderStyle.None;
        ClientSize=new Size(1920,1080);
        showFPS=true;
    }
    void FrameTrial(){
        loopTest=true;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
        PrepareTrial();
        Bounds=new Rectangle(-5000,-5000,1920,1080);
        trialLog.AppendLine("Offscreen "+ClientSize.Width+"x"+ClientSize.Height+" / queued mouse movement / 0.5s warmup per scene");
        BeginTrial();
        StartLoop();Application.Run(this);
    }
    void Benchmark(){
        // An actual 1080p destination DC rather than a hidden form (whose
        // clipped paint could be discarded). Timings are uncapped render and
        // GDI present costs, not the physical refresh rate of the monitor.
        const int warmup=6,samples=40;
        var report=new StringBuilder();
        try{
            PrepareTrial();
            if(ClientSize!=new Size(1920,1080))throw new InvalidOperationException("1080p client unavailable");
            using(var target=new DibSurface(1920,1080))
            using(var image=target.dc==IntPtr.Zero?target.AsBitmap():null)
            using(var dst=image==null?Graphics.FromHdc(target.dc):Graphics.FromImage(image)){
                string worst="";double worstP95=0;int slow=0;
                var costs=new double[samples];
                report.AppendLine("1920x1080 uncapped, mean/p95 ms, 6 warm frames + 40 moving frames per scene");
                for(trialIndex=0;trialIndex<trialNames.Length;trialIndex++){
                    BeginTrial();
                    double sum=0;
                    for(int i=-warmup;i<samples;i++){
                        long begin=Stopwatch.GetTimestamp();
                        int x=955+(int)(420*Math.Cos(i*.14)),y=578+(int)(186*Math.Sin(i*.13));
                        OnMouseMove(new MouseEventArgs(MouseButtons.None,0,x,y,0));
                        // Benchmark the close, wet frames as well as approach.
                        if(trialIndex==16||trialIndex==18)
                            landingStart=clock-Math.Max(0,i)/(double)samples*(LandingDuration-.04);
                        if(trialIndex==21&&i>=0&&i%3==0)
                            OnMouseWheel(new MouseEventArgs(MouseButtons.None,0,1100,760,i<24?-120:120));
                        Step(1.0/60);
                        using(var paint=new PaintEventArgs(dst,ClientRectangle))OnPaint(paint);
                        double ms=(Stopwatch.GetTimestamp()-begin)*1000.0/Stopwatch.Frequency;
                        if(i<0)continue;
                        costs[i]=ms;sum+=ms;
                        if(ms>1000.0/60)slow++;
                    }
                    Array.Sort(costs);double p95=costs[(int)Math.Ceiling(samples*.95)-1];
                    if(p95>worstP95){worstP95=p95;worst=trialNames[trialIndex];}
                    if(trialIndex%3!=0)report.Append("  |  ");
                    report.AppendFormat("{0}: {1:F2}/{2:F2}",trialNames[trialIndex],sum/samples,p95);
                    if(trialIndex%3==2||trialIndex==trialNames.Length-1)report.AppendLine();
                }
                report.AppendFormat("1920x1080 worst p95 {0:F2} ms ({1}); >16.67 ms: {2}/{3} frames.",
                    worstP95,worst,slow,samples*trialNames.Length);
            }
        }catch(Exception e){report.AppendLine("Benchmark failed: "+e);}
        File.WriteAllText("tests/bench.txt",report.ToString());
    }
}
