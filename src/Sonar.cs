using System;
partial class Game {
    bool IceJig {get{return Winter&&(method==6||method==7||method==11);}}
    bool CloseIce{get{return Winter&&!menu&&(state==Play.Wait||state==Play.Bite||state==Play.Fight||state==Play.Result);}}
    double feetX,feetY,startDistance;
    double[] lureLog=new double[145],fishLog=new double[145];
    readonly bool[] biteEcho=new bool[145];
    int logCount,echoStage,visits,refusals;
    double fishDepth,echoAge,echoTick,drift,decide,baseDepth,dropAge,liftSpeed,temper,slowMove,fright;
    // The full water column is useful as soon as the tackle enters the ice.
    // Z or a click on the LCD can still switch to a dedicated bottom window.
    bool zoom;
    void InitEcho(){
        sounderLogStamp=-1;
        logCount=echoStage=visits=refusals=0;
        fishDepth=-1;echoAge=echoTick=dropAge=fright=0;slowMove=0;
        baseDepth=LakeDepth(px,py);
        depth=Math.Min(depth,Math.Max(.21,baseDepth-(method==6?.24:.58)));
        lureDepth=.06;liftSpeed=0;
        ResetMotion();
        BeginBottomEcho();
    }
    void IceLift(){
        if(MetalIce){kickAge=0;return;}
        double pause=.32;
        if(echoStage==1||echoStage==2)fright+=actionAge<pause?.36:.09;
        actionScore=actionAge>=pause&&actionAge<5?1.25:.62;
        actionAge=0;liftSpeed=1.22;
    }
    void UpdateEcho(double dt){
        dropAge+=dt;
        if(held){
            depth-=dt*(.81*(1+ReelBoost))*ReelPace;
            if(depth<=.04){ResetRod();Tell("Леска смотана. Выберите лунку.");return;}
        }
        if(MetalIce){MoveMetal(dt);return;}
        double wanted=Clamp(depth-handLift,.05,baseDepth-.03);
        double fall=BaitClass(bait)=="Мормышки"?Clamp(.24+BaitWeight(bait)*.22,.28,.74):.43;
        if(liftSpeed>0){
            lureDepth=Math.Max(.08,lureDepth-liftSpeed*dt);
            liftSpeed=Math.Max(0,liftSpeed-dt*6);
        }else if(lureDepth>wanted)lureDepth=Math.Max(wanted,lureDepth-dt*1.1*ReelPace);
        else lureDepth=Math.Min(wanted,lureDepth+dt*(dropAge<baseDepth/2+.24?2.45:fall));
        echoAge+=dt;
        if(echoStage==0){
            double effect=actionAge<1.8?actionScore:.12;
            if(dropAge>baseDepth/2&&Encounter(dt,effect,.138)){
                int targetFish=Choose(px,py,bait,lureDepth,false);
                if(targetFish<0){DelayBiteWatch(5,5);SampleEcho(dt);return;}
                species=targetFish;
                visits++;echoStage=1;echoAge=fright=slowMove=0;fishDepth=baseDepth-.035;
                drift=.3+.37*rand.NextDouble();temper=rand.NextDouble();decide=1.05+rand.NextDouble()*1.85;
            }
        }else if(echoStage==1||echoStage==2){
            double target=Math.Min(baseDepth-.03,lureDepth+.06+.07*Math.Sin(echoAge*3));
            fishDepth+=Clamp(target-fishDepth,-dt*drift,dt*.35);
            if(echoStage==1&&Math.Abs(fishDepth-lureDepth)<.28&&echoAge>.95){echoStage=2;echoAge=0;}
            double chance=Clamp(.59+Math.Min(.23,slowMove*.8)+(actionAge>.68?.12:0)-fright-(actionAge>6?.18:0),.11,.88);
            if(echoAge>8||fright>.98||(echoAge>decide&&HasIceTakeContact)){
                if(fright>.98||temper>=chance||!TryIceTake(1.85)){
                    echoStage=3;echoAge=0;refusals++;
                }
            }
        }else{
            fishDepth=Math.Min(baseDepth,fishDepth+dt*.56);
            if(echoAge>2.6||fishDepth>=baseDepth){
                echoStage=0;fishDepth=-1;echoAge=0;DelayBiteWatch(8,7);
            }
        }
        SampleEcho(dt);
    }
    int sensitivity=3,zoomMode;
    bool sonarOn=true;
    void SwitchZoom(){zoomMode=(zoomMode+1)%5;zoom=zoomMode!=0;}
    void Sonar(){
        if(upgrades[4]>0) DrawIceSounder();
    }
}
