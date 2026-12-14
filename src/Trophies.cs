using System;
partial class Game {
    const int TrophyBlue=0x65baff;
    readonly int[] trophyAt=new int[CountFish],blueAt=new int[CountFish];
    enum CatchRank { Ordinary, Trophy, Blue }
    CatchRank Rank(int i,int weight){
        return weight>=blueAt[i]?CatchRank.Blue:weight>=trophyAt[i]?CatchRank.Trophy:CatchRank.Ordinary;
    }
    int RankColor(CatchRank rank){return rank==CatchRank.Blue?TrophyBlue:rank==CatchRank.Trophy?Gold:Ice;}
    int Premium(CatchRank rank){return rank==CatchRank.Blue?4:rank==CatchRank.Trophy?2:1;}
    int MaximumGrams(int i){return (int)Math.Round(high[i]*1000);}
    const double GoldTrophyChance=.025,BlueTrophyChance=.0004;
    const double OrdinaryRollEnd=1-GoldTrophyChance-BlueTrophyChance,GoldRollEnd=1-BlueTrophyChance;
    // A single roll determines rank. Loaded records still use the original
    // integer-gram thresholds and don't change rank after the update.
    int CatchWeight(int i,double roll){
        int small=(int)(low[i]*1000);
        if(roll<OrdinaryRollEnd)return Math.Min(trophyAt[i]-1,small+(int)((trophyAt[i]-small)*Math.Pow(roll/OrdinaryRollEnd,2.1)));
        if(roll<GoldRollEnd)return Math.Min(blueAt[i]-1,trophyAt[i]+(int)((blueAt[i]-trophyAt[i])*Math.Pow((roll-OrdinaryRollEnd)/GoldTrophyChance,1.55)));
        return Math.Min(MaximumGrams(i),blueAt[i]+(int)((MaximumGrams(i)-blueAt[i]+1)*Math.Pow((roll-GoldRollEnd)/BlueTrophyChance,1.6)));
    }
    double StrikeWindow(double normal,CatchRank rank){
        return normal*(rank==CatchRank.Blue?.61:rank==CatchRank.Trophy?.77:.92)+HookGrace;
    }
    void Cup(int x,int y,CatchRank rank){
        int color=RankColor(rank);
        Oval(x-7,y-3,8,9,color,255,false,2);Oval(x+7,y-3,8,9,color,255,false,2);
        Box(x-7,y-9,14,7,color);Oval(x,y-3,14,12,color,255,true);
        Box(x-2,y+2,4,6,color);Box(x-7,y+7,14,3,color);
        Box(x-5,y-7,2,5,Light,200);
    }
    void TrophyThresholds(int i){
        for(int k=0;k<2;k++){
            CatchRank rank=k==0?CatchRank.Trophy:CatchRank.Blue;
            int x=817+184*k,weight=k==0?trophyAt[i]:blueAt[i];
            Tile(x,345,178,58,Ink);
            Cup(x+18,363,rank);
            Txt(k==0?"Трофей  ×2":"Синий трофей  ×4",x+36,363,15,RankColor(rank),false,1,136);
            Txt("от "+Weight(weight),x+89,386,16,Light,true);
        }
    }
}
