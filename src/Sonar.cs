using System;
using System.Drawing;
partial class Game {
    bool IceJig {get{return Winter&&(method==6||method==7||method==11);}}
    bool CloseIce{get{return Winter&&!menu&&(state==Play.Wait||state==Play.Bite||state==Play.Fight||state==Play.Result);}}
    double feetX,feetY,startDistance;
    double[] lureLog=new double[145],fishLog=new double[145];
    int logCount,echoStage,visits,refusals;
    double fishDepth,echoAge,echoTick,drift,decide,baseDepth,dropAge,liftSpeed,temper,slowMove,fright;
    bool zoom=true;
    void InitEcho(){
        logCount=echoStage=visits=refusals=0;
        fishDepth=-1;echoAge=echoTick=dropAge=fright=0;slowMove=0;
        baseDepth=LakeDepth(px,py);
        depth=Math.Min(depth,Math.Max(.21,baseDepth-(method==6?.24:.58)));
        lureDepth=.06;liftSpeed=0;
        ResetMotion();
        BeginBottomEcho();
    }
    void IceLift(){
        if(MetalIce){kickAge=0;return;}
        double pause=.32;
        if(echoStage==1||echoStage==2)fright+=actionAge<pause?.36:.09;
        actionScore=actionAge>=pause&&actionAge<5?1.25:.62;
        actionAge=0;liftSpeed=1.22;
    }
    void UpdateEcho(double dt){
        dropAge+=dt;
        if(held){
            depth-=dt*(.81*(1+ReelBoost))*ReelPace;
            if(depth<=.04){ResetRod();Tell("Леска смотана. Выберите лунку.");return;}
        }
        if(MetalIce){MoveMetal(dt);return;}
        double wanted=Clamp(depth-handLift,.05,baseDepth-.03);
        double fall=BaitClass(bait)=="Мормышки"?Clamp(.24+BaitWeight(bait)*.22,.28,.74):.43;
        if(liftSpeed>0){
            lureDepth=Math.Max(.08,lureDepth-liftSpeed*dt);
            liftSpeed=Math.Max(0,liftSpeed-dt*6);
        }else if(lureDepth>wanted)lureDepth=Math.Max(wanted,lureDepth-dt*1.1*ReelPace);
        else lureDepth=Math.Min(wanted,lureDepth+dt*(dropAge<baseDepth/2+.24?2.45:fall));
        echoAge+=dt;
        if(echoStage==0){
            double effect=actionAge<1.8?actionScore:.056;
            if(dropAge>baseDepth/2&&Encounter(dt,effect,.115)){
                int targetFish=Choose(px,py,bait,lureDepth,false);
                if(targetFish<0){DelayBiteWatch(5,5);SampleEcho(dt);return;}
                species=targetFish;
                visits++;echoStage=1;echoAge=fright=slowMove=0;fishDepth=baseDepth-.035;
                drift=.3+.37*rand.NextDouble();temper=rand.NextDouble();decide=1.05+rand.NextDouble()*1.85;
            }
        }else if(echoStage==1||echoStage==2){
            double target=Math.Min(baseDepth-.03,lureDepth+.06+.07*Math.Sin(echoAge*3));
            fishDepth+=Clamp(target-fishDepth,-dt*drift,dt*.35);
            if(echoStage==1&&Math.Abs(fishDepth-lureDepth)<.28&&echoAge>.95){echoStage=2;echoAge=0;}
            double chance=Clamp(.54+Math.Min(.23,slowMove*.8)+(actionAge>.68?.12:0)-fright-(actionAge>6?.18:0),.11,.88);
            if(echoAge>8||fright>.98||echoStage==2&&echoAge>decide){
                if(echoStage==2&&temper<chance&&Math.Abs(fishDepth-lureDepth)<.38){
                    Take(1.85);
                }else{echoStage=3;echoAge=0;refusals++;}
            }
        }else{
            fishDepth=Math.Min(baseDepth,fishDepth+dt*.56);
            if(echoAge>2.6||fishDepth>=baseDepth){
                echoStage=0;fishDepth=-1;echoAge=0;DelayBiteWatch(9,8);
            }
        }
        SampleEcho(dt);
    }
    void Sonar(){
        int x=882,y=122;
        if(upgrades[4]==0){
            Card(x,y,370,104);Txt("Приманка   "+N(lureDepth)+" м   /   Дно   "+N(baseDepth)+" м",x+185,y+25,17,Ice,true);
            Btn(x+11,y+46,348,45,"Эхолот в магазине   •   B",()=>PanelMode(3),false,17);
            return;
        }
        Device();
    }
    int sensitivity=3,zoomMode=2;
    bool sonarOn=true;
    void SwitchZoom(){zoomMode=(zoomMode+1)%5;zoom=zoomMode!=0;}
    void Device(){
        const int x=930,y=123;
        Tile(x+100,y-20,49,33,0x151f2c,255,4);
        for(int i=0;i<5;i++)Box(x+103+i*8,y-17,4,19,0x435164);
        Tile(x+5,y+9,294,436,0x04142d,150,62);
        Tile(x,y,292,437,0x07192c,255,59);
        Tile(x+4,y+3,284,429,0x376dce,255,56);
        Tile(x+9,y+8,274,417,0x16458b,255,52);
        for(int j=0;j<4;j++)foreach(int side in new[]{x+3,x+260}){
            Tile(side,y+97+j*53,29,39,0x081831,255,9);
            Tile(side+3,y+98+j*53,23,31,0x243b59,255,7);
        }
        Tile(x+28,y+15,236,389,0x0c1a29,255,23);
        Tile(x+32,y+18,228,382,0x222e40,255,23);
        Tile(x+42,y+24,208,284,0x071019,255,10);
        Txt("ПРАКТИК  8",x+146,y+39,17,0xe2e4e6,true,2);
        int sx=x+51,sy=y+54,h=233,w=190;
        Box(sx,sy,w,h+12,0x000811);
        if(sonarOn){
            int chart=sy+32,ht=184,span=135;
            int scale=new[]{0,1,2,3,5}[zoomMode];
            double top=zoom?Math.Max(0,baseDepth-scale):0;
            Txt(N(baseDepth)+" м",sx+3,sy+15,23,Gold);
            Txt(zoom?"× "+scale+" м":"АВТО",sx+103,sy+15,13,Light,true);
            for(int j=0;j<5;j++)Box(sx+142+8*j,sy+20-3*j,6,6+3*j,j<sensitivity?Aqua:Blue);
            for(int j=0;j<=4;j++){
                int gy=chart+j*ht/4;Box(sx,gy,span,1,0x3e7086,135);
                Txt(N(top+j*(baseDepth-top)/4),sx+155,gy,12,Ice);
            }
            Box(sx+span+1,chart,1,ht,Ice);
            Box(sx,chart+ht,span+18,5,0xe45422);Box(sx,chart+ht,span+18,2,Gold);
            var snap=g.Save();g.SetClip(new Rectangle(sx,chart,span+19,ht));
            for(int j=0;j<Math.Min(logCount,145);j++){
                int xx=sx+span-1-j*span/145,k=(logCount-1-j)%145;
                int yy=chart+(int)(ht*(lureLog[k]-top)/(baseDepth-top));
                if(Balance)DrawBottomEcho(k,(k+1)%145,j,xx,chart,ht,top,sx+span+3);
                int strength=(int)Math.Round((sensitivity+1)*fishPower[k]);
                if(fishLog[k]>0&&strength>0){
                    int fy=chart+(int)(ht*(fishLog[k]-top)/(baseDepth-top));
                    int thick=Math.Max(1,strength+(int)(1.4*Math.Sin(k*.24)));
                    if(Balance){
                        int colorFish=strength>=4?Gold:strength>=2?0xf27b35:0xb2473b;
                        int next=(k+1)%145, newer=(int)Math.Round((sensitivity+1)*fishPower[next]);
                        if(j>0&&fishLog[next]>0&&newer>0){
                            int ny=chart+(int)(ht*(fishLog[next]-top)/(baseDepth-top));
                            if(Math.Abs(ny-fy)<ht/3)
                                Line(xx,fy,xx+1,ny,colorFish,Math.Max(1,thick-1));
                        }
                        Box(xx,fy-thick/2,2,thick+1,colorFish);
                        if(j==0)Box(sx+span+3,fy-thick/2,2+thick*2,thick+1,colorFish);
                    }else{
                        Box(xx,fy-thick,2,thick*2+1,0x156ae4);
                        Box(xx,fy-thick/2,2,thick+1,Red);Box(xx,fy-1,2,3,Gold);
                        if(j==0)Box(sx+span+3,fy-2,thick*2+2,5,Gold);
                    }
                }
                double gain=returnLog[k]*(.46+sensitivity*.18);
                if(gain<.095)continue;
                int color=gain>.62?Aqua:gain>.33?0x28b2be:0x3268a4;
                if(j>0&&returnLog[(k+1)%145]>.1){
                    int next=(k+1)%145,yy2=chart+(int)(ht*(lureLog[next]-top)/(baseDepth-top));
                    Line(xx,yy,xx+1,yy2,color,gain>.62?2:1);
                }
                Box(xx,yy,2,1,color);
                if(j==0)Box(sx+span+3,yy-1,(int)(10*gain),3,color);
                if(sensitivity>=4&&k%3==0)Box(xx,chart+(k*71%ht),2,2,0x264184);
            }
            g.Restore(snap);
            double range=Math.Sqrt(lureDepth*lureDepth+across*across);
            Txt(EchoGain(across,lureDepth)*(.46+sensitivity*.18)<.095?"Вне луча":range<top?"Выше окна    •    Z":"Приманка   "+N(range)+" м",sx+w/2,sy+232,14,Aqua,true);
        }
        KeyButton(x+45,y+333,51,44,"Z",SwitchZoom);
        KeyButton(x+103,y+315,86,36,"+",()=>sensitivity=Math.Min(5,sensitivity+1));
        KeyButton(x+103,y+357,86,36,"−",()=>sensitivity=Math.Max(1,sensitivity-1));
        KeyButton(x+196,y+333,51,44,"",()=>sonarOn=!sonarOn);
        using(var powerRing=new Pen(C(sonarOn?Aqua:Red),2))g.DrawArc(powerRing,x+212,y+348,18,18,-57,294);
        Line(x+221,y+344,x+221,y+356,sonarOn?Aqua:Red,2);
        if(Balance&&sonarOn){
            Tile(x+10,y+413,273,24,Ink,235);
            Box(x+24,y+424,13,3,Aqua);Txt("Балансир",x+44,y+425,12,Ice);
            Box(x+145,y+424,13,3,Gold);Txt("Эхо рыбы",x+165,y+425,12,Ice);
        }
        Tile(x+10,y+439,273,28,Ink,235);
        Txt("Z   Масштаб    •    ±   Чувствительность",x+146,y+452,13,Ice,true);
    }
    void KeyButton(int x,int y,int w,int h,string text,Action act){
        Tile(x,y+3,w,h,0x050b16,255,11);
        Tile(x,y,w,h,Over(x,y,w,h)?Blue:0x394659,255,11);
        Txt(text,x+w/2,y+h/2-2,19,Light,true);
        Hit(x,y,w,h,act);
    }
}
