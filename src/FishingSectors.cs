using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

partial class Game {
    const int WaterSectorCount=5;
    int waterSector,sectorPreviewWater,sectorMapReturn;
    readonly int[] rememberedSectors=new int[10];
    readonly double[][] sectorDepthLabels=new double[10*WaterSectorCount][];
    bool sectorSettingsDirty;
    static readonly string[][] sectorNames={
        new[]{"Сосновый берег","Кувшинковая бухта","Затопленная коса","Тёмная яма","Каменный свал"},
        new[]{"Мельничный плёс","Заводь за мельницей","Стрежень","Яма под обрывом","Речной перекат"},
        new[]{"Горный плёс","Тихий карман","Струя порога","Чаша под скалой","Каменная гряда"},
        new[]{"Берёзовый берег","Камышовый карман","Старая канава","Прудовая яма","Затопленный сад"},
        new[]{"Берег плотины","Мелкий залив","Старое русло","Яма у плотины","Каменная бровка"},
        new[]{"Камышовый берег","Тихая протока","Слияние рукавов","Омут в дельте","Песчаная коса"},
        new[]{"Городской спуск","Тихий причал","Фарватер","Яма у опоры","Каменная насыпь"},
        new[]{"Байкальский берег","Галечная бухта","Подводная полка","Глубина под скалами","Каменный мыс"},
        new[]{"Ленский берег","Протока у косы","Средняя струя","Яма у столбов","Каменистый перекат"},
        new[]{"Берег фьорда","Тихая бухта","Глубокий пролив","Впадина фьорда","Подводный риф"}
    };
    static int ValidSector(int s){return Math.Max(0,Math.Min(WaterSectorCount-1,s));}
    static string SectorName(int water,int sector){return sectorNames[water][ValidSector(sector)];}
    static string SectorTip(int water,int sector){
        bool sea=water==9,river=water==1||water==2||water==5||water==6||water==8;
        switch(sector){
            case 1:return sea?"Укрытая от течения бухта с пологим дном.":river?"Мелкий защищённый рукав рядом с основным течением.":"Тёплое мелководье с тростником, полкой и кромкой глубины.";
            case 2:return sea?"В проливе глубина и течение меняются вдоль свала.":river?"Русловая ложбина и бровки с обеих сторон струи.":"Затопленное русло или полка: ищите переходы между глубинами.";
            case 3:return sea?"Глубокая впадина с крутым краем и вторым желобом.":"Выраженная яма и ступени на подходе к ней.";
            case 4:return sea?"Гребень рифа с каменистыми террасами.":"Неровный каменистый край: бугры, бровки и короткие свалы.";
            default:return "Прибрежная зона с отмелью, свалами и отдельными ямами.";
        }
    }
    string SectorDepthLabel(int water,int sector){
        int key=water*WaterSectorCount+ValidSector(sector);
        var range=sectorDepthLabels[key];
        if(range==null)range=sectorDepthLabels[key]=SectorDepthRange(water,sector);
        return N(range[0])+"–"+N(range[1])+" м";
    }

    void OpenSectorMap(int water,bool fromWorld){
        if(!WaterOpen(water)){Tell(places[water]+" откроется на уровне "+waterLevel[water]);return;}
        if(!menu&&(state!=Play.Ready||paused||HasWetParkedRods())){Tell("Перед переездом смотайте снасти: F5–F7 и R.");return;}
        sectorPreviewWater=water;sectorMapReturn=fromWorld?4:0;
        ResetSectorMapPreview();
        PanelMode(7);
    }
    void CloseSectorMap(){PanelMode(sectorMapReturn);}
    void ChooseSectorFromMap(int sector){
        if(!WaterOpen(sectorPreviewWater))return;
        int target=ValidSector(sector);
        if(menu){
            if(sectorPreviewWater!=place)SelectWater(sectorPreviewWater);
            waterSector=target;
        }else{
            if(sectorPreviewWater!=place||state!=Play.Ready||paused||HasWetParkedRods()){CloseSectorMap();return;}
            TravelSector(target);
        }
        RememberSector();
        PanelMode(0);
        Tell(places[place]+"  •  "+SectorName(place,waterSector));
        Save();
    }
    void RememberSector(){
        if(rememberedSectors[place]==waterSector)return;
        rememberedSectors[place]=waterSector;sectorSettingsDirty=true;
    }
    void ReadSectorPreferences(){
        sectorSettingsDirty=false;Array.Clear(rememberedSectors,0,rememberedSectors.Length);
        try{
            string path=savePath+".sectors";
            if(!File.Exists(path))return;
            string[] words=File.ReadAllText(path).Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
            for(int i=0;i<Math.Min(words.Length,rememberedSectors.Length);i++){
                int n;
                if(int.TryParse(words[i],out n)&&n>=0&&n<WaterSectorCount)rememberedSectors[i]=n;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void WriteSectorPreferences(){
        if(!sectorSettingsDirty)return;
        string path=savePath+".sectors",temp=path+".tmp";
        File.WriteAllText(temp,string.Join(" ",rememberedSectors));
        if(File.Exists(path))File.Replace(temp,path,null,true);else File.Move(temp,path);
        sectorSettingsDirty=false;
    }

    class SectorVisit {
        public readonly List<Hole> Holes=new List<Hole>();
        public double X=640,Y=570,TrapCalm,TrapX,TrapY;
    }
    readonly SectorVisit[] sectorVisits=new SectorVisit[WaterSectorCount];
    int tripSectorWater=-1,tripSectorSeason=-1;
    bool HasSectorTrip{get{return tripSectorWater==place&&tripSectorSeason==season&&
        sectorVisits[waterSector]!=null&&ReferenceEquals(holes,sectorVisits[waterSector].Holes);}}
    void ResetSectorTrip(){
        for(int i=0;i<WaterSectorCount;i++)sectorVisits[i]=new SectorVisit();
        tripSectorWater=place;tripSectorSeason=season;holes=sectorVisits[waterSector].Holes;
        trapCalm=trapLastX=trapLastY=0;
    }
    void ClearWaterTrip(){
        tripSectorWater=tripSectorSeason=-1;
        holes=new List<Hole>();
    }
    void TravelSector(int next){
        if(next==waterSector)return;
        ClearRodStations();
        if(!HasSectorTrip)ResetSectorTrip();
        var from=sectorVisits[waterSector];
        from.X=feetX;from.Y=feetY;from.TrapCalm=trapCalm;from.TrapX=trapLastX;from.TrapY=trapLastY;
        waterSector=next;
        var dest=sectorVisits[next];holes=dest.Holes;
        px=ax=feetX=dest.X;py=ay=feetY=dest.Y;
        trapCalm=dest.TrapCalm;trapLastX=dest.TrapX;trapLastY=dest.TrapY;
        feedLife=0;held=false;state=Play.Ready;elapsed=0;
        if(IceJig)depth=12;
        NewSpot();bgId=-1;
    }
    int CountSectorTraps(){
        if(!HasSectorTrip)return holes.Count(h=>h.flag>=0);
        return sectorVisits.Sum(v=>v.Holes.Count(h=>h.flag>=0));
    }
    Hole FindSectorTrap(int number){
        if(!HasSectorTrip)return holes.Find(h=>h.flag>=0&&h.number==number);
        foreach(var v in sectorVisits){
            var found=v.Holes.Find(h=>h.flag>=0&&h.number==number);
            if(found!=null)return found;
        }
        return null;
    }
    int SectorOfTrap(Hole target){
        if(HasSectorTrip)for(int i=0;i<WaterSectorCount;i++)if(sectorVisits[i].Holes.Contains(target))return i;
        return waterSector;
    }
    void ClearSectorTraps(){
        if(!HasSectorTrip){foreach(var h in holes)h.flag=-1;return;}
        foreach(var v in sectorVisits){
            foreach(var h in v.Holes)h.flag=-1;
            v.TrapCalm=0;
        }
    }
    void TickAllTraps(double dt){
        trapCalm-=dt;
        if(!Winter)return;
        foreach(var h in holes)if(h.flag>0)StepTrap(h,dt);
        if(!HasSectorTrip)return;
        // Remote sectors use their own terrain and disturbance, but the same weather/time.
        int here=waterSector;
        double calm=trapCalm,tx=trapLastX,ty=trapLastY;
        try{
            for(int i=0;i<WaterSectorCount;i++)if(i!=here){
                var v=sectorVisits[i];
                if(v.Holes.Count==0)continue;
                waterSector=i;trapCalm=v.TrapCalm-dt;trapLastX=v.TrapX;trapLastY=v.TrapY;
                foreach(var h in v.Holes)if(h.flag>0)StepTrap(h,dt);
                v.TrapCalm=trapCalm;v.TrapX=trapLastX;v.TrapY=trapLastY;
            }
        }finally{waterSector=here;trapCalm=calm;trapLastX=tx;trapLastY=ty;}
    }
}
