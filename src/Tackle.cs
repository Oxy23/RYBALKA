using System;
using System.IO;
using System.Globalization;
using System.Linq;
partial class Game {
    const int GearKinds=12;
    readonly int[] owned=Enumerable.Repeat(1,GearKinds).ToArray(),equipped=new int[GearKinds];
    readonly double[] scarcity=new double[CountFish];
    static readonly string[] category={"Спиннинги","Поплавочные","Фидеры","Нахлыстовые","Зимние удочки","Донные и морские","Лески","Катушки","Крючки","Балансиры","Зимние блёсны","Ледобуры","Эхолот"};
    static readonly int[] rodSlot={1,2,0,0,3,1,4,4,4,5,5,4};
    static readonly double[] strengthScale={1.12,.84,1.21,.88,1,1.65,1,1,1.04};
    static readonly double[] ratings={1.8,2.7,3.8,5.1,7.2,9.5,12,16,22,32};
    // Keep the first meaningful upgrade within reach of the starter purse.
    // Higher grades are bought as long-term, component-by-component goals.
    static readonly int[] prices={0,80,170,345,630,1040,1650,2570,3850,5850};
    static readonly double[] factors={1,.8,1.05,.94,.85,1.25,.55,.88,.4,.52,.45,.65};
    static readonly int[] tierColor={0x8eabb7,0x68bb9d,0x66e8c1,0x62baff,0x858afe,0xcd86fb,0xff9454,0xff7071,0xffcd62,0xffef99};
    static readonly int[] questPay={30,35,50,45,65,55};
    int RodSlot{get{return rodSlot[method];}}
    int RodTier{get{return equipped[RodSlot];}}
    double ReelBoost{get{return GearTier(7,equipped[7])*.058;}}
    double HookGrace{get{return GearTier(8,equipped[8])*.093;}}
    int QuestPay{get{return questPay[quest%6]+Math.Min(15,3*(quest/6));}}
    double Rating(int slot,int level){return ratings[GearTier(slot,level)]*strengthScale[slot]*ModelFactor(slot,level);}
    int Weakest(int rod){
        int weak=rod;
        foreach(int slot in new[]{6,8})if(Rating(slot,equipped[slot])<Rating(weak,equipped[weak]))weak=slot;
        return weak;
    }
    double RigRating(int rod){int slot=Weakest(rod);return Rating(slot,equipped[slot]);}
    double GearPressure(int weight){
        double force=.24+weight*.00048;
        return Clamp(Math.Sqrt(force/RigRating(RodSlot)),.23,2.6);
    }
    string BreakMessage(){
        int slot=Weakest(RodSlot);
        return (slot==6?"Леска оборвалась":slot==8?"Крючок разогнулся":"Удилище перегружено")+". Ослабьте фрикцион или усильте комплект.";
    }
    static readonly int[][] lureWeights={
        new[]{14,8,11,16,9,20,13,23,17,26,6,12,10,15,19,21,24,28},
        new[]{9,5,8,12,6,16,10,19,14,22,4,7,8,11,13,17,21,24}
    };
    static readonly double[][] lureWidth={
        new[]{1,.72,1.14,.88,1.22,1.08,.76,1.32,1.41,.94,.64,1.31,1.42,.97,1.25,1.52,1.48,1.55},
        new[]{1,1.3,.85,.66,1.46,1.14,.72,1.32,1.62,.92,.78,1.16,.83,1.36,.98,1.25,1.59,1.06}
    };
    int LureWeight(int slot,int i){return lureWeights[slot-9][i];}
    double LureSweep(int slot,int i){return lureWidth[slot-9][i];}
    string ItemName(int slot,int i){return catalogNames[slot][i];}
    int Cost(int slot,int i){
        if(slot==12)return 70;
        if(slot==LineSlot&&i==0)return 20; // starter gear includes the first pack only
        int tier=GearTier(slot,i);
        double value=prices[tier]*factors[slot];
        if(i>=10)value=Math.Max(20,value*ModelFactor(slot,i)+5+(i%4)*5);
        return 5*(int)Math.Round(value/5);
    }
    bool Owns(int slot,int i){
        return i>=0&&i<ShopLimit(slot)&&(slot==12?upgrades[4]>0:(owned[slot]&(1<<i))!=0);
    }
    static string SpecDecimal(double n){return n.ToString("0.00",CultureInfo.GetCultureInfo("ru-RU"));}
    string Stat(int slot,int i){
        if(slot==12)return "Зум и чувствительность";
        if(slot==LineSlot)return N(Rating(slot,i))+" кг  /  "+SpecDecimal(LineDiameterUm(i)/1000d)+" мм";
        if(slot==7)return N(ReelBrake(i))+" кгс   /   +"+(int)Math.Round(GearTier(slot,i)*5.8)+"%";
        if(slot==8)return N(Rating(slot,i))+" кг   /   +"+SpecDecimal(GearTier(slot,i)*.093)+" с";
        if(slot==9||slot==10)return LureWeight(slot,i)+" г    /    ход ×"+SpecDecimal(LureSweep(slot,i));
        if(slot==11)return "+"+(GearTier(slot,i)*10)+"% бурения";
        return N(Rating(slot,i))+" кг";
    }
    void MigrateGear(){
        int[] slots={6,7,11,8};
        for(int i=0;i<4;i++){
            int t=Math.Min(9,upgrades[i]*3);
            owned[slots[i]]=(1<<(t+1))-1;equipped[slots[i]]=t;
        }
    }
    void RestoreGear(int[] a){
        if(a.Length==332){MigrateGear();return;}
        for(int k=0;k<GearKinds;k++){
            int mask=a[332+k],level=a[332+GearKinds+k];
            if(mask<0||mask>=(1<<ShopLimit(k))||(mask&1)==0||level<0||level>=ShopLimit(k)||(mask&(1<<level))==0)throw new InvalidDataException();
            owned[k]=mask;equipped[k]=level;
        }
    }
    // Estimate rarity from the same weighted catch pools used for live play.
    void Market(){
        int savedPlace=place,savedSeason=season,savedMethod=method;
        var probability=new double[CountFish];var samples=new int[CountFish];
        for(place=0;place<10;place++)for(season=0;season<4;season++){
            hour=season==1?13:8;
            foreach(char type in Options){
                method=type-'0';
                foreach(char food in BaitLegacyOptions(method,Sea))foreach(int y in new[]{380,460,550}){
                    int f=FoodId(food);
                    double bottom=LakeDepth(760,y),z=method==4?.1:method==0?Math.Min(1.5,bottom):bottom-.16;
                    double[] pool=local[place].Select(i=>Chance(i,760,y,f,z)).ToArray();
                    double sum=pool.Sum();
                    if(sum<=0)continue;
                    for(int j=0;j<pool.Length;j++){
                        int i=local[place][j];
                        probability[i]+=pool[j]/sum;samples[i]++;
                    }
                }
            }
        }
        for(int i=0;i<CountFish;i++){
            double p=probability[i]/Math.Max(1,samples[i]);
            scarcity[i]=Clamp(Math.Sqrt(.029/Math.Max(.0005,p))*Math.Pow(4.0/waters[i].Length,.32),.62,5.5);
        }
        place=savedPlace;season=savedSeason;method=savedMethod;hour=0;
    }
    string Rarity(int i){return scarcity[i]<1?"Обычная":scarcity[i]<1.65?"Нечастая":scarcity[i]<2.7?"Редкая":"Очень редкая";}
    int ValueOf(int i,int weight){
        double kg=weight*.001;
        double size=Clamp((kg-low[i])/(high[i]-low[i]),0,1);
        double combat=1+Math.Min(.8,Math.Sqrt(kg)*.12)+(Predator(i)?.13:0);
        // Common small fish still sell, but easy shore farming scales much
        // less than targeting larger specimens. Rarity and weight both
        // matter, while medals retain their separate premium.
        double demand=.46+.33*kg/(kg+1.1);
        double rarityValue=Math.Pow(scarcity[i],.88);
        int basePrice=Math.Max(3,(int)Math.Round((8+13*Math.Sqrt(kg)+1.55*kg)*rarityValue*combat*(1+.35*size)*demand));
        return basePrice*Premium(Rank(i,weight));
    }
}
