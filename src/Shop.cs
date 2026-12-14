using System;
using System.Drawing;
using System.Linq;
partial class Game{
    int tab,item;
    string shopNote="";
    void ShopSelect(int slot){tab=slot;item=slot==12?0:equipped[slot];shopNote="";}
    bool ShopLocked {get{return !menu&&state!=Play.Ready&&state!=Play.Walk&&tab!=12;}}
    void Buy(){
        if(ShopLocked){shopNote="Сначала уберите снасть клавишей R";return;}
        if(!Owns(tab,item)){
            int cost=Cost(tab,item);
            if(coins<cost){shopNote="Не хватает "+(cost-coins)+" монет";Sound(4);return;}
            coins-=cost;
            if(tab==12)upgrades[4]=1;
            else owned[tab]|=1<<item;
            Sound(3);
        }
        if(tab!=12)equipped[tab]=item;
        shopNote=tab==12?"Эхолот установлен":"Снасть установлена";
        Save();
    }
    void Shop(){
        DialogFrame("Магазин снастей");
        Txt("Уровень "+(1+xp/160)+"    •    "+xp+" опыта    •    Поймано "+total,646,95,16,Ice,true,1,394);
        Tile(886,72,232,46,Ink);
        IconAt("\uE7BF",913,95,19,Gold);Txt(coins+" монет",1011,94,20,Gold,true);
        for(int j=0;j<category.Length;j++){
            int i=j,y=148+31*i;
            bool on=i==tab;
            Tile(95,y,204,29,on?Gold:Over(95,y,204,29)?Blue:Ink,255,4);
            Txt(category[i],107,y+14,16,on?Ink:Light);
            if(on)IconAt("\uE76C",277,y+15,14,Ink);
            Hit(95,y,204,29,()=>ShopSelect(i));
        }
        Txt("МОДЕЛЬ",329,161,13,Ice);
        Txt(tab==12?"ФУНКЦИИ":tab==11?"СКОРОСТЬ":tab==7?"ФРИКЦИОН / СМОТКА":tab==9||tab==10?"МАССА И ХОД":tab==8?"НАГРУЗКА И ОКНО":"НАГРУЗКА",533,161,13,Ice);
        Txt("ЦЕНА",743,161,13,Ice);
        int limit=tab==12?1:10;
        for(int j=0;j<limit;j++){
            int i=j,y=180+37*i;
            bool own=Owns(tab,i),active=own&&(tab==12||equipped[tab]==i);
            Tile(317,y,490,34,i==item?0x38647c:Over(317,y,490,34)?0x285673:Blue,255,4);
            Box(320,y+5,4,24,i==item?Gold:tierColor[i]);
            Txt(ItemName(tab,i),333,y+16,16,i==item?Light:Ice,false,1,195);
            Txt(Stat(tab,i),533,y+16,15,Light,false,0,168);
            Txt(active?"Выбрано":own?"Куплено":Cost(tab,i).ToString(),754,y+16,15,own?Aqua:Gold,true,1,101);
            Hit(317,y,490,34,()=>{item=i;shopNote="";});
        }
        if(tab==12){
            string[] hints={"Эхолот работает в лунке с мормышкой,","балансиром или зимней блесной.","","Бирюзовый след показывает приманку.","Слабый след указывает на край луча.","Жёлтая отметка над дном показывает рыбу.","","Z меняет масштаб, V показывает взмах.","На корпусе можно менять чувствительность."};
            for(int i=0;i<hints.Length;i++)Txt(hints[i],328,252+i*30,17,i==3?Aqua:i==5?Gold:Light,false,0);
        }
        Card(826,149,354,400,Ink,Blue);
        Txt(ItemName(tab,item),1003,178,22,Light,true,2,321);
        GearPicture(1004,243);
        string info=tab<6?"Быстрее утомляет рыбу":tab==6?"Сглаживает рывки":tab==7?"Фрикцион и скорость подмотки":tab==8?"Даёт больше времени на подсечку":tab==9?"Уходит в сторону и возвращается":tab==10?"Покачивается на свободном падении":tab==11?"Сокращает время бурения":"Помогает увидеть подходы рыбы";
        Txt(info,1003,313,16,Aqua,true,1,329);
        Txt(Stat(tab,item),1003,344,20,Light,true,1,326);
        int rod=tab<6?tab:RodSlot;
        if(tab<9&&tab!=7){
            int weak=rod;
            double capacity=Rating(rod,tab==rod?item:equipped[rod]);
            foreach(int slot in new[]{6,8}){
                double limitKg=Rating(slot,tab==slot?item:equipped[slot]);
                if(limitKg<capacity){weak=slot;capacity=limitKg;}
            }
            Txt("Комплект   "+N(RigRating(rod))+" → "+N(capacity)+" кг",1003,381,16,Ice,true);
            Txt("Предел задаёт "+(weak==6?"леска":weak==8?"крючок":"удилище"),1003,404,15,Ice,true);
        }else if(tab==7){
            Txt("Предел комплекта   "+N(RigRating(rod))+" кгс",1003,381,16,Ice,true);
            Txt("Ступень "+DragSetting(item)+"   •   "+DragLabel(item),1003,405,16,DragLimit(item)>=RigRating(rod)?Red:Aqua,true);
        }else if(tab==9||tab==10){
            Txt("Тяжелее — быстрее погружение",1003,381,15,Ice,true);
            Txt("Больше ход — шире движение",1003,404,15,Ice,true);
        }else if(tab!=12)Txt("Сейчас    "+ItemName(tab,equipped[tab]),1003,391,16,Ice,true);
        bool has=Owns(tab,item),used=has&&(tab==12||equipped[tab]==item);
        Txt(shopNote!=""?shopNote:ShopLocked?"Перед заменой смотайте леску":used?"Уже в комплекте":has?"Можно сменить бесплатно":"Покупка сразу установит снасть",1003,442,15,Gold,true,1,330);
        Btn(845,470,316,56,used?"Установлено":has?"Установить":"Купить за "+Cost(tab,item),Buy,!used&&!ShopLocked&&(has||coins>=Cost(tab,item)),19);
        int q=quest%need.Length;
        Tile(96,565,1086,80,Blue);
        Txt("ЗАДАНИЕ   •   +"+QuestPay+" МОНЕТ",115,585,15,Gold);
        Txt(tasks[q]+"    "+progress+" / "+need[q],115,617,19);
        Txt("J   Цены на рыбу в журнале",986,605,17,Ice,true);
        Hit(830,570,340,67,()=>PanelMode(1));
    }
    void GearPicture(int x,int y){
        int c=tierColor[item];
        Oval(x,y+40,195,13,0x051322,180,true);
        var snap=g.Save();g.TranslateTransform(x,y);
        if(tab<6||tab==11){
            g.RotateTransform(-14);
            Line(-120,0,125,0,Ice,3);Line(-116,0,-44,0,0xb77941,14);
            Line(-115,-3,-44,-3,0xe1b572,4);Line(-45,0,24,0,c,7);
            if(tab==11){
                for(int n=-36;n<120;n+=18)Line(n,-15,n+12,15,c,7);
                Line(-103,-22,-103,22,Red,9);
            }else{
                for(int n=29;n<=125;n+=24)Oval(n,5,8,9,Ice);
                for(int n=-111;n<-40;n+=16)Line(n,-8,n,8,Ink,2);
                Oval(-30,16,31,31,c,255,true);Oval(-30,16,21,21,Ink,255,true);Line(-30,16,-11,28,Light,4);
            }
        }else if(tab==6||tab==7){
            g.RotateTransform(-12);
            Tile(-37,-31,74,67,Blue);Tile(-45,-35,92,10,Ice);Tile(-45,28,92,10,Ice);
            for(int n=-23;n<28;n+=5)Line(-36,n,35,n,c,3);
            if(tab==7){Line(40,-13,66,21,Ice,8);Line(66,21,91,21,Gold,13);}
            else Line(34,8,106,38,c,2);
        }else if(tab==8){
            Oval(24,-32,13,13,Ice,255,false,4);Line(24,-26,24,9,c,5);
            using(var pen=new Pen(C(c),5))g.DrawArc(pen,-24,-14,48,48,0,180);
            Line(-24,10,-24,-15,c,5);Line(-24,-15,-15,-4,c,3);
        }else if(tab==9||tab==10){
            if(tab==10)g.RotateTransform(-27);
            Oval(0,-18,12,12,Ice);
            Oval(0,0,tab==9?132:107,37,c,255,true);
            Oval(-3,6,104,15,Light,230,true);
            Oval(-40,-4,10,10,Ink,255,true);
            if(tab==9){Line(54,0,92,-21,Red,8);Line(54,0,92,21,Red,8);}
            Line(0,18,0,43,Light,3);
            using(var pen=new Pen(C(Ice),3))g.DrawArc(pen,-13,22,26,22,0,180);
        }else{
            Tile(-35,-48,70,100,0x3260b8,255,15);Tile(-25,-39,50,80,0x081321);
            Line(-21,17,20,17,Gold,3);Line(-18,10,3,-8,Aqua,2);Line(3,-8,18,10,Aqua,2);
            Txt("8",0,28,12,Light,true);
        }
        g.Restore(snap);
    }
}
