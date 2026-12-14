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
        double fx=fight?fishX:CloseIce?610:state==Play.Ready||state==Play.Charge?ax:px;
        double fy=fight?fishY:CloseIce?481:state==Play.Ready||state==Play.Charge?ay:py;
        int rx=CloseIce?215:1025,ry=739;
        int tx=CloseIce?(int)(573+(handX-640)*.46):(int)(592+(handX-640)*.76);
        int ty=CloseIce?(int)(288+(handY-360)*.38):(int)(260+(handY-360)*.56);
        if(state==Play.Charge){ty-=(int)(power*133);tx+=(int)(power*186);}
        if(twitched<.42)ty-=(int)(95*Math.Sin(Math.PI*twitched/.42));

        if(fight){ty-=78;tx+=(int)(sideVelocity*.06*rodFlex);}
        ty=(int)Clamp(ty+Math.Sin(clock*2)*4,83,510);
        int bend=(int)(fight?9+rodFlex*66:15);
        double bendForce=fight?rodFlex:UsesFloat?0:TakeForce;
        double tipDrop=bendForce*Clamp(fy-ty,65,CloseIce?122:146);
        double tipShift=Clamp(fx-tx,-86,86)*bendForce*.74;
        if(fight){
            tipShift=(Clamp((fx-tx)*.65,-202,202)+Clamp(sideVelocity*.16,-36,36))*rodFlex;
            tipDrop=Clamp(fy-ty,48,CloseIce?163:194)*rodFlex;
        }
        PointF prev=new PointF(rx,ry);
        for(int j=1;j<=32;j++){
            double t=j/32.0;
            double flex=fight?t*t*t:t*t*t*t;
            PointF pt=new PointF((float)(rx+(tx-rx)*t+tipShift*flex),(float)(ry+(ty-ry)*t-4*t*(1-t)*bend+tipDrop*flex));
            float d=(float)(17-14*t);
            Line(prev.X,prev.Y,pt.X,pt.Y,0x081326,d+3);
            Line(prev.X,prev.Y,pt.X,pt.Y,j%7==0?tierColor[GearTier(RodSlot,RodTier)]:0x354459,d);
            Line(prev.X-1,prev.Y,pt.X-1,pt.Y,0xb7e6ea,1);
            if(j%7==0||j==32){
                float sz=(float)(17-10*t);
                Oval(pt.X+(CloseIce?1:-1)*sz*.6,pt.Y+3,sz,sz,Ink,255,false,3);
                Oval(pt.X+(CloseIce?1:-1)*sz*.6,pt.Y+3,sz,sz,Ice,217,false,1);
            }
            prev=pt;
        }
        tx=(int)prev.X;ty=(int)prev.Y;
        if(state==Play.Ready||state==Play.Charge){
            if(state==Play.Charge){
                for(int i=1;i<23;i++){
                    double t=i/23.0;
                    Oval(tx+(ax-tx)*t,ty+(ay-ty)*t-(lowCast?50:135)*t*(1-t)*4,6,6,Light,217,true);
                }
            }
            fx=tx+8*Math.Sin(clock*2);fy=ty+94;
        }else if(state==Play.Air){
            double t=elapsed/(lowCast?.38:.6);fx=tx+(px-tx)*t;fy=ty+(py-ty)*t-(lowCast?50:135)*Math.Sin(t*Math.PI);
        }
        if(CloseIce&&!fight)fx+=sidePull*80+(MetalIce?across*24:0);
        double sag=fight?Clamp(1-lineForce/.13,0,1)*56:(1-bendForce)*(FishingNow?Math.Min(31,Math.Abs(tx-fx)*.092):0);
        using(var under=new Pen(C(Ink,117),3))
        using(var line=new Pen(C(Light,234),1.35f)){
            foreach(var pen in new[]{under,line})g.DrawBezier(pen,tx,ty,tx+(float)(fx-tx)*.29f,ty+(float)(fy-ty)*.37f+(float)sag,tx+(float)(fx-tx)*.67f,ty+(float)(fy-ty)*.79f+(float)sag,(float)fx,(float)fy);
        }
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
            Oval(fx,fy,35+10*Math.Sin(clock*3),12,Ice,130);
            if(upgrades[4]>0&&IceJig){
                using(var p=new Pen(C(0x18202d),6))g.DrawBezier(p,1080,129,899,24,847,432,746,460);
                Oval(746,464,48,25,Ink,255,true);Oval(746,458,41,20,0xff6a38,255,true);Oval(746,453,19,11,Ink,255,true);
            }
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
