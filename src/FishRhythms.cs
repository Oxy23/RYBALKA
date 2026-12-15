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
    static readonly FishRhythm[] fishRhythm=new FishRhythm[CountFish];
    static readonly string[] speciesFood=new string[CountFish];
    static readonly double[] sunUp={5.8,4.7,6.6,8.0},sunDown={19.35,21.1,18.05,16.3};
    double Sunrise{get{return sunUp[season];}}
    double Sunset{get{return sunDown[season];}}

    static void SetFishTraits(){
        if(ecology==null)ecology=LoadFishEcology();
        for(int i=0;i<CountFish;i++){
            fishRhythm[i]=ecology[i].Rhythm;
            speciesFood[i]=ecology[i].Baits;
        }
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
        double fit=rank==0?1.39:rank==1?1.18:rank==2?1.08:.88;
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
