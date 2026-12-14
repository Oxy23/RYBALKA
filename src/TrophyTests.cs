using System;
using System.Text;
partial class Game {
    double TrophyBattle(int id,int weight){
        state=Play.Ready;held=false;mx=640;my=360;handX=mx;handY=my;
        px=788;py=426;species=id;grams=weight;perfect=false;
        dial[Reel]=27;runRandom=new Random(14);StartFight();
        int ticks=0;
        for(;ticks<5000&&state==Play.Fight;ticks++){
            if(surge>0){Release();mx=640+(int)fishDir*230;my=493;}
            else{Press();mx=640;my=340;}
            Step(.02);
        }
        Check(state==Play.Result,"trophy battle "+fish[id]+" "+weight+" left "+distance+" stamina "+stamina);
        return ticks*.02;
    }
    void TrophyTests(StringBuilder log){
        for(int i=0;i<CountFish;i++){
            int t=trophyAt[i],b=blueAt[i],cap=MaximumGrams(i);
            Check(t>(int)(1000*low[i])&&t<b&&b<cap,"weight bounds "+i);
            Check(Rank(i,t-1)==CatchRank.Ordinary&&Rank(i,t)==CatchRank.Trophy&&
                  Rank(i,b-1)==CatchRank.Trophy&&Rank(i,b)==CatchRank.Blue,"gram thresholds "+i);
            Check(ValueOf(i,t)>=2*ValueOf(i,t-1)&&ValueOf(i,b)>=2*ValueOf(i,b-1),"price steps "+i);
            Check(CatchWeight(i,OrdinaryRollEnd-1e-9)<t&&CatchWeight(i,OrdinaryRollEnd)==t&&
                  CatchWeight(i,GoldRollEnd-1e-9)<b&&CatchWeight(i,GoldRollEnd)==b&&CatchWeight(i,.999999999)==cap,"distribution "+i);
        }
        Check(StrikeWindow(2,CatchRank.Blue)<StrikeWindow(2,CatchRank.Trophy)&&
              StrikeWindow(2,CatchRank.Trophy)<StrikeWindow(2,CatchRank.Ordinary),"strike time");
        int gold=0,blue=0;
        for(int j=0;j<100000;j++){
            CatchRank rank=Rank(6,CatchWeight(6,(j+.5)/100000));
            if(rank==CatchRank.Blue)blue++;else if(rank==CatchRank.Trophy)gold++;
        }
        Check(gold==2500&&blue==40,"rate");
        log.AppendLine("160 species: gram boundaries, price jumps, max weight, 100000 rolls "+gold+" gold / "+blue+" blue OK");
        season=2;SelectWater(0);StartTrip();SetGear(2);
        for(int s=0;s<9;s++){equipped[s]=9;owned[s]|=1<<9;}
        quest=progress=0;
        double normal=TrophyBattle(6,trophyAt[6]-1);
        double goldTime=TrophyBattle(6,trophyAt[6]);
        Shot("gold-trophy");int original=coins;int payout=price;Claim(false);
        Check(coins==original+payout&&payout==ValueOf(6,trophyAt[6]),"gold sale");
        double blueTime=TrophyBattle(6,blueAt[6]);
        Shot("blue-trophy");original=coins;payout=price;Claim(false);
        Check(coins==original+payout&&payout==ValueOf(6,blueAt[6]),"blue sale");
        Check(blueTime>goldTime&&goldTime>normal,"trophy endurance");
        log.AppendFormat("Zander: 4999g {0:F2}s, 5000g {1:F2}s, 6500g {2:F2}s\n",normal,goldTime,blueTime);
        best[6]=0;LoadProfile();
        Check(Rank(6,best[6])==CatchRank.Blue,"saved blue");
        quest=progress=0;
        TrophyBattle(5,trophyAt[5]);original=coins;Claim(true);
        Check(coins==original&&Rank(5,best[5])==CatchRank.Trophy,"released trophy");
        PanelMode(1);selected=6;Shot("trophy-journal");PanelMode(0);
        season=2;SelectWater(9);StartTrip();SetGear(9);
        double tuna=TrophyBattle(156,MaximumGrams(156));
        log.AppendLine("95 kg tuna landed: "+tuna.ToString("F2")+"s / sale, release and history OK");
    }
}
