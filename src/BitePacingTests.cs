using System;
using System.Linq;
using System.Text;

partial class Game {
    double PaceLiveReplay(int seed,double dt,bool favorable,int style){
        rand=new Random(seed);season=1;SelectWater(0);SetGear(style);menu=false;overlay=0;paused=false;
        held=false;mx=my=-1;wind=0;clock=0;hour=favorable?5.45:12.1;weather=0;
        px=favorable?755:661;py=favorable?455:561;spotX=315;spotY=405;spotTime=90;feedLife=0;
        depth=favorable?Math.Max(.38,LakeDepth(px,py)-.83):.20;
        BeginWait();
        for(int i=0;i<720/dt&&state==Play.Wait;i++)Step(dt);
        return state==Play.Bite?wetAge:720;
    }
    void BitePacingTests(StringBuilder log){
        const int trials=64;
        double[] favorable=new double[trials],poor=new double[trials],floatTimes=new double[trials];
        for(int j=0;j<trials;j++){
            int seed=8119+107*j;
            favorable[j]=PaceLiveReplay(seed,.05,true,5);
            poor[j]=PaceLiveReplay(seed,.05,false,5);
            floatTimes[j]=PaceLiveReplay(seed,.05,true,0);
        }
        Array.Sort(favorable);Array.Sort(poor);Array.Sort(floatTimes);
        double median=(favorable[trials/2]+favorable[trials/2-1])*.5;
        double cold=(poor[trials/2]+poor[trials/2-1])*.5;
        double flo=(floatTimes[trials/2]+floatTimes[trials/2-1])*.5;
        log.AppendLine("Bite replay: favorable live min "+N(favorable[0])+" s / median "+N(median)+
            " s / p90 "+N(favorable[(int)(trials*.9)])+" s; poor live median "+N(cold)+" s; float median "+N(flo)+" s");
        Check(favorable[0]>=LiveBaitMinSoak&&poor[0]>=LiveBaitMinSoak,"no live bait bite during soak");
        Check(median>=89&&median<=152&&cold>median*1.35,"live bait differs materially with depth, spot and time");
        Check(flo>=14&&flo<=50&&floatTimes[0]>=7.5,"ordinary float has a real wait and still catches");
        for(int j=0;j<6;j++){
            int seed=8119+j*107;
            double low=PaceLiveReplay(seed,1.0/30,true,5),high=PaceLiveReplay(seed,1.0/120,true,5);
            Check(Math.Abs(low-high)<1.25,"bite wait comparable at 30 and 120 FPS");
        }
        season=1;SelectWater(9);SetGear(10);bait=5;px=712;py=446;
        BeginWait();
        for(int j=0;j<LiveBaitMinSoak/.05-1&&state==Play.Wait;j++)Step(.05);
        Check(state==Play.Wait&&interest==0,"live bait also needs its soak on a marine bottom rig");
        ResetRod();season=1;SelectWater(0);SetGear(0);ax=755;ay=455;hour=7;feedCount=5;feedLife=0;spotTime=90;
        double before=Chance(0,ax,ay,bait,1.5);
        Feed();
        Check(Math.Abs(Chance(0,ax,ay,bait,1.5)-before)<1e-8,"groundbait does not attract fish before settling");
        for(int j=0;j<480;j++)Step(.05);
        Check(Chance(0,ax,ay,bait,1.5)>before*1.5,"settled groundbait attracts peaceful fish");
        rand=new Random(37122);season=3;SelectWater(0);SetGear(8);menu=false;overlay=0;paused=false;
        clock=0;hour=8;wind=0;held=false;state=Play.Ready;trapCalm=0;feedLife=0;spotTime=120;
        holes.Clear();
        for(int i=0;i<5;i++){
            var h=new Hole(430+i*145,440+i%2*34);
            holes.Add(h);feetX=ax=h.x;feetY=ay=h.y;Press();Release();
        }
        for(int j=0;j<TrapMinSoak/.05-1;j++)Step(.05);
        Check(holes.All(h=>h.flag==1&&h.target<0),"all five traps wait through minimum soak without preselecting fish");
        int prev=0;
        for(int j=0;j<560/.05&&prev<holes.Count;j++){
            Step(.05);
            int raised=holes.Count(h=>h.flag==0);
            Check(raised<prev+2,"independent tip-up flags");
            prev=raised;
        }
        Check(holes.Count(h=>h.flag==0)>=4,"normal winter traps eventually alarm");
        log.AppendLine("Bite pacing / depth and time / 30 vs 120 FPS / minimum independent tip-up soaks OK");
    }
}
