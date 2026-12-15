using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
partial class Game {
    const int CountFish=160;
    int place;
    static readonly string[] places={"Сосновое озеро","Река у мельницы","Горный порог","Берёзовый пруд","Водохранилище","Камышовая дельта","Набережная","Скалы Байкала","Ленские столбы","Северное море"};
    static readonly string[] waterTips={"Тихая вода","Умеренное течение","Быстрое течение","Заросшие отмели","Глубинные бровки","Тёплое мелководье","Городское течение","Крутой свал","Сильное течение","Приливы и отливы"};
    static readonly string[] methods={"012345","012345","0243","0152","01235","01235","012345","012345","012345","9:02"};
    static readonly double[] flow={0,6,14,0,1,3,7,0,10,0};
    static readonly double[] scaleDepth={1,.95,.78,.51,1.31,.68,1.04,1.56,1.14,1.86};
    bool Sea{get{return place==9;}}
    double CurrentSpeed{get{return Sea?8*Math.Sin(hour*.51):flow[place];}}
    string Options{get{return Winter?"67;8":Sea||methods[place].IndexOf('1')<0?methods[place]:methods[place]+":";}}
    string SeasonTip{get{return Sea?(new[]{"Сельдь подходит к пирсу. Возьмите креветку и настройте спуск.","На приливе ищите стаи у поверхности. Попробуйте блесну.","Стаи хищников охотятся у пирса. Подбрасывайте пилькер над дном.","Море не замерзает. Ищите треску на глубине с пилькером."})[season]:seasonTips[season];}}
    static readonly string[] fish=new string[CountFish],diet=new string[CountFish],waters=new string[CountFish];
    static readonly double[] high=new double[CountFish],low=new double[CountFish],pref=new double[CountFish];
    static readonly char[] group=new char[CountFish];
    int[][] local=new int[10][];
    static Stream Resource(string name){return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);}
    void Catalog(){
        string[] foodList={"01239","0123","0249","01239","02356789","5678","568","013","025679","0568","0123","012457","0589","02479","25679","4567","029","123","02479","0279","0589","05","5678","5678"};
        double[] depths={2,1.5,.7,4.6,2.7,2.6,5,3.4,2.8,5.8,1.6,1.4,5.6,2,3,1.5,2,1.5,3,1,5,6,8,2};
        using(var reader=new StreamReader(Resource("catalog.txt"))){
            for(int i=0;i<CountFish;i++){
                string[] row=reader.ReadLine().Split(new[]{'|'});fish[i]=row[0];waters[i]=row[1];group[i]=row[2][0];
                int type=group[i]-'a';
                high[i]=double.Parse(row[3],System.Globalization.CultureInfo.InvariantCulture);
                trophyAt[i]=int.Parse(row[4]);blueAt[i]=int.Parse(row[5]);
                low[i]=high[i]*(high[i]<1?.18:.078);pref[i]=depths[type];diet[i]=foodList[type];if(i==6||i==96)diet[i]+="7";
                if(waters[i].Contains("9"))diet[i]+=("vqtcs".Contains(row[2])?"A":"AB");
            }
        }
        SetFishTraits();
        for(int p=0;p<10;p++)local[p]=Enumerable.Range(0,CountFish).Where(i=>waters[i].Contains(p.ToString())).ToArray();
    }
    static bool Predator(int i){return "efgijmopwx".IndexOf(group[i])>=0;}
    // Strict live-fish diet, distinct from the broader behavioral "predator"
    // flag above. Catalog IDs are stable across save versions.
    static readonly HashSet<int> liveFishEaters=new HashSet<int>{
        // Perches, pikes, zander/bersh, large trout/charr and large inland predators.
        4,5,6,8,9,12,14,15,28,41,44,45,46,54,55,56,57,58,59,68,83,94,95,96,97,99,101,102,103,
        // Cod family, piscivorous flatfish and offshore/pelagic predators.
        112,114,115,116,117,118,119,120,122,124,128,132,133,134,135,136,141,143,144,146,147,148,
        152,153,156,157,158,159
    };
    bool TakesLiveFish(int i){return liveFishEaters.Contains(i);}
    string FoodOptions{get{return BaitCatalogueOptions(method,Sea);}}
    int FoodId(char c){return BaitId(c);}
    bool Eats(int i,int food){
        if(i<0||i>=CountFish||food<0||food>=foods.Length)return false;
        int b=BaitBase(food);
        if(b==5)return TakesLiveFish(i);
        if(b<0||b>11)return false;
        // Bream, common coarse fish and bottom feeders take these in nature;
        // the old group-level table was too narrow for a few of these staples.
        if(b==2&&(group[i]=='d'||group[i]=='b'||i==10||i==11||i==21))return true;
        if(b==9&&(i==1||i==3||i==7||i==10||i==16))return true;
        if(b==4&&"ilno".IndexOf(group[i])>=0)return true;
        return diet[i].IndexOf("0123456789AB"[b])>=0;
    }
    double BaitPreference(int i,int food,int b,double bottom,double level){
        double weight=BaitWeight(food),baseWeight=BaitWeight(b);
        bool winterMetal=MetalIce&&(Balance?b==8:b==7);
        if(winterMetal){
            weight=LureMass;baseWeight=Balance?14:9;
        }else if(food==b)return 1; // keep the incoming pace of starter tackle
        double relative=Clamp(Math.Log(Math.Max(.01,weight)/Math.Max(.01,baseWeight)),-2,2);
        double mouth=Clamp(Math.Log(high[i]/2.1)*.34,-.67,.67);
        double size=Math.Exp(relative*mouth*(BaitIsArtificial(food)?.78:.60));
        double above=Math.Max(0,bottom-level);
        double factor=1;
        bool trout="ino".IndexOf(group[i])>=0,river=Sea||CurrentSpeed>=4;
        bool bottomFish="djgmquvw".IndexOf(group[i])>=0,smallCoarse="acq".IndexOf(group[i])>=0;
        if(winterMetal){
            double winterFit=BaitClass(food)=="Вибы"?(i==6||i==96?1.16:i==4?.91:1)*(above<1.15?1.09:.89):1;
            return Clamp(size*winterFit,.36,2.4);
        }
        switch(BaitClass(food)){
            case "Насекомые":
                factor=trout||group[i]=='l'?1.43:bottomFish?.74:1;
                factor*=level<.55?1.31:level>1.8?.64:1;
                break;
            case "Попперы":
                factor=above>.55&&level<.55?(group[i]=='p'||group[i]=='f'?1.25:1):.55;
                if(bottomFish)factor*=.73;
                break;
            case "Спиннербейты":
                factor=(group[i]=='f'||i==4||i==15?1.29:.92)*(above>.32?1.10:.82);
                break;
            case "Вибы":
                factor=(i==6||i==96||group[i]=='w'?1.25:1)*(.73+.34*Math.Exp(-.62*above*above));
                break;
            case "Пилькеры":
                factor=(Sea&&above<1.3?1.20:.91)*(group[i]=='w'?1.12:1);
                break;
            case "Мормышки":
                factor=(i==4||i==25||smallCoarse?1.14:.89)*(Winter?1.05:.75);
                break;
            case "Вертушки":
                factor=(trout||i==4||i==99?1.29:1)*(river?1.17:.96);
                factor*=level<1.6?1.13:above<.5&&bottom>3?.81:1;
                if(trout)factor*=weight<6?1.31:weight>12?.58:1;
                break;
            case "Колебалки":
                factor=group[i]=='f'||i==15||Sea&&TakesLiveFish(i)?1.34:1;
                factor*=weight>=13&&bottom>=3?1.22:weight>=13?.84:1;
                break;
            case "Воблеры":
                double target=b==6?Math.Min(bottom,1.8+.083*weight):Math.Min(bottom,.40+.055*weight);
                factor=(.68+.56*Math.Exp(-.44*Math.Pow(level-target,2)))*(TakesLiveFish(i)?1.13:.87);
                break;
            case "Силикон":
                factor=(.75+.42*Math.Exp(-.85*above*above))*(bottomFish?1.23:1);
                if(weight>=12)factor*=bottom>3.1?1.16:.83;
                break;
        }
        // Distinctions within the natural families are deliberately small,
        // but favor the matching hatch, a surface meal, or a bottom presentation.
        switch(food){
            case 12: if(smallCoarse||i==3)factor*=1.24;break;                  // manure worm
            case 14: case 16: if(bottomFish&&above<.95)factor*=1.24;break;     // lobworm/dendrobaena
            case 17: if(i==0||i==4||i==20)factor*=1.18;break;
            case 18: if(i==3||i==10||i==16)factor*=1.21;break;
            case 19: case 20: if(bottomFish&&above<.9)factor*=1.25;break;     // bloodworm
            case 21: factor*=trout&&river?1.50:river?1.19:.90;break;         // caddis
            case 23: case 24: if(i==11||i==21||trout)factor*=1.19;break;
            case 26: if(trout&&level<.6)factor*=1.19;break;                   // mayfly
            case 27: if(smallCoarse||i==3)factor*=1.26;break;                  // barley
            case 28: if(i==3||i==7||i==33)factor*=1.27;break;                  // peas
            case 29: case 30: if(smallCoarse||i==1)factor*=1.15;break;
            case 32: if(bottomFish&&Sea)factor*=1.23;break;                   // squid strip
            case 33: if(Sea&&TakesLiveFish(i))factor*=1.39;break;             // cut herring
        }
        return Clamp(size*factor,.31,2.65);
    }
    void SelectWater(int where){
        ClearRodStations();
        if(place!=where){place=where;ClearWaterTrip();}
        waterSector=0;SetGear(Options[0]-'0');
    }
}
