using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
partial class Game {
    void HomeBackdrop(){
        // The entire location remains visible. Only the text edge and the
        // strips beneath small interactive controls need any contrast tint.
        using(var wash=new LinearGradientBrush(new Rectangle(0,0,825,720),C(0x080f12,212),C(0x080f12,0),0f)){
            var mix=new Blend(4){Positions=new[]{0f,.35f,.7f,1f},Factors=new[]{0f,.16f,.66f,1f}};
            wash.Blend=mix;
            g.FillRectangle(wash,0,0,825,720);
        }
        Fade(0,0,1280,125,98,0,0x090f10);
        Fade(0,420,1280,300,0,86,0x090f10);
    }
    void HomeShortcut(int x,int w,string label,FieldGlyph glyph,int destination){
        bool over=Over(x,27,w,40);
        if(over)FieldPanel(x,27,w,40,FieldRaised,220,10);
        FieldIcon(glyph,x+20,47,over?ReferenceAccent:ReferenceText,19);
        Txt(label,x+37,46,15,over?ReferenceAccent:ReferenceText,false,1,w-39);
        Hit(x,27,w,40,()=>PanelMode(destination));
    }
    void Home(){
        FieldProfile(51,48);
        ReferenceAmount(coins,258,47);
        FieldPanel(656,22,575,50,FieldInk,187,14,0xffffff,40);
        HomeShortcut(663,104,"Рюкзак",FieldGlyph.Bag,5);
        HomeShortcut(770,114,"Магазин",FieldGlyph.Shop,3);
        HomeShortcut(886,111,"Журнал",FieldGlyph.Book,1);
        FieldIconButton(1007,27,40,FieldGlyph.Help,()=>PanelMode(2));
        Box(1060,36,1,22,FieldFog,125);
        FieldIconButton(1076,27,40,muted?FieldGlyph.Muted:FieldGlyph.Sound,ToggleSound);
        FieldIconButton(1128,27,40,FieldGlyph.FullScreen,FullScreen);
        FieldIconButton(1180,27,40,FieldGlyph.Close,()=>Close());

        // Shoreline brand mark, drawn at native output scale.
        var old=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var p=new Pen(C(ReferenceAccent),2.1f)){
            p.StartCap=LineCap.Round;p.EndCap=LineCap.Round;
            g.DrawBezier(p,54,164,72,145,98,182,117,161);
            g.DrawBezier(p,54,172,78,157,94,189,117,170);
            g.DrawArc(p,73,137,28,28,193,140);
        }
        g.SmoothingMode=old;
        Txt("Тихая заводь",50,219,57,ReferenceText,false,1,590);
        FieldPanel(54,285,449,72,FieldInk,177,14,0xffffff,44);
        FieldIcon(FieldGlyph.Pin,82,321,ReferenceAccent,24);
        bool changing=Over(101,285,296,72);
        Txt(places[place],105,307,21,changing?ReferenceAccent:ReferenceText,false,1,282);
        Txt(SectorName(place,waterSector),105,334,15,ReferenceMuted,false,0,277);
        Hit(54,285,342,72,()=>PanelMode(4));
        FieldIconButton(401,301,40,FieldGlyph.Back,()=>CycleOpenWater(-1));
        FieldIconButton(453,301,40,FieldGlyph.Next,()=>CycleOpenWater(1));

        FieldPanel(54,373,449,54,FieldInk,189,13,0xffffff,40);
        for(int j=0;j<4;j++){
            int i=j,x=59+110*j;bool on=i==season,hover=Over(x,378,108,44);
            if(on||hover)FieldPanel(x,378,108,44,on?ReferenceAccent:FieldRaised,on?244:212,10);
            FieldIcon((FieldGlyph)((int)FieldGlyph.Spring+i),x+21,400,on?FieldInk:ReferenceAccent,19);
            Txt(seasons[i],x+38,399,15,on?FieldInk:ReferenceText,false,1,67);
            Hit(x,378,108,44,()=>season=i);
        }
        SectorWrap(notice>0?note:SeasonTip,55,449,440,16,23,3,notice>0?ReferenceAccent:ReferenceText,0);
        bool start=Over(54,544,255,57);
        FieldPanel(54,544,255,57,start?0xd4f391:ReferenceAccent,255,13);
        Txt("На рыбалку",79,571,21,FieldInk);
        FieldIcon(FieldGlyph.Arrow,278,572,FieldInk,24);
        Hit(54,544,255,57,TryStartTrip);
        bool map=Over(322,544,181,57);
        FieldPanel(322,544,181,57,map?FieldRaised:FieldInk,215,13,map?ReferenceAccent:0xffffff,map?218:74);
        FieldIcon(FieldGlyph.Map,347,572,map?ReferenceAccent:ReferenceText,20);
        Txt("Карта участка",369,571,16,map?ReferenceAccent:ReferenceText,false,1,127);
        Hit(322,544,181,57,()=>OpenSectorMap(place,false));
        Txt("Все водоёмы",55,647,16,Over(54,625,145,44)?ReferenceAccent:ReferenceText);
        FieldIcon(FieldGlyph.Next,184,648,ReferenceAccent,15);
        Hit(54,625,145,44,()=>PanelMode(4));
    }
    void GoHome(){ClearRodStations();menu=true;paused=false;held=false;overlay=0;state=Play.Ready;notice=0;Save();}
    void PauseScreen(){
        FieldPanel(433,160,414,398,FieldInk,244,20,0x6a7879,125);
        Txt("Пауза",640,213,31,ReferenceText,true);
        Txt(places[place]+"    /    "+TimeString,640,251,15,ReferenceMuted,true,0,367);
        FieldAction(470,286,340,50,"Продолжить",()=>paused=false,true,18);
        FieldAction(470,347,340,45,"Выбрать водоём",()=>{GoHome();PanelMode(4);},false,16);
        FieldAction(470,403,340,45,"Главное меню",GoHome,false,16);
        FieldIconButton(596,485,36,muted?FieldGlyph.Muted:FieldGlyph.Sound,ToggleSound);
        FieldIconButton(647,485,36,FieldGlyph.FullScreen,FullScreen);
    }
    void Result(){
        CatchRank rank=Rank(species,grams);
        bool prize=rank!=CatchRank.Ordinary;
        int accent=prize?RankColor(rank):ReferenceAccent;
        FieldPanel(355,84,570,554,FieldInk,243,21,0xc3cfcc,94);
        string label=prize?(rank==CatchRank.Blue?"СИНИЙ ТРОФЕЙ":"ТРОФЕЙ"):record?"ЛИЧНЫЙ РЕКОРД":"УЛОВ";
        if(prize)Cup(640-(int)(g.MeasureString(label,Face(15)).Width/2)-23,128,rank);
        Txt(label,640,128,15,accent,true);
        Txt(fish[species],640,172,32,ReferenceText,true,1,493);
        // Keep a subtle contact shadow, not a coloured badge across the lake.
        for(int j=0;j<6;j++)Oval(640,384,252-j*20,24-j*3,0x040608,25,true);
        DrawCatchPreview3D();
        Txt(Weight(grams),640,413,31,accent,true);
        string fact=prize?"Порог "+Weight(rank==CatchRank.Blue?blueAt[species]:trophyAt[species])+"    /    Цена ×"+Premium(rank)+(record?"    /    Личный рекорд":""):
            Rarity(species)+" рыба   /   "+places[place];
        Txt(fact,640,454,16,ReferenceMuted,true,0,510);
        Txt((perfect?"Точная подсечка    /    ":"")+"Опыт  +"+fishXP+" XP",640,481,16,ReferenceText,true,1,491);
        Box(387,505,506,1,ReferenceLine,182);
        FieldAction(388,526,243,61,"Продать   +"+price+" мон.",()=>Claim(false),true,18);
        FieldAction(649,526,243,61,"Отпустить   +"+ReleaseExperience(fishXP)+" XP",()=>Claim(true),false,17);
        Txt(IceJig&&Near(px,py)!=null?"После улова вы останетесь у этой лунки":"Enter    Продать       /       L    Отпустить",640,611,13,ReferenceMuted,true,0,480);
    }
    void DialogBackdrop(){
        FieldBackdrop();
        if(overlay==7||overlay==3||overlay==5)return;
        FieldPanel(62,45,1156,630,FieldInk,218,20,0xe2f0ee,55);
        if(overlay==4)for(int i=0;i<10;i++){
            int x=97+219*(i%5),y=158+i/5*224;
            FieldPanel(x,y,208,206,FieldSlate,242,12,place==i?ReferenceAccent:ReferenceLine,place==i?225:120);
            var view=g.Save();
            using(var path=FieldPath(x+4,y+4,200,112,9)){
                try{
                    g.SetClip(path,CombineMode.Intersect);
                    View(i,season,x+4,y+4,200,112);
                    if(!WaterOpen(i))Box(x+4,y+4,200,112,FieldInk,119);
                }finally{g.Restore(view);}
            }
        }
        if(overlay==8)WaterSpeciesBackdrop();
        if(overlay==1){
            int[] ids=BookIds;
            for(int j=0;j<16&&j+bookPage*16<ids.Length;j++){
                int i=ids[j+bookPage*16],x=96+j%4*177,y=154+j/4*107;
                FieldPanel(x,y,168,99,i==selected?0x344031:FieldSlate,232,10);
                FishArt(i,x+84,y+38,103);
            }
            FieldPanel(812,144,375,500,FieldSlate,182,12);
            FishArt(selected,999,233,165);
        }
    }
    void Outline(int x,int y,int w,int h,int color){
        FieldPanel(x,y,w,h,FieldInk,0,10,color,244);
    }
    void DialogFrame(string title){
        Txt(title,96,94,26,ReferenceText,false,1,480);
        FieldIconButton(1142,74,43,FieldGlyph.Close,Back);
        Box(99,133,1082,1,ReferenceLine,184);
    }
    void Map(){
        DialogFrame("Выберите водоём");
        Txt(seasons[season]+"   /   10 водоёмов   /   50 участков",941,94,16,ReferenceMuted,true,0,370);
        for(int j=0;j<10;j++){
            int i=j,x=97+219*(j%5),y=158+j/5*224;
            bool opened=WaterOpen(i);
            if(!opened){
                FieldPanel(x+38,y+45,132,31,FieldInk,232,9);
                FieldIcon(FieldGlyph.Lock,x+56,y+60,ReferenceMuted,15);
                Txt("Уровень "+waterLevel[i],x+72,y+60,14,ReferenceText);
            }else if(place==i){
                FieldPanel(x+12,y+12,26,26,ReferenceAccent,255,13);
                FieldIcon(FieldGlyph.Check,x+25,y+25,FieldInk,18);
            }
            if(place!=i&&Over(x,y,208,206))Outline(x,y,208,206,opened?ReferenceAccent:ReferenceMuted);
            Txt(places[i],x+13,y+137,17,opened?ReferenceText:ReferenceMuted,false,1,180);
            Txt(waterTips[i],x+13,y+161,13,ReferenceMuted,false,0,184);
            if(opened)FieldIcon(FieldGlyph.Next,x+187,y+185,ReferenceAccent,14);
            Hit(x,y,208,206,()=>OpenSectorMap(i,true));
            FieldAction(x+9,y+173,159,27,"Рыбы водоёма · "+local[i].Length,()=>OpenWaterSpecies(i),false,12);
        }
        Txt(notice>0?note:"Выберите водоём, затем отметьте участок на карте.",640,629,16,notice>0?ReferenceAccent:ReferenceMuted,true,0,1050);
    }
    int bookPage;
    bool allFish,showAllJournalBait;
    int[] BookIds{get{return allFish?Enumerable.Range(0,CountFish).ToArray():local[place];}}
    void BookChange(int dir){
        cachedPanel=0;
        var ids=BookIds;int pages=(ids.Length+15)/16;
        bookPage=(bookPage+pages+dir)%pages;selected=ids[bookPage*16];
    }
    void Journal(){
        DialogFrame("Журнал рыболова");
        int goldSpecies=0,blueSpecies=0;
        for(int i=0;i<CountFish;i++){
            CatchRank rank=Rank(i,best[i]);
            if(rank==CatchRank.Blue)blueSpecies++;else if(rank==CatchRank.Trophy)goldSpecies++;
        }
        Txt("Виды   "+counts.Count(v=>v>0)+" / "+CountFish,409,95,16,ReferenceMuted);
        Cup(602,95,CatchRank.Trophy);Txt(goldSpecies.ToString(),624,95,17,Gold);
        Cup(696,95,CatchRank.Blue);Txt(blueSpecies.ToString(),718,95,17,TrophyBlue);
        FieldAction(786,75,321,42,allFish?"Все водоёмы  ·  сменить":places[place]+"  ·  сменить",()=>{allFish=!allFish;bookPage=0;BookChange(0);},false,16);
        int[] ids=BookIds;
        for(int j=0;j<16&&j+bookPage*16<ids.Length;j++){
            int i=ids[j+bookPage*16],x=96+j%4*177,y=154+j/4*107;
            if(selected==i||Over(x,y,168,99))Outline(x,y,168,99,selected==i?ReferenceAccent:ReferenceMuted);
            CatchRank mark=Rank(i,best[i]);
            if(mark!=CatchRank.Ordinary)Cup(x+17,y+18,mark);
            else if(counts[i]>0)FieldIcon(FieldGlyph.Check,x+17,y+18,ReferenceAccent,15);
            Txt(fish[i],x+84,y+81,14,i==selected?ReferenceAccent:ReferenceText,true,1,157);
            Hit(x,y,168,99,()=>{selected=i;cachedPanel=0;});
        }
        FieldIconButton(290,596,42,FieldGlyph.Back,()=>BookChange(-1));
        FieldIconButton(546,596,42,FieldGlyph.Next,()=>BookChange(1));
        Txt("Страница   "+(bookPage+1)+" / "+((ids.Length+15)/16),442,617,16,ReferenceMuted,true);
        int n=selected;
        Txt(fish[n],999,169,22,ReferenceAccent,true,1,338);
        Txt("Рекорд    "+(counts[n]==0?"—":Weight(best[n]))+"     ·     Уловов   "+counts[n],999,303,15,RankColor(Rank(n,best[n])),true,1,337);
        Txt(Rarity(n)+" рыба   ·   "+ValueOf(n,(int)(low[n]*1000))+"–"+ValueOf(n,MaximumGrams(n))+" монет",999,326,14,ReferenceText,true,1,337);
        TrophyThresholds(n);
        DrawFishRhythm(n);
        FieldAction(817,518,110,24,"Условия",()=>{showAllJournalBait=false;showJournalWaters=false;},!showAllJournalBait&&!showJournalWaters,12);
        FieldAction(935,518,108,24,"Водоёмы",()=>{showAllJournalBait=false;showJournalWaters=true;},showJournalWaters,12);
        FieldAction(1051,518,122,24,"Все приманки",()=>{showAllJournalBait=true;showJournalWaters=false;},showAllJournalBait,12);
        if(showAllJournalBait){
            Txt("Совместимые семейства наживок",828,553,14,ReferenceAccent);
            var food=Enumerable.Range(0,BaitLegacyCount).Where(i=>Eats(n,i)).Select(i=>foods[i]).ToArray();
            for(int j=0;j<4;j++)Txt(string.Join(", ",food.Skip(j*3).Take(3)),828,575+j*18,14,ReferenceText,false,0,341);
        }else if(showJournalWaters){
            Txt("Встречается на этих водоёмах",828,553,14,ReferenceAccent);
            for(int j=0;j<5;j++)Txt(string.Join(", ",waters[n].Skip(j*2).Take(2).Select(c=>places[c-'0'])),828,570+j*17,14,ReferenceText,false,0,341);
        }else DrawEcologyGuide(n);
    }
    void FieldHelpRow(int x,int y,string key,string text){
        FieldPanel(x,y-14,114,28,FieldRaised,211,6);
        Txt(key,x+57,y,14,ReferenceAccent,true,1,106);
        Txt(text,x+129,y,15,ReferenceText,false,0,384);
    }
    void Help(){
        DialogFrame("Как ловить");
        Txt("На воде",99,168,20,ReferenceText);
        Txt("Подо льдом",663,168,20,ReferenceText);
        FieldHelpRow(99,208,"ЛКМ","Зажмите для заброса, отпустите в зелёной зоне.");
        FieldHelpRow(99,244,"ЛКМ  /  Shift","Мотайте леску. С Shift подмотка быстрее.");
        FieldHelpRow(99,280,"ПКМ  /  X","Рывок или подсечка. Спиннинг ведите с паузами.");
        FieldHelpRow(99,316,"Колесо","Спуск. При вываживании меняет фрикцион.");
        FieldHelpRow(99,352,"A / D","Настройте фрикцион. На 30 шпуля заблокирована.");
        FieldHelpRow(99,388,"F5 – F7","Возьмите удочку. Остальные ждут на стойке.");
        FieldHelpRow(99,424,"F  /  C","Прикормить точку или сменить тип заброса.");
        FieldHelpRow(663,208,"ЛКМ / WASD","Идите по льду. С Shift можно бежать.");
        FieldHelpRow(663,244,"Пробел","Бурите с паузами, чтобы бур остывал.");
        FieldHelpRow(663,280,"ЛКМ","Нажмите на лунку для ловли или жерлицы.");
        FieldHelpRow(663,316,"Мышь / ПКМ","Удочка движется по двум осям. ПКМ — взмах.");
        FieldHelpRow(663,352,"Z  /  V","Масштаб эхолота или данные взмаха.");
        FieldHelpRow(663,388,"Эхолот","Полоса снизу — рыба. Подъём не обещает клёв.");
        FieldHelpRow(663,424,"Жерлицы","4 — поставить у лунки. До пяти за раз.");
        Box(99,458,1082,1,ReferenceLine);
        Txt("Q / E    Снасть     ·     Tab    Наживка     ·     1–3    Комплекты     ·     R    Смотать     ·     T    +3 часа и снять жерлицы",99,489,15,ReferenceText,false,0,1074);
        Txt("G    Глубина     ·     N    Карта     ·     I    Рюкзак     ·     B    Магазин     ·     K    Профиль     ·     J    Журнал     ·     H    Справка",99,524,15,ReferenceText,false,0,1074);
        Txt("P    Пауза     ·     M    Звук     ·     F11    Полный экран     ·     F3    Частота кадров     ·     Esc    Назад",99,559,15,ReferenceText,false,0,1074);
        FieldPanel(97,597,1086,47,FieldSlate,235,10);
        Txt("Наведите на название водоёма, чтобы открыть меню. Для настройки снасти наведите на глубину или наживку.",640,620,16,ReferenceAccent,true,0,1049);
    }
}
