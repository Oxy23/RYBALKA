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
        double pool=Math.Pow(Rate(x,y,food,z),1.23);
        double phase=.5+.5*Math.Sin(hour*2.15+x*.012+y*.073+place*1.35);
        double window=.43+.72*phase;
        if(style==5||style==8||style==10&&food==5){
            double level=style==8?.52:.83;
            double cover=.42+.77*Math.Exp(-.58*Math.Pow(above-level,2));
            double heat=Hot?.56:1;
            return pool*(.76+.3*phase)*cover*heat;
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
    void Take(double window){
        grams=CatchWeight(species,rand.NextDouble());
        state=Play.Bite;elapsed=0;biteTime=StrikeWindow(window,Rank(species,grams));
        takeX=px;takeY=py;takeDepth=lureDepth;takeAcross=across;
        takeDirection=px<240?1:px>1040?-1:Math.Sin(clock*7+species)>0?1:-1;
        sideways=method==5||Math.Cos(clock*4.2+px)>.06;
    }
    double TakeForce{
        get{
            if(state!=Play.Bite)return 0;
            double tug=.73+.16*Math.Sin(elapsed*11)+.09*Math.Sin(elapsed*22);
            return (1-Math.Exp(-18*elapsed))*tug;
        }
    }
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
        if(!IceJig)DelayBiteWatch(LivePresentation?25:4.5,LivePresentation?16:4);
        if(IceJig){
            echoStage=3;echoAge=0;refusals++;vSpeed=hSpeed=0;
            if(BalanceZander){zanderMayReturn=false;zanderReturned=true;}
        }
    }
    void DrawBobber(int x,int y){
        bool take=state==Play.Bite;
        double travel=take?Clamp(elapsed/.55,0,1):0;
        double nibble=!take&&interest>threshold*.74?Math.Pow(Math.Max(0,Math.Sin(clock*10)),3)*8:0;
        int sink=(int)(2+2*Math.Sin(clock*3.1)+nibble+(take?(sideways?8+7*TakeForce:39*travel+4*TakeForce):0));
        int lean=(int)(sideways&&take?takeDirection*14*TakeForce:Math.Sin(clock*2)*2);
        // Only the part above the current waterline is visible.
        var old=g.Save();
        g.SetClip(new System.Drawing.Rectangle(x-42,y-64,84,66));
        Line(x,y+sink,x+lean,y+sink-38,Ink,6);
        Line(x,y+sink,x+lean,y+sink-37,0xff682f,3);
        Line(x+lean*.68,y+sink-26,x+lean*.82,y+sink-31,Light,4);
        int bx=x+lean/4;
        Oval(bx,y+sink-6,14,24,Ink,255,true);
        Oval(bx,y+sink-6,10,20,Light,255,true);
        Oval(bx,y+sink-10,10,12,0xff4021,255,true);
        g.Restore(old);
        double radius=take?30+75*(elapsed%1):36+Math.Sin(clock*4)*8;
        Oval(x,y,radius,6+radius*.12,Light,take?190:153);
        if(take&&sideways)for(int j=1;j<=4;j++){
            Oval(x-j*takeDirection*12*travel,y+j*2,22+j*10,8+j*4,Light,178-j*32);
        }
    }
}
