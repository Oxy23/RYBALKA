using System;
using System.Globalization;
using System.IO;
using System.Linq;

partial class Game {
    enum FeedingZone {Bottom,NearBottom,Mid,Upper}
    enum PreferredTerrain {Bank,Edge,EdgePit,Open,Flat}
    sealed class FishEcology {
        internal readonly string Seasons,Baits,Habitat,Tactic;
        internal readonly double Min,Max;
        internal readonly FeedingZone Zone;
        internal readonly PreferredTerrain Terrain;
        internal readonly FishRhythm Rhythm;
        internal FishEcology(string[] row){
            Seasons=row[1];Rhythm=(FishRhythm)Enum.Parse(typeof(FishRhythm),row[2]);
            Min=double.Parse(row[3],CultureInfo.InvariantCulture);Max=double.Parse(row[4],CultureInfo.InvariantCulture);
            Zone=(FeedingZone)Enum.Parse(typeof(FeedingZone),row[5]);
            Baits=row[6];Habitat=row[7];Tactic=row[8];Terrain=(PreferredTerrain)Enum.Parse(typeof(PreferredTerrain),row[9]);
        }
    }
    static FishEcology[] ecology;
    static FishEcology[] LoadFishEcology(){
        var result=new FishEcology[CountFish];
        using(var reader=new StreamReader(Resource("fish-ecology.txt"))){
            string line;
            while((line=reader.ReadLine())!=null){
                if(line.Length==0||line[0]=='#')continue;
                string[] row=line.Split('|');
                int id;
                if(row.Length!=10||!int.TryParse(row[0],out id)||id<0||id>=result.Length||result[id]!=null)
                    throw new InvalidDataException("Fish ecology record: "+line);
                var p=new FishEcology(row);
                if(p.Seasons.Length==0||p.Seasons.Distinct().Count()!=p.Seasons.Length||
                    p.Seasons.Any(c=>c<'0'||c>'3')||p.Min<.3||p.Max<=p.Min||p.Max>32||
                    p.Baits.Length==0||p.Baits.Any(c=>"0123456789AB".IndexOf(c)<0)||
                    string.IsNullOrEmpty(p.Habitat)||string.IsNullOrEmpty(p.Tactic))
                    throw new InvalidDataException("Fish ecology settings for "+id);
                result[id]=p;
            }
        }
        if(result.Any(p=>p==null))throw new InvalidDataException("Incomplete fish ecology catalog");
        return result;
    }
    double SeasonAffinity(int id){
        string order=ecology[id].Seasons;
        int rank=order.IndexOf((char)('0'+season));
        // A season is a weight, not a calendar gate. Winter catches on a
        // warm-water species remain uncommon rather than mathematically impossible.
        return rank==0?1.27:rank==1?1.10:rank>=2?.99:.83;
    }
    static double DepthAffinity(FishEcology p,double depth){
        double outside=Math.Max(0,Math.Max(p.Min-depth,depth-p.Max));
        double t=outside/(.68+.21*(p.Max-p.Min));
        return .72+.38/(1+t*t);
    }
    double ForageDepth(int id,double bottom){
        var p=ecology[id];
        switch(p.Zone){
            case FeedingZone.Bottom:return Math.Max(.05,bottom-.12);
            case FeedingZone.NearBottom:
                double rise=Math.Min(Math.Max(.23,bottom*.12),1.25);
                if((id==6||id==96)&&!Winter&&Daylight(hour)<.5)rise*=.83;
                return Math.Max(.08,bottom-rise);
            case FeedingZone.Mid:return Math.Min(bottom,Math.Max(.23,bottom*(Winter?.70:.57)));
            default:return Math.Min(bottom,Math.Max(.17,Math.Min(1.05,bottom*.28)));
        }
    }
    double HorizonWeight(int id,double bottom,double level){
        var zone=ecology[id].Zone;
        double spread=zone==FeedingZone.Upper?.80:zone==FeedingZone.Mid?Math.Max(1.05,bottom*.23):
            zone==FeedingZone.NearBottom?Math.Max(1.05,bottom*.13):Math.Max(.81,bottom*.095);
        double delta=(level-ForageDepth(id,bottom))/spread;
        // Less suitable horizons still work. Do not square-multiply two
        // separate horizon penalties in the same selection score.
        return .30+.70/(1+.70*delta*delta);
    }
    double TerrainAffinity(int id,Habitat at,double bottom){
        switch(ecology[id].Terrain){
            case PreferredTerrain.Bank:return at==Habitat.Shallow?1.17:at==Habitat.Pit?.87:bottom<3.2?1.07:.96;
            case PreferredTerrain.Edge:return at==Habitat.Slope?1.19:at==Habitat.Flat?.94:1.0;
            case PreferredTerrain.EdgePit:return at==Habitat.Pit||at==Habitat.Slope?1.14:at==Habitat.Shallow?.87:1;
            case PreferredTerrain.Open:return at==Habitat.Flat&&bottom>=2.2?1.14:at==Habitat.Shallow?.91:1;
            default:return at==Habitat.Flat?1.14:at==Habitat.Pit?.96:1;
        }
    }
    double RigAffinity(int id,int baitBase,int style){
        int rank=ecology[id].Baits.IndexOf(BaitSymbol(baitBase));
        if(rank<0||style<0)return 1;
        bool bottom=ecology[id].Zone==FeedingZone.Bottom||ecology[id].Zone==FeedingZone.NearBottom;
        if(baitBase==4)return style==4?1.11:1;
        if(baitBase==5)return style==5||style==8||style==10?1.06:1;
        if(baitBase==6)return style==3||style==9?1.10:1;
        if(baitBase==7)return style==11||style==2?1.08:1;
        if(baitBase==8)return style==7?1.08:1;
        if(baitBase==11)return style==9?1.11:1;
        return bottom&&(style==1||style==10||style==6)?1.07:!bottom&&style==0?1.07:1;
    }
    static string GuideDepth(double m){return m.ToString("0.#",CultureInfo.GetCultureInfo("ru-RU"));}
    string GuideSeason(int id){
        return string.Join(" / ",ecology[id].Seasons.Select(c=>seasons[c-'0'].ToLowerInvariant()));
    }
    string GuideDepthRange(int id){
        var p=ecology[id];
        return GuideDepth(p.Min)+"–"+GuideDepth(p.Max)+" м";
    }
    static readonly string[] horizonLabels={"у самого дна","в придонном слое","в толще воды","ближе к поверхности"};
    bool showJournalWaters;
    void DrawEcologyGuide(int id){
        var p=ecology[id];
        Txt("Лучшие сезоны: "+GuideSeason(id),828,553,14,Gold,false,0,350);
        Txt("Участок "+GuideDepthRange(id)+"  ·  "+horizonLabels[(int)p.Zone],828,576,14,ReferenceText,false,0,350);
        Txt("Где: "+p.Habitat,828,598,13,ReferenceText,false,0,350);
        Txt(p.Tactic,828,620,13,ReferenceText,false,0,350);
        Txt("Игровые ориентиры, не гарантия улова",828,641,12,ReferenceMuted,false,0,350);
    }
}
