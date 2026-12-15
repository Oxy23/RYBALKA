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

    void DrawRodStations(){
        if(!RodStationsRelevant)return;
        Card(22,421,262,118);
        Txt("УДОЧКИ НА ПОДСТАВКАХ",35,438,13,Ice);
        for(int i=0;i<RodStationCount;i++){
            int index=i;
            bool active=i==rodStationIndex;
            RodStationFrame f=rodStations[i];
            Play stage=active?state:f==null?Play.Ready:f.Stage;
            bool biting=stage==Play.Bite,wet=stage==Play.Wait||biting;
            string label=biting?"Поклёвка":stage==Play.Fight?"Рыба на крючке":stage==Play.Result?"Улов":
                wet?"Заброшена":stage==Play.Air||stage==Play.Charge?"Заброс":i==0?"Своя снасть":"Снасть базы";
            int x=35+82*i,y=452;
            int color=biting?0xf9ac56:active?Gold:wet?0x355e67:Blue;
            Tile(x,y,77,66,color,245,5);
            Txt("F"+(5+i),x+38,y+16,16,active||biting?Ink:Light,true);
            Txt(label,x+38,y+38,11,active||biting?Ink:Ice,true,1,71);
            if(active)Txt("В руках",x+38,y+54,11,Ink,true);
            else if(biting&&f!=null)Bar(x+9,y+52,60,1-f.Elapsed/Math.Max(.01,f.BiteTime),Red,8);
            Hit(x,y,77,66,()=>SelectRodStation(index));
        }
    }
    void DrawParkedRods(){
        if(menu||Winter)return;
        for(int i=0;i<RodStationCount;i++){
            RodStationFrame f=rodStations[i];
            if(i==rodStationIndex||f==null||!f.Wet||f.Water!=place||f.Season!=season)continue;
            int x=(int)f.X,y=(int)f.Y,root=512+126*i;
            bool biting=f.Stage==Play.Bite;
            double pulse=biting?2.5*Math.Sin(clock*17+i):0;
            int tint=biting?0xffab62:0xc2d6d6;
            // Each physical outfit rests at a different point on the bank.
            Line(root-15,665,root+9,609+pulse,0x151c20,5,220);
            Line(root-10,661,root+10,609+pulse,tint,2,238);
            Line(root+9,609+pulse,x,y,tint,1,105);
            Oval(x,y,biting?26:12,biting?10:5,tint,biting?227:182,false,1.3f);
            Tile(x-17,y-25,35,17,biting?0x935232:Ink,226,4);
            Txt("F"+(5+i),x,y-17,11,Light,true);
        }
    }
}
