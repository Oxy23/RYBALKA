using System;
using System.IO;
using System.Linq;
using System.Text;

partial class Game {
    double ChanceAt(int id,int food,double at,double z){
        hour=at;
        return Chance(id,760,441,food,z);
    }

    string PeakRhythmHours(int id,int s){
        season=s;
        var strengths=Enumerable.Range(0,24).Select(h=>FishActivity(id,h+.5)).ToArray();
        double edge=strengths.Max()*ActivityPeakShare;
        var groups=new System.Collections.Generic.List<string>();
        for(int h=0;h<24;){
            if(strengths[h]<edge){h++;continue;}
            int start=h;while(h<24&&strengths[h]>=edge)h++;
            groups.Add(start.ToString("00")+":00–"+h.ToString("00")+":00");
        }
        return string.Join(" / ",groups);
    }

    void FishRhythmTests(StringBuilder log){
        rand=new Random(6629);menu=false;overlay=0;paused=false;
        season=2;SelectWater(4);weather=1;feedLife=0;spotX=300;spotY=405;
        Check(FishActivity(4,11)>3*FishActivity(4,0),"perch favors daylight");
        Check(FishActivity(6,Sunset)>2.7*FishActivity(6,12.4),"zander peaks near the low-light window");
        Check(FishActivity(9,0)>2.8*FishActivity(9,13)&&FishActivity(12,1)>4*FishActivity(12,13),
            "catfish and burbot favor night");
        Check(FishActivity(7,22)>FishActivity(7,12)*1.3,"carp warm-night activity");
        Check(Math.Abs(FishActivity(6,23.999)-FishActivity(6,0))<.003,"no midnight discontinuity");
        double warm=Sunset;season=3;
        Check(warm>Sunset+1&&FishActivity(6,Sunset)>FishActivity(6,warm),"winter twilight occurs earlier");

        season=1;SelectWater(0);weather=1;
        Check(ChanceAt(3,2,7,3.8)>1.15*ChanceAt(3,1,7,3.8)&&ChanceAt(3,5,0,3.8)==0,
            "bream prefers maggot to grain but never takes live fish");
        Check(ChanceAt(7,1,21,3.8)>1.15*ChanceAt(7,0,21,3.8),
            "carp favors corn");
        int spinner=Array.IndexOf(foods,"Серебряная оса");
        int jig=Array.IndexOf(foods,"Виброхвост «Лаймовый ёрш»");
        Check(ChanceAt(4,spinner,9,1.3)>2*ChanceAt(4,spinner,0,1.3),"same spinner differs by time");
        season=2;SelectWater(4);double bottom=LakeDepth(760,441)-.26;
        Check(ChanceAt(6,jig,Sunset,bottom)>2.7*ChanceAt(6,jig,12.1,bottom),"nightfall jig near the bottom favors zander");
        Check(ChanceAt(12,0,1,bottom)>3*ChanceAt(12,0,12,bottom),"night crawlers favor burbot");
        season=1;
        const double x=676,y=523,z=1.18;
        var original=local[place];
        try{
            local[place]=new[]{4,5,6};
            int[] day=new int[CountFish],night=new int[CountFish];
            const int trials=1400;
            for(int j=0;j<trials;j++){
                hour=10;day[Choose(x,y,jig,z,false)]++;
                hour=22;night[Choose(x,y,jig,z,false)]++;
            }
            log.AppendLine("Diel catch mix (1400 weighted draws per period) / perch "+day[4]+" by day, "+night[4]
                +" by night / zander "+day[6]+" by day, "+night[6]+" by night");
            double shift=((night[6]+1.0)/(night[4]+1.0))/((day[6]+1.0)/(day[4]+1.0));
            Check(night[6]>day[6]+35&&day[4]>night[4]+35&&shift>2,
                "same rig/water, species mix actually changes: odds ratio "+shift);
        }finally{local[place]=original;}

        weather=0;SelectWater(0);
        var csv=new StringBuilder("Вид;Режим в игре;Лучшие часы летом;Лучшие часы зимой;Предпочитаемые приманки\n");
        for(int i=0;i<CountFish;i++){
            string summer=PeakRhythmHours(i,1),winter=PeakRhythmHours(i,3);
            Check(summer.Length>0&&winter.Length>0&&BestBaits(i).Length>0,"species has a profile and bait recommendations");
            csv.AppendLine(fish[i]+";"+rhythmLabels[(int)fishRhythm[i]]+";"+summer+";"+winter+";"+BestBaits(i));
        }
        File.WriteAllText("tests/fish-rhythms.csv",csv.ToString(),Encoding.UTF8);
        season=1;SelectWater(4);hour=18;PanelMode(1);selected=6;cachedPanel=0;
        Shot("diel-zander");
        showAllJournalBait=true;Shot("diel-zander-all-bait");showAllJournalBait=false;
        season=3;SelectWater(0);hour=2;selected=12;cachedPanel=0;
        Shot("diel-burbot");PanelMode(0);
        log.AppendLine("160 daily profiles / seasonal sunrise / diet whitelist / best hours CSV and journal OK");
    }
}
