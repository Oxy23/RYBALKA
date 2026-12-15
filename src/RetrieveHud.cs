using System;
using System.Drawing;

partial class Game {
    const int RetrieveSamples=55;
    const double RetrieveSampleStep=.10;
    enum RetrieveStyle { Sinking, Pause, Slow, Fast, StopGo, Twitch, LiftDrop }
    struct RetrievePoint {
        internal readonly double Depth, Bottom;
        internal RetrievePoint(double depth,double bottom){Depth=depth;Bottom=bottom;}
    }
    readonly RetrievePoint[] retrieveHistory=new RetrievePoint[RetrieveSamples];
    int retrieveCount,retrieveHead;
    double retrieveTimer,retrieveDepth,lastRetrieveLift=-100,nearBedLift=-100,stopGoUntil=-100;
    double retrieveStateSince,previousReelSpan,retrieveFall;
    bool retrieveReeling,retrieveFast;
    RetrieveStyle retrieveStyle;
    bool UsesRetrieveReadout {get{return !Winter&&(method==2||method==3||method==9);}}
    bool RetrieveReadoutVisible {get{return UsesRetrieveReadout&&state==Play.Wait&&!menu&&!paused&&overlay==0&&!bathymetry;}}

    static double RetrieveBottomGap(double depth,double bottom){return Math.Max(0,bottom-depth);}
    void ResetRetrieveReadout(){
        retrieveCount=retrieveHead=0;
        retrieveTimer=RetrieveSampleStep;
        retrieveDepth=lureDepth;
        lastRetrieveLift=nearBedLift=stopGoUntil=-100;
        retrieveStateSince=clock;previousReelSpan=retrieveFall=0;
        retrieveReeling=retrieveFast=false;
        retrieveStyle=RetrieveStyle.Sinking;
    }
    void MarkRetrieveLift(double oldDepth){
        if(!UsesRetrieveReadout||state!=Play.Wait)return;
        // Only a rod action that moved the submerged lure (or gave a
        // topwater artificial bait a real stroke) counts as a twitch.
        if(oldDepth-lureDepth<.031&&!SurfacePlug)return;
        double floor=LakeDepth(px,py);
        lastRetrieveLift=clock;
        if(!SurfacePlug&&RetrieveBottomGap(oldDepth,floor)<=Math.Min(.40,Math.Max(.19,floor*.11))
            &&oldDepth-lureDepth>=.15)nearBedLift=clock;
    }
    void TrackRetrieve(double dt,double oldLine){
        if(dt<=0||!UsesRetrieveReadout||state!=Play.Wait)return;
        bool reeling=held&&oldLine-lineLeft>dt*.018;
        if(reeling!=retrieveReeling){
            double span=clock-retrieveStateSince;
            if(retrieveReeling)previousReelSpan=span;
            else if(span>=.27&&span<=2.4&&previousReelSpan>=.28)stopGoUntil=clock+2.55;
            retrieveStateSince=clock;
            retrieveReeling=reeling;
        }
        retrieveFast=retrieveReeling&&ReelPace>1.3;
        double delta=Clamp((lureDepth-retrieveDepth)/dt,-3,3);
        retrieveFall+=(delta-retrieveFall)*(1-Math.Exp(-dt*11));
        retrieveDepth=lureDepth;
        // A confirmed lift from the bed outranks a plain rod twitch. A pause
        // that is too long ends the last recognized stop-and-go pattern.
        if(clock-nearBedLift<=2.25)retrieveStyle=RetrieveStyle.LiftDrop;
        else if(clock-lastRetrieveLift<=1.55)retrieveStyle=RetrieveStyle.Twitch;
        else if(clock<stopGoUntil&&(reeling||clock-retrieveStateSince<1.2))retrieveStyle=RetrieveStyle.StopGo;
        else if(reeling)retrieveStyle=retrieveFast?RetrieveStyle.Fast:RetrieveStyle.Slow;
        else retrieveStyle=retrieveFall>.10?RetrieveStyle.Sinking:RetrieveStyle.Pause;
        retrieveTimer+=dt;
        if(retrieveTimer<RetrieveSampleStep)return;
        retrieveTimer%=RetrieveSampleStep;
        double bottom=LakeDepth(px,py);
        retrieveHistory[retrieveHead]=new RetrievePoint(Clamp(lureDepth,0,bottom),bottom);
        retrieveHead=(retrieveHead+1)%RetrieveSamples;
        if(retrieveCount<RetrieveSamples)retrieveCount++;
    }
    RetrievePoint RetrieveAt(int i){
        return retrieveHistory[(retrieveHead-retrieveCount+i+RetrieveSamples)%RetrieveSamples];
    }
    static string RetrieveZone(double z,double b){
        double gap=RetrieveBottomGap(z,b);
        if(gap<=.18)return "У самого дна";
        if(z<=Math.Min(.68,Math.Max(.23,b*.19)))return "У поверхности";
        if(gap<=Math.Min(1.05,Math.Max(.40,b*.19)))return "Над дном";
        return "В полводы";
    }
    static readonly string[] retrieveLabels={"Погружение","Пауза","Равномерная","Равномерная","С остановками","Рывками","Джиговая ступенька"};

    void HudRetrieve(){
        if(!RetrieveReadoutVisible)return;
        const int x=980,y=19,w=282,h=179;
        const int cx=x+13,cy=y+71,cw=w-27,ch=66;
        const int water=0x8ddfec,bed=0xbdad82;
        Glass(x,y,w,h,14,HudGraphite,216,HudWhite,35);
        Txt("ПРОВОДКА",x+13,y+15,12,Ice,false,1,150);
        Txt(retrieveReeling?retrieveFast?"Быстро":"Медленно":"Без подмотки",x+172,y+15,12,
            retrieveReeling?HudLime:Ice,false,0,100);
        Txt(retrieveLabels[(int)retrieveStyle],x+13,y+39,19,HudWhite,false,1,w-25);
        var last=retrieveCount==0?new RetrievePoint(lureDepth,LakeDepth(px,py)):RetrieveAt(retrieveCount-1);
        double range=Math.Max(.25,last.Bottom);
        for(int i=0;i<retrieveCount;i++)range=Math.Max(range,RetrieveAt(i).Bottom);
        Glass(cx,cy,cw,ch,6,0x0d2937,225);
        for(int row=0;row<3;row++)Box(cx+4,cy+4+row*(ch-8)/2,cw-8,1,0x548092,104);
        const float pad=4;
        float px0=0,pb0=0,pd0=0;
        for(int i=0;i<retrieveCount;i++){
            var p=RetrieveAt(i);
            float xx=cx+pad+(cw-2*pad)*(i+RetrieveSamples-retrieveCount)/(RetrieveSamples-1);
            float yb=cy+pad+(ch-2*pad)*(float)(p.Bottom/range);
            float yd=cy+pad+(ch-2*pad)*(float)(p.Depth/range);
            if(i>0){
                Line(px0,pb0,xx,yb,bed,1,166);
                Line(px0,pd0,xx,yd,water,1.9f);
            }
            if(i==retrieveCount-1){
                Oval(xx,yd,6,6,water,255,true);
            }
            px0=xx;pb0=yb;pd0=yd;
        }
        Txt(RetrieveZone(last.Depth,last.Bottom),x+13,y+151,14,water,false,1,165);
        Txt(N(last.Depth)+" / "+N(last.Bottom)+" м",x+176,y+151,14,HudWhite,false,0,98);
        Txt("Голубая — приманка   ·   песочная — дно",x+13,y+168,11,Ice,false,0,w-26);
    }
}
