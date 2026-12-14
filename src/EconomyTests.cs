using System;
using System.Linq;
using System.Text;

partial class Game {
    // This is a market benchmark for landed, sold fish, not a promise of
    // income per minute: bites, missed strikes and breaks aren't simulated.
    void EconomyTests(StringBuilder log){
        const int trials=10000,starterCoins=80;
        menu=false;overlay=0;season=1;SelectWater(0);hour=6;weather=0;
        SetGear(0);feedLife=0;spotX=spotY=-1000;
        quest=progress=0;
        Check(owned.All(mask=>mask==1)&&equipped.All(i=>i==0),"a new player gets the full starter loadout");
        Check(Owns(1,0)&&Owns(LineSlot,0)&&Owns(8,0)&&Cost(LineSlot,0)<=starterCoins/3&&LineStock(0)>0,
              "free entry rig and affordable line supply");

        int early=Cost(1,1)+Cost(LineSlot,1)+Cost(8,1);
        int middle=Cost(1,4)+Cost(LineSlot,4)+Cost(8,4);
        int top=Cost(1,9)+Cost(LineSlot,9)+Cost(8,9);
        Check(Cost(1,1)<=starterCoins&&early>starterCoins&&early<160,"first upgrade is affordable and first rig is attainable");
        Check(middle>=5*early&&top>=8*middle,"medium and high tackle are longer term goals");
        int oldPike=OldOrdinaryPrice(5,3500),currentPike=ValueOf(5,3500)/Premium(Rank(5,3500));
        int oldRoach=OldOrdinaryPrice(0,350),currentRoach=ValueOf(0,350)/Premium(Rank(0,350));
        Check(currentRoach>=3&&currentRoach<=.65*oldRoach,"shore farm price is cut without zero payouts");
        Check(currentPike>=.62*oldPike&&currentPike<=.85*oldPike&&currentPike>2*currentRoach,
              "larger specimens preserve a material payout advantage");
        for(int i=0;i<CountFish;i++){
            int t=trophyAt[i],b=blueAt[i],cap=MaximumGrams(i);
            int a=ValueOf(i,t-1),gold=ValueOf(i,t),blue=ValueOf(i,b);
            Check(a>0&&gold>a&&blue>gold&&ValueOf(i,cap)>=blue,"trophy sale retains positive price jumps");
        }

        // Deterministic market sample from the actual species selection and
        // weight roll on the starter lake at morning, shallow float + worm.
        Random previous=rand;
        rand=new Random(71001);
        int[][] draws=new int[trials][];
        try{
            for(int j=0;j<trials;j++){
                int id=Choose(668,532,0,1.5,false);
                int weight=CatchWeight(id,rand.NextDouble());
                draws[j]=new[]{id,weight,ValueOf(id,weight)};
            }
        }finally{rand=previous;}
        int[] sorted=draws.Select(row=>row[2]).OrderBy(v=>v).ToArray();
        double ordinary=draws.Where(row=>Rank(row[0],row[1])==CatchRank.Ordinary).Average(row=>row[2]);
        double gross=sorted.Average();
        Check(ordinary>=6&&ordinary<=17&&sorted[trials/2]>=4,"ordinary starter income neither deadlocks nor prints money");

        int[] catches=new int[1000];
        for(int run=0;run<catches.Length;run++){
            int wallet=starterCoins,j=0;
            while(wallet<early&&j<25){
                wallet+=draws[(run*31+j)%trials][2];
                j++;
                if(j==need[0])wallet+=QuestPay;
            }
            catches[run]=j;
        }
        Array.Sort(catches);
        Check(catches[900]<=8,"first complete upgrade is not blocked by unlucky catches");
        log.AppendFormat("economy / shore landed sales n={0} mean {1:F2}, ordinary {2:F2}, median {3}, P90 {4} coins\n",
            trials,gross,ordinary,sorted[trials/2],sorted[trials*9/10]);
        log.AppendFormat("economy / roach 350 g: {0}->{1}; pike 3500 g: {2}->{3}; starter/medium/top rig {4}/{5}/{6} coins\n",
            oldRoach,currentRoach,oldPike,currentPike,early,middle,top);
        log.AppendFormat("economy / first upgrade with 80 starting coins + {0} first quest: median {1}, P90 {2} sold catches\n",
            QuestPay,catches[500],catches[900]);
    }

    int OldOrdinaryPrice(int i,int weight){
        double kg=weight*.001;
        double size=Clamp((kg-low[i])/(high[i]-low[i]),0,1);
        double combat=1+Math.Min(.8,Math.Sqrt(kg)*.12)+(Predator(i)?.13:0);
        return Math.Max(5,(int)Math.Round((8+13*Math.Sqrt(kg)+1.55*kg)*scarcity[i]*combat*(1+.35*size)));
    }
}
