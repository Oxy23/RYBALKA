using System;

partial class Game {
    // All speeds are metres per second except lateral current (map units/s).
    // Updated only on an active spinning, jigging or pilker rig.
    double castLength,lureVelocity,lureSweep,lureSwing,lurePickup,lureVibration,lureWash,lureFallTime;
    double kickOrigin,kickUntil;
    bool kickReported,kickBedReported;
    int followingFish=-1;
    double followerGap,followerZ,followerAge,followerPatience;
    double retrieveDistanceAtHook;
    double CastWaterMetres(double x,double y){
        return Clamp(Distance(640,LandingY,x,y)*.079,6,46);
    }
    void ResetOpenWaterMotion(){
        retrieveDistanceAtHook=0;
        followingFish=-1;
        lureVelocity=lureSweep=lureSwing=lurePickup=lureVibration=lureWash=lureFallTime=0;
        kickUntil=-1;kickReported=kickBedReported=false;
        if(!UsesRetrieveReadout)return;
        castLength=method==9?Math.Max(2,LakeDepth(castX,castY)):CastWaterMetres(castX,castY);
        lureDepth=SurfacePlug?.09:Math.Min(.32,LakeDepth(px,py));
    }
    void KickOpenLure(){
        kickOrigin=lureDepth;
        kickUntil=clock+.40;
        kickReported=kickBedReported=false;
        if(SurfacePlug){
            lureVibration=Math.Max(lureVibration,1.22);
            MarkRetrieveLift(kickOrigin);
            return;
        }
        double impulse=method==2?2.45:3.85;
        lureVelocity=Math.Max(-4.65,Math.Min(0,lureVelocity)*.30-impulse);
        lureSwing+=sidePull*(method==2?28:12);
        lureVibration=Math.Max(lureVibration,method==2?.91:1.04);
    }
    double StepOpenWaterMotion(double dt){
        while(dt>1e-8){
            double h=Math.Min(dt,.01666667);dt-=h;
            StepOpenWaterMotionSmall(h);
        }
        if(!SurfacePlug&&clock<=kickUntil){
            double lift=kickOrigin-lureDepth;
            if((!kickReported&&lift>=.031)||(!kickBedReported&&lift>=.15)){
                MarkRetrieveLift(kickOrigin);
                kickReported=true;
                kickBedReported|=lift>=.15;
            }
        }
        return OpenLureAppeal();
    }
    void StepOpenWaterMotionSmall(double dt){
        string pattern=BaitClass(bait);
        double speed=(held?(method==9?1.68:1.87):0)*(1+ReelBoost)*ReelPace;
        lurePickup+=(speed-lurePickup)*(1-Math.Exp(-dt*(held?9:15)));
        if(method!=9)lineLeft=Math.Max(0,lineLeft-lurePickup*dt/castLength);
        double localFlow=CurrentSpeed;
        double drift=localFlow*(method==9?.27:.57)+(lureDepth<.7?wind*.29:0);
        lureWash=Clamp(lureWash+drift*dt,-167,167);
        lureSwing+=(sidePull*(method==2?32:9)*lurePickup-lureSwing*5.4)*dt;
        lureSweep=Clamp(lureSweep+(lureSwing-lureSweep*2.7)*dt,-26,26);
        double radius=method==9?1:lineLeft;
        px=640+(castX-640+lureWash+lureSweep)*radius;
        py=LandingY+(castY-LandingY)*radius;
        SnapToWater(ref px,ref py);
        double bottom=LakeDepth(px,py);
        double waterSpeed=Math.Abs(localFlow)*.048;
        double againstLine=lurePickup+waterSpeed;
        double lift=Clamp(raiseSpeed*.0025,-.35,1.80);
        if(SurfacePlug){
            lureVelocity=0;
            lureDepth=Clamp(lureDepth+(.09-lureDepth)*(1-Math.Exp(-dt*12)),0,bottom);
        }else{
            double sink=(method==9?1.22:method==3?.94:1.03)*BaitSinkModifier(bait);
            double pull=(method==2?.80:method==9?1.65:.46)*lurePickup;
            if(pattern=="Воблеры"&&method==2){
                // The lip dives with forward flow; a floating body rises on slack.
                double swimmingDepth=.75+Math.Min(1.95,BaitWeight(bait)*.072)*Clamp(againstLine*.72,0,1);
                sink=held?Clamp((swimmingDepth-lureDepth)*1.12,-1.15,1.35):-.46;
                pull=0;
            }
            if(pattern=="Спиннербейты")pull*=1.24;
            if(pattern=="Вибы")pull*=.87;
            double target=Clamp(sink-pull-lift,-3.6,4.2);
            lureVelocity+=(target-lureVelocity)*(1-Math.Exp(-dt*(lureVelocity<target?3.7:7.8)));
            lureDepth+=lureVelocity*dt;
            double top=Math.Min(.07,bottom);
            if(lureDepth<=top){lureDepth=top;lureVelocity=Math.Max(0,lureVelocity);}
            if(lureDepth>=bottom){lureDepth=bottom;lureVelocity=Math.Min(0,lureVelocity);}
        }
        if(method==9){
            double paid=lureDepth/Math.Max(1,bottom);
            // The pilker sinks on free line; winding lifts it vertically.
            lineLeft=held&&lureDepth<=.095?0:Math.Max(.02,paid);
        }
        bool offBed=bottom-lureDepth>.07;
        lureFallTime=offBed&&lureVelocity>.12?Math.Min(3,lureFallTime+dt):0;
        double working=Clamp(againstLine*.49,0,1.2);
        if(pattern=="Вертушки"||pattern=="Спиннербейты")working=Clamp((againstLine-.52)*.85,0,1.25);
        if(pattern=="Попперы")working=0;
        if(method==3||method==9)working*=.43;
        if(!offBed&&!SurfacePlug)working*=.21;
        lureVibration+=(working-lureVibration)*(1-Math.Exp(-dt*(working>lureVibration?7:2.55)));
    }
    double OpenLureAppeal(){
        string pattern=BaitClass(bait);
        double gap=LakeDepth(px,py)-lureDepth;
        double falling=lureFallTime>.085&&lureFallTime<2.1?1:0;
        double twitch=Clamp(1-actionAge/1.3,0,1);
        double movement=Clamp(lureVibration,0,1.24);
        if(SurfacePlug)return .11+1.12*twitch+.21*movement;
        if(pattern=="Вертушки"||pattern=="Спиннербейты")
            return .09+movement*.92+(falling*.15+twitch*.14);
        if(pattern=="Воблеры")return .19+movement*.61+twitch*.64;
        if(method==3||method==9||pattern=="Силикон"||pattern=="Пилькеры"){
            double byBottom=1-Math.Min(.65,Math.Abs(gap-.43)*.145);
            return (.14+falling*.67+twitch*.70+movement*.30)*byBottom;
        }
        return .15+movement*.62+falling*.33+twitch*.41;
    }
    void StartOpenFollow(int fish){
        followingFish=fish;
        followerAge=0;
        followerGap=.83+rand.NextDouble()*.66;
        followerZ=Clamp(lureDepth+(Sea?.62:.44),.07,LakeDepth(px,py));
        followerPatience=2.6+rand.NextDouble()*1.45;
    }
    void StepOpenFollow(double dt,double appeal){
        followerAge+=dt;
        double now=lureDepth;
        double attraction=.82+Math.Min(1.15,appeal)*.93;
        char family=group[followingFish];
        if(family=='f'||family=='i'||family=='o')attraction+=.34;
        if(family=='g'||family=='m'||family=='w')attraction-=.13;
        // A lure moving away must actually be caught up with. The fish can
        // close the horizontal gap but still miss a fast vertical snap.
        double opening=lurePickup*.66+Math.Abs(lureSweep)*.012;
        followerGap=Clamp(followerGap+dt*(opening-attraction),.035,4.2);
        followerZ+=Clamp(now-followerZ,-dt*attraction*.82,dt*attraction*.82);
        if(followerAge>=.32&&followerGap<=.24&&Math.Abs(followerZ-now)<=.23&&
            appeal>=.19&&lureVelocity> -2.05){
            species=followingFish;followingFish=-1;
            double remaining=method==9?0:castLength*lineLeft;
            retrieveDistanceAtHook=Math.Max(2,Math.Sqrt(remaining*remaining+now*now));
            Take(1.75);
        }else if(followerAge>followerPatience||followerGap>=3.9){
            followingFish=-1;
            DelayBiteWatch(1.8,2.1);
        }
    }
}
