using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
partial class Game {
    void Logo(){
        string[] letters={
        "11111/11111/00100/00100/00100/00100/00100",
        "10001/10011/10011/10101/11001/11001/10001",
        "10001/10001/01010/00100/01010/10001/10001",
        "01110/11011/10001/11111/11111/10001/10001",
        "01111/11001/10001/01111/00111/01001/10001",
        "11110/00011/00001/01110/00001/00011/11110",
        "11110/10001/10001/11110/10001/10001/11110",
        "01110/11011/10001/10001/10001/11011/01110",
        "01110/01010/01010/01010/01010/11111/10001",
        "10000/10000/10000/11110/10001/10001/11110"};
        string word="01234 536789";
        for(int pass=0;pass<4;pass++){
            int x=640-35*11;
            foreach(char ch in word){
                if(ch!=' '){
                    var rows=letters[ch-'0'].Split(new[]{'/'});
                    for(int j=0;j<7;j++)for(int k=0;k<5;k++)if(rows[j][k]=='1'){
                        int r=pass==0?6:pass==1?4:0;
                        Box(x+k*11-r,83+j*11+(pass==0?8:pass==2?5:0)-r,12+r*2,12+r*2,pass<2?Ink:pass==2?0xb87634:j<4?0xfff9d9:0xffe6a1);
                    }
                }
                x+=ch==' '?55:66;
            }
        }
    }
    void ToolsRow(){
        Btn(1090,22,47,45,"",ToggleSound,false,18,muted?"\uE74F":"\uE767");
        Btn(1148,22,47,45,"",FullScreen,false,18,full?"\uE73F":"\uE740");
        Btn(1206,22,48,45,"",()=>{if(menu)Close();else{paused=true;held=false;}},false,18,menu?"\uE8BB":"\uE769");
    }
    void HomeBackdrop(){
        Fade(0,0,1280,199,88,0);Fade(0,337,1280,384,0,250);
        Logo();
        for(int i=0;i<4;i++){
            int x=220+213*i;
            Card(x,455,201,97,Ink,i==season?Gold:0x53778e);
            View(place,i,x+4,459,193,89);Fade(x+4,473,193,75,0,246);
        }
    }
    void Home(){
        Btn(25,22,152,45,"Журнал",()=>PanelMode(1),false,18,"\uE736");
        Btn(246,22,155,45,"I   Рюкзак",()=>PanelMode(5),false,18);
        Btn(412,22,152,45,"K   Профиль",()=>PanelMode(6),false,18);
        Btn(188,22,47,45,"",()=>PanelMode(2),false,18,"\uE897");
        ToolsRow();
        Tile(497,189,286,33,Ink,218);Txt("Р Ы Б А Л К А   •   4   С Е З О Н А",640,204,15,Light,true);
        int y=385;
        Btn(418,y,49,49,"",()=>CycleOpenWater(-1),false,18,"\uE76B");
        Btn(479,y,322,49,places[place],()=>PanelMode(4),false,22,"\uE707");
        Btn(813,y,49,49,"",()=>CycleOpenWater(1),false,18,"\uE76C");
        Btn(883,y,181,49,"Карта участков",()=>OpenSectorMap(place,false),false,16);
        Txt(SectorName(place,waterSector),640,444,15,Ice,true);
        for(int j=0;j<4;j++){
            int i=j,x=220+213*j;bool on=i==season;
            if(!on&&Over(x,455,201,97))Outline(x,455,201,97,Light);
            Txt(seasons[i],x+16,526,22,on?Gold:Light);
            if(on){Tile(x+157,465,33,30,Gold);IconAt("\uE73E",x+174,480,19,Ink);}
            Hit(x,455,201,97,()=>season=i);
        }
        Txt(notice>0?note:SeasonTip,640,580,19,notice>0?Gold:Light,true,1,1120);
        Btn(475,610,330,68,"НА РЫБАЛКУ",TryStartTrip,true,25,"\uE768");
        Btn(895,621,212,48,"Все водоёмы",()=>PanelMode(4),false,18,"\uE909");
        Btn(173,621,212,48,"Магазин",()=>PanelMode(3),false,18,"\uE90F");
    }
    void Hud(){
        Card(22,20,311,79);
        Txt(places[place],39,39,20,Light,false,1,215);
        Txt(SectorName(place,waterSector),39,64,15,Aqua,false,1,272);
        Txt(seasons[season]+"   •   "+WeatherName+"   "+Temperature+"°C",39,85,13,Ice);
        Btn(258,29,59,25,"N Карта",()=>OpenSectorMap(place,false),false,12);
        Btn(345,20,131,48,TimeString,PassTime,false,20,"\uE823");
        Tile(345,74,131,25,Ink,222);Txt(DayPart+"   •   T +3 ч",410,86,13,Ice,true);
        Tile(486,20,240,48,Ink,221);Txt("Ветер "+(wind>=0?"→ ":"← ")+N(Math.Abs(wind))+" м/с",606,43,17,Light,true);
        Tile(486,74,240,25,Ink,222);Txt(Sea?(CurrentSpeed>=0?"Прилив":"Отлив"):waterTips[place],606,86,14,Ice,true);
        Btn(828,22,140,45,coins.ToString(),()=>PanelMode(3),false,19,"\uE7BF");
        Btn(828,74,140,25,"K   Профиль",()=>PanelMode(6),false,14);
        Btn(978,22,46,45,"",()=>PanelMode(1),false,18,"\uE736");
        Btn(1034,22,46,45,"",()=>PanelMode(2),false,18,"\uE897");
        ToolsRow();
        if(!CloseIce)Btn(736,20,82,48,"G",()=>bathymetry=!bathymetry,bathymetry,17,"\uE707");
        if(!CloseIce){Tile(736,74,82,25,Ink,222);Txt("Глубины",777,86,14,Ice,true);}
        Card(22,115,262,213);
        Btn(35,119,150,28,"I   Рюкзак",()=>PanelMode(5),false,15);
        Txt("Q / E",224,136,14,Ice);
        Btn(35,152,37,39,"",()=>CycleGear(-1),false,16,"\uE76B");
        Btn(234,152,37,39,"",()=>CycleGear(1),false,16,"\uE76C");
        Txt(gear[method],153,169,19,Light,true,1,158);
        Btn(35,203,236,40,(MetalIce?WinterLureTitle():BaitLabelWithWeight(bait)),()=>OpenBagFor(BagFood),false,17,"\uE8AB");
        if(CanDepth){
            Btn(35,255,37,39,"−",()=>ChangeDepth(Winter&&FishingNow?1:-1));Btn(234,255,37,39,"+",()=>ChangeDepth(Winter&&FishingNow?-1:1));
            Txt(Winter&&depth>=11.9?"Авто • дно":"Спуск  "+depth.ToString("0.##")+" м",153,274,17,Light,true);
        }else Txt(method==4?"По поверхности":method==2?"Проводка":method==8?"Живец у дна":"У дна",153,274,17,Ice,true);
        Txt(ItemName(RodSlot,RodTier)+"   •   "+N(RigRating(RodSlot))+" кг    [I]",153,310,15,Aqua,true,1,242);
        Hit(25,295,250,30,()=>OpenBagFor(RodSlot));
        if(state==Play.Ready&&!Winter&&method!=9)Btn(22,340,262,42,lowCast?"C   Низкий заброс":"C   Высокий заброс",()=>lowCast=!lowCast,false,16);
        if(Winter&&state!=Play.Result&&(!CloseIce||TrapCount>0)){
            int top=FishingNow?135:89,leftX=FishingNow?300:906;
            Card(leftX,top,348,57);
            Txt("Жерлицы  "+TrapCount+" / "+TrapLimit,leftX+15,top+28,16,Ice);
            for(int j=1;j<=TrapLimit;j++){
                Hole trap=Trap(j);
                int ix=leftX+144+38*(j-1);
                Tile(ix,top+11,33,34,trap==null?Blue:trap.flag==0?0xf14731:Gold);
                Txt(j.ToString(),ix+16,top+27,17,trap==null?Ice:trap.flag==0?Light:Ink,true);
                if(trap!=null&&state==Play.Ready)Hit(ix,top+11,33,34,()=>VisitTrap(trap));
            }
        }
        if(state==Play.Ready&&Winter){
            Tile(22,339,262,40,Ink,235);
            Txt("Ходьба   WASD    •    Бег   Shift",153,359,15,Ice,true);
        }
        if(state==Play.Ready){
            int x=(int)ax,y=(int)ay;
            Oval(x,y,59,23,Ink,187,false,5);Oval(x,y,59,23,Light);
            Oval(x,y,10,6,Gold,255,true);
            double z=LakeDepth(ax,ay);
            string label=BottomName(HabitatAt(ax,ay,z))+"   •   "+N(z)+" м";
            if(Winter)label+="   •   "+(Near(ax,ay)==null?"Бурить":"Лунка");
            if(Winter&&Distance(feetX,feetY,ax,ay)>26)label=BottomName(HabitatAt(ax,ay,z))+"   •   "+N(z)+" м   /   Идти "+(int)(Distance(feetX,feetY,ax,ay)*.24)+" м";
            int w=(int)g.MeasureString(label,Face(16)).Width+26;x=(int)Clamp(x,30+w/2,1250-w/2);
            int caption=Winter&&Near(ax,ay)!=null&&Near(ax,ay).flag>=0?y-99:y-44;
            Tile(x-w/2,caption-15,w,33,Ink,240);Txt(label,x,caption,16,Light,true);
        }
        if(IceJig&&FishingNow){Sonar();}
        else if(FishingNow){
            Tile(966,91,288,69,Ink,233);
            Txt("Приманка   "+N(lureDepth)+" м    /    "+N(LakeDepth(px,py))+" м",1110,111,16,Ice,true);
            Bar(986,132,248,method==4?slack:lineLeft,method==4?Gold:Aqua);
        }
        if(IceJig&&FishingNow&&upgrades[4]>0&&sonarOn){
            Tile(22,340,262,70,Ink,235);
            Box(58,358,25,4,Aqua);Txt("Приманка",101,359,16,Aqua);
            Box(58,385,25,4,Gold);Txt("Сигнал рыбы",101,387,16,Gold);
        }
        if(FishingNow&&MetalIce&&showStroke)StrokePanel();
        if(FishingNow&&!IceJig){
            Tile(22,340,262,70,Ink,235);
            Txt("ЛКМ    Мотать   •   Shift    Быстрее",153,359,14,Ice,true);
            Txt("F    Прикормить точку",153,387,16,Ice,true);
        }
        if(state==Play.Ready||FishingNow&&!IceJig||state==Play.Fight)DragPanel();
        DrawRodStations();
        Actions();
    }
    void DragPanel(){
        int x=state==Play.Fight?22:992,y=state==Play.Fight?339:FishingNow?172:Winter?156:90;
        int color=DragLimit(Reel)>=RigRating(RodSlot)?Red:Aqua;
        Card(x,y,262,91);
        Txt(ItemName(7,Reel)+"   /   "+N(ReelBrake(Reel))+" кгс",x+131,y+20,16,Light,true);
        Btn(x+13,y+37,40,40,"−",()=>AdjustDrag(-1));
        Btn(x+209,y+37,40,40,"+",()=>AdjustDrag(1));
        Txt("ФРИКЦИОН   "+DragSetting(Reel),x+131,y+45,13,Ice,true);
        Txt(DragLabel(Reel),x+131,y+66,17,color,true);
        Hit(x+21,y+3,220,32,()=>OpenBagFor(7));
    }
    void FightPanel(){
        bool slip=spoolSpeed>.06;
        int warn=tension>.85?Red:tension>.67?Gold:Aqua;
        Txt("НАТЯЖЕНИЕ",46,624,14,Ice);
        Txt(lineForce.ToString("0.00")+" / "+N(rigLimit)+" кгс",295,624,17,warn,true);
        Bar(46,642,332,tension,warn,17);
        if(DragLimit(Reel)<rigLimit)Box(46+(int)(328*DragLimit(Reel)/rigLimit),638,3,25,Light);
        Txt(rodJolt>.35?"Не дёргай удилище: скачок нагрузки":"Подматывай на паузах   •   Удилище плавно",46,678,15,rodJolt>.35?Gold:Ice,false,1,349);
        Box(403,617,2,65,Blue);
        Txt("Силы рыбы",431,626,15,Ice);Bar(547,620,181,stamina,Gold,15);
        Txt(Winter?"До лунки":"До берега",431,658,15,Ice);
        Txt(N(distance)+" м",673,658,18,Light,true);
        Bar(431,675,297,distance/startDistance,Aqua);
        Box(754,617,2,65,Blue);
        double remaining=startDistance+reserve-distance;
        Txt("Запас лески   "+N(remaining)+" м",785,625,17,remaining<reserve*.2?Red:Light);
        Bar(785,641,215,remaining/(startDistance+reserve),remaining<reserve*.2?Red:Ice);
        Txt("Фрикцион   •   колесо, A / D",785,676,15,Ice);
        Txt(slip?"Отдача лески":reelSpeed>.06?(ReelPace>1?"Быстрая подмотка":"Подмотка"):"Шпуля",1141,625,15,Ice,true);
        Txt(slip?N(spoolSpeed)+" м/с":reelSpeed>.06?N(reelSpeed)+" м/с":"ЛКМ   •   Shift быстрее",1141,663,reelSpeed>.06||slip?20:14,slip?Gold:Aqua,true);
    }
    void Actions(){
        Card(22,600,1234,100);
        if(state==Play.Fight){FightPanel();return;}
        string a="",b="";double meter=-1;int color=Gold;
        switch(state){
            case Play.Walk:a="Идём по льду   •   "+(int)(Distance(feetX,feetY,px,py)*.24)+" м";b="R    Остановиться";break;
            case Play.Ready:
                if(Winter&&Distance(feetX,feetY,ax,ay)>26){a="Нажмите на лёд или идите на WASD";b="На месте зажмите пробел для бурения. К готовой лунке можно вернуться.";break;}
                if(Winter&&Near(ax,ay)!=null&&method==8){
                    Hole at=Near(ax,ay);
                    a=at.flag<0?"ЛКМ    Поставить жерлицу":at.flag==0?"Жерлица №"+at.number:"ЛКМ    Снять жерлицу №"+at.number;
                    b="Живец у дна   •   Установлено "+TrapCount+" из "+TrapLimit;break;
                }
                a=Winter?(Near(ax,ay)==null?"Выберите место и зажмите ЛКМ":"Нажмите на лунку"):method==9?"Выберите точку и нажмите ЛКМ":"Зажмите ЛКМ на воде для заброса";
                b=Winter&&Near(ax,ay)==null?"Держите ЛКМ или пробел. Давайте буру остыть.":tips[method];break;
            case Play.Charge:a=lowCast?"Низкий заброс   •   Слабее снос":"Высокий заброс   •   Проще попасть";b="Цельтесь мышью. Отпустите ЛКМ в зелёной зоне";meter=power;break;
            case Play.Air:a=perfect?"Точный заброс!":"Заброс";b="Дождитесь приводнения";break;
            case Play.Drill:a="Бурение   "+(int)(100*drilled)+"%";b=heat>.76?"Отпустите ЛКМ, дайте буру остыть":"Держите ЛКМ, следите за нагревом";meter=heat;color=heat>.76?Red:Aqua;break;
            case Play.Bite:
            case Play.Wait:
                if(IceJig){a=(VibIce?"Виб / раттлин":gear[method])+"   •   "+(MetalIce?WinterLureTitle():BaitLabelWithWeight(bait));b="Дно   "+N(baseDepth)+" м    •    "+BottomName(HabitatAt(px,py,baseDepth))+"    •    Спуск   "+N(depth)+" м    •    Shift + ЛКМ";break;}
                a=gear[method]+"   •   "+BaitLabelWithWeight(bait);b="Дно   "+N(LakeDepth(px,py))+" м    •    "+BottomName(HabitatAt(px,py,LakeDepth(px,py)))+"    •    "+(method==4?"Слабина "+(int)(slack*100)+"%":"Остаток лески "+(int)(lineLeft*100)+"%");break;

        }
        Txt(a,47,630,24,Light,false,1,meter>=0?515:750);
        Txt(b,47,669,17,Ice,false,1,meter>=0?520:750);
        if(meter>=0){
            int x=584;
            if(state==Play.Charge){
                Txt("СИЛА",x,630,14,Ice);
                Bar(x,653,300,1,0x9f4b4d,18);Box(x+(int)(300*(Goal-(lowCast?.064:.096))),655,lowCast?38:58,14,0x32b88a);Box(x+(int)(meter*296),647,5,30,color);
            }else{Txt("НАГРЕВ",x,630,14,Ice);Bar(x,653,300,meter,color,17);}
        }
        if(state==Play.Ready||FishingNow)Btn(830,622,205,54,"F   Прикорм   ×"+feedCount,Feed,false,17);
        Btn(1051,622,182,54,state==Play.Ready?"В меню":"R   Смотать",()=>{if(state==Play.Ready)GoHome();else ResetRod();},false,17);
    }
    void GoHome(){ClearRodStations();menu=true;paused=false;held=false;overlay=0;state=Play.Ready;notice=0;Save();}
    void PauseScreen(){
        Card(433,176,414,368);
        Txt("Пауза",640,230,34,Gold,true);
        Btn(479,280,322,60,"Продолжить",()=>paused=false,true,22);
        Btn(479,359,322,56,"Выбрать водоём",()=>{GoHome();PanelMode(4);});
        Btn(479,434,322,56,"Главное меню",GoHome);
    }
    void Result(){
        CatchRank rank=Rank(species,grams);
        bool prize=rank!=CatchRank.Ordinary;
        int accent=prize?RankColor(rank):Gold;
        Card(365,82,550,556,Panel,accent);
        if(prize){
            Tile(452,102,376,43,Ink);
            Cup(481,123,rank);Cup(799,123,rank);
            Txt(rank==CatchRank.Blue?"СИНИЙ ТРОФЕЙ":"ТРОФЕЙ",640,123,23,accent,true,2);
        }else Txt(record?"ЛИЧНЫЙ РЕКОРД":"ЕСТЬ УЛОВ!",640,128,20,Gold,true);
        Txt(fish[species],640,180,35,Light,true,2,514);
        Oval(640,313,412,166,0x23495d,240,true);
        if(prize)Oval(640,313,412,166,accent,175,false,3);
        FishArt(species,640,308,344);
        Txt(Weight(grams)+(prize?"":"    •    "+Rarity(species)),640,441,25,Light,true);
        if(prize){
            Txt((price/Premium(rank))+" × "+Premium(rank)+" = "+price+" монет    •    Порог "+Weight(rank==CatchRank.Blue?blueAt[species]:trophyAt[species])+(record?"    •    Личный рекорд":""),640,472,17,accent,true,1,512);
        }
        Txt((perfect?"Точная подсечка    •    ":"")+"Опыт  +"+fishXP,640,prize?500:486,17,Aqua,true);
        Btn(391,527,236,72,"Продать   +"+price,()=>Claim(false),true,20);
        Btn(649,527,240,72,"Отпустить   +"+ReleaseExperience(fishXP)+" XP",()=>Claim(true),false,18);
        if(IceJig&&Near(px,py)!=null)Txt("После улова вы останетесь у этой лунки",640,620,15,Ice,true);
    }
    void DialogBackdrop(){
        if(overlay==7)return;
        Card(65,49,1150,622,Panel,0x6991a5,255);
        if(overlay==4)for(int i=0;i<10;i++){
            int x=97+219*(i%5),y=158+i/5*224;
            Card(x,y,208,206,Blue,place==i?Gold:Blue);
            View(i,season,x+4,y+4,200,112);
        }
        if(overlay==1){
            int[] ids=BookIds;
            for(int j=0;j<16&&j+bookPage*16<ids.Length;j++){
                int i=ids[j+bookPage*16],x=96+j%4*177,y=154+j/4*107;
                Card(x,y,168,99,Blue,Blue);
                FishArt(i,x+84,y+38,103);
            }
            FishArt(selected,999,231,173);
        }
    }
    void Outline(int x,int y,int w,int h,int color){
        Box(x+5,y,w-10,2,color);Box(x+5,y+h-2,w-10,2,color);
        Box(x,y+5,2,h-10,color);Box(x+w-2,y+5,2,h-10,color);
    }
    void DialogFrame(string title){
        Txt(title,99,94,30,Light,false,2);Btn(1142,74,44,43,"",()=>PanelMode(0),false,17,"\uE8BB");
        Box(99,133,1082,2,0x31536b);
    }
    void Map(){
        DialogFrame("Выберите водоём");
        Txt(seasons[season]+"   /   10 водоёмов • 50 участков",974,94,18,Gold,true);
        for(int j=0;j<10;j++){
            int i=j,x=97+219*(j%5),y=158+j/5*224;
            bool opened=WaterOpen(i);
            if(!opened){
                Box(x+3,y+3,202,199,0x0b1821,176);
                Tile(x+33,y+63,142,36,Ink);
                Txt("Уровень "+waterLevel[i],x+104,y+79,18,Gold,true);
            }
            if(place!=i&&Over(x,y,208,206))Outline(x,y,208,206,opened?Light:Gold);
            Txt(places[i],x+11,y+136,19,opened?Light:Ice,false,1,184);
            Txt(waterTips[i],x+11,y+163,14,Ice,false,1,188);
            Txt(opened?"5 участков   •   "+local[i].Length+" видов":"Закрыто до уровня "+waterLevel[i],x+11,y+186,14,opened?Aqua:Gold);
            Hit(x,y,208,206,()=>OpenSectorMap(i,true));
        }
        Txt(notice>0?note:"Выберите водоём, чтобы открыть его большую карту с пятью участками.",640,628,18,notice>0?Gold:Ice,true,1,1050);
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
        Txt("Виды   "+counts.Count(v=>v>0)+" / 160",428,95,17,Ice);
        Cup(602,95,CatchRank.Trophy);Txt(goldSpecies.ToString(),624,95,18,Gold);
        Cup(696,95,CatchRank.Blue);Txt(blueSpecies.ToString(),718,95,18,TrophyBlue);
        Btn(786,73,321,46,allFish?"Все водоёмы  •  сменить":places[place]+"  •  сменить",()=>{allFish=!allFish;bookPage=0;BookChange(0);},false,17);
        int[] ids=BookIds;
        for(int j=0;j<16&&j+bookPage*16<ids.Length;j++){
            int i=ids[j+bookPage*16],x=96+j%4*177,y=154+j/4*107;
            if(selected==i||Over(x,y,168,99))Outline(x,y,168,99,selected==i?Gold:Ice);
            CatchRank mark=Rank(i,best[i]);
            if(mark!=CatchRank.Ordinary)Cup(x+17,y+18,mark);
            else if(counts[i]>0)IconAt("\uE73E",x+17,y+18,16,Aqua);
            Txt(fish[i],x+84,y+81,15,Light,true,1,159);
            Hit(x,y,168,99,()=>{selected=i;cachedPanel=0;});
        }
        Btn(290,596,49,42,"‹",()=>BookChange(-1),false,26);Btn(546,596,49,42,"›",()=>BookChange(1),false,26);
        Txt("Страница   "+(bookPage+1)+" / "+((ids.Length+15)/16),442,617,17,Ice,true);
        int n=selected;
        Txt(fish[n],999,162,23,Gold,true,1,340);
        Txt("Рекорд    "+(counts[n]==0?"—":Weight(best[n]))+"     •     Уловов   "+counts[n],999,303,16,RankColor(Rank(n,best[n])),true,1,350);
        Txt(Rarity(n)+" рыба   •   "+ValueOf(n,(int)(low[n]*1000))+"–"+ValueOf(n,MaximumGrams(n))+" монет",999,326,15,Light,true,1,350);
        TrophyThresholds(n);
        DrawFishRhythm(n);
        Btn(1031,526,146,26,showAllJournalBait?"Водоёмы":"Все приманки",()=>showAllJournalBait=!showAllJournalBait,false,13);
        if(showAllJournalBait){
            Txt("ПОДХОДЯТ",828,537,15,Aqua);
            var food=Enumerable.Range(0,BaitLegacyCount).Where(i=>Eats(n,i)).Select(i=>foods[i]).ToArray();
            for(int j=0;j<4;j++)Txt(string.Join(", ",food.Skip(j*3).Take(3)),828,558+j*20,15,Light,false,0,350);
        }else{
            Txt("ВОДОЁМЫ",828,537,15,Aqua);
            for(int j=0;j<5;j++)Txt(string.Join(", ",waters[n].Skip(j*2).Take(2).Select(c=>places[c-'0'])),828,558+j*20,15,Light,false,0,350);
        }
    }
    void Help(){
        DialogFrame("Как ловить");
        string[] lines={
        "Выберите место на воде. Круги от малька выдают хищника. C меняет заброс. Отпустите ЛКМ в зелёной зоне.",
        "Двигайте удочку мышью. ЛКМ сматывает леску, Shift + ЛКМ ускоряет подмотку. ПКМ — рывок и подсечка.",
        "Ведите удочку за рыбой и опускайте при рывке. Колесо и A / D меняют фрикцион. На 30 шпуля заблокирована.",
        "Для спиннинга чередуйте подмотку и паузы. Джиг и пилькер подбрасывайте ПКМ раз в 1–2 секунды.",
        "На течении подтягивайте мушку каждые 2 секунды. Фидером забрасывайте в одно прикормленное место.",
        "Зимой щёлкните по льду. Бурите пробелом с паузами. Ставьте до пяти жерлиц и возвращайтесь по номеру.",
        "G открывает карту глубин. Судака и леща ищите в ямах у дна. V показывает данные взмаха. F3 показывает FPS.",
        "Эхолот продаётся в магазине. Z меняет масштаб. Жёлтая полоса показывает рыбу. Подход не гарантирует клёв."};
        for(int i=0;i<lines.Length;i++)Txt(lines[i],103,164+i*38,18,Light,false,0,1074);
        Box(99,460,1082,2,0x31536b);
        string[] keysText={"Q / E   Снасть     •     Tab   Приманка     •     Колесо / ↑ ↓   Спуск     •     F   Прикорм     •     A / D   Фрикцион",
        "R   Смотать     •     T   Пропустить 3 часа и снять жерлицы     •     P   Пауза     •     F11   Полный экран",
        "I   Рюкзак     •     1–3   Комплекты     •     B   Магазин     •     K   Профиль     •     J   Журнал     •     H   Помощь     •     Esc   Назад"};
        for(int i=0;i<3;i++)Txt(keysText[i],102,498+i*40,18,Aqua,false,1,1074);
        Txt(SeasonTip,640,628,19,Gold,true);
    }
}
