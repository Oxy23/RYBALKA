using System;
partial class Game {
    bool MetalIce {get{return Winter&&(method==7||method==11);}}
    bool Balance {get{return method==7;}}
    bool VibIce {get{return Winter&&Balance&&BaitClass(bait)=="Вибы";}}
    double across,hSpeed,vSpeed,phase,strokeSize,strokePeak,strokeIdle,kickAge;
    double tipY,tipX,course,rest,agitation,signal,controlSpeed,fishAcross,closeTime;
    double vibPulse;
    double[] returnLog=new double[145],fishPower=new double[145];
    bool descending,showStroke=true;
    int LureGrade {get{return equipped[Balance?9:10];}}
    // Legacy bait IDs represent the equipped shop jig. Explicit catalogue
    // selections are complete lures, not an extra weight on that jig.
    double SelectedIceMass {
        get{return MetalIce&&bait!=(Balance?8:7)&&BaitIsArtificial(bait)?BaitWeight(bait):0;}
    }
    double LureMass {
        get{
            double selectedMass=SelectedIceMass;
            return selectedMass>0?selectedMass:LureWeight(Balance?9:10,LureGrade);
        }
    }
    double SwingLength {get{return SelectedIceMass>0?1:LureSweep(Balance?9:10,LureGrade);}}
    void ResetMotion(){
        across=hSpeed=vSpeed=phase=strokeSize=strokePeak=rest=agitation=signal=controlSpeed=fishAcross=closeTime=vibPulse=0;
        strokeIdle=kickAge=3;course=1;tipY=0;tipX=sidePull;descending=true;
        twitched=1;
    }
    // The sonar measures range. The echo gets weaker near the beam edge.
    double EchoGain(double lateral,double z){
        double r=.13+z*.172;
        return Math.Exp(-1.25*lateral*lateral/(r*r));
    }
    void SampleEcho(double dt){
        echoTick+=dt;
        if(echoTick<.08)return;
        echoTick-=.08;
        int idx=logCount%145;
        lureLog[idx]=Math.Sqrt(lureDepth*lureDepth+across*across);
        returnLog[idx]=EchoGain(across,lureDepth);
        fishLog[idx]=fishDepth<0?-1:Math.Sqrt(fishDepth*fishDepth+fishAcross*fishAcross);
        fishPower[idx]=EchoGain(fishAcross,fishDepth);
        if(Balance)SampleBottomEcho(idx);
        logCount++;
    }
    void MoveMetal(double dt){
        // Integrate small time steps even on slower displays. Positive z points down.
        if(dt<=0)return;
        bool balance=Balance,vib=VibIce;
        double massRatio=Math.Sqrt(LureMass/(balance?14:9));
        double sweep=SwingLength;
        double vibRate=vib?1/Math.Pow(massRatio,.26):0;
        double kickDuration=vib?.36:.42,kickLift=vib?.19:.32;
        int n=Math.Max(1,(int)Math.Ceiling(dt*120));
        double dy=(handLift-tipY)/n,dx=(sidePull-tipX)/n;
        for(int i=0;i<n&&state==Play.Wait;i++){
            double h=dt/n;
            wetAge+=h;
            if(balance)StepBottomEcho(h);
            tipY+=dy;tipX+=dx;
            double ySpeed=dy/h,xSpeed=dx/h;
            if(kickAge<kickDuration){
                double a=Math.PI*kickAge/kickDuration;
                ySpeed+=kickLift*Math.Cos(a)*Math.PI/kickDuration;
            }
            double kick=kickAge<kickDuration?kickLift*Math.Sin(Math.PI*kickAge/kickDuration):0;
            kickAge+=h;
            double length=Clamp(depth-tipY-kick,.075,baseDepth-.02);
            if(descending){
                lureDepth=Math.Min(length,lureDepth+h*(vib?2.55:2.35)*massRatio);
                descending=lureDepth<length-.001;
                if(!descending)strokeIdle=3;
                SampleEcho(h);
                continue;
            }
            double up=Math.Max(0,ySpeed);
            double movement=Math.Sqrt(ySpeed*ySpeed+.11*xSpeed*xSpeed);
            controlSpeed+=(movement-controlSpeed)*(1-Math.Exp(-h*19));
            if(movement>.06){
                if(strokeIdle>.22){strokeSize=strokePeak=0;course=across>.06?-1:across<-.06?1:-course;}
                strokeIdle=0;
                strokeSize+=up*h;
                strokePeak=Math.Max(strokePeak,controlSpeed);
            }else strokeIdle+=h;

            // A taut line carries the lift. The lure keeps its momentum on release.
            double taut=Clamp(1+(lureDepth-length)/.085,0,1);
            double push=taut*up*Clamp(up/1.35,.04,1.7);
            double sideForce=push*course*(vib?1.25:balance?5.7:1.75)+xSpeed*taut*(vib?.56:balance?1.35:.54);
            double fall=(vib?.92:balance?.67:.83)*massRatio;
            double loose=Clamp((length-lureDepth)*18,0,1);
            if(vib){
                // Under tension its nose slices up in a tight vibration.
                // With slack it stops driving to either side and falls head first.
                double drive=taut*Clamp((up-.10)/.78,0,1);
                vibPulse+=(drive-vibPulse)*(1-Math.Exp(-h*(drive>vibPulse?24:13)));
                phase=(phase+h*vibRate*(29+21*Clamp(up,0,1.5)))%(2*Math.PI);
                sideForce+=vibPulse*Math.Sin(phase)*7.6;
            }else{
                phase+=h*(balance?4:14)*massRatio;
                if(!balance){
                    sideForce+=loose*6.8*Math.Sin(phase);
                    fall*=1+.31*loose*Math.Cos(phase*2);
                }
            }
            double centering=vib?13.5:balance?4.7:10.2;
            hSpeed+=h*(sideForce*sweep-centering*across-(vib?4.8:balance?1.86:3.05)*hSpeed);
            hSpeed=Clamp(hSpeed,-2.8,2.8);
            across+=h*hSpeed;
            double limit=Math.Min(length*.72,vib?.32:balance?1.38:.55);
            if(Math.Abs(across)>limit){across=Math.Sign(across)*limit;hSpeed*=-.23;}
            double maxZ=Math.Sqrt(Math.Max(.001,length*length-across*across));
            double gravity=5.1*massRatio;
            double resistance=vSpeed>=0?gravity*vSpeed*vSpeed/(fall*fall):vSpeed*2.4;
            double pull=Math.Max(0,(lureDepth-maxZ)*320+taut*(vSpeed+ySpeed)*13);
            vSpeed=Clamp(vSpeed+h*(gravity-resistance-pull),-3.8,1.9);
            lureDepth+=vSpeed*h;
            if(lureDepth>maxZ+.022){lureDepth=maxZ+.022;vSpeed=Math.Min(0,vSpeed);}
            if(lureDepth<.045){lureDepth=.045;vSpeed=Math.Max(0,vSpeed);}
            lureDepth=Math.Min(lureDepth,baseDepth-.016);

            double speed=Math.Sqrt(vSpeed*vSpeed+hSpeed*hSpeed);
            double calmLimit=vib?.21:balance?.24:.19;
            rest=speed<calmLimit&&controlSpeed<.18?rest+h:0;
            double flash=Math.Min(2.6,speed+.45*push);
            signal=Math.Max(signal*Math.Exp(-h*.91),flash);
            agitation=agitation*Math.Exp(-h*1.35)+h*Math.Max(0,controlSpeed-1.6);
            // Both ice-jig bodies use the same encounter and follow sequence.
            if(balance)ReactToBalance(h,speed);else ReactToMetal(h,speed);
            SampleEcho(h);
        }
    }
    void ReactToMetal(double dt,double speed){
        echoAge+=dt;
        if(echoStage==0){
            double attraction=.022+Math.Min(1.45,signal*1.37)/(1+agitation*1.9);
            if(Encounter(dt,attraction,.106)){
                int target=Choose(px,py,bait,lureDepth,false);
                if(target<0){DelayBiteWatch(5,5);return;}
                species=target;
                visits++;echoStage=1;echoAge=fright=closeTime=0;
                fishDepth=baseDepth-.03;fishAcross=0;
                drift=.39+rand.NextDouble()*.24;temper=rand.NextDouble();
                decide=Balance?.53+rand.NextDouble()*.67:.63+rand.NextDouble()*.84;
            }
            return;
        }
        if(echoStage==3){
            fishDepth=Math.Min(baseDepth,fishDepth+dt*.54);
            fishAcross*=Math.Exp(-dt*2);
            if(echoAge>3||fishDepth>=baseDepth){
                echoStage=0;fishDepth=-1;echoAge=0;DelayBiteWatch(9.5,7.5);
            }
            return;
        }
        bool cautious=species==6||species==96,pike=species==5||species==101;
        double chase=drift*(cautious?.88:pike?1.65:1.22);
        double v=lureDepth+.06-fishDepth,u=across-fishAcross;
        double gap=Math.Sqrt(v*v+u*u);
        double frac=Math.Min(1,dt*chase/Math.Max(.085,gap));
        fishAcross+=frac*u;fishDepth=Math.Min(baseDepth-.018,fishDepth+v*frac);
        double tolerance=cautious?1.13:pike?2.16:1.61;
        if(gap<.72)fright+=dt*(Math.Max(0,speed-tolerance)*1.8+Math.Max(0,controlSpeed-tolerance)*1.05);
        fright=Math.Max(0,fright-dt*.068);
        if(gap<.28&&echoStage==1){echoStage=2;echoAge=0;}
        bool goodPause=rest>(cautious?.37:.16)&&rest<4.6;
        bool flutter=!Balance&&vSpeed>.14&&vSpeed<1.05;
        bool attack=gap<(pike?.38:Balance?.29:.255)&&speed<(pike?1.38:flutter?.98:Balance?.64:.53);
        if(attack){
            closeTime+=dt*(goodPause?1.36:flutter?1.05:pike?.96:.63);
        }else closeTime=Math.Max(0,closeTime-dt*(Balance&&gap<.60?.43:.55));
        double chance=Clamp(.51+(goodPause?.18:0)+(flutter?.11:0)+(GearTier(Balance?9:10,LureGrade)*.009)-fright*.51-Math.Max(0,rest-5)*.09,.06,.86);
        if(fright>.91||echoAge>7.5||closeTime>decide){
            if(attack&&fright<=.91&&closeTime>decide&&temper<chance){
                Take(1.85);
            }else{echoStage=3;echoAge=0;refusals++;}
        }
    }
    void StrokePanel(){
        int y=upgrades[4]>0&&sonarOn?423:341;
        Tile(22,y,262,142,Ink,235);
        string label=descending?"Погружение":rest>.15?"Пауза  "+N(rest)+" с":
            VibIce?(vibPulse>.16&&vSpeed<-.09?"Подъём • вибрация":vSpeed>.075?"Ровный спуск":vSpeed<-.14?"Подъём":"Под лункой"):
            vSpeed<-.14?"Подъём":Balance?(across*hSpeed<0?"Возврат":"Уход в сторону"):"Осыпание";
        Txt(label,39,y+21,18,Gold);
        Txt("V",256,y+21,14,Ice,true);
        Txt("Взмах",39,y+50,15,Ice);Txt((int)Math.Round(strokeSize*100)+" см",206,y+50,16,Light,true);
        Txt("Пик скорости",39,y+76,15,Ice);Txt(N(strokePeak)+" м/с",206,y+76,16,Light,true);
        Txt("Смещение",39,y+102,15,Ice);Txt((int)Math.Round(across*100)+" см",206,y+102,16,Light,true);
        Box(42,y+125,222,2,Blue);Box(152,y+120,2,12,Ice);
        Oval(153+108*Clamp(across/1.2,-1,1),y+126,9,9,Aqua,255,true);
    }
}
