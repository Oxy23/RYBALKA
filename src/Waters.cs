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
    string Options{get{return Winter?"67;8":methods[place];}}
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
                string[] row=reader.ReadLine().Split('|');fish[i]=row[0];waters[i]=row[1];group[i]=row[2][0];
                int type=group[i]-'a';
                high[i]=double.Parse(row[3],System.Globalization.CultureInfo.InvariantCulture);
                trophyAt[i]=int.Parse(row[4]);blueAt[i]=int.Parse(row[5]);
                low[i]=high[i]*(high[i]<1?.18:.078);pref[i]=depths[type];diet[i]=foodList[type];if(i==6||i==96)diet[i]+="7";
                if(waters[i].Contains("9"))diet[i]+=("vqtcs".Contains(row[2])?"A":"AB");
            }
        }
        for(int p=0;p<10;p++)local[p]=Enumerable.Range(0,CountFish).Where(i=>waters[i].Contains(p.ToString())).ToArray();
    }
    static bool Predator(int i){return "efgijmopwx".IndexOf(group[i])>=0;}
    string FoodOptions{get{return Sea?(method==0?"A":method==2?"76":method==9?"B":"A5"):foodOpts[method];}}
    int FoodId(char c){return c>='A'?c-'A'+10:c-'0';}
    bool Eats(int i,int food){return diet[i].IndexOf("0123456789AB"[food])>=0;}
    void SelectWater(int where){
        place=where;SetGear(Options[0]-'0');
    }
}
