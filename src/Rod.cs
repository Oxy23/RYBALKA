using System;
partial class Game {
    double handX=640,handY=390,handLift,sidePull,twitched=2,sideSpeed,raiseSpeed,wiggle,rodOrigin;
    void MoveRod(double dt){
        StepScenicReel(dt);
        if(twitched<1)twitched+=dt;
        double dx=handX,dy=handY;
        if(mx>=0&&my>=0&&mx<1280&&my<720){
            double filter=MetalIce&&state==Play.Wait?1-Math.Exp(-dt*20):Math.Min(1,dt*13);
            handX+=(mx-handX)*filter;
            handY+=(my-handY)*filter;
        }
        sideSpeed=(handX-dx)/Math.Max(.001,dt);
        raiseSpeed=(dy-handY)/Math.Max(.001,dt);
        sidePull=Clamp((handX-640)/540,-1,1);
        handLift=Clamp((rodOrigin-handY)*.0024,-.54,.95);
        if(state==Play.Wait&&ActiveLure&&!MetalIce){
            double movement=Math.Abs(handX-dx)*.37+Math.Abs(handY-dy);
            wiggle=Clamp(wiggle+movement-dt*18,0,180);
            if(wiggle>31){
                wiggle=0;
                if(actionAge>.32){actionAge=0;actionScore=1.1;}
                if(IceJig&&echoStage>0){
                    if(raiseSpeed>0&&raiseSpeed<400)slowMove+=.06;
                    if(Math.Abs(raiseSpeed)>1650||Math.Abs(sideSpeed)>2100)fright+=.16;
                }
            }
        }
    }
    void Twitch(){
        if(menu||paused||overlay!=0){if(paused||overlay!=0)Back();return;}
        if(state==Play.Bite){
            hookTime=elapsed;perfect=elapsed<biteTime*.48;twitched=0;BeginFight();return;
        }
        if(state==Play.Charge){ResetRod();return;}
        if(twitched<.17)return;
        twitched=0;
        if(state==Play.Fight){
            strikeImpulse=.58;Sound(0);return;
        }
        if(state!=Play.Wait)return;
        Sound(0);
        if(IceJig){IceLift();return;}
        if(!ActiveLure){interest*=.32;return;}
        double beforeLift=lureDepth;
        if(method==3||method==9){
            actionScore=actionAge>.85&&actionAge<2.7?1.7:.58;
            lureDepth=Math.Max(.12,lureDepth-1.24);
        }
        if(method==2){lureDepth=Math.Max(.18,lureDepth-.71);castX+=sidePull*30; SnapToWater(ref castX,ref castY);}
        MarkRetrieveLift(beforeLift);
        if(method==4)slack=Math.Max(0,slack-.12);
        actionAge=0;
    }
}
