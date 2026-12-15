using System;
using System.IO;
using System.Linq;
partial class Game {
    Random runRandom;
    static readonly double[] maxBrake={2,2.9,4,5.4,7.5,10,13,17,23,33};
    readonly int[] dial=new int[ShopLimit(7)];
    bool dialsChanged;
    // Keep reel adjustments separate so a previous build can still open the main profile.
    void ReadDials(){
        try{
            string file=savePath+".reels";
            if(!File.Exists(file))return;
            int[] saved=File.ReadAllText(file).Split(new[]{' '}).Select(int.Parse).ToArray();
            if(saved.Length>=10&&saved.Length<=dial.Length&&saved.All(n=>n>=0&&n<=30))saved.CopyTo(dial,0);
        }catch(Exception){Tell("Настройки катушек сброшены");}
    }
    void WriteDials(){
        if(!dialsChanged)return;
        try{
            File.WriteAllText(savePath+".reels",string.Join(" ",dial));
            dialsChanged=false;
        }catch(IOException){Tell("Не удалось сохранить фрикцион");}
        catch(UnauthorizedAccessException){Tell("Не удалось сохранить фрикцион");}
    }
    int Reel {get{return equipped[7];}}
    int DragSetting(int reel){
        if(dial[reel]!=0)return dial[reel];
        return (int)Clamp(Math.Floor(29*.68*RigRating(RodSlot)/ReelBrake(reel)),1,19);
    }
    double DragLimit(int reel){
        int n=DragSetting(reel);
        return n==30?double.PositiveInfinity:ReelBrake(reel)*n/29;
    }
    string DragLabel(int reel){return DragSetting(reel)==30?"Блокировка":DragLimit(reel).ToString("0.00")+" кгс";}
    void AdjustDrag(int step){
        if(menu||paused||overlay!=0||state==Play.Result)return;
        dialsChanged=true;
        dial[Reel]=(int)Clamp(DragSetting(Reel)+step,1,30);
    }

    // Force in kgf, lengths in metres, lateral displacement in view coordinates.
    double lineForce,reelSpeed,runDuration,runForce,runAngle,sideVelocity,offsetX,offsetY,spoolSpeed,stroke,rodFlex,strikeImpulse,clickTime;
    double reserve,rigLimit,rodLimit,loadRatio,mass,aggression,endurance;
    double catchPeakForce,rodJolt;
    double hookGrip,hookWear,fishCruise,fishDive,fishStaying;
    bool brakeSlipping;
    string fightCue;
    double lastFightCue;
    void TuneFightSpecies(){
        char family=group[species];
        // Pike and salmonids make wide fast runs, bottom-oriented fish dig
        // down, and coarse fish tire steadily with fewer lateral sweeps.
        fishCruise=family=='f'||family=='i'||family=='o'||family=='p'||family=='x'?1.24:
                   "dgjmquvw".IndexOf(family)>=0?.81:.97;
        fishDive="gjmquvw".IndexOf(family)>=0?1.25:.72;
        fishStaying="hjkmquvw".IndexOf(family)>=0?1.12:family=='e'?.90:1;
    }
    double ProfileCatchPeak(){return catchPeakForce;}
    double RunIntensity {get{return surge<=0?0:Math.Sin(Math.PI*Math.Pow(1-surge/runDuration,.68))*runForce;}}
    void StartFight(double initialHook=1){
        if(runRandom==null)runRandom=test?new Random(4217):new Random();
        state=Play.Fight; notice=0; elapsed=loose=surge=0; stamina=1;
        startDistance=distance=Winter?Math.Max(1.2,lureDepth):
            UsesRetrieveReadout&&retrieveDistanceAtHook>0?retrieveDistanceAtHook:CastWaterMetres(px,py);
        hookGrip=Clamp(initialHook,.58,1);
        hookWear=0;brakeSlipping=false;fightCue="";lastFightCue=-10;
        TuneFightSpecies();
        reserve=ReelEscapeReserve(startDistance);
        rigLimit=RigRating(RodSlot);rodLimit=Rating(RodSlot,RodTier);
        loadRatio=GearPressure(grams);
        mass=grams*.001;
        CatchRank rank=Rank(species,grams);
        aggression=(Predator(species)?1.16:.92)*(rank==CatchRank.Blue?1.19:rank==CatchRank.Trophy?1.09:1);
        endurance=(rank==CatchRank.Blue?1.45:rank==CatchRank.Trophy?1.22:1)*fishStaying;
        fishX=Winter?610:px;fishY=Winter?481:py;
        turnIn=.65+runRandom.NextDouble()*.65;fishDir=runRandom.Next(2)==0?-1:1;
        offsetX=offsetY=sideVelocity=spoolSpeed=reelSpeed=stroke=strikeImpulse=clickTime=rodJolt=0;
        lineForce=Math.Min(.33*rigLimit,Math.Min(DragLimit(Reel),.16+mass*.24));
        tension=lineForce/rigLimit;rodFlex=FlexTarget();catchPeakForce=lineForce;
    }
    double ReelEscapeReserve(double castDistance){
        double ordinary=(Winter?21:48)+GearTier(7,Reel)*3;
        int line=FittedLineId(RodSlot,RodTier);
        int metres=line==equipped[LineSlot]?FittedLineMeters(RodSlot,RodTier):0;
        return metres>0?Math.Min(ordinary,Math.Max(1,metres-castDistance)):ordinary;
    }
    double FlexTarget(){
        return Clamp(Math.Sqrt(lineForce/rodLimit)*(.72+.44*mass/(mass+rodLimit)),0,1.12);
    }
    void Fight(double dt){
        // Integrate in short steps to keep sudden changes in spool speed stable.
        while(dt>0&&state==Play.Fight){
            double step=Math.Min(dt,.0125);dt-=step;
            FightStep(step);
        }
    }
    void FightStep(double dt){
        turnIn-=dt;surge=Math.Max(0,surge-dt);
        if(turnIn<=0){
            // Below the ice sideways space is smaller; a fish still turns,
            // but in open water steering can influence which way it bolts.
            fishDir=-fishDir;
            if(!Winter&&Math.Abs(sidePull)>.72&&runRandom.NextDouble()<.35)
                fishDir=sidePull>0?-1:1;
            runDuration=surge=.58+runRandom.NextDouble()*.54+stamina*.28;
            runForce=(.76+.55*runRandom.NextDouble())*aggression;
            runAngle=(runRandom.NextDouble()*1.64-.48)*fishDive;
            turnIn=runDuration+(.68+runRandom.NextDouble()*1.6)/aggression;
            if(stamina>.16)Sound(1);
        }
        double burst=RunIntensity*stamina;
        double reach=Clamp(distance/Math.Max(1,startDistance),0,1);
        double speed=(.22+stamina*.78)*(1+burst*2.35)*fishCruise;
        double cross=Clamp(sidePull*fishDir,-1,1);
        double targetV=(fishDir*speed+sidePull*.63)*(Winter?46:94);
        sideVelocity+=(targetV-sideVelocity)*(1-Math.Exp(-dt*5.2));
        double span=(Winter?119:265)*Math.Sqrt(reach);
        offsetX=Clamp(offsetX+dt*(sideVelocity-offsetX*.79),-span,span);
        offsetY+=(Math.Sin(elapsed*3.1)*12*stamina-42*burst*runAngle-offsetY)*dt*3;
        if(!Winter){
            fishX=640+(px-640)*reach+offsetX;
            fishY=LandingY+(py-LandingY)*reach+offsetY*Math.Sqrt(reach)-Math.Max(0,distance-startDistance)*3;
            SnapToWater(ref fishX,ref fishY);
        }else{
            fishX=610+offsetX;fishY=481+offsetY*.48;
        }

        // Movement with the run yields line. Counter-steering shortens the run at higher load.
        double motion=Clamp((raiseSpeed-.76*sideSpeed*fishDir)/950,-1.45,1.45);
        stroke+=(motion-stroke)*(1-Math.Exp(-dt*13));
        strikeImpulse*=Math.Exp(-dt*7);
        double hand=Clamp((368-handY)/365,-1,1);
        double resistance=.14+mass*.33*aggression;
        double pull=(Math.Min(.12,resistance*.045)+resistance*(.76*stamina+burst*(1.15+.34*runAngle)))*(1+.1*hand-.17*cross);
        // An abrupt sweep stores energy in the bent blank. It briefly
        // raises peak load even after the player stops moving the mouse.
        double jerk=Clamp((Math.Abs(raiseSpeed)+.37*Math.Abs(sideSpeed)-510)/1050,0,1.26);
        rodJolt+=(jerk-rodJolt)*(1-Math.Exp(-dt*(jerk>rodJolt?13:4.7)));
        double leverage=(.31+Math.Min(rigLimit,resistance)*.6)*(stroke+.15*hand+strikeImpulse);
        leverage+=Math.Min(rigLimit,resistance)*.25*rodJolt*(.63+.48*burst);
        double winding=held?(.14+Math.Min(rigLimit,resistance)*.27)*(1+.18*(ReelPace-1)):0;
        double demand=Math.Max(0,pull+leverage+winding);
        double brake=DragLimit(Reel);
        // Static friction starts the spool; kinetic friction is a little
        // lower. Spool inertia filters spikes without exceeding max drag.
        brakeSlipping=brakeSlipping?demand>brake*.87:demand>brake;
        double force=Math.Min(brakeSlipping?brake*.94:brake,demand);
        lineForce+=(force-lineForce)*(1-Math.Exp(-dt*(13+2*GearTier(6,equipped[6]))));
        lineForce=Math.Min(lineForce,brake);
        catchPeakForce=Math.Max(catchPeakForce,lineForce);
        tension=lineForce/rigLimit;
        rodFlex+=(FlexTarget()-rodFlex)*(1-Math.Exp(-dt*12));
        if(tension>=1){Miss(BreakMessage());return;}

        double slip=brakeSlipping?Math.Max(0,pull+leverage-brake*.96):0;
        double paid=slip>0?(.85+1.9*stamina+burst*2.35)*(Winter?.81:.91+(.09*fishCruise))*slip/(slip+brake):0;
        spoolSpeed+=(paid-spoolSpeed)*(1-Math.Exp(-dt*(paid>spoolSpeed?20:13)));
        if(spoolSpeed<.002)spoolSpeed=0;
        clickTime-=dt;
        if(spoolSpeed>.08&&clickTime<=0){Sound(6);clickTime=.035+.155/(1+spoolSpeed*1.8);}
        double grip=Clamp(lineForce/resistance,0,1.15);
        double recovery=held?Clamp((brake-pull-leverage)/Math.Max(.14,winding),0,1):0;
        recovery*=Clamp(1-spoolSpeed*.39,0,1);
        recovery*=Clamp(1-.24*rodJolt-.082*burst,.53,1);
        double fatigue=(.044+.121*grip+.029*burst+.058*recovery+.035*Math.Max(0,-cross))*
                       (.16+.84*Clamp(grip*2,0,1))*(1+GearTier(RodSlot,RodTier)*.025)/(1+.21*Math.Sqrt(mass));
        // Yield on a fast run; this is not the same as leaving slack.
        double rest=grip<.25&&stamina>.30?.010*(1-grip*4):0;
        stamina=Clamp(stamina+dt*(rest-.96*fatigue/endurance),0,1);
        reelSpeed=recovery*(Winter?2.45:5.8)*(1+ReelBoost)*ReelPace*(1-.55*stamina)/(1+.25*loadRatio);
        // Lifting moves a taut fish toward the angler. Dropping the tip
        // without gathering line can momentarily unload the hook.
        double pump=Math.Max(0,stroke)*grip*(Winter?.9:2.4)*Clamp(1-burst*.25,.44,1);
        distance=Math.Max(Math.Max(0,stamina-.27)*(Winter?1.7:4.7),distance+(spoolSpeed-reelSpeed-pump)*dt);
        if(distance>startDistance+reserve){Miss("Рыба вытянула всю леску со шпули.");return;}
        double slackLimit=Math.Min(.075,resistance*.3);
        loose=lineForce<slackLimit&&spoolSpeed<.04?loose+dt*(stroke<-.4?1.24:1):Math.Max(0,loose-dt*2);
        if(loose>1.40*hookGrip){Miss("Рыба сошла из-за слабины лески.");return;}
        // Don't toss a random loss roll. Repeated jerks at high tension can
        // work out a poorly seated hook; sustained smooth recovery cannot.
        if(hookGrip<.95&&tension>.68&&rodJolt>.19&&spoolSpeed<.09)
            hookWear+=dt*rodJolt*(tension-.60)*(1.12-hookGrip);
        else if(rodJolt<.18&&tension<.72)hookWear=Math.Max(0,hookWear-dt*.016);
        if(hookWear>.13+.29*hookGrip){Miss("Рыба сошла: слабая подсечка и резкие рывки.");return;}
        if(elapsed-lastFightCue>.24){
            fightCue=loose>.23?"Слабина · подмотайте":
                rodJolt>.35?"Не дёргайте удилище: скачок нагрузки":
                tension>.84?"Сбавьте нагрузку · ослабьте фрикцион":
                spoolSpeed>.16?"Фрикцион отдаёт леску · не форсируйте":
                elapsed<3&&hookGrip<.79?"Поздняя подсечка · держите леску натянутой":"";
            lastFightCue=elapsed;
        }
        if(distance<.08&&stamina<.27)Land();
    }
}
