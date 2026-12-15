using System;

partial class Game {
    // Echo phases for balance jigs: 0 empty, 4 look at the bottom, 1 rise,
    // 2 follow, 3 disengage. The screen only paints acoustic returns.
    const double IceStrikeDrive=1.27;
    double balanceHome, balanceSide, balanceLag, balanceVz, balanceVx;
    double balanceBudget, balanceSpent, balanceInterest, balanceStrike, balanceRoll, balanceReact, balanceClimb;

    void StartBalanceEcho(int target) {
        species=target;
        visits++;echoStage=4;echoAge=fright=0;
        balanceHome=Math.Max(.15,baseDepth-.12-rand.NextDouble()*.16);
        double radius=.13+balanceHome*.172;
        balanceSide=(rand.Next(2)==0?-1:1)*radius*(.54+rand.NextDouble()*.36);
        fishDepth=balanceHome;fishAcross=balanceSide;
        balanceLag=lureDepth;balanceVz=balanceVx=0;
        drift=.16+rand.NextDouble()*.16;
        temper=rand.NextDouble();
        balanceReact=.55+rand.NextDouble()*1.25;
        balanceClimb=.19+1.25*(1-temper)*(1-temper)+rand.NextDouble()*.24;
        balanceBudget=1.5+rand.NextDouble()*3.8;
        balanceInterest=balanceSpent=balanceStrike=0;
        balanceRoll=.12-Math.Log(Math.Max(1e-10,1-rand.NextDouble()));
        if(BalanceZander)ResetZanderPresentation();
    }

    void LeaveBalanceEcho() {
        echoStage=3;echoAge=0;refusals++;
        zanderMayReturn=BalanceZander&&!zanderReturned&&zanderSawLure&&fright<.43&&temper>.25&&temper<.79;
        zanderReturnMotion=0;
    }

    void SwimBalance(double dt,double targetZ,double targetX,double topSpeed) {
        double demandZ=Clamp((targetZ-fishDepth)*1.7,-topSpeed,.36);
        double demandX=Clamp((targetX-fishAcross)*1.3,-.24,.24);
        double response=1-Math.Exp(-dt*3.2);
        balanceVz+=(demandZ-balanceVz)*response;
        balanceVx+=(demandX-balanceVx)*response;
        fishDepth=Clamp(fishDepth+balanceVz*dt,.09,baseDepth-.028);
        fishAcross+=balanceVx*dt;
    }

    void ReactToBalance(double dt,double speed) {
        echoAge+=dt;
        if(echoStage==0){
            // Preserve the rare-encounter gate and its original settling period.
            if(!WinterMetalEncounter(dt))return;
            int target=Choose(px,py,bait,lureDepth,false);
            if(target<0)DelayBiteWatch(5,5);else{StartBalanceEcho(target);SelectBottomApproach();}
            return;
        }
        if(echoStage==3){
            if(BalanceZander&&ZanderReturn(dt))return;
            double radius=.13+balanceHome*.172;
            SwimBalance(dt,balanceHome+.06,Math.Sign(balanceSide)*Math.Max(1.1,radius*1.55),.18);
            if((echoAge>1.3&&Math.Abs(fishDepth-balanceHome)<.10&&EchoGain(fishAcross,fishDepth)<.11)||echoAge>16){
                echoStage=0;fishDepth=-1;echoAge=0;DelayBiteWatch(8,6.5);
            }
            return;
        }

        bool cautious=species==6||species==96,pike=species==5||species==101;
        double pace=drift*(cautious?.88:pike?1.13:1);
        double gap=Distance(fishAcross,fishDepth,across,lureDepth);
        double glideUp=Clamp((-vSpeed-.025)/.07,0,1)*Clamp((.53+vSpeed)/.22,0,1);
        double burst=Math.Max(Math.Max(0,controlSpeed-1.10),Math.Max(0,speed-.88)*.85);
        if(gap<1.10)fright=Clamp(fright+dt*(burst*(cautious?2.45:1.9)-.095),0,1.4);
        double signalGood=Clamp(signal,0,.8)*(1-Clamp(agitation*.75,0,.7));
        double looming=Math.Max(0,lureDepth-fishDepth-.06);
        balanceInterest=Clamp(balanceInterest+dt*(.58*signalGood+.40*glideUp-.09-.46*burst-.75*looming),0,1);
        balanceLag+=(lureDepth-balanceLag)*(1-Math.Exp(-dt*(cautious?1.32:1.75)));

        if(echoStage==4){
            // A mark can arrive horizontally, and stay in the bottom zone.
            SwimBalance(dt,balanceHome,balanceSide*.42,.10);
            if(echoAge>=balanceReact&&temper<.58+.32*balanceInterest&&fright<.71){
                echoStage=1;echoAge=0;
            }else if(echoAge>balanceReact+1.65||fright>.91)LeaveBalanceEcho();
            return;
        }

        double offset=echoStage==1?.15:cautious?.135:.105;
        double trail=Clamp(balanceLag+offset,.12,balanceHome);
        if(looming>.08)trail=Math.Max(trail,Math.Min(balanceHome,lureDepth+.08));
        double riseAllowance=balanceClimb+balanceInterest*.52;
        if(echoStage==1&&gap>.38&&balanceHome-fishDepth>riseAllowance){
            LeaveBalanceEcho();return;
        }
        double targetX=across*(echoStage==1?.52:.87);
        if(BalanceZander&&!ZanderApproachControl(dt,gap,glideUp,speed,ref trail,ref targetX))return;
        // A committed fish closes the last few centimetres itself before taking.
        // Keep the movement bounded and do not pull it onto an erratic lure.
        bool closeForTake=echoStage==2&&gap<.36&&fright<.55&&burst<.12&&speed<.47
            &&balanceStrike>.54*balanceRoll&&(!BalanceZander||!zanderHover||rest>.42);
        if(closeForTake){
            trail=Math.Min(balanceHome,lureDepth+.034);
            targetX=across;
            pace=Math.Max(pace,.37);
        }
        SwimBalance(dt,trail,targetX,pace);
        if(echoStage==1&&gap<.36&&echoAge>.32){echoStage=2;echoAge=0;}

        double idlePenalty=rest>4.5?Math.Min(.62,(rest-4.5)*.11):0;
        balanceSpent+=dt*(.22+.24*temper+idlePenalty+.43*burst+.42*looming
            + (gap>.72?.21:0) - .19*glideUp - .11*balanceInterest);
        balanceSpent=Math.Max(0,balanceSpent);
        // Only a fish that has closed the gap can strike, on a pause or rising after the lure.
        bool pause=rest>.27&&rest<4.6;
        double reach=(cautious?.235:pike?.32:.27)+(glideUp>.32?.052:0);
        bool close=echoStage==2&&gap<reach&&looming<.10;
        double strike=BalanceZander?ZanderStrikeFactor(gap,glideUp,speed,pause,close)
            :close&&burst<.12&&speed<.47&&(pause||glideUp>.32)?pause?1:1.48:0;
        if(strike>0){
            double drive=(.13+.17*(1-temper)+.10*balanceInterest)*strike;
            // Make a viable close-range take more likely without more arrivals or a wider strike zone.
            balanceStrike+=dt*drive*IceStrikeDrive*Math.Max(.12,1-.80*fright);
        }else balanceStrike=Math.Max(0,balanceStrike-dt*.17);
        if(fright>.94||balanceSpent>balanceBudget||echoAge>16)LeaveBalanceEcho();
        else if(strike>0&&balanceStrike>balanceRoll)TryIceTake(1.85);
    }
}
