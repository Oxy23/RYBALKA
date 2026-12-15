using System;
using System.Linq;

partial class Game {
    // Smooth, circular curves: sunrise, morning, midday, afternoon, sunset,
    // early night, solar midnight, late night. These are game tuning, not hard feeding rules.
    enum FishRhythm { Day, Visual, Dawn, Edge, Twilight, Night, DeepNight, Benthic, Flexible, Pelagic, LateDay, DawnDay }
    const double ActivityPeakShare=.80;
    static readonly double[][] activityCurve={
        new[]{.81,1.30,1.34,1.14,.80,.43,.28,.40}, // Day
        new[]{1.32,1.41,.94,1.08,1.29,.29,.12,.25}, // Visual, e.g. perch and pike
        new[]{1.76,1.30,.64,.65,.90,.36,.25,.58}, // Dawn
        new[]{1.39,.94,.55,.72,1.47,.85,.39,.61}, // Both light transitions
        new[]{1.49,.62,.34,.52,1.74,1.18,.74,.98}, // Twilight, e.g. zander
        new[]{.76,.39,.23,.32,1.08,1.60,1.53,1.13}, // Night, e.g. eels and catfish
        new[]{.54,.22,.11,.18,.84,1.51,1.88,1.49}, // Deep night, e.g. burbot
        new[]{1.24,.88,.62,.76,1.32,1.17,.71,.83}, // Dusk and dawn bottom feeders
        new[]{1.03,1.04,.92,.99,1.08,.90,.71,.91}, // Flexible
        new[]{1.11,1.04,.70,.85,1.24,1.17,.92,.88}, // Pelagic
        new[]{.94,.83,.68,.94,1.53,1.11,.60,.64}, // Late day
        new[]{1.25,1.46,1.25,.99,.70,.36,.29,.61} // Morning and day
    };
    static readonly string[] rhythmLabels={
        "Дневной","Утро и день","Рассвет","Рассвет и закат","Сумерки","Ночной","Глубокая ночь",
        "Утро и вечер","В течение суток","Утро и вечер","Вечер","Утро и день"
    };
    static readonly FishRhythm[] groupRhythm={
        FishRhythm.DawnDay,FishRhythm.Edge,FishRhythm.Day,FishRhythm.Benthic,FishRhythm.Visual,FishRhythm.Visual,
        FishRhythm.Twilight,FishRhythm.LateDay,FishRhythm.Dawn,FishRhythm.Night,FishRhythm.Edge,FishRhythm.Edge,
        FishRhythm.DeepNight,FishRhythm.DawnDay,FishRhythm.Edge,FishRhythm.DawnDay,FishRhythm.Benthic,FishRhythm.Day,
        FishRhythm.Pelagic,FishRhythm.Pelagic,FishRhythm.Benthic,FishRhythm.LateDay,FishRhythm.Twilight,FishRhythm.DawnDay
    };
    static readonly string[] groupFood={
        "290","309","240","290","795","758","658","130","470","056","209","402",
        "509","427","648","765","092","931","290","92A","0A9","A09","B5A","B75"
    };
    static readonly FishRhythm[] fishRhythm=new FishRhythm[CountFish];
    static readonly string[] speciesFood=new string[CountFish];
    static readonly double[] sunUp={5.8,4.7,6.6,8.0},sunDown={19.35,21.1,18.05,16.3};
    double Sunrise{get{return sunUp[season];}}
    double Sunset{get{return sunDown[season];}}

    static void SetFishRhythm(FishRhythm profile,params int[] ids){foreach(int id in ids)fishRhythm[id]=profile;}
    static void SetFishFood(string preferences,params int[] ids){foreach(int id in ids)speciesFood[id]=preferences;}
    static void SetFishTraits(){
        for(int i=0;i<CountFish;i++){
            int category=group[i]-'a';
            fishRhythm[i]=groupRhythm[category];speciesFood[i]=groupFood[category];
        }
        SetFishRhythm(FishRhythm.Day,2,20,23,34,41,43,78,79,98,128,132,137,139,142);
        SetFishRhythm(FishRhythm.Dawn,8,11,15,30,45,54,55,60,61,68,94,134,135);
        SetFishRhythm(FishRhythm.Edge,1,10,14,21,32,49,52,53,59,80,86,101,102,105,107,117,129,136,144,157);
        SetFishRhythm(FishRhythm.Twilight,6,16,25,26,37,44,46,74,89,96,100,108,124,141,148);
        SetFishRhythm(FishRhythm.Night,7,9,28,47,83,92,95,103,116,118,121,125,146,147,151);
        SetFishRhythm(FishRhythm.DeepNight,12,27,104,111);
        SetFishRhythm(FishRhythm.Benthic,3,17,18,24,29,81,82,84,87,90,91,112,113,119,123,126,150,152,154);
        SetFishRhythm(FishRhythm.Flexible,38,39,56,58,66,67,69,71,77,114,115,122,149,158,159);
        SetFishRhythm(FishRhythm.LateDay,33,57,62,64,70,72,97,106,120,127,138,140,145,153);
        SetFishRhythm(FishRhythm.DawnDay,0,4,19,22,42,99,110,156);
        SetFishFood("290",0,3,16,17,18,62,63,64,65);
        SetFishFood("302",1,32);SetFishFood("130",7,33,34);
        SetFishFood("789",4,41,99);SetFishFood("758",5,101);
        SetFishFood("658",6,96);SetFishFood("470",8,13,14,55,60,61);
        SetFishFood("506",9,95,103);SetFishFood("509",12,28,111);
        SetFishFood("402",11,21,93);SetFishFood("750",15,68,94,108);
        SetFishFood("A5B",112,116,117,119,121,122,124,143,147,151,158);
    }
    double SunPhase(double at){
        // Phase 0 at local sunrise and 4 at sunset, wrapped continuously to 8.
        double up=Sunrise, down=Sunset;
        if(at>=up&&at<down)return 4*(at-up)/(down-up);
        if(at<up)at+=24;
        return 4+4*(at-down)/(24-down+up);
    }
    static double ClockGap(double a,double b){
        double d=Math.Abs(a-b);
        return Math.Min(d,24-d);
    }
    double Daylight(double at){
        // A short soft-light transition shortly before and after each solar boundary.
        double span=Math.Min(ClockGap(at,Sunrise),ClockGap(at,Sunset));
        double physical=Clamp(.5+(at>=Sunrise&&at<Sunset?span:-span)/2.5,0,1);
        return physical*physical*(3-2*physical);
    }
    string DayPart{
        get{
            if(ClockGap(hour,Sunrise)<1.15)return "Рассвет";
            if(ClockGap(hour,Sunset)<1.15)return "Сумерки";
            return hour>=Sunrise&&hour<Sunset?"День":"Ночь";
        }
    }
    double FishActivity(int id,double at){
        double phase=SunPhase(at);
        int start=(int)phase&7;
        double f=phase-Math.Floor(phase);
        f=f*f*(3-2*f);
        var curve=activityCurve[(int)fishRhythm[id]];
        double tuned=curve[start]+(curve[(start+1)&7]-curve[start])*f;
        double contrast=Winter?.85:weather==2?.91:1;
        return .84+(tuned-.84)*contrast;
    }

    double SpeciesBaitFit(int id,int food,int b,double light,double above){
        int rank=speciesFood[id].IndexOf(BaitSymbol(b));
        double fit=rank==0?1.32:rank==1?1.16:rank==2?1.07:.86;
        bool visual=fishRhythm[id]==FishRhythm.Day||fishRhythm[id]==FishRhythm.DawnDay||
            fishRhythm[id]==FishRhythm.Dawn||fishRhythm[id]==FishRhythm.Visual;
        if(BaitClass(food)=="Вертушки"&&visual)fit*=.76+.45*light;
        if((id==4||id==99)&&b==7&&food!=7&&BaitClass(food)=="Вертушки")fit*=1.11;
        if((id==5||id==101)&&BaitClass(food)=="Колебалки")fit*=1.14;
        // An imitation fished near the bottom can be more effective for zander
        // in low light. Live bait keeps its strict species whitelist.
        if((id==6||id==96)&&b==6)fit*=1+(1-light)*.24*Clamp(1-above*.6,0,1);
        if((id==9||id==12||id==28||id==95||id==103)&&(b==0||b==5))
            fit*=1+(1-light)*.18*Clamp(1-above*.65,0,1);
        if((b==1||b==3)&&(id==7||id==10||id==33)&&Hot&&above<.8)fit*=1.08;
        return fit;
    }
    string BestBaits(int id){
        string[] labels={"червь","кукуруза","опарыш","тесто","мушки","живец","виброхвост","блёсны","балансир","мотыль","морская наживка","пилькер"};
        var list=speciesFood[id].Select(FoodId).Where(b=>b>=0&&Eats(id,b)).Concat(
            Enumerable.Range(0,BaitLegacyCount).Where(b=>Eats(id,b))).Distinct().Take(3);
        return string.Join("  •  ",list.Select(b=>(id==4||id==99)&&b==7?"вертушки":(id==5||id==101)&&b==7?"колебалки":labels[b]));
    }
    void DrawFishRhythm(int id){
        int x=828,y=443;
        Txt("КЛЁВ  /  "+rhythmLabels[(int)fishRhythm[id]],x,421,14,Aqua);
        double best=0;
        for(int k=0;k<24;k++)best=Math.Max(best,FishActivity(id,k+.5));
        for(int k=0;k<24;k++){
            double at=k+.5,strength=FishActivity(id,at);
            int colour=strength>=ActivityPeakShare*best?Gold:strength>=.68*best?0x4ab6ae:0x36557b;
            Box(x+k*14,y,12,11,colour);
        }
        if(!menu){int now=x+(int)(hour*14);Box(now-1,y-4,2,16,Light);}
        foreach(int k in new[]{0,6,12,18})Txt(k.ToString("00")+":00",x+k*14,y+23,12,Ice);
        Txt("пик",1168,y+23,12,Gold,true);
        Txt("Лучшие наживки и приманки",x,487,13,Aqua);
        Txt(BestBaits(id),x,509,15,Light,false,0,350);
    }
}
