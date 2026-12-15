using System;
partial class Game {
    bool FishingNow {get{return state==Play.Wait||state==Play.Bite;}}
    bool UsesFloat {get{return method==0||method==5;}}
    bool LivePresentation {get{return BaitBase(bait)==5&&(method==5||method==10);}}
    double takeDirection,takeDepth,takeX,takeY,takeAcross;
    bool sideways;
    const double LiveBaitMinSoak=40,TrapMinSoak=73;
    double wetAge,settleUntil,nextWaterSample,waterQuality;
    double BiteDraw(){return .075-Math.Log(Math.Max(1e-10,1-rand.NextDouble()));}
    void StartBiteWatch(){
        wetAge=0;
        double settle=LivePresentation?LiveBaitMinSoak:IceJig?12:ActiveLure?5.2:7.5;
        DelayBiteWatch(settle,LivePresentation?9:IceJig?5:3);
    }
    void DelayBiteWatch(double minimum,double spread){
        interest=0;threshold=BiteDraw();
        settleUntil=wetAge+minimum+spread*rand.NextDouble();
        nextWaterSample=-1;
    }
    // The local catch pool and a slowly moving school change the real encounter
    // rate. The same seed plus the same cast gives a comparable run at any FPS.
    double EncounterQuality(int style,double x,double y,int food,double z){
        double bottom=LakeDepth(x,y),above=bottom-z;
        double pool=Math.Pow(Rate(x,y,food,z,style),1.23);
        double phase=.5+.5*Math.Sin(hour*2.15+x*.012+y*.073+place*1.35);
        double window=.43+.72*phase;
        if(style==5||style==8||style==10&&food==5){
            double level=style==8?.52:.83;
            double cover=.42+.77*Math.Exp(-.58*Math.Pow(above-level,2));
            double heat=Hot?.56:1;
            // Preserve live-bait cast pacing as the species mix is reweighted.
            return pool*(.76+.3*phase)*cover*heat*(style==8?1:.76);
        }
        double period=Sea?1+.13*Math.Max(0,CurrentSpeed):Hot?.65:1;
        return pool*window*period;
    }
    bool Encounter(double dt,double effort,double intensity){
        // Partial first step keeps the true no-bite interval independent of FPS.
        double active=Math.Min(dt,wetAge-settleUntil);
        if(active<=0||effort<=0)return false;
        if(wetAge>=nextWaterSample){
            waterQuality=EncounterQuality(method,px,py,bait,lureDepth);
            nextWaterSample=wetAge+.32;
        }
        interest+=active*waterQuality*effort*intensity;
        return interest>=threshold;
    }
    // A take starts only at the hook, not just at a matching sonar range.
    // The sonar measures slant range, so two separate targets can share a row.
    const double IceTakeContact=.20;
    bool HasIceTakeContact{
        get{
            double dx=fishAcross-across,dz=fishDepth-lureDepth;
            return IceJig&&echoStage==2&&fishDepth>0&&dx*dx+dz*dz<=IceTakeContact*IceTakeContact;
        }
    }
    bool TryIceTake(double window){
        if(!HasIceTakeContact)return false;
        Take(window);
        fishDepth=lureDepth;
        fishAcross=across;
        StoreEchoSample();
        echoTick=0;
        return true;
    }
    void Take(double window){
        grams=CatchWeight(species,rand.NextDouble());
        state=Play.Bite;elapsed=0;biteTime=StrikeWindow(window,Rank(species,grams));
        takeX=px;takeY=py;takeDepth=lureDepth;takeAcross=across;
        takeDirection=px<240?1:px>1040?-1:Math.Sin(clock*7+species)>0?1:-1;
        sideways=method==5||Math.Cos(clock*4.2+px)>.06;
    }
    static double HookQuality(double time,double window){
        double progress=Clamp(time/Math.Max(.1,window),0,1);
        return Clamp(1-Math.Max(0,progress-.42)*.68,.60,1);
    }
    static double TakeForceAt(double seconds){
        double tug=.73+.16*Math.Sin(seconds*11)+.09*Math.Sin(seconds*22);
        return (1-Math.Exp(-18*seconds))*tug;
    }
    double TakeForce{get{return state==Play.Bite?TakeForceAt(elapsed):0;}}
    void TakeStep(double dt){
        wetAge+=dt;
        if(IceJig){
            double shove=BalanceZander?(zanderHit==1?-.10:zanderHit==2?.18:.12):.17;
            fishDepth=lureDepth=Clamp(takeDepth+shove*TakeForce,.04,baseDepth-.02);
            across=fishAcross=takeAcross+takeDirection*.12*TakeForce;
            if(Balance)StepBottomEcho(dt);
            SampleEcho(dt);
        }else{
            double glide=sideways?Math.Min(1,elapsed/1.35):.05*TakeForce;
            px=takeX+takeDirection*(UsesFloat?93*glide:23*TakeForce);
            py=takeY-(UsesFloat?12*glide:5*TakeForce);
            // Preserve the familiar movement envelope for the old central
            // water, but don't teleport a bite from a new edge back to it.
            if(takeX>=109&&takeX<=1171&&takeY>=366&&takeY<=574){
                px=Clamp(px,105,1174);py=Clamp(py,362,577);
            }
            SnapToWater(ref px,ref py);
        }
        if(elapsed<biteTime)return;
        // A missed take leaves the lure in the water.
        state=Play.Wait;elapsed=0;
        if(!IceJig){
            if(UsesRetrieveReadout)retrieveDistanceAtHook=0;
            DelayBiteWatch(LivePresentation?25:4.5,LivePresentation?16:4);
        }
        if(IceJig){
            echoStage=3;echoAge=0;refusals++;vSpeed=hSpeed=0;
            if(BalanceZander){zanderMayReturn=false;zanderReturned=true;}
        }
    }
}
