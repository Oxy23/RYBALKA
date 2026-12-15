using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

partial class Game {
    void VerifySpeciesEcology(StringBuilder report){
        var signatures=new HashSet<string>();
        var guide=new StringBuilder("Вид;Любимые сезоны;Лучшие часы в первый сезон;Глубина участка в игре, м;Положение приманки;Водоёмы;Приманки;Места;Тактика\n");
        var depthsByWater=new List<double>[places.Length];
        for(int w=0;w<places.Length;w++){
            depthsByWater[w]=new List<double>();
            for(int sector=0;sector<WaterSectorCount;sector++){
                var surface=WaterFootprint.For(w,sector,false);
                for(int y=215;y<643;y+=15)for(int x=100;x<1190;x+=24)
                    if(surface.Contains(x,y))depthsByWater[w].Add(SectorDepthAt(w,sector,x,y));
                foreach(var mark in SectorDepthMarks(w,sector))
                    if(surface.Contains(mark.x,mark.y))depthsByWater[w].Add(SectorDepthAt(w,sector,mark.x,mark.y));
            }
        }
        double savedHour=hour;
        int savedSeason=season;
        try{
            for(int i=0;i<CountFish;i++){
                var p=ecology[i];
                Check(p!=null&&signatures.Add(p.Seasons+"|"+p.Rhythm+"|"+p.Min+"|"+p.Max+"|"+p.Zone+"|"+p.Habitat),
                    "distinct researched profile for "+fish[i]);
                Check(p.Baits.All(c=>Eats(i,FoodId(c))),"guide does not recommend an incompatible bait for "+fish[i]+" "+p.Baits);
                season=p.Seasons[0]-'0';
                double goodSeason=SeasonAffinity(i);int other=(season+2)%4;
                season=other;
                Check(SeasonAffinity(i)>0&&SeasonAffinity(i)<=goodSeason,"a secondary or off season does not hard-lock "+fish[i]);
                Check(waters[i].Any(w=>depthsByWater[w-'0'].Any(d=>d>=p.Min&&d<=p.Max)),
                    "preferred bottom band exists on playable water for "+fish[i]);
                double shallow=(p.Min+p.Max)*.5;
                Check(DepthAffinity(p,shallow)>DepthAffinity(p,p.Max+7),"target area depth helps "+fish[i]);
                const double b=6;
                double ideal=ForageDepth(i,b),opposite=ideal>3?.12:b;
                Check(ideal>=0&&ideal<=b&&HorizonWeight(i,b,ideal)>HorizonWeight(i,b,opposite),
                    "guide describes a working lure horizon for "+fish[i]);
                string watersList=string.Join(" / ",waters[i].Select(c=>places[c-'0']));
                guide.AppendLine(fish[i]+";"+GuideSeason(i)+";"+PeakRhythmHours(i,p.Seasons[0]-'0')+
                    ";"+GuideDepthRange(i)+";"+horizonLabels[(int)p.Zone]+";"+watersList+";"+BestBaits(i)+";"+p.Habitat+";"+p.Tactic);
            }
            season=3;hour=18;SelectWater(3);SetGear(6);
            Check(Chance(7,609,435,0,LakeDepth(609,435)-.1)>0,
                "carp still has a nonzero chance out of its best season");
            Check(Chance(3,609,435,5,1.8)==0,"new affinity does not bypass live-bait diet");
            season=2;SelectWater(4);hour=Sunset;
            double zb=LakeDepth(760,408);
            Check(Chance(6,760,408,6,zb-.5)>Chance(6,760,408,6,.16)*2,
                "zander lure works better near bottom than at surface");
            Check(Chance(2,760,408,2,.47)>Chance(2,760,408,2,zb-.1)*1.32,
                "bleak favors surface rather than bream's bottom");
            File.WriteAllText("tests/fish-ecology-guide.csv",guide.ToString(),Encoding.UTF8);
            PanelMode(1);selected=6;showAllJournalBait=showJournalWaters=false;cachedPanel=0;Shot("ecology-zander");
            selected=3;cachedPanel=0;Shot("ecology-bream");
            selected=112;cachedPanel=0;Shot("ecology-cod");PanelMode(0);
        }finally{hour=savedHour;season=savedSeason;}
        report.AppendLine("160 independent ecology profiles: compatible baits, off-season chance, terrain depth, lure horizon and guide verified");
    }
}
