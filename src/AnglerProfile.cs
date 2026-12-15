using System;
using System.IO;
using System.Linq;

partial class Game {
    const string AnglerFormat="ANGLER1";
    readonly int[] profileTracked=new int[CountFish],profileGold=new int[CountFish],profileBlue=new int[CountFish];
    readonly int[] profilePeak=new int[CountFish],profilePeakWeight=new int[CountFish];
    bool profileStatsChanged;

    // Legacy profiles already record experience, catches and personal
    // best weights. They don't record complete historical trophy counts
    // or the line force in each fight, so neither is backfilled.
    void CaptureProfileCatch(){
        if(state!=Play.Result||species<0||species>=CountFish||grams<=0)return;
        profileTracked[species]++;
        profileStatsChanged=true;
        CatchRank rank=Rank(species,grams);
        if(rank==CatchRank.Blue)profileBlue[species]++;
        else if(rank==CatchRank.Trophy)profileGold[species]++;

        double force=ProfileCatchPeak();
        if(!(force>0)||double.IsInfinity(force))return;
        int measured=Math.Max(1,(int)Math.Round(Math.Min(1e6,force)*1000));
        if(measured>profilePeak[species]||measured==profilePeak[species]&&grams>profilePeakWeight[species]){
            profilePeak[species]=measured;
            profilePeakWeight[species]=grams;
        }
    }

    static long AnglerXPFor(int level){
        long n=Math.Max(0,level-1);
        return 100*n+40*n*(n-1);
    }
    int AnglerLevel{
        get{
            int lo=1,hi=10000;
            while(lo<hi){
                int mid=(lo+hi+1)/2;
                if(AnglerXPFor(mid)<=xp)lo=mid;else hi=mid-1;
            }
            return lo;
        }
    }
    int AnglerRecord(int[] scores,int[] tiebreaker){
        int winner=-1;
        for(int i=0;i<CountFish;i++){
            if(counts[i]==0||scores[i]<=0)continue;
            if(winner<0||scores[i]>scores[winner]||
              (scores[i]==scores[winner]&&tiebreaker!=null&&tiebreaker[i]>tiebreaker[winner]))winner=i;
        }
        return winner;
    }
    int AnglerPastCatches{get{return Math.Max(0,total-profileTracked.Sum());}}

    void WriteAnglerStats(){
        // All fields are whole numbers for locale-independent, lossless
        // parsing. A sibling file keeps the base format compatible.
        if(!profileStatsChanged)return;
        try{
            string path=savePath+".angler";
            string[] lines=new string[CountFish+1];
            lines[0]=AnglerFormat;
            for(int i=0;i<CountFish;i++)
                lines[1+i]=profileTracked[i]+" "+profileGold[i]+" "+profileBlue[i]+" "+profilePeak[i]+" "+profilePeakWeight[i];
            File.WriteAllLines(path+".tmp",lines);
            if(File.Exists(path))File.Replace(path+".tmp",path,null,true);else File.Move(path+".tmp",path);
            profileStatsChanged=false;
        }catch(IOException){
            Tell("Не удалось записать статистику рыболова");
        }catch(UnauthorizedAccessException){
            Tell("Нет доступа к статистике рыболова");
        }
    }
    void ReadAnglerStats(){
        profileStatsChanged=false;
        foreach(int[] data in new[]{profileTracked,profileGold,profileBlue,profilePeak,profilePeakWeight})
            Array.Clear(data,0,data.Length);
        try{
            string path=savePath+".angler";
            if(!File.Exists(path))return;
            string[] lines=File.ReadAllLines(path);
            if(lines.Length!=CountFish+1||lines[0]!=AnglerFormat)return;
            for(int i=0;i<CountFish;i++){
                string[] cells=lines[i+1].Split(new[]{' '});
                if(cells.Length!=5)continue;
                int tracked,gold,blue,peak,weight;
                if(!int.TryParse(cells[0],out tracked)||!int.TryParse(cells[1],out gold)||!int.TryParse(cells[2],out blue)||
                   !int.TryParse(cells[3],out peak)||!int.TryParse(cells[4],out weight))continue;
                if(tracked<0||tracked>counts[i]||gold<0||blue<0||(long)gold+blue>tracked||
                   peak<0||weight<0||weight>best[i]||(peak==0)!=(weight==0)||tracked==0&&peak!=0)continue;
                profileTracked[i]=tracked;profileGold[i]=gold;profileBlue[i]=blue;profilePeak[i]=peak;profilePeakWeight[i]=weight;
            }
        }catch(IOException){
            Tell("Не удалось прочитать статистику рыболова");
        }catch(UnauthorizedAccessException){
            Tell("Нет доступа к статистике рыболова");
        }
    }
}
