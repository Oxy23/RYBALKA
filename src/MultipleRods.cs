using System;

partial class Game {
    const int RodStationCount=3;
    // F5 is the player's outfit. F6 and F7 are two separately provided
    // starter outfits on the bank, not copies of a purchased rod or reel.
    readonly RodStationFrame[] rodStations=new RodStationFrame[RodStationCount];
    readonly RodStationFrame rodStationForeground=new RodStationFrame();
    int rodStationIndex;
    bool LoanerRodSelected {get{return rodStationIndex>0;}}
    int SelectedRodStation {get{return rodStationIndex;}}

    sealed class RodStationFrame {
        public Play Stage;
        public int Water,Season,Method,Bait,Species,Grams,Price,FishXp;
        public readonly int[] Gear=new int[GearKinds];
        public Random ParkedRandom;
        public bool Perfect,Record,Sideways,LowCast;
        public double FeedX,FeedY,FeedLife,FeedMatures;
        public double AimX,AimY,X,Y,Depth,Elapsed,Power,Interest,Threshold,ActionAge,ActionScore,
                      CastX,CastY,LureDepth,LineLeft,Slack,WetAge,SettleUntil,NextSample,WaterQuality,
                      TakeDirection,TakeDepth,TakeX,TakeY,TakeAcross,BiteTime,HookTime,
                      Origin,HandLift,Wiggle,Twitched;
        public bool Wet {get{return Stage==Play.Wait||Stage==Play.Bite;}}
    }

    static bool IsRodStationMethod(int m){return m==0||m==1||m==5||m==10;}
    bool RodStationLocked {get{
        return held||(state!=Play.Ready&&state!=Play.Wait&&state!=Play.Bite);
    }}
    bool RodStationsRelevant {get{
        if(menu||Winter)return false;
        return LoanerStationMethod()>=0||rodStations[1]!=null||rodStations[2]!=null;
    }}

    void CaptureRodStation(RodStationFrame f){
        f.Stage=state;f.Water=place;f.Season=season;f.Method=method;f.Bait=bait;
        f.Species=species;f.Grams=grams;f.Price=price;f.FishXp=fishXP;
        Array.Copy(equipped,f.Gear,GearKinds);
        f.Perfect=perfect;f.Record=record;f.Sideways=sideways;f.LowCast=lowCast;
        f.AimX=ax;f.AimY=ay;f.X=px;f.Y=py;f.Depth=depth;f.Elapsed=elapsed;f.Power=power;
        f.FeedX=feedX;f.FeedY=feedY;f.FeedLife=feedLife;f.FeedMatures=feedMatures;
        f.Interest=interest;f.Threshold=threshold;f.ActionAge=actionAge;f.ActionScore=actionScore;
        f.CastX=castX;f.CastY=castY;f.LureDepth=lureDepth;f.LineLeft=lineLeft;f.Slack=slack;
        f.WetAge=wetAge;f.SettleUntil=settleUntil;f.NextSample=nextWaterSample;f.WaterQuality=waterQuality;
        f.TakeDirection=takeDirection;f.TakeDepth=takeDepth;f.TakeX=takeX;f.TakeY=takeY;f.TakeAcross=takeAcross;
        f.BiteTime=biteTime;f.HookTime=hookTime;
        f.Origin=rodOrigin;f.HandLift=handLift;f.Wiggle=wiggle;f.Twitched=twitched;
    }
    void RestoreRodStation(RodStationFrame f){
        state=f.Stage;method=f.Method;bait=f.Bait;species=f.Species;grams=f.Grams;price=f.Price;fishXP=f.FishXp;
        Array.Copy(f.Gear,equipped,GearKinds);
        perfect=f.Perfect;record=f.Record;sideways=f.Sideways;lowCast=f.LowCast;
        ax=f.AimX;ay=f.AimY;px=f.X;py=f.Y;depth=f.Depth;elapsed=f.Elapsed;power=f.Power;
        feedX=f.FeedX;feedY=f.FeedY;feedLife=f.FeedLife;feedMatures=f.FeedMatures;
        interest=f.Interest;threshold=f.Threshold;actionAge=f.ActionAge;actionScore=f.ActionScore;
        castX=f.CastX;castY=f.CastY;lureDepth=f.LureDepth;lineLeft=f.LineLeft;slack=f.Slack;
        wetAge=f.WetAge;settleUntil=f.SettleUntil;nextWaterSample=f.NextSample;waterQuality=f.WaterQuality;
        takeDirection=f.TakeDirection;takeDepth=f.TakeDepth;takeX=f.TakeX;takeY=f.TakeY;takeAcross=f.TakeAcross;
        biteTime=f.BiteTime;hookTime=f.HookTime;
        rodOrigin=f.Origin;handLift=f.HandLift;wiggle=f.Wiggle;twitched=f.Twitched;
    }
    int LoanerStationMethod(){
        if(IsRodStationMethod(method)&&BagAvailable(method))return method;
        if(BagAvailable(10))return 10;
        if(BagAvailable(1))return 1;
        if(BagAvailable(0))return 0;
        return BagAvailable(5)?5:-1;
    }
    RodStationFrame NewLoanerStation(int m){
        var f=new RodStationFrame{
            Stage=Play.Ready,Water=place,Season=season,Method=m,
            Depth=m==5?2.5:1.5,AimX=ax,AimY=ay,X=ax,Y=ay,LineLeft=1,
            Bait=FoodId(BaitCatalogueOptions(m,Sea)[0]),Origin=handY,Twitched=1
        };
        char baitCode=BaitSymbol(bait);
        if(m==method&&OwnsBait(bait)&&BaitCatalogueOptions(m,Sea).IndexOf(baitCode)>=0){
            f.Bait=bait;f.Depth=depth;
        }
        // Unrelated family selections are not modified; this outfit itself
        // is fixed to basic hardware and cannot borrow purchases from F5.
        Array.Copy(equipped,f.Gear,GearKinds);
        f.Gear[rodSlot[m]]=f.Gear[LineSlot]=f.Gear[7]=f.Gear[8]=0;
        return f;
    }
    bool SelectRodStation(int index){
        if(index<0||index>=RodStationCount||menu||paused||overlay!=0)return false;
        if(Winter){Tell("Подо льдом используйте жерлицы. Подставки доступны по открытой воде.");return false;}
        if(index==rodStationIndex)return true;
        if(RodStationLocked){Tell("Переключайте удочки после заброса или вываживания.");return false;}
        if(FishingNow&&!IsRodStationMethod(method)){
            Tell("Активную проводку нельзя оставить на подставке.");
            return false;
        }
        RodStationFrame incoming=rodStations[index];
        if(incoming==null){
            int m=LoanerStationMethod();
            if(index==0||m<0){Tell("Здесь нет подходящей снасти для подставки.");return false;}
            incoming=NewLoanerStation(m);
            rodStations[index]=incoming;
        }
        if(incoming.Water!=place||incoming.Season!=season){
            ClearRodStations();
            Tell("При смене места все снасти снимаются с подставок.");
            return false;
        }

        RodStationFrame outgoing=rodStations[rodStationIndex];
        if(outgoing==null)outgoing=rodStations[rodStationIndex]=new RodStationFrame();
        CaptureRodStation(outgoing);
        rodStationIndex=index;
        RestoreRodStation(incoming);
        // A new button press is required after moving to another outfit.
        held=false;sideSpeed=raiseSpeed=0;
        Tell("F"+(5+index)+"  "+gear[method]+(index>0?"  •  Снасть базы":"  •  Ваша снасть")+
            (state==Play.Bite?"  •  Сейчас клюёт":state==Play.Wait?"  •  Заброшена":"  •  Готова к забросу"));
        return true;
    }
    int[] RodStationSaveGear(){
        return LoanerRodSelected&&rodStations[0]!=null?rodStations[0].Gear:equipped;
    }
    void ClearRodStations(){
        if(LoanerRodSelected&&rodStations[0]!=null){
            RestoreRodStation(rodStations[0]);
            state=Play.Ready;held=false;elapsed=0;
        }else if(state==Play.Wait||state==Play.Bite||state==Play.Charge||state==Play.Air){
            state=Play.Ready;held=false;elapsed=0;
        }
        Array.Clear(rodStations,0,rodStations.Length);
        rodStationIndex=0;
    }
    bool HasWetParkedRods(){
        for(int i=0;i<rodStations.Length;i++)if(i!=rodStationIndex&&rodStations[i]!=null&&rodStations[i].Wet)return true;
        return false;
    }
    bool RodStationCanLand(double x,double y){
        if(Winter||!IsRodStationMethod(method))return true;
        for(int i=0;i<rodStations.Length;i++){
            RodStationFrame f=rodStations[i];
            if(i==rodStationIndex||f==null||!f.Wet)continue;
            if(Distance(f.CastX,f.CastY,x,y)<48||Distance(f.X,f.Y,x,y)<35){
                Tell("Выберите отдельную точку. Здесь уже заброшена удочка F"+(5+i)+".");
                return false;
            }
        }
        return true;
    }

    void StepRodStations(double dt){
        if(dt<=0||menu||paused||overlay!=0||Winter||state==Play.Result)return;
        // Don't touch the classic single-rod path until something is parked.
        bool haveWet=false;
        for(int i=0;i<rodStations.Length;i++){
            RodStationFrame f=rodStations[i];
            if(i!=rodStationIndex&&f!=null&&f.Wet&&f.Water==place&&f.Season==season&&IsRodStationMethod(f.Method)){
                haveWet=true;break;
            }
        }
        if(!haveWet)return;

        CaptureRodStation(rodStationForeground);
        bool originalHeld=held;
        double originalNotice=notice;
        string originalNote=note;
        Random originalRandom=rand;
        int newBite=-1;
        try{
            for(int i=0;i<rodStations.Length;i++){
                RodStationFrame f=rodStations[i];
                if(i==rodStationIndex||f==null||!f.Wet||f.Water!=place||f.Season!=season||!IsRodStationMethod(f.Method))continue;
                if(f.ParkedRandom==null)f.ParkedRandom=new Random(originalRandom.Next());
                rand=f.ParkedRandom;
                RestoreRodStation(f);
                held=false; // only the rod in the player's hands can retrieve
                elapsed+=dt;feedLife-=dt;
                Play before=state;
                // Same settling, location, bait and hook-window rules as the
                // controlled rod. Neither path can start a fight without input.
                if(before==Play.Wait)WaitFish(dt);
                else TakeStep(dt);
                if(before==Play.Wait&&state==Play.Bite&&newBite<0)newBite=i;
                CaptureRodStation(f);
            }
        }finally{
            rand=originalRandom;RestoreRodStation(rodStationForeground);
            held=originalHeld;notice=originalNotice;note=originalNote;
        }
        if(newBite>=0){
            Sound(1);
            if(state!=Play.Fight&&state!=Play.Bite&&notice<.5)Tell("Клюёт на F"+(5+newBite)+"   •   Переключитесь и подсекайте");
        }
    }

    void HudRodGlyph(int x,int y,int c,int m){
        // A cork handle, reel, blank, guides and a slightly bowed tip. Different
        // pole and feeder silhouettes let a player identify a stand at a glance.
        Line(x-22,y+15,x-12,y+7,c,4.2f);
        Line(x-12,y+7,x+12,y-10,c,1.9f);
        Line(x+12,y-10,x+21,y-15,c,1.25f);
        Line(x+21,y-15,x+24,y-15,c,1);
        Line(x-3,y+1,x+1,y+7,c,1.9f);
        Oval(x+2,y+7,6.2,6.2,c,255,true);
        Line(x+3,y+6,x+7,y+3,c,1.65f);
        Line(x+7,y+2,x+9,y+5,c,1.65f);
        if(m==0||m==5){
            Line(x+24,y-15,x+24,y-5,c,.75f,211);
            Oval(x+24,y-4,2.4,5.5,c,236,true);
        }else if(m==1||m==10){
            Line(x+24,y-15,x+24,y-7,c,.8f,210);
            Line(x+22,y-6,x+26,y-6,c,2.6f);
        }
    }
    const int RackLeft=1138,RackWidth=126,RackRow=54;
    int RackTop{get{return bathymetry?16:505;}}
    bool OverRodRack{get{return Over(RackLeft,RackTop,RackWidth,RackRow*RodStationCount)&&RodStationsRelevant;}}
    void DrawRodStations(){
        if(!RodStationsRelevant)return;
        // The key label, glyph and light all select the same rod. Dragging a
        // charged cast is still allowed to aim at the water behind the rack.
        int x=RackLeft,y=RackTop,w=RackWidth,rh=RackRow;
        Glass(x,y,w,rh*3,17,HudGraphite,210,HudWhite,65);
        for(int i=0;i<RodStationCount;i++){
            int index=i;
            bool active=i==rodStationIndex;
            RodStationFrame f=rodStations[i];
            Play stage=active?state:f==null?Play.Ready:f.Stage;
            int m=active?method:f!=null?f.Method:LoanerStationMethod();
            bool biting=stage==Play.Bite,wet=stage==Play.Wait||biting;
            int top=y+i*rh,cy=top+rh/2;
            bool hover=Over(x,top,w,rh)&&!held;
            if(i>0)Line(x+12,top,x+w-12,top,HudWhite,.9f,53);
            if(hover)Glass(x+6,top+3,w-12,rh-6,9,0xffffff,31);
            if(active)Glass(x+3,cy-15,4,30,2,HudLime,255);
            int tint=active||hover?HudWhite:0xd9dddd;
            Txt("F"+(5+i),x+23,cy,17,tint,true,active?1:0);
            HudRodGlyph(x+69,cy-1,active?0xd4d8d7:0xafb6b7,m);
            if(biting){
                double remaining=1-(active?elapsed:f.Elapsed)/Math.Max(.01,active?biteTime:f.BiteTime);
                Oval(x+107,cy,19,19,HudAmber,(int)(65+31*Math.Sin(clock*12)),true);
                Oval(x+107,cy,12,12,HudAmber,255,true);
                using(var arc=new System.Drawing.Pen(C(HudAmber,226),1.25f))
                    g.DrawArc(arc,x+97,cy-10,20,20,-90,(float)(359*Clamp(remaining,0,1)));
            }else if(wet){
                Oval(x+107,cy,11,11,0xd3ddd8,214,false,1.5f);
                Oval(x+107,cy,4,4,HudWhite,196,true);
            }else Oval(x+107,cy,11.5,11.5,stage==Play.Fight?HudLime:0x858d90,211,true);
            Hit(x,top,w,rh,()=>SelectRodStation(index));
            if(hover){
                string title=(i==0?"Своя снасть":"Снасть базы")+"  ·  "+(m<0?"Недоступна":gear[m]);
                string status=biting?active?"Клюёт · ПКМ":"Клюёт · переключитесь":stage==Play.Fight?"На крючке":stage==Play.Air||stage==Play.Charge?"Заброс":
                    wet?"В воде":active?"В руках":"На подставке";
                int tipY=bathymetry?186:435;
                Glass(993,tipY,271,62,12,HudGraphite,225,HudWhite,38);
                Txt(title,1007,tipY+18,15,HudWhite,false,1,244);
                Txt(status,1007,tipY+44,14,biting?HudAmber:HudLime,false,1,243);
            }
        }
    }
    void DrawParkedRods(View3D view){
        if(view==null||menu||Winter)return;
        for(int i=0;i<RodStationCount;i++){
            RodStationFrame f=rodStations[i];
            if(i==rodStationIndex||f==null||!f.Wet||f.Water!=place||f.Season!=season)continue;
            int x=(int)f.X,y=(int)f.Y,root=394+179*i;
            bool biting=f.Stage==Play.Bite;
            double pulse=biting?3.5*Math.Sin(clock*17+i):0;
            int tint=biting?HudAmber:0xd2deda;
            float tipX=(float)(root+Clamp((x-root)*.43,-156,156)),tipY=(float)(580+pulse-.15*(540-y));
            if(rodModel==null)rodModel=new RodModel3D();
            V3 seat=View3D.At(root,727,.99f),tip=View3D.At(tipX,tipY,1.81f);
            V3 dir=(tip-seat).Unit;
            RodModel3D.DrawRest(view,seat,tip);
            V3 actual=rodModel.DrawBlank(view,seat+dir*.145f,tip,false,f.Method,biting?.13f:0,0,(float)pulse*.065f);
            V3 entry=View3D.At((float)f.X,(float)f.Y,SceneDistance(f.Y));
            if(f.Method==0||f.Method==5)entry=DrawFloatingTackle3D(view,entry,f);
            else Oval(x,y,biting?29:15,biting?10:5,tint,biting?236:162,false,1.15f);
            rodModel.DrawLine(view,seat+new V3(0,.052f,.03f),actual,entry,false,biting?1.9f:7f);
        }
    }
    void DrawParkedMarkers(){
        for(int i=0;i<RodStationCount;i++){
            RodStationFrame f=rodStations[i];
            if(i==rodStationIndex||f==null||!f.Wet||f.Water!=place||f.Season!=season)continue;
            int x=(int)f.X,y=(int)f.Y;
            bool biting=f.Stage==Play.Bite;
            // The station label must never mask the live antenna.
            if(f.Method==0||f.Method==5)y-=44;
            Glass(x-15,y-28,30,18,6,biting?HudAmber:HudGraphite,biting?245:182);
            Txt("F"+(5+i),x,y-19,12,biting?Ink:HudWhite,true);
        }
    }
}
