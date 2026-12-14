using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

partial class Game {
    enum Play {Ready,Walk,Charge,Air,Drill,Wait,Bite,Fight,Result}
    Play state;
    const int TrapLimit=5;
    int TrapCount {get{return holes.Count(h=>h.flag>=0);}}
    Hole Trap(int number){return holes.Find(h=>h.flag>=0&&h.number==number);}
    void VisitTrap(Hole h){
        if(state!=Play.Ready||menu||paused||overlay!=0||!Winter||h==null||h.flag<0)return;
        ax=h.x;ay=h.y;Press();Release();
    }
    class Hole {
        public double x,y,flag=-1;
        public int target,number;
        public Hole(double px,double py){x=px;y=py;}
    }
    List<Hole> holes=new List<Hole>();
    Hole Near(double x,double y){return holes.Find(h=>Distance(h.x,h.y,x,y)<48);}
    int weather,grams,price,species,feedCount,fishXP;
    bool record,perfect,lowCast;
    double hour,wind,ax=710,ay=460,px,py,depth=1.5,elapsed,power,heat,drilled;
    double feedX,feedY,feedLife,spotX,spotY,spotTime;
    double interest,threshold,actionAge,actionScore,castX,castY,lureDepth,lineLeft,slack;
    double tension,stamina,distance,surge,loose,fishX,fishY,fishDir,turnIn,biteTime,hookTime,soundWait;
    static double Distance(double x,double y,double x2,double y2){return Math.Sqrt((x-x2)*(x-x2)+(y-y2)*(y-y2));}
    bool Hot {get{return season==1&&hour>=10&&hour<17&&weather==0;}}
    bool Night {get{return hour<5||hour>=21;}}
    bool Dawn {get{return hour>=5&&hour<9||hour>=17&&hour<21;}}
    string TimeString {get{return ((int)hour).ToString("00")+":"+((int)(hour*60)%60).ToString("00");}}
    string WeatherName {get{return weather==0?"Ясно":weather==1?"Облачно":Winter?"Снег":"Дождь";}}
    int Temperature{get{return new[]{10,23,9,-11}[season]+(int)(5*Math.Cos((hour-14)*Math.PI/12))-weather*2;}}
    double Goal {get{return .32+Clamp(Distance(640,705,ax,ay)/685,0,1)*.52;}}
    bool CanDepth{get{return method==0||method==5||method==6||method==7||method==11;}}
    void StartTrip(){
        menu=false;overlay=0;paused=false;note="";notice=0;feedCount=5;feedLife=0;
        hour=new[]{10.0,6.0,8.0,11.0}[season];weather=Winter?2:0;wind=1.4;
        feetX=640;feetY=570;holes.Clear();NewSpot();ax=season==0?615:spotX;ay=season==0?536:spotY;
        SetGear(BagAvailable(preferredMethod)?preferredMethod:Sea?9:new[]{0,0,2,6}[season]);state=Play.Ready;held=false;elapsed=0;Save();
    }
    void NewSpot(){spotX=480+rand.Next(536);spotY=389+rand.Next(139);spotTime=20+rand.Next(15);}
    void PassTime(){
        if(menu||state!=Play.Ready||overlay!=0)return;
        hour=(hour+3)%24;weather=rand.Next(3);wind=rand.Next(-40,41)/10.0;
        NewSpot();feedLife=0;
        foreach(var h in holes)h.flag=-1;
        Tell((Hot?"Жара. Ищите рыбу на глубине":Night?"Ночь. Активны сом, налим и судак":Dawn?"Сумерки. Рыба идёт к берегу":WeatherName+"  •  "+TimeString)+(Winter?"  •  Жерлицы сняты":""));
    }
    void SetGear(int m){method=m;bait=FoodId(FoodOptions[0]);ApplySavedKit(m);depth=m==5?2.5:m==6||m==7||m==11?12:1.5;}
    void CycleGear(int direction){
        if(state!=Play.Ready||menu)return;
        int pos=Options.IndexOf((char)('0'+method));
        SetGear(Options[(pos+Options.Length+direction)%Options.Length]-'0');
    }
    void CycleFood(){
        if(state!=Play.Ready||menu)return;
        string s=FoodOptions;bait=FoodId(s[(s.IndexOf("0123456789AB"[bait])+1)%s.Length]);
    }
    void ChangeDepth(int dir){if(!menu&&overlay==0&&!paused&&CanDepth&&(state==Play.Ready||FishingNow)){
            if(Winter&&FishingNow){depth=Clamp(depth-dir*.2,.2, LakeDepth(px,py)-.05);if(!MetalIce&&dir>0)slowMove+=.2;}
            else depth=Clamp(depth+dir*.25,.25,12);
        }}
    void Feed(){
        if(menu||state!=Play.Ready&&!FishingNow)return;
        if(feedCount<=0){Tell("Прикорм закончился до следующего выезда");return;}
        if(Winter&&state==Play.Ready&&Near(ax,ay)==null){Tell("Сначала пробурите лунку");return;}
        feedCount--;feedX=state==Play.Ready?ax:px;feedY=state==Play.Ready?ay:py;feedLife=65;
        Sound(1);Tell("Прикорм привлекает мирную рыбу в круге");
    }
    double Chance(int i,double x,double y,int food,double level) {
        if(!Eats(i,food))return 0;
        bool pred=Predator(i);
        double b=LakeDepth(x,y),p=pref[i],v=i==0||i==4||i==1?1.35:i>=8?.56:1;
        if(Sea){
            v*=1+Math.Max(0,CurrentSpeed)*.14;
            if(season==2&&pred)v*=2.6;
            if(season==0&&group[i]=='t')v*=3;
            if(season==3)v*=group[i]=='w'?2:.6;
            if(season==1&&group[i]=='x')v*=2;
        }else if(season==0){
            p*=.68;v*=b<2.6?1.75:.75;
            if(food==0||food==2)v*=1.34;
            if(i==9)v*=.12;
        }else if(season==1){
            if(Hot){p+=1.8;v*=b<3?.25:1.32;}
            if(Dawn){p*=.76;v*=1.5;}
            if(i==7||i==10||i==9)v*=1.9;
            if(i==12)v*=.025;
        }else if(season==2){
            v*=pred?2.5:.6;
            if(i==5||i==6)v*=1.5;
            if(i==7||i==10)v*=.25;
        }else{
            if("hjkr".IndexOf(group[i])>=0||i==2||i==15)return 0;
            if(i==1)v*=.08;
            if((i==6||i==96)&&b>=3.4)v*=i==6?6:2;
            p+=1.1;v*=i==12||i==4?1.95:.81;
        }
        v*=HabitatWeight(i,x,y,b,level,ref p);
        if(Night)v*=i==9||i==12||i==6?3:.35;
        else if(i==9||i==12)v*=.27;
        if(weather==2&&!Winter)v*=i==8||i==13||i==11?1.9:1.12;
        if(!Winter&&Distance(x,y,spotX,spotY)<95)v*=pred?(season==2?3:1.6):1.24;
        if(feedLife>0&&Distance(x,y,feedX,feedY)<87)v*=pred?.9:2.55;
        if(food==1&&i==7||food==3&&i==1||food==6&&i==6||food==7&&i==5||food==9&&i==0)v*=1.75;
        double ideal=("dgjmkhuvqw".IndexOf(group[i])>=0)?b:i==2||i==15||i==11?.35:Math.Min(b,p*.8);
        return v/(1+.24*Math.Pow(b-p,2)+.55*Math.Pow(level-ideal,2));
    }
    int Choose(double x,double y,int food,double level,bool likely){
        double[] a=local[place].Select(i=>Chance(i,x,y,food,level)).ToArray();
        if(likely)return local[place][Array.IndexOf(a,a.Max())];
        double z=rand.NextDouble()*a.Sum();
        for(int i=0;i<a.Length;i++){z-=a[i];if(z<0)return local[place][i];}
        return local[place][Array.IndexOf(a,a.Max())];
    }
    double Rate(double x,double y,int food,double level){
        double sum=0;foreach(int i in local[place])sum+=Chance(i,x,y,food,level);
        return Clamp(Math.Sqrt(sum/(Sea?5:4.5)),.34,2.4);
    }
    void Press(){
        if(overlay!=0||paused||menu||held)return;
        held=true;
        switch(state){
            case Play.Ready:
                px=ax;py=ay;elapsed=0;perfect=false;
                if(method==9){BeginWait();break;}
                if(!Winter){power=0;state=Play.Charge;break;}
                Hole hole=Near(px,py);
                if(hole!=null){px=hole.x;py=hole.y;}
                if(Distance(feetX,feetY,px,py)>26){state=Play.Walk;return;}
                if(hole==null){state=Play.Drill;drilled=heat=0;Sound(5);break;}
                px=hole.x;py=hole.y;
                if(hole.flag>=0){
                    if(hole.flag==0){
                        species=hole.target;grams=CatchWeight(species,rand.NextDouble());hole.flag=-1;SetGear(8);lureDepth=LakeDepth(px,py)-.4;notice=0;BeginFight();
                    }
                    else if(method==8){hole.flag=-1;Tell("Жерлица снята");}
                    else Tell("Здесь стоит жерлица. Выберите другую лунку.");
                }else if(method==8){
                    if(TrapCount>=TrapLimit){Tell("Уже стоят пять жерлиц. Снимите одну, чтобы переставить.");break;}
                    hole.number=Enumerable.Range(1,TrapLimit).First(n=>Trap(n)==null);
                    hole.target=Choose(px,py,5,LakeDepth(px,py)-.4,false);
                    hole.flag=18+(8+rand.Next(38))/Rate(px,py,5,LakeDepth(px,py)-.4);Tell("Жерлица №"+hole.number+" установлена   •   "+TrapCount+" / "+TrapLimit);
                }else BeginWait();
                break;
            case Play.Wait:
                if(method==4)slack=Math.Max(0,slack-.21);
                if(method==2||method==4)actionAge=0;
                break;
        }
    }
    void Release(){
        if(!held)return;
        held=false;
        if(state==Play.Charge){
            double err=power-Goal;
            if(elapsed<.19)err=(rand.NextDouble()-.5)*.32;
            perfect=Math.Abs(err)<(lowCast?.064:.096);
            px=Clamp(ax+(perfect?0:err*(ax-640)*.84)+wind*(lowCast?1.2:5.5),110,1170);py=Clamp(ay-(perfect?0:err*212),366,572);
            state=Play.Air;elapsed=0;Sound(0);
        }
    }
    void BeginWait(){
        state=Play.Wait;rodOrigin=handY;wiggle=handLift=0;elapsed=interest=slack=0;actionAge=5;actionScore=0;
        threshold=3.1+rand.NextDouble()*2.9;
        castX=px;castY=py;lineLeft=1;
        lureDepth=method==2?.4:method==4?.1:CanDepth?Math.Min(depth,LakeDepth(px,py)):LakeDepth(px,py);
        if(method==1){
            if(feedLife>0&&Distance(px,py,feedX,feedY)<80)threshold*=.62;
            feedLife=46;feedX=px;feedY=py;
        }
        if(IceJig)InitEcho();
        Sound(1);
    }
    void BeginFight(){
        StartFight();
        Sound(1);
    }
    void ResetRod(){
        if(state==Play.Result)return;
        if(IceJig)depth=12;
        if(state!=Play.Ready)Tell("Снасть убрана");
        state=Play.Ready;held=false;elapsed=0;
    }
    void Miss(string s){ResetRod();Tell(s);Sound(4);}
    void Land(){
        state=Play.Result;held=false;elapsed=0;notice=0;
        record=grams>best[species];
        price=ValueOf(species,grams);
        fishXP=12+price/4+(perfect?8:0);
        Sound(3);
    }
    void Claim(bool release){
        if(state!=Play.Result)return;
        CaptureProfileCatch();
        total++;counts[species]++;best[species]=Math.Max(grams,best[species]);
        xp+=fishXP*(release?2:1);if(!release)coins+=price;
        int n=quest%need.Length;
        bool ok=new[]{true,Predator(species),release,grams>1000,method==1||lureDepth>=LakeDepth(px,py)-.45,ActiveLure}[n];
        if(ok&&++progress>=need[n]){int pay=QuestPay;progress=0;quest++;coins+=pay;Tell("Задание выполнено!  +"+pay+" монет");Sound(3);}
        if(IceJig)depth=12;state=Play.Ready;elapsed=0;Save();
    }
    void Step(double dt){
        if(paused||overlay!=0)return;
        clock+=dt;notice-=dt;soundWait-=dt;
        if(menu||state==Play.Result)return;
        MoveRod(dt);
        hour=(hour+dt/60)%24;feedLife-=dt;spotTime-=dt;
        if(spotTime<=0)NewSpot();
        foreach(Hole h in holes)if(h.flag>0){
            h.flag=Math.Max(0,h.flag-dt);
        }
        if(Winter&&(state==Play.Ready||state==Play.Walk)){
            int dx=(keys.Contains(Keys.D)?1:0)-(keys.Contains(Keys.A)?1:0);
            int dy=(keys.Contains(Keys.S)?1:0)-(keys.Contains(Keys.W)?1:0);
            if(dx!=0||dy!=0){
                state=Play.Ready;
                double speed=dt*(keys.Contains(Keys.ShiftKey)?340:178)/Math.Sqrt(dx*dx+dy*dy);
                ax=feetX=Clamp(feetX+dx*speed,111,1168);ay=feetY=Clamp(feetY+dy*speed,368,570);
            }
        }
        elapsed+=dt;
        switch(state){
            case Play.Walk:
                double d=Distance(feetX,feetY,px,py);
                if(d<6+dt*260){
                    feetX=ax=px;feetY=ay=py;state=Play.Ready;held=false;elapsed=0;
                    Tell(Near(px,py)==null?"На месте. Зажмите ЛКМ или пробел для бурения.":"У лунки   •   ЛКМ или пробел");
                }else{feetX+=(px-feetX)*dt*260/d;feetY+=(py-feetY)*dt*260/d;}
                break;
            case Play.Charge: power=1-Math.Abs((elapsed*1.03)%2-1);break;
            case Play.Air: if(elapsed>(lowCast?.37:.59))BeginWait();break;
            case Play.Drill:
                heat=Clamp(heat+dt*(held?.65:-1.08),0,1);
                if(held){
                    drilled+=dt*(.31*(1+.1*GearTier(11,equipped[11])))*(heat>.92?.08:1);
                    if(soundWait<0){Sound(5);soundWait=.25;}
                }
                if(drilled>=1){holes.Add(new Hole(px,py));state=Play.Ready;held=false;Tell("Лунка готова! Нажмите на неё, чтобы начать ловлю.");Sound(1);}
                break;
            case Play.Wait: WaitFish(dt);break;
            case Play.Bite:
                TakeStep(dt);
                break;
            case Play.Fight: Fight(dt);break;
        }
    }
    void WaitFish(double dt){
        actionAge+=dt;
        if(IceJig){UpdateEcho(dt);return;}
        double effort=1,b=LakeDepth(px,py);
        if(held){
            lineLeft-=dt*(method==2||method==3?.085:.16)*(1+ReelBoost);
            if(method!=2&&method!=3){
                double k=Math.Min(1,dt*.16/Math.Max(.01,lineLeft));
                px+=(640-px)*k;py+=(572-py)*k;
            }
        }
        if(method==2||method==3){
            if(method==2){
                castX=Clamp(castX+dt*sidePull*23,116,1164);
                lureDepth=Clamp(lureDepth+dt*((held?-.49:1.12)-Clamp(raiseSpeed*.002,-1.2,1.2)),.35,b);
                effort=held?(actionAge<1.6?1.08:.62):actionAge<2.6?1.44:0;
            }
            px=640+(castX-640)*lineLeft;py=556+(castY-556)*lineLeft;
        }
        if(method==3||method==9){
            double target=b;
            lureDepth=Clamp(lureDepth+dt*(.82-Clamp(raiseSpeed*.004,-1,3)),.12,target);
            effort=actionAge<2.9?actionScore:.035;
        }
        if(method==4){
            slack=Math.Max(0,slack+dt*(held?-.95:.18+Math.Abs(wind)*.022));lineLeft-=dt*.049;
            px=Clamp(px+dt*(wind*4+8+CurrentSpeed),116,1164);
            effort=slack<.72&&actionAge<3?1.4:.14;
            if(slack>1){Miss("Слишком много слабины. Подтягивайте шнур чаще.");return;}
        }
        if(method==0||method==5||method==1||method==10){
            px=Clamp(px+(method==0?wind*.9+CurrentSpeed:0)*dt,116,1164);
            lureDepth=method==1||method==10?b:Math.Min(depth,b);
            if(method==5)effort=.79;
            if(held)effort*=.1;
        }
        lureDepth=Math.Min(lureDepth,LakeDepth(px,py));
        if(lineLeft<=0){ResetRod();Tell("Леска смотана. Выберите точку нового заброса.");return;}
        interest+=dt*Rate(px,py,bait,lureDepth)*effort*(perfect?1.15:1);
        if(interest>=threshold&&elapsed>1.8){
            species=Choose(px,py,bait,lureDepth,false);Take(method==5?2.35:1.75);
        }
    }
}
