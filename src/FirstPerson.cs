using System;
using System.Drawing;
using System.Drawing.Drawing2D;
partial class Game {
    void FirstPerson(){
        if(Winter&&!CloseIce){
            if(state==Play.Drill){
                int x=(int)px,y=(int)py;
                Oval(x,y,52*drilled+9,17*drilled+6,Ink,220,true);
                Box(x-6,y-162,12,164,Ink);Box(x-3,y-161,6,162,0x6dadb4);
                for(int j=0;j<6;j++){
                    int spin=(int)(22*Math.Cos(drilled*63));
                    Line(x-spin,y-16-j*17,x+spin,y-1-j*17,Ink,11);
                    Line(x-spin,y-17-j*17,x+spin,y-2-j*17,0x2adedb,7);
                }
                int turn=(int)(43*Math.Cos(drilled*63));
                Line(x-turn,y-153,x+turn,y-153,Ink,9);
                Line(x+turn,y-169,x+turn,y-138,Red,12);
                Line(x-turn,y-162,x-turn,y-129,Red,12);
                return;
            }
            double destX=state==Play.Walk?px:ax,destY=state==Play.Walk?py:ay;
            double dist=Distance(feetX,feetY,destX,destY);
            for(double d=20;d<dist-12;d+=16)Oval(feetX+(destX-feetX)*d/dist,feetY+(destY-feetY)*d/dist,6,4,Ink,164,true);
            int xx=(int)feetX,yy=(int)feetY;
            if(state==Play.Walk||dist>27){
                Oval(xx,yy,40,15,0x223966,129,true);
                for(int i=0;i<2;i++)Tile(xx-14+i*17,yy-14+(int)(state==Play.Walk?Math.Sin(clock*18+i*Math.PI)*6:0),11,21,Ink,240,3);
                Tile(xx-36,yy-54,72,29,Ink);Txt("Вы",xx,yy-41,15,Light,true);
            }
            return;
        }
        bool fight=state==Play.Fight;
        bool onIce=CloseIce;
        double fx=fight?fishX:onIce?IceHoleViewX:state==Play.Ready||state==Play.Charge?ax:px;
        double fy=fight?fishY+(onIce?IceHoleViewY-481:0):onIce?IceHoleViewY:state==Play.Ready||state==Play.Charge?ay:py;
        WristPose wrist=ScenicWrist(onIce,fight);
        double bendForce=fight?rodFlex:(UsesFloat?0:TakeForce);
        if(onIce&&!fight)bendForce=Math.Max(bendForce,.13+Math.Max(0,handLift)*.13);
        PointF[] guides=DrawScenicBlank(wrist,onIce,bendForce,fx,fy,fight);
        DrawScenicGrip(wrist,onIce);
        PointF tip=guides[guides.Length-1];
        float tx=tip.X,ty=tip.Y;
        if(state==Play.Ready||state==Play.Charge){
            if(state==Play.Charge){
                for(int i=1;i<20;i++){
                    double t=i/20.0;
                    Oval(tx+(ax-tx)*t,ty+(ay-ty)*t-(lowCast?46:123)*t*(1-t)*4,3.8,3.8,0xf2f5cf,(int)(85+84*t),true);
                }
            }
            fx=tx+8*Math.Sin(clock*2);fy=ty+87;
        }else if(state==Play.Air){
            double t=Clamp(elapsed/(lowCast?.38:.6),0,1);
            fx=tx+(px-tx)*t;fy=ty+(py-ty)*t-(lowCast?50:135)*Math.Sin(t*Math.PI);
        }
        if(onIce&&!fight)fx+=Clamp(sidePull*14+(MetalIce?across*4:0),-32,32);
        double sag=fight?Clamp(1-lineForce/.13,0,1)*46:(1-bendForce)*(FishingNow?Math.Min(31,Math.Abs(tx-fx)*.092):0);
        DrawLineToWater(tip,fx,fy,sag,onIce);
        if(fight){
            double splash=Clamp(RunIntensity*stamina,0,1.3);
            double size=Clamp(52+Math.Sqrt(mass)*23,54,151);
            Oval(fx,fy,size,16+7*splash,Ink,117,true);
            for(int j=0;j<4;j++){
                double age=(clock*1.72+j*.25)%1;
                double trail=(CloseIce?.13:.34)*sideVelocity*age;
                Oval(fx-trail,fy+age*7,15+size*age,6+age*(14+9*splash),Ice,(int)((1-age)*215));
            }
            if(splash>.08)for(int j=0;j<15;j++){
                double age=(clock*2.9+j*.263)%1;
                double dx=Math.Sin(j*2.37)*size*.62*age;
                double dy=4*age*(1-age)*(11+j%6*7)*splash;
                Oval(fx+dx-sideVelocity*.072*age,fy-dy,2+j%3,3+age*3,Light,(int)(235*(1-age)),true);
            }
            if(distance<(Winter?.95:4.8)){
                var snap=g.Save();
                g.TranslateTransform((float)fx,(float)fy);
                if(sideVelocity>0)g.ScaleTransform(-1,1);
                g.RotateTransform((float)(Math.Sin(clock*10)*stamina*18));
                FishArt(species,0,0,(int)Clamp(69+Math.Sqrt(mass)*24,70,164));
                g.Restore(snap);
            }
        }else if(CloseIce){
            double wave=(clock*.73)%1;
            Oval(fx,fy+2,11+wave*26,3+wave*6,0xc3e6ee,(int)(64*(1-wave)),false,1);
        }else{
            int x=(int)fx,y=(int)fy;
            if(FishingNow&&!UsesFloat)Oval(x,y,45+Math.Sin(clock*4)*15+TakeForce*38,10,Light,197);
            if(UsesFloat&&FishingNow)DrawBobber(x,y);
            else if(state!=Play.Wait&&state!=Play.Bite){
                Oval(x,y,12,25,Ink,255,true);Oval(x,y,8,21,Gold,255,true);Box(x-4,y+3,8,6,Red);
            }else Oval(x,y,13,5,Gold,200,true);
        }
    }
}
