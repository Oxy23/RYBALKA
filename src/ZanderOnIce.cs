using System;

partial class Game {
    const int ZanderFishId=6;
    bool BalanceZander {get{return Balance&&species==ZanderFishId;}}
    double zanderHoverAge,zanderHoverZ,zanderHoverX,zanderAnchor,ZanderHigh;
    double zanderStepWindow,zanderNearAge,zanderShock,zanderReturnMotion;
    bool zanderHover,zanderSawLure,zanderMayReturn,zanderReturned;
    int zanderHit; // 0 pause, 1 chase, 2 controlled fall

    void ResetZanderPresentation(){
        zanderHover=zanderSawLure=zanderMayReturn=zanderReturned=false;
        zanderHoverAge=zanderHoverZ=zanderHoverX=zanderAnchor=zanderStepWindow=zanderNearAge=zanderShock=zanderReturnMotion=0;
        ZanderHigh=lureDepth;
        zanderHit=0;
    }

    // Zander can inspect the lure without closing the last few centimetres.
    // Water-relative height is used for the movement, not the slant range shown on the screen.
    bool ZanderApproachControl(double dt,double gap,double glideUp,double speed,ref double targetZ,ref double targetX){
        zanderStepWindow=Math.Max(0,zanderStepWindow-dt);
        if(gap<.46)
            zanderShock=Math.Max(0,zanderShock-dt*.72)+dt*Math.Max(0,controlSpeed-1.08)*2.1;
        else zanderShock=Math.Max(0,zanderShock-dt*1.14);
        if(zanderShock>.63){
            fright=Math.Max(fright,.96);
            LeaveBalanceEcho();return false;
        }
        if(echoStage!=2)return true;
        zanderNearAge+=dt;
        if(!zanderSawLure){
            zanderSawLure=true;
            zanderHover=temper>=.29&&zanderStepWindow<=0;
            zanderHoverX=fishAcross;zanderHoverZ=fishDepth;
            zanderAnchor=ZanderHigh=lureDepth;
            zanderHoverAge=0;
        }
        // Slow step up, or a small settling drop after a lift. A free fall cannot trigger this.
        if(speed<.76&&lureDepth<ZanderHigh)ZanderHigh=lureDepth;
        if(!zanderHover)return true;
        zanderHoverAge+=dt;
        double lift=zanderAnchor-lureDepth;
        bool step=lift>=.12&&lift<=.36&&glideUp>.26;
        bool dip=ZanderHigh<zanderAnchor-.065&&lureDepth>ZanderHigh+.035&&lureDepth<ZanderHigh+.16
            &&vSpeed>.04&&vSpeed<.40&&controlSpeed<.5&&temper<.58;
        if(zanderHoverAge>.38&&zanderHoverAge<4.4&&(step||dip)&&fright<.58){
            zanderHover=false;
            zanderStepWindow=2.8;
            balanceSpent=Math.Max(0,balanceSpent-.35);
            return true;
        }
        if(zanderHoverAge>4.65||lift>.59){
            LeaveBalanceEcho();return false;
        }
        // Fish can visibly hang while the lure is moved; it does not mirror every twitch.
        targetZ=zanderHoverZ;targetX=zanderHoverX;
        return true;
    }

    double ZanderStrikeFactor(double gap,double glideUp,double speed,bool pause,bool close){
        zanderHit=0;
        if(echoStage!=2||fright>.62||zanderNearAge<.29||gap>.305||controlSpeed>.61||speed>.59)return 0;
        bool drop=ZanderHigh<zanderAnchor-.065&&lureDepth>ZanderHigh+.033&&lureDepth<ZanderHigh+.185
            &&vSpeed>.055&&vSpeed<.43&&lureDepth-fishDepth<.095;
        // The temperaments overlap: some fish take at rest, some chase an escaping
        // lure, and some hit as it settles. A player's move only creates a window.
        if(drop){
            zanderHit=2;
            return temper<.32?.72:temper<.67?1.95:.66;
        }
        if(close&&glideUp>.33&&!zanderHover){
            zanderHit=1;
            return (zanderStepWindow>0?1.34:.88)*(temper>.46?1.35:.94);
        }
        if(close&&pause){
            double look=zanderHoverAge>.42&&zanderHoverAge<3.1?1.14:1;
            return look*(temper<.39?1.48:temper<.70?.62:.35);
        }
        return 0;
    }

    bool ZanderReturn(double dt){
        if(!zanderMayReturn)return false;
        // A reluctant fish briefly remains below the lure. It gets at most one
        // second pass, with the original strike roll and without a new encounter.
        double nearBottom=Math.Max(.13,balanceHome-.04);
        SwimBalance(dt,nearBottom,balanceSide*.64,.20);
        if(echoAge>6.25){zanderMayReturn=false;return false;}
        if(echoAge>1.75&&echoAge<5.7&&Math.Abs(fishDepth-nearBottom)<.36
            &&vSpeed<-.05&&vSpeed>-.40&&controlSpeed<.62&&lureDepth>fishDepth-1.4)
            zanderReturnMotion+=dt*(-vSpeed);
        else zanderReturnMotion=Math.Max(0,zanderReturnMotion-dt*.032);
        if(zanderReturnMotion>.067){
            zanderReturned=true;zanderMayReturn=false;
            zanderSawLure=zanderHover=false;zanderHoverAge=zanderNearAge=0;zanderStepWindow=1.2;
            zanderShock=fright=0;balanceLag=lureDepth;balanceSpent=Math.Min(balanceSpent,balanceBudget*.53);
            balanceStrike*=.20;echoAge=0;echoStage=1;
        }
        return true;
    }
}
