using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

partial class Game {
    enum Play {Ready,Walk,Charge,Air,Drill,Wait,Bite,Fight,Result}
    Play state;
    const double LandingDuration=1.90;
    double landingStart=double.NegativeInfinity;
    bool gaffRequested;
    double gaffSelectedProgress;
    bool GaffAvailable{get{return Winter&&grams>=1400&&LandingActive;}}
    bool LandingActive{get{return state==Play.Result&&clock<landingStart+LandingDuration;}}
    double LandingProgress{get{return Clamp((clock-landingStart)/LandingDuration,0,1);}}
    void SkipLanding(){landingStart=double.NegativeInfinity;gaffRequested=false;}
    const int TrapLimit=5;
    int TrapCount {get{return CountSectorTraps();}}
    Hole Trap(int number){return FindSectorTrap(number);}
    void VisitTrap(Hole h){
        if(state!=Play.Ready||menu||paused||overlay!=0||!Winter||h==null||h.flag<0)return;
        int targetSector=SectorOfTrap(h);
        if(targetSector!=waterSector){TravelSector(targetSector);RememberSector();}
        ax=h.x;ay=h.y;Press();Release();
    }
    class Hole {
        public double x,y,flag=-1;
        public int target,number,trapBait=5;
        public BottomScene Bottom;
        public double trapAge,trapSettle,trapPressure,trapThreshold=double.MaxValue,trapQuality,trapSample;
        public Hole(double px,double py){x=px;y=py;}
    }
    List<Hole> holes=new List<Hole>();
    Hole Near(double x,double y){return holes.Find(h=>Distance(h.x,h.y,x,y)<48);}
    int weather,grams,price,species,feedCount,fishXP;
    bool record,perfect,lowCast;
    double hour,wind,ax=710,ay=460,px,py,depth=1.5,elapsed,power,heat,drilled;
    double feedX,feedY,feedLife,feedMatures,spotX,spotY,spotTime;
    double trapCalm,trapLastX,trapLastY;
    double interest,threshold,actionAge,actionScore,castX,castY,lureDepth,lineLeft,slack;
    double tension,stamina,distance,surge,loose,fishX,fishY,fishDir,turnIn,biteTime,hookTime,soundWait;
    static double Distance(double x,double y,double x2,double y2){return Math.Sqrt((x-x2)*(x-x2)+(y-y2)*(y-y2));}
    bool Hot {get{return season==1&&hour>=10&&hour<17&&weather==0;}}
    string TimeString {get{return ((int)hour).ToString("00")+":"+((int)(hour*60)%60).ToString("00");}}
    string WeatherName {get{return weather==0?"Ясно":weather==1?"Облачно":Winter?"Снег":"Дождь";}}
    int Temperature{get{return new[]{10,23,9,-11}[season]+(int)(5*Math.Cos((hour-14)*Math.PI/12))-weather*2;}}
    double Goal {get{return .32+Clamp(Distance(640,705,ax,ay)/685,0,1)*.52;}}
    bool ShiftHeld {get{return keys.Contains(Keys.ShiftKey)||keys.Contains(Keys.LShiftKey)||keys.Contains(Keys.RShiftKey);}}
    double ReelPace {get{return held&&ShiftHeld?1.65:1;}}
    bool CanDepth{get{return method==0||method==5||method==6||method==7||method==11;}}
    void StartTrip(){
        ClearRodStations();
        menu=false;overlay=0;paused=false;note="";notice=0;feedCount=5;feedLife=0;SkipLanding();
        hour=new[]{10.0,6.0,8.0,11.0}[season];weather=Winter?2:0;wind=1.4;
        feetX=640;feetY=570;ResetSectorTrip();NewSpot(true);ax=season==0?615:spotX;ay=season==0?536:spotY;
        SetGear(BagAvailable(preferredMethod)?preferredMethod:Sea?9:new[]{0,0,2,6}[season]);state=Play.Ready;held=false;elapsed=0;Save();
    }
    void NewSpot(bool arrival=false){
        // Keep the first hint within an easy cast on starter gear. Subsequent
        // feeding activity can move out to any part of the full surface.
        if(arrival){
            spotX=480+rand.Next(536);spotY=389+rand.Next(139);
            SnapToWater(ref spotX,ref spotY);
        }else{
            var surface=LakeSurface;
            int x=52+rand.Next(WaterFootprint.Width-104);
            spotX=x;
            spotY=rand.Next(surface.Top[x]+12,surface.Bottom[x]-11);
        }
        spotTime=38+rand.Next(35);
    }
    void PassTime(){
        if(menu||state!=Play.Ready||overlay!=0)return;
        if(HasWetParkedRods()){Tell("Сначала смотайте удочки на F5–F7.");return;}
        ClearRodStations();
        hour=(hour+3)%24;weather=rand.Next(3);wind=rand.Next(-40,41)/10.0;
        NewSpot();feedLife=0;trapCalm=0;
        ClearSectorTraps();
        Tell((Hot?"Жара. Ищите рыбу на глубине":DayPart+"  •  "+TimeString+"  •  J — часы клёва")+(Winter?"  •  Жерлицы сняты":""));
    }
    void SetGear(int m){method=m;bait=FoodId(FoodOptions[0]);ApplySavedKit(m);depth=m==5?2.5:m==6||m==7||m==11?12:1.5;}
    void CycleGear(int direction){
        if(state!=Play.Ready||menu)return;
        if(LoanerRodSelected){Tell("Своя снасть и смена способа ловли — F5.");return;}
        int pos=Options.IndexOf((char)('0'+method));
        SetGear(Options[(pos+Options.Length+direction)%Options.Length]-'0');
    }
    void CycleFood(){
        if(state!=Play.Ready||menu)return;
        string s=FoodOptions;
        int current=s.IndexOf(BaitSymbol(bait));
        for(int next=1;next<=s.Length;next++){
            int candidate=FoodId(s[(current+next)%s.Length]);
            if(OwnsBait(candidate)){bait=candidate;return;}
        }
    }
    void ChangeDepth(int dir){if(!menu&&overlay==0&&!paused&&CanDepth&&(state==Play.Ready||FishingNow)){
            if(Winter&&FishingNow){depth=Clamp(depth-dir*.2,.2, LakeDepth(px,py)-.05);if(!MetalIce&&dir>0)slowMove+=.2;}
            else depth=Clamp(depth+dir*.25,.25,12);
        }}
    void Feed(){
        if(menu||state!=Play.Ready&&!FishingNow)return;
        if(feedCount<=0){Tell("Прикорм закончился до следующего выезда");return;}
        if(Winter&&state==Play.Ready&&Near(ax,ay)==null){Tell("Сначала пробурите лунку");return;}
        feedCount--;PutFeed(state==Play.Ready?ax:px,state==Play.Ready?ay:py,110,12);
        Sound(1);Tell("Прикорм опускается. Мирная рыба подойдёт не сразу");
    }
    void PutFeed(double x,double y,double lifetime,double settle){
        if(feedLife<=0||Distance(x,y,feedX,feedY)>48){
            feedX=x;feedY=y;feedMatures=clock+settle;
        }
        feedLife=Math.Max(feedLife,lifetime);
    }
    double Chance(int i,double x,double y,int food,double level,int style=-1){
        double b=LakeDepth(x,y);
        return ChanceAtHabitat(i,x,y,food,level,b,HabitatAt(x,y,b),style);
    }
    double ChanceAtHabitat(int i,double x,double y,int food,double level,double b,Habitat substrate,int style){
        if(!Eats(i,food))return 0;
        int baseFood=BaitBase(food);
        bool pred=Predator(i);
        double p=pref[i],v=i==0||i==4||i==1?1.35:i>=8?.56:1;
        if(Sea){
            v*=1+Math.Max(0,CurrentSpeed)*.14;
        }else if(season==0){
            p*=.75;v*=b<2.6?1.42:.90;
            if(baseFood==0||baseFood==2)v*=1.22;
        }else if(season==1){
            if(Hot){p+=1.35;v*=b<3?.52:1.21;}
            if(ClockGap(hour,Sunrise)<2.1||ClockGap(hour,Sunset)<2.1)p*=.90;
        }else if(season==2){
            v*=pred?1.48:1.02;
        }else{
            // The broad winter adjustment is independent of bait compatibility.
            // Warm-water fish are very uncommon, but not locked to a calendar slot.
            if("hjkr".IndexOf(group[i])>=0||i==2||i==15)v*=.32;
            if(i==1||i==32)v*=.41;
            if((i==6||i==96)&&b>=3.4)v*=i==6?4.7:1.92;
            p+=.87;v*=i==12||i==4?1.67:.89;
        }
        var e=ecology[i];
        v*=SeasonAffinity(i)*DepthAffinity(e,b)*HorizonWeight(i,b,level)*RigAffinity(i,baseFood,style<0?method:style);
        v*=TerrainAffinity(i,substrate,b);
        // Keep a broad regional contour bias underneath the individual range.
        double middle=e.Min+(e.Max-e.Min)*.39;
        p=p*.66+middle*.34;
        v*=HabitatWeight(i,substrate,b,level,ref p);
        v*=FishActivity(i,hour);
        if(weather==2&&!Winter)v*=i==8||i==13||i==11?1.9:1.12;
        if(!Winter&&Distance(x,y,spotX,spotY)<95)v*=pred?(season==2?3:1.6):1.24;
        if(feedLife>0&&Distance(x,y,feedX,feedY)<87){
            double scent=Clamp((clock-feedMatures)/10,0,1)*Clamp(feedLife/24,0,1);
            v*=pred?1-.06*scent:1+1.15*scent;
        }
        v*=SpeciesBaitFit(i,food,baseFood,Daylight(hour),Math.Max(0,b-level));
        v*=BaitPreference(i,food,baseFood,b,level);
        double regional=(b-p)/Math.Max(1,1+(e.Max-e.Min)*.10);
        return v/(1+.20*regional*regional);
    }
    int Choose(double x,double y,int food,double level,bool likely,int style=-1){
        int[] present=local[place];
        var weights=new double[present.Length];
        double b=LakeDepth(x,y);Habitat at=HabitatAt(x,y,b);
        int best=-1,last=-1;double totalWeight=0,max=0;
        for(int k=0;k<present.Length;k++){
            double w=ChanceAtHabitat(present[k],x,y,food,level,b,at,style);
            if(!(w>0))continue;
            weights[k]=w;totalWeight+=w;last=present[k];
            if(w>max){best=present[k];max=w;}
        }
        if(last<0)return -1;
        if(likely)return best;
        double target=rand.NextDouble()*totalWeight;
        for(int k=0;k<weights.Length;k++){
            if(weights[k]<=0)continue;
            target-=weights[k];
            if(target<0)return present[k];
        }
        return last; // only the last positive entry, should floating point round up
    }
    double Rate(double x,double y,int food,double level,int style=-1){
        double b=LakeDepth(x,y),sum=0;Habitat at=HabitatAt(x,y,b);
        foreach(int i in local[place])sum+=ChanceAtHabitat(i,x,y,food,level,b,at,style);
        return sum<=0?0:Clamp(Math.Sqrt(sum/(Sea?5:4.5)),.34,2.4);
    }
    void SetTrap(Hole hole){
        hole.number=Enumerable.Range(1,TrapLimit).First(n=>Trap(n)==null);
        hole.flag=1;hole.target=-1;hole.trapAge=hole.trapPressure=hole.trapSample=0;
        hole.trapBait=BaitBase(bait)==5?bait:5;
        hole.trapSettle=TrapMinSoak+rand.NextDouble()*22;
        hole.trapThreshold=BiteDraw();
    }
    void StepTrap(Hole h,double dt){
        if(h.flag<=0)return;
        h.trapAge+=dt;
        double active=Math.Min(dt,h.trapAge-h.trapSettle);
        if(active<=0)return;
        // One raised flag briefly disturbs only nearby holes. Each trap still
        // has its own soak, random draw and local bait/depth evaluation.
        if(trapCalm>0&&Distance(h.x,h.y,trapLastX,trapLastY)<190)return;
        double z=LakeDepth(h.x,h.y)-.45;
        if(h.trapAge>=h.trapSample){
            h.trapQuality=EncounterQuality(8,h.x,h.y,h.trapBait,z);
            h.trapSample=h.trapAge+.72;
        }
        h.trapPressure+=active*h.trapQuality*.013;
        if(h.trapPressure<h.trapThreshold)return;
        int target=Choose(h.x,h.y,h.trapBait,z,false,8);
        if(target<0){h.trapPressure=0;h.trapThreshold=BiteDraw();return;}
        h.target=target;h.flag=0;
        trapCalm=11+rand.NextDouble()*7;trapLastX=h.x;trapLastY=h.y;
    }
    void PlaceTipUp(Hole hole){
        if(hole.flag>=0){Tell("Здесь уже стоит жерлица.");return;}
        if(TrapCount>=TrapLimit){Tell("Уже стоят пять жерлиц. Снимите одну, чтобы переставить.");return;}
        if(!LoadHookPortion())return;
        SetTrap(hole);Tell("Жерлица №"+hole.number+" установлена   •   "+TrapCount+" / "+TrapLimit);
    }
    void QuickTipUp(){
        if(!Winter||state!=Play.Ready||held)return;
        if(LoanerRodSelected){Tell("Своя снасть и смена способа ловли — F5.");return;}
        if(method!=8)SetGear(8);
        var hole=Near(ax,ay)??holes.Where(h=>h.flag<0&&Distance(feetX,feetY,h.x,h.y)<=26)
            .OrderBy(h=>Distance(feetX,feetY,h.x,h.y)).FirstOrDefault();
        if(hole==null){Tell("Жерлица выбрана. Пробурите лунку или подойдите к свободной.");return;}
        if(hole.flag>=0){Tell("Здесь уже стоит жерлица. Выберите другую лунку.");return;}
        if(Distance(feetX,feetY,hole.x,hole.y)>26){Tell("Жерлица выбрана. Подойдите к выбранной лунке.");return;}
        px=hole.x;py=hole.y;
        PlaceTipUp(hole);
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
                    PlaceTipUp(hole);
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
            px=ax+(perfect?0:err*(ax-640)*.84)+wind*(lowCast?1.2:5.5);
            py=ay-(perfect?0:err*212);
            SnapToWater(ref px,ref py);
            state=Play.Air;elapsed=0;Sound(0);
        }
    }
    void BeginWait(){
        if(!RodStationCanLand(px,py)||!LoadHookPortion()){state=Play.Ready;held=false;elapsed=0;return;}
        state=Play.Wait;rodOrigin=handY;wiggle=handLift=0;elapsed=interest=slack=0;actionAge=5;actionScore=0;
        StartBiteWatch();
        castX=px;castY=py;lineLeft=1;
        lureDepth=method==2?.4:method==4?.1:CanDepth?Math.Min(depth,LakeDepth(px,py)):LakeDepth(px,py);
        ResetRetrieveReadout();
        if(method==1)PutFeed(px,py,92,9);
        if(IceJig)InitEcho();
        if(LivePresentation)Tell("Дайте живцу освоиться. Ищите бровку и выставляйте спуск чуть выше дна");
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
        state=Play.Result;held=false;elapsed=0;notice=0;landingStart=clock;gaffRequested=false;gaffSelectedProgress=0;
        record=grams>best[species];
        price=ValueOf(species,grams);
        fishXP=CatchExperience(species,grams,perfect);
        Sound(3);
    }
    void Claim(bool release){
        if(state!=Play.Result)return;
        SkipLanding();CaptureProfileCatch();
        total++;counts[species]++;best[species]=Math.Max(grams,best[species]);
        int previousLevel=AnglerLevel;
        xp+=release?ReleaseExperience(fishXP):fishXP;
        if(!release)coins+=price;
        int n=quest%need.Length;
        bool ok=new[]{true,Predator(species),release,grams>1000,method==1||lureDepth>=LakeDepth(px,py)-.45,ActiveLure}[n];
        if(ok&&++progress>=need[n]){int pay=QuestPay;progress=0;quest++;coins+=pay;Tell("Задание выполнено!  +"+pay+" монет");Sound(3);}
        if(AnglerLevel>previousLevel)Tell("Получен уровень "+AnglerLevel+"   •   Проверьте новые снасти и водоёмы");
        held=false;
        if(IceJig&&Near(px,py)!=null){
            // A new drop into the same hole, not a return to the overhead map.
            int history=logCount;
            double timing=echoTick, previousDepth=depth;
            BeginWait();
            depth=Clamp(previousDepth,.045,baseDepth-.02);
            logCount=history;echoTick=timing;
            if(notice<=0)Tell(release?"Рыба отпущена. Снасть снова опускается.":"Рыба продана. Снасть снова опускается.");
        }else{
            if(IceJig)depth=12;
            state=Play.Ready;elapsed=0;
        }
        Save();
    }
    void Step(double dt){
        if(paused||overlay!=0)return;
        clock+=dt;notice-=dt;soundWait-=dt;
        if(menu||state==Play.Result)return;
        MoveRod(dt);
        hour=(hour+dt/60)%24;feedLife-=dt;spotTime-=dt;
        if(spotTime<=0)NewSpot();
        TickAllTraps(dt);
        StepRodStations(dt);
        if(Winter&&(state==Play.Ready||state==Play.Walk)){
            int dx=(keys.Contains(Keys.D)?1:0)-(keys.Contains(Keys.A)?1:0);
            int dy=(keys.Contains(Keys.S)?1:0)-(keys.Contains(Keys.W)?1:0);
            if(dx!=0||dy!=0){
                state=Play.Ready;
                double speed=dt*(ShiftHeld?340:178)/Math.Sqrt(dx*dx+dy*dy);
                feetX+=dx*speed;feetY+=dy*speed;
                SnapToWater(ref feetX,ref feetY);
                ax=feetX;ay=feetY;
            }
        }
        elapsed+=dt;
        switch(state){
            case Play.Walk:
                double d=Distance(feetX,feetY,px,py);
                if(d<6+dt*260){
                    feetX=ax=px;feetY=ay=py;state=Play.Ready;held=false;elapsed=0;
                    Tell(Near(px,py)==null?"На месте. Зажмите ЛКМ или пробел для бурения.":"У лунки   •   ЛКМ или пробел");
                }else{
                    feetX+=(px-feetX)*dt*260/d;feetY+=(py-feetY)*dt*260/d;
                    SnapToWater(ref feetX,ref feetY);
                }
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
            case Play.Wait:
                double oldLine=lineLeft;
                WaitFish(dt);
                TrackRetrieve(dt,oldLine);
                break;
            case Play.Bite:
                TakeStep(dt);
                break;
            case Play.Fight: Fight(dt);break;
        }
    }
    void WaitFish(double dt){
        actionAge+=dt;
        if(!MetalIce)wetAge+=dt;
        if(IceJig){UpdateEcho(dt);return;}
        double effort=1,b=LakeDepth(px,py);
        if(held){
            lineLeft-=dt*(method==2||method==3?.085:.16)*(1+ReelBoost)*ReelPace;
            if(method!=2&&method!=3){
                double k=Math.Min(1,dt*.16*ReelPace/Math.Max(.01,lineLeft));
                px+=(640-px)*k;py+=(LandingY-py)*k;
            }
        }
        if(method==2||method==3){
            if(method==2){
                castX+=dt*sidePull*23;
                SnapToWater(ref castX,ref castY);
                lureDepth=SurfacePlug?Clamp(lureDepth+(.095-lureDepth)*Math.Min(1,dt*4.6),.07,.23):
                    Clamp(lureDepth+dt*((held?-.49*ReelPace:1.12*BaitSinkModifier(bait))-Clamp(raiseSpeed*.002,-1.2,1.2)),.35,b);
                effort=held?(actionAge<1.6?1.08:.62):actionAge<2.6?1.44:0;
            }
            px=640+(castX-640)*lineLeft;py=LandingY+(castY-LandingY)*lineLeft;
        }
        if(method==3||method==9){
            double target=b;
            lureDepth=Clamp(lureDepth+dt*(.82*BaitSinkModifier(bait)-Clamp(raiseSpeed*.004,-1,3)),.12,target);
            effort=actionAge<2.9?actionScore:.035;
        }
        if(method==4){
            slack=Math.Max(0,slack+dt*(held?-.95*ReelPace:.18+Math.Abs(wind)*.022));lineLeft-=dt*.049;
            px+=dt*(wind*4+8+CurrentSpeed);
            effort=slack<.72&&actionAge<3?1.4:.14;
            if(slack>1){Miss("Слишком много слабины. Подтягивайте шнур чаще.");return;}
        }
        if(method==0||method==5||method==1||method==10){
            if(method==0)px+=(wind*.9+CurrentSpeed)*dt;
            lureDepth=method==1||method==10?b:Math.Min(depth,b);
            if(LivePresentation)effort=.95;
            if(held)effort*=.1;
        }
        SnapToWater(ref px,ref py);
        lureDepth=Math.Min(lureDepth,LakeDepth(px,py));
        if(lineLeft<=0){ResetRod();Tell("Леска смотана. Выберите точку нового заброса.");return;}
        double intensity=LivePresentation?.014:ActiveLure?(method==9?.065:.089):.124;
        if(Encounter(dt,effort*BaitWorkModifier(bait)*(perfect?1.09:1),intensity)){
            int target=Choose(px,py,bait,lureDepth,false);
            if(target<0){DelayBiteWatch(5,5);return;}
            species=target;Take(LivePresentation?2.35:1.75);
        }
    }
}
