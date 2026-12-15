using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Game {
    const int IceHoleViewX=610,IceHoleViewY=527;
    double viewReelAngle,viewReelSpeed,viewReelContact,viewReelTravel,viewSupport;
    double viewRingAge=4,viewLoad,viewBendSpring,viewBendVelocity,viewPull,viewFishYaw;
    Play lastScenicState=Play.Ready;
    void StepScenicReel(double dt){
        if(dt<=0)return;
        // Visual animation only; gameplay still owns loading, hook timing,
        // line tension and the actual amount of retrieved line.
        bool turns=held&&(state==Play.Wait||state==Play.Fight);
        double contactGoal=turns||viewReelSpeed>68?1:0;
        viewReelContact+=(contactGoal-viewReelContact)*(1-Math.Exp(-dt*(turns?17:11)));
        double target=turns?(ShiftHeld?605:394):0;
        target*=EaseView((viewReelContact-.45)/.43);
        viewReelSpeed+=(target-viewReelSpeed)*(1-Math.Exp(-dt*(turns?15:19)));
        if(viewReelSpeed>.3){
            viewReelTravel+=viewReelSpeed*dt;
            // Deliberately reverse the previous advancing screen phase.
            viewReelAngle=(360-viewReelTravel%360)%360;
        }

        if(state==Play.Charge){
            double nextAge=elapsed+dt;
            double ready=EaseView(nextAge/.24),visiblePower=1-Math.Abs((nextAge*1.03)%2-1);
            viewLoad+=(ready*(.27+.73*EaseView(visiblePower))-viewLoad)*(1-Math.Exp(-dt*13));
        }else if(state==Play.Air){
            if(lastScenicState!=Play.Air)viewRingAge=0;
        }else viewLoad+=(0-viewLoad)*(1-Math.Exp(-dt*12));
        if(state!=Play.Charge&&viewRingAge<4)viewRingAge+=dt;
        if(state==Play.Charge&&lastScenicState!=Play.Charge)viewRingAge=4;
        double supportGoal=!Winter&&(state==Play.Charge||state==Play.Air&&elapsed<.14)&&viewReelContact<.25?1:0;
        viewSupport+=(supportGoal-viewSupport)*(1-Math.Exp(-dt*(supportGoal>0?14:7.7)));
        double pullTarget=state==Play.Fight?Clamp(RunIntensity,0,1.2):0;
        viewPull+=(pullTarget-viewPull)*(1-Math.Exp(-dt*12));
        if(state==Play.Fight){
            double facing=(sideVelocity>7||Math.Abs(sideVelocity)<=7&&fishDir>0)?Math.PI:0;
            if(lastScenicState!=Play.Fight)viewFishYaw=facing;
            else viewFishYaw+=(facing-viewFishYaw)*(1-Math.Exp(-dt*8.6));
        }
        // A critically controlled damped spring, substepped because the
        // same motion must look stable at both high and low frame rates.
        double load=state==Play.Fight?Clamp(rodFlex,0,1.12):UsesFloat?0:TakeForce;
        if(CloseIce)load+=.11+Math.Max(0,handLift)*.13;
        int n=Math.Max(1,(int)Math.Ceiling(dt*144));double h=Math.Min(.023,dt/n);
        for(int i=0;i<n;i++){
            viewBendVelocity+=((load-viewBendSpring)*155-viewBendVelocity*20)*h;
            viewBendSpring+=viewBendVelocity*h;
        }
        lastScenicState=state;
    }
    struct WristPose {
        public float X,Y,Angle;
        public WristPose(float x,float y,float angle){X=x;Y=y;Angle=angle;}
    }
    static double EaseView(double t){
        t=Clamp(t,0,1);return t*t*(3-2*t);
    }
    WristPose ScenicWrist(bool onIce,bool fighting){
        double x=onIce?374:982,y=onIce?506:514;
        double horizontal=Clamp((handX-640)/640,-1,1);
        double vertical=Clamp((390-handY)/390,-1,1);
        x+=horizontal*(onIce?71:55);
        y-=vertical*(onIce?41:34);
        double angle=(onIce?-43:-130)+horizontal*(onIce?6:18)-vertical*13*(onIce?1:-1);
        double breathe=Math.Sin(clock*2.35);
        y+=breathe*(onIce?1.4:2.1);
        angle+=Math.Sin(clock*1.45)*(onIce?.7:1.2);
        if(!onIce){
            double t=state==Play.Air?Clamp(elapsed/(lowCast?.38:.60),0,1):
                state==Play.Charge?0:Clamp(viewRingAge/(lowCast?.38:.60),0,1);
            double load=viewLoad*(1-EaseView(t/.35));
            double forward=EaseView(t/.23)*(1-EaseView((t-.28)/.76));
            double recoil=CastTipRebound();
            x+=load*46-forward*56;
            y+=-load*35-forward*35+recoil*4;
            angle+=load*(lowCast?17:34)-forward*(lowCast?12:21)+recoil*5;
        }
        if(twitched<.46){
            double strike=Math.Pow(Math.Sin(Math.PI*Clamp(twitched/.46,0,1)),.92);
            y-=strike*(onIce?32:38);
            angle+=strike*(onIce?-15:18);
        }
        if(fighting){
            double hook=EaseView(elapsed/.19);
            x+=Clamp(sideVelocity*.035,-27,27)*hook;
            y-=hook*(18+22*Clamp(rodFlex,0,1)-12*viewPull);
            angle+=hook*(onIce?-11:13)-viewPull*(onIce?-4:7);
        }
        if(viewReelSpeed>4){
            double phase=viewReelAngle*Math.PI/180;
            double amount=Clamp(viewReelSpeed/320,0,1);
            x+=Math.Sin(phase)*2.1*amount;
            y+=Math.Cos(phase)*2.4*amount;
            angle+=Math.Sin(phase)*1.15*amount;
        }
        return new WristPose((float)x,(float)y,(float)angle);
    }
    double CastTipRebound(){
        if(viewRingAge>.79||state==Play.Charge||Winter)return 0;
        double t=Math.Max(0,viewRingAge-.075);
        return Math.Sin(t*24)*Math.Exp(-t*7.7)*EaseView(t/.08)*(lowCast?.56:1);
    }
}
