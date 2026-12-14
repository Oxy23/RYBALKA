using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Text;
partial class Game {
    bool loopTest;
    readonly string[] trialNames={"Sonar","Fight","Shore","Night ice (5 traps)","Depth map","Menu","Journal","Shop","Waters","Night sonar"};
    readonly System.Collections.Generic.List<double> intervals=new System.Collections.Generic.List<double>();
    readonly StringBuilder trialLog=new StringBuilder();
    double trialStart,lastPresentation;
    int trialIndex,deliveredMoves;
    void QueueTrialInput(double now){
        int x=(int)((640+190*Math.Sin(now*4))*ratio+ox);
        int y=(int)((380+130*Math.Cos(now*5))*ratio+oy);
        BeginInvoke((MethodInvoker)delegate{
            OnMouseMove(new MouseEventArgs(MouseButtons.None,0,x,y,0));
            deliveredMoves++;
        });
    }
    void BeginTrial(){
        bathymetry=false;
        if(trialIndex==0||trialIndex==9){
            season=3;SelectWater(4);StartTrip();SetGear(7);upgrades[4]=1;
            px=760;py=408;BeginWait();
            for(int i=0;i<650;i++)Step(.01);
            threshold=1e6;
            if(trialIndex==9)hour=23;
        }else if(trialIndex==1){
            season=2;SelectWater(0);StartTrip();SetGear(2);TrialFight(4100,16);turnIn=.09;
        }else if(trialIndex==3){
            season=3;SelectWater(0);StartTrip();SetGear(8);hour=23;
            for(int j=0;j<5;j++)holes.Add(new Hole(360+j*146,398+j%2*104){number=j+1,flag=j==1?0:50});
        }else{
            season=1;SelectWater(0);StartTrip();bathymetry=trialIndex==4;menu=trialIndex==5||trialIndex==8;
            if(trialIndex==6)PanelMode(1);
            if(trialIndex==7)PanelMode(3);
            if(trialIndex==8)PanelMode(4);
        }
        trialStart=previous=watch.Elapsed.TotalSeconds;
        lastPresentation=0;deliveredMoves=0;intervals.Clear();
    }
    void MeasurePresented(){
        double t=watch.Elapsed.TotalSeconds;
        if(t-trialStart<.5)return;
        if(lastPresentation>0)intervals.Add((t-lastPresentation)*1000);
        lastPresentation=t;
    }
    bool AdvanceTrial(double now){
        if(now-trialStart<3)return true;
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
    void FrameTrial(){
        loopTest=true;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
        FormBorderStyle=FormBorderStyle.None;
        Bounds=new Rectangle(-5000,-5000,1920,1080);
        trialLog.AppendLine("Offscreen "+ClientSize.Width+"x"+ClientSize.Height+" / queued mouse movement / 0.5s warmup per scene");
        showFPS=true;BeginTrial();
        StartLoop();Application.Run(this);
    }
    void Benchmark(){
        var report=new StringBuilder();
        try{
            season=3;SelectWater(4);StartTrip();SetGear(7);upgrades[4]=1;
            px=760;py=385;BeginWait();
            for(int j=0;j<800;j++){Step(.016);if(state!=Play.Wait)BeginWait();}
            foreach(bool combat in new[]{false,true}){
            report.AppendLine(combat?"Fight":"Sonar");
            if(combat){season=2;SelectWater(0);StartTrip();SetGear(2);TrialFight(4100,16);turnIn=.09;}
            foreach(int width in new[]{1440,1920}){
                ClientSize=new Size(width,width*9/16);
                using(Graphics dst=CreateGraphics()){
                    for(int i=0;i<32;i++){
                        mx=640+(int)(270*Math.Cos(i*.14));my=395+(int)(100*Math.Sin(i*.13));
                        Step(.016);
                        var timer=Stopwatch.StartNew();
                        OnPaint(new PaintEventArgs(dst,ClientRectangle));
                        if(i==1||i==31)report.AppendLine(width+" / "+i+" / "+timer.Elapsed.TotalMilliseconds+" ms");
                        if(i>=2)sumMs+=timer.Elapsed.TotalMilliseconds;
                    }
                    report.AppendLine("mean "+width+" "+(sumMs/30).ToString("F2")+" ms");sumMs=0;
                }
            }
            }
        }catch(Exception e){report.AppendLine(e.ToString());}
        File.WriteAllText("tests/bench.txt",report.ToString());
    }
    double sumMs;
}
