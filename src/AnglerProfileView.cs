using System;
using System.Globalization;
using System.Linq;

partial class Game {
    const int ProfilePageSize=10;
    static readonly CultureInfo AnglerLocale=CultureInfo.GetCultureInfo("ru-RU");
    bool profileSpeciesView,profileOnlyCaught=true;
    int profileSpeciesPage,profileSort,profileSelection=-1;
    static string AnglerNumber(long n){return n.ToString("N0",AnglerLocale);}
    static string AnglerForce(int milli){return (milli/1000d).ToString("0.###",AnglerLocale)+" кгс";}

    void ProfileView(){
        DialogFrame("Профиль рыболова");
        Btn(686,74,201,43,"Сводка",()=>profileSpeciesView=false,!profileSpeciesView,18);
        Btn(898,74,226,43,"Уловы по видам",()=>profileSpeciesView=true,profileSpeciesView,18);
        if(profileSpeciesView)ProfileSpeciesTable();else ProfileOverview();
    }
    void ProfileOverview(){
        Card(96,151,1086,110,Ink,Blue);
        int level=AnglerLevel;
        long start=AnglerXPFor(level),next=AnglerXPFor(level+1);
        Txt("УРОВЕНЬ",122,174,13,Ice);
        Txt(level.ToString(),122,218,43,Gold);
        Box(244,170,1,71,Blue);
        Txt("Опыт     "+AnglerNumber(xp)+" XP",273,178,21,Light);
        Txt("До уровня "+(level+1)+"   •   "+AnglerNumber(next-xp)+" XP",1025,178,17,Aqua,true,1,255);
        Bar(273,204,880,(xp-start)/(double)(next-start),Aqua,14);
        Txt(AnglerNumber(xp-start)+" / "+AnglerNumber(next-start)+" XP на этом уровне",273,235,14,Ice);
        Txt(NextWaterHint(),797,235,14,Aqua,false,1,365);

        ProfileMetric(96,"РЫБ ПОЙМАНО",AnglerNumber(total),Aqua);
        ProfileMetric(370,"ВИДОВ В УЛОВЕ",counts.Count(n=>n>0)+" / "+CountFish,Ice);
        ProfileMetric(644,"ЗОЛОТЫЕ ТРОФЕИ",AnglerNumber(profileGold.Sum()),Gold);
        ProfileMetric(918,"СИНИЕ ТРОФЕИ",AnglerNumber(profileBlue.Sum()),TrophyBlue);

        int heavy=AnglerRecord(best,null),strong=AnglerRecord(profilePeak,profilePeakWeight);
        ProfileRecordCard(96,heavy,"САМАЯ КРУПНАЯ",heavy<0?"":Weight(best[heavy]),"Личный рекорд по весу");
        ProfileRecordCard(641,strong,"САМАЯ СИЛЬНАЯ",strong<0?"":AnglerForce(profilePeak[strong]),
            strong<0?"Пик натяжения будет записан после вываживания":"Пик натяжения   •   Вес "+Weight(profilePeakWeight[strong]));
        Txt(AnglerPastCatches>0?
            "Ранние уловы: "+AnglerNumber(AnglerPastCatches)+". Их количество и лучшие веса сохранены, но не цвета трофеев и сила.":
            "В статистику попадают и проданные, и отпущенные рыбы.",640,626,15,Ice,true,1,1070);
    }
    void ProfileMetric(int x,string label,string value,int color){
        Card(x,273,264,80,Ink,Blue);
        Txt(label,x+15,294,13,Ice);
        Txt(value,x+15,327,26,color);
    }
    void ProfileRecordCard(int x,int id,string label,string value,string explanation){
        Card(x,366,541,228,Ink,Blue);
        Txt(label,x+21,391,14,Aqua);
        if(id<0){
            Txt("Пока нет рекорда",x+270,480,23,Light,true);
            Txt(explanation,x+270,516,15,Ice,true,1,485);
            return;
        }
        if(label=="САМАЯ КРУПНАЯ"&&Rank(id,best[id])!=CatchRank.Ordinary)
            Cup(x+493,392,Rank(id,best[id]));
        FishArt(id,x+138,482,228);
        Txt(fish[id],x+264,455,25,Light,false,1,251);
        Txt(value,x+264,495,31,Gold,false,1,252);
        Txt(explanation,x+264,531,15,Ice,false,1,251);
        Btn(x+263,553,250,27,"Подробнее об улове",()=>ProfileSelectSpecies(id),false,14);
    }

    int[] ProfileSpeciesIds(){
        var ids=Enumerable.Range(0,CountFish);
        if(profileOnlyCaught)ids=ids.Where(i=>counts[i]>0);
        if(profileSort==1)return ids.OrderByDescending(i=>best[i]).ThenBy(i=>fish[i],StringComparer.Create(AnglerLocale,true)).ToArray();
        if(profileSort==2)return ids.OrderBy(i=>fish[i],StringComparer.Create(AnglerLocale,true)).ToArray();
        return ids.OrderByDescending(i=>counts[i]).ThenByDescending(i=>best[i]).ThenBy(i=>fish[i],StringComparer.Create(AnglerLocale,true)).ToArray();
    }
    void ProfileSelectSpecies(int id){
        profileSpeciesView=true;profileSelection=id;
        int at=Array.IndexOf(ProfileSpeciesIds(),id);
        profileSpeciesPage=Math.Max(0,at)/ProfilePageSize;
    }
    void ProfileMovePage(int direction){
        int[] ids=ProfileSpeciesIds();
        if(ids.Length==0)return;
        profileSpeciesPage=Math.Min((ids.Length-1)/ProfilePageSize,Math.Max(0,profileSpeciesPage+direction));
        profileSelection=ids[profileSpeciesPage*ProfilePageSize];
    }
    void ProfileBrowseWheel(int delta){
        if(profileSpeciesView&&delta!=0)ProfileMovePage(delta>0?-1:1);
    }
    void ProfileSpeciesTable(){
        Btn(96,151,171,36,profileOnlyCaught?"Пойманные виды":"Все виды",
            ()=>{profileOnlyCaught=!profileOnlyCaught;profileSpeciesPage=0;profileSelection=-1;},profileOnlyCaught,16);
        string sort=profileSort==1?"По весу рекорда":profileSort==2?"По названию":"По числу уловов";
        Btn(277,151,205,36,sort,
            ()=>{profileSort=(profileSort+1)%3;profileSpeciesPage=0;profileSelection=-1;},false,16);
        int[] ids=ProfileSpeciesIds();
        Txt("Видов: "+ids.Length,510,169,16,Ice);
        if(ids.Length==0){
            Card(96,205,1086,395,Ink,Blue);
            Txt("Пока нет уловов",640,361,26,Light,true);
            Txt("Вернитесь после первой рыбы или посмотрите список всех видов.",640,406,17,Ice,true);
            return;
        }
        int pages=(ids.Length+ProfilePageSize-1)/ProfilePageSize;
        profileSpeciesPage=Math.Max(0,Math.Min(pages-1,profileSpeciesPage));
        int begin=profileSpeciesPage*ProfilePageSize,end=Math.Min(begin+ProfilePageSize,ids.Length);
        int at=Array.IndexOf(ids,profileSelection);
        if(at<begin||at>=end)profileSelection=ids[begin];
        Txt("ВИД",111,209,14,Ice);
        Txt("ПОЙМАНО",467,209,14,Ice,true);
        Txt("РЕКОРД",602,209,14,Ice,true);
        Cup(709,209,CatchRank.Trophy);Cup(777,209,CatchRank.Blue);

        for(int j=begin;j<end;j++){
            int sid=ids[j],row=j-begin,y=226+35*row;
            bool on=sid==profileSelection;
            Tile(96,y,714,32,on?0x365e75:Over(96,y,714,32)?0x294e65:row%2==0?Ink:0x193b51,255,4);
            if(on)Box(100,y+5,3,22,Gold);
            Txt(fish[sid],112,y+15,16,on?Light:Ice,false,1,321);
            Txt(AnglerNumber(counts[sid]),467,y+15,16,on?Light:Ice,true);
            Txt(best[sid]>0?Weight(best[sid]):"—",602,y+15,16,RankColor(Rank(sid,best[sid])),true);
            string marker=counts[sid]>profileTracked[sid]?"*":"";
            Txt(profileGold[sid]+marker,709,y+15,16,Gold,true);
            Txt(profileBlue[sid]+marker,777,y+15,16,TrophyBlue,true);
            Hit(96,y,714,32,()=>profileSelection=sid);
        }
        if(profileSpeciesPage>0)Btn(96,584,115,41,"Назад",()=>ProfileMovePage(-1),false,16);
        if(profileSpeciesPage+1<pages)Btn(694,584,116,41,"Дальше",()=>ProfileMovePage(1),false,16);
        Txt("Страница "+(profileSpeciesPage+1)+" / "+pages,454,604,16,Ice,true);
        if(AnglerPastCatches>0)Txt("* Ранние уловы не входят в счётчик трофеев.",114,647,14,Ice);
        ProfileSpeciesCard(profileSelection);
    }
    void ProfileSpeciesCard(int id){
        Card(826,151,356,474,Ink,Blue);
        Txt(fish[id],1004,178,24,Light,true,1,320);
        FishArt(id,1004,269,225);
        if(best[id]>0&&Rank(id,best[id])!=CatchRank.Ordinary)Cup(1146,218,Rank(id,best[id]));
        Txt("Поймано: "+AnglerNumber(counts[id]),850,354,18,Light);
        Txt("Лучший вес: "+(counts[id]>0?Weight(best[id]):"—"),850,385,18,Light);
        Txt("Пик натяжения: "+(profilePeak[id]>0?AnglerForce(profilePeak[id]):"нет замера"),850,414,16,Aqua);
        Box(849,438,310,1,Blue);
        Cup(859,462,CatchRank.Trophy);
        Txt("Золотых: "+AnglerNumber(profileGold[id]),887,462,17,Gold);
        Txt("от "+Weight(trophyAt[id]),1100,462,14,Ice,true,1,144);
        Cup(859,496,CatchRank.Blue);
        Txt("Синих: "+AnglerNumber(profileBlue[id]),887,496,17,TrophyBlue);
        Txt("от "+Weight(blueAt[id]),1100,496,14,Ice,true,1,144);
        if(counts[id]>profileTracked[id]){
            Txt("Ранние уловы: "+AnglerNumber(counts[id]-profileTracked[id]),850,540,15,Ice);
            Txt("Цвет трофея не записывался",850,564,15,Ice);
        }else if(counts[id]==0)Txt("Этот вид ещё не пойман.",850,540,15,Ice);
    }
}
