using System;
using System.Globalization;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Game {
    const int ProfilePageSize=10;
    static readonly CultureInfo AnglerLocale=CultureInfo.GetCultureInfo("ru-RU");
    bool profileSpeciesView,profileOnlyCaught=true;
    int profileSpeciesPage,profileSort,profileSelection=-1;
    static string AnglerNumber(long n){return n.ToString("N0",AnglerLocale);}
    static string AnglerForce(int milli){return (milli/1000d).ToString("0.###",AnglerLocale)+" кгс";}

    void ProfileView(){
        DialogFrame("Профиль рыболова");
        FieldAction(737,74,164,43,"Сводка",()=>profileSpeciesView=false,!profileSpeciesView,16);
        FieldAction(910,74,208,43,"Уловы по видам",()=>profileSpeciesView=true,profileSpeciesView,16);
        if(profileSpeciesView)ProfileSpeciesTable();else ProfileOverview();
    }
    void ProfileOverview(){
        int level=AnglerLevel;
        long start=AnglerXPFor(level),next=AnglerXPFor(level+1);
        double fraction=Clamp((xp-start)/(double)(next-start),0,1);
        var mode=g.SmoothingMode;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        Oval(154,205,85,85,ReferenceLine,227,false,4);
        if(fraction>0)using(var pen=new Pen(C(ReferenceAccent),4))
            g.DrawArc(pen,112,163,84,84,-90,(float)(fraction*360));
        g.SmoothingMode=mode;
        Txt(level.ToString(),154,195,30,ReferenceAccent,true,1,55);
        Txt("уровень",154,221,13,ReferenceMuted,true);
        Txt(AnglerNumber(xp)+" XP",235,177,23,ReferenceText);
        Txt("До уровня "+(level+1)+"   ·   "+AnglerNumber(next-xp)+" XP",1015,178,16,ReferenceText,true,1,300);
        FieldPanel(237,201,923,7,ReferenceLine,244,4);
        int width=(int)Math.Round(fraction*923);
        if(width>1)FieldPanel(237,201,width,7,ReferenceAccent,255,4);
        Txt(AnglerNumber(xp-start)+" из "+AnglerNumber(next-start)+" XP на этом уровне",235,231,15,ReferenceMuted,false,0,410);
        Txt(NextWaterHint(),795,231,15,ReferenceAccent,false,1,370);

        FieldPanel(96,271,1086,83,FieldSlate,218,11);
        ProfileMetric(96,"Рыб поймано",AnglerNumber(total),ReferenceText);
        ProfileMetric(367,"Видов в улове",counts.Count(n=>n>0)+" / "+CountFish,ReferenceText);
        ProfileMetric(638,"Золотые трофеи",AnglerNumber(profileGold.Sum()),Gold);
        ProfileMetric(909,"Синие трофеи",AnglerNumber(profileBlue.Sum()),TrophyBlue);

        int heavy=AnglerRecord(best,null),strong=AnglerRecord(profilePeak,profilePeakWeight);
        ProfileRecordCard(96,heavy,true,heavy<0?"":Weight(best[heavy]),"Личный рекорд по весу");
        ProfileRecordCard(646,strong,false,strong<0?"":AnglerForce(profilePeak[strong]),
            strong<0?"Измерьте пик натяжения при вываживании":"Пик натяжения   ·   Вес "+Weight(profilePeakWeight[strong]));
        Txt(AnglerPastCatches>0?
            "Ранние уловы: "+AnglerNumber(AnglerPastCatches)+". Количество и лучший вес сохранены, но сила и цвет трофея неизвестны.":
            "В статистике учитываются и проданные, и отпущенные рыбы.",640,626,15,ReferenceMuted,true,0,1070);
    }
    void ProfileMetric(int x,string label,string value,int color){
        if(x>96)Box(x,286,1,54,ReferenceLine,160);
        Txt(label,x+23,296,15,ReferenceMuted,false,0,216);
        Txt(value,x+23,326,25,color,false,1,215);
    }
    void ProfileRecordCard(int x,int id,bool heavy,string value,string explanation){
        FieldPanel(x,371,536,222,FieldSlate,204,11);
        Txt(heavy?"Самая крупная":"Самая сильная",x+22,397,17,ReferenceText);
        if(id<0){
            // A quiet placeholder, not a fictional fish or record.
            using(var pen=new Pen(C(ReferenceLine),2)){
                var mode=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;
                for(int i=0;i<2;i++)g.DrawBezier(pen,x+240,449+i*6,x+258,436+i*6,x+271,461+i*6,x+296,447+i*6);
                g.SmoothingMode=mode;
            }
            Txt("Пока нет рекорда",x+268,493,21,ReferenceText,true);
            Txt(explanation,x+268,526,15,ReferenceMuted,true,0,489);
            return;
        }
        if(heavy&&Rank(id,best[id])!=CatchRank.Ordinary)Cup(x+502,398,Rank(id,best[id]));
        FishArt(id,x+134,490,228);
        Txt(fish[id],x+261,448,21,ReferenceText,false,1,251);
        Txt(value,x+261,485,28,ReferenceAccent,false,1,251);
        Txt(explanation,x+261,518,15,ReferenceMuted,false,0,251);
        FieldAction(x+261,544,250,33,"Подробнее об улове",()=>ProfileSelectSpecies(id),false,14);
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
        FieldAction(96,151,171,36,profileOnlyCaught?"Пойманные виды":"Все виды",
            ()=>{profileOnlyCaught=!profileOnlyCaught;profileSpeciesPage=0;profileSelection=-1;},profileOnlyCaught,16);
        string sort=profileSort==1?"По весу рекорда":profileSort==2?"По названию":"По числу уловов";
        FieldAction(277,151,205,36,sort,
            ()=>{profileSort=(profileSort+1)%3;profileSpeciesPage=0;profileSelection=-1;},false,16);
        int[] ids=ProfileSpeciesIds();
        Txt("Видов: "+ids.Length,510,169,16,Ice);
        if(ids.Length==0){
            FieldPanel(96,205,1086,395,FieldSlate,207,12);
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
            bool over=Over(96,y,714,32);
            if(on||over||row%2==0)FieldPanel(96,y,714,32,on?0x344031:over?FieldRaised:FieldSlate,228,6);
            if(on)Box(100,y+5,3,22,ReferenceAccent);
            Txt(fish[sid],112,y+15,16,on?ReferenceAccent:ReferenceText,false,1,318);
            Txt(AnglerNumber(counts[sid]),467,y+15,15,on?ReferenceText:ReferenceMuted,true,1,109);
            Txt(best[sid]>0?Weight(best[sid]):"—",602,y+15,15,RankColor(Rank(sid,best[sid])),true,1,126);
            string marker=counts[sid]>profileTracked[sid]?"*":"";
            Txt(profileGold[sid]+marker,709,y+15,15,Gold,true,1,61);
            Txt(profileBlue[sid]+marker,777,y+15,15,TrophyBlue,true,1,60);
            Hit(96,y,714,32,()=>profileSelection=sid);
        }
        if(profileSpeciesPage>0)FieldAction(96,584,115,41,"Назад",()=>ProfileMovePage(-1),false,16);
        if(profileSpeciesPage+1<pages)FieldAction(694,584,116,41,"Дальше",()=>ProfileMovePage(1),false,16);
        Txt("Страница "+(profileSpeciesPage+1)+" / "+pages,454,604,16,Ice,true);
        if(AnglerPastCatches>0)Txt("* Ранние уловы не входят в счётчик трофеев.",114,647,14,Ice);
        ProfileSpeciesCard(profileSelection);
    }
    void ProfileSpeciesCard(int id){
        FieldPanel(826,151,356,474,FieldSlate,217,12);
        Txt(fish[id],1004,182,22,ReferenceText,true,1,320);
        FishArt(id,1004,269,225);
        if(best[id]>0&&Rank(id,best[id])!=CatchRank.Ordinary)Cup(1146,218,Rank(id,best[id]));
        Txt("Поймано",849,355,16,ReferenceMuted,false,0);
        Txt("Лучший вес",849,385,16,ReferenceMuted,false,0);
        Txt("Пик натяжения",849,415,16,ReferenceMuted,false,0);
        Txt(AnglerNumber(counts[id]),1081,355,17,ReferenceText,true,1,151);
        Txt(counts[id]>0?Weight(best[id]):"—",1081,385,17,ReferenceText,true,1,151);
        Txt(profilePeak[id]>0?AnglerForce(profilePeak[id]):"Нет замера",1081,415,16,ReferenceAccent,true,1,151);
        Box(849,438,310,1,ReferenceLine);
        Cup(859,462,CatchRank.Trophy);
        Txt("Золотых: "+AnglerNumber(profileGold[id]),887,462,16,Gold,false,1,141);
        Txt("от "+Weight(trophyAt[id]),1096,462,14,ReferenceMuted,true,0,125);
        Cup(859,496,CatchRank.Blue);
        Txt("Синих: "+AnglerNumber(profileBlue[id]),887,496,16,TrophyBlue,false,1,141);
        Txt("от "+Weight(blueAt[id]),1096,496,14,ReferenceMuted,true,0,125);
        if(counts[id]>profileTracked[id]){
            Txt("Ранние уловы: "+AnglerNumber(counts[id]-profileTracked[id]),850,540,15,Ice);
            Txt("Цвет трофея не записывался",850,564,15,Ice);
        }else if(counts[id]==0)Txt("Этот вид ещё не пойман.",850,540,15,Ice);
    }
}
