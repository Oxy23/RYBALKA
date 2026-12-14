using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

partial class Game{
    int tab,item;
    string shopNote="";
    int shopFilter,shopSort,shopCartPage;
    bool shopCartOpen;
    const int ShopPageSize=8;
    // A cart is a pending selection, not another ownership mask. It is
    // session-local: switching between the shop and bag keeps it intact.
    readonly List<int> shopCart=new List<int>();
    static readonly string[] shopFamilies={"УДИЛИЩА","КОМПЛЕКТУЮЩИЕ","ЗИМНЯЯ ЛОВЛЯ"};
    static readonly string[] shopUses={
        "Спиннинг и джиг","Поплавок и живцовая ловля","Донная ловля с кормушкой",
        "Нахлыст на мушку","Ловля со льда","Пилькер и морская донка",
        "Сглаживает рывки рыбы","Фрикцион и скорость подмотки","Запас времени на подсечку",
        "Уходит в сторону и возвращается","Покачивается на свободном падении",
        "Сокращает время бурения","Показывает рыбу под лункой"
    };
    static int ShopLimit(int slot){return slot==12?1:10;}
    static bool ShopValid(int slot,int level){
        return slot>=0&&slot<category.Length&&level>=0&&level<ShopLimit(slot);
    }
    static int ShopId(int slot,int level){return 10*slot+level;}
    void ShopSelect(int slot){
        if(!ShopValid(slot,0))return;
        tab=slot;
        item=slot==12?0:equipped[slot];
        shopFilter=0;
        shopNote="";
        shopCartOpen=false;
    }
    int ShopCartTotal {get{return shopCart.Sum(id=>Cost(id/10,id%10));}}
    void ShopToggleCart(int slot,int level){
        if(!ShopValid(slot,level)||Owns(slot,level))return;
        int id=ShopId(slot,level);
        bool removed=shopCart.Remove(id);
        if(!removed)shopCart.Add(id);
        shopNote=removed?"Убрано из корзины":"В корзине • "+ShopCartTotal+" мон.";
    }
    // Individual and batch sales share the same validation, debit and save.
    // No implicit equipment swaps, including while a cast or fight is paused.
    bool ShopPurchase(IEnumerable<int> requested){
        int[] ids=requested.Distinct().ToArray();
        if(ids.Length==0){shopNote="Корзина пуста";return false;}
        if(ids.Any(id=>!ShopValid(id/10,id%10)||Owns(id/10,id%10))){
            shopNote="Эта модель уже куплена";
            return false;
        }
        int cost=ids.Sum(id=>Cost(id/10,id%10));
        if(coins<cost){shopNote="Не хватает "+(cost-coins)+" мон.";Sound(4);return false;}
        coins-=cost;
        foreach(int id in ids){
            int slot=id/10,level=id%10;
            if(slot==12)upgrades[4]=1;
            else owned[slot]|=1<<level;
            shopCart.Remove(id);
        }
        shopNote=ids.Length>1?"Покупки в рюкзаке • "+ids.Length+" шт.":
            ids[0]/10==12?"Эхолот доступен в лунке":"Покупка в рюкзаке";
        shopFilter=0; // keep the purchased row visible even in the budget filter
        Sound(3);Save();
        return true;
    }
    bool ShopCheckout(){return ShopPurchase(shopCart);}
    void Buy(){
        if(ShopValid(tab,item))ShopPurchase(new[]{ShopId(tab,item)});
    }
    int[] ShopRows(){
        IEnumerable<int> ids=Enumerable.Range(0,ShopLimit(tab));
        if(shopFilter==1)ids=ids.Where(i=>!Owns(tab,i)&&Cost(tab,i)<=coins);
        if(shopFilter==2)ids=ids.Where(i=>Owns(tab,i));
        if(shopSort==1)ids=ids.OrderByDescending(i=>Cost(tab,i));
        else if(shopSort==2)ids=ids.OrderBy(i=>ItemName(tab,i),StringComparer.CurrentCultureIgnoreCase);
        else ids=ids.OrderBy(i=>Cost(tab,i));
        return ids.ToArray();
    }
    void ShopFilterBy(int filter){
        shopFilter=filter;
        shopNote="";
        int[] rows=ShopRows();
        if(rows.Length>0&&!rows.Contains(item))item=rows[0];
    }
    void ShopPill(int x,int y,int w,string label,bool active,Action action){
        bool over=Over(x,y,w,32);
        Tile(x,y,w,32,active?Aqua:over?0x375c72:Ink,255,5);
        Txt(label,x+w/2,y+15,15,active?Ink:over?Gold:Ice,true,1,w-10);
        Hit(x,y,w,32,action);
    }
    void Shop(){
        DialogFrame(shopCartOpen?"Корзина":"Магазин снастей");
        Tile(485,73,186,44,Ink);
        Oval(505,94,15,15,Gold,255,false,2);Oval(505,94,8,8,Gold,255,true);
        Txt(coins+" мон.",589,94,19,Gold,true,1,145);
        Btn(686,73,240,42,shopCartOpen?"Вернуться в магазин":
            "Корзина  "+shopCart.Count+"   /   "+ShopCartTotal+" мон.",
            ()=>{shopCartOpen=!shopCartOpen;shopCartPage=0;shopNote="";},false,17);
        Btn(941,73,183,42,"Рюкзак",()=>PanelMode(5),false,18);
        if(shopCartOpen){ShopCartView();return;}
        ShopCategories();
        ShopCatalog();
        int q=quest%need.Length;
        Tile(96,567,1086,78,Ink);
        Txt("ЗАДАНИЕ   •   +"+QuestPay+" МОНЕТ",115,587,14,Gold);
        Txt(tasks[q]+"    "+progress+" / "+need[q],115,617,18);
        Btn(845,584,317,42,"Цены на рыбу в журнале",()=>PanelMode(1),false,17);
    }
    void ShopCategories(){
        int y=146,family=0;
        for(int j=0;j<category.Length;j++){
            if(j==0||j==6||j==9){
                Txt(shopFamilies[family++],103,y+11,13,Ice);
                y+=22;
            }
            int i=j;
            bool on=i==tab;
            int count=ShopLimit(i),have=0;
            for(int k=0;k<count;k++)if(Owns(i,k))have++;
            Tile(96,y,204,24,on?Gold:Over(96,y,204,24)?0x355d72:Ink,255,4);
            Txt(category[i],105,y+11,15,on?Ink:Light,false,1,142);
            Txt(have+"/"+count,271,y+11,14,on?Ink:have==count?Aqua:Ice,true);
            Hit(96,y,204,24,()=>ShopSelect(i));
            y+=26;
        }
    }
    void ShopCatalog(){
        ShopPill(316,146,69,"Все",shopFilter==0,()=>ShopFilterBy(0));
        ShopPill(391,146,130,"По карману",shopFilter==1,()=>ShopFilterBy(1));
        ShopPill(527,146,113,"Куплено",shopFilter==2,()=>ShopFilterBy(2));
        ShopPill(646,146,165,shopSort==0?"Сначала дешевле":shopSort==1?"Сначала дороже":"По названию",
            false,()=>{shopSort=(shopSort+1)%3;shopNote="";});
        int[] ids=ShopRows();
        if(ids.Length==0){
            Tile(316,191,865,360,Ink);
            Txt(shopFilter==1?"Нет новых моделей в пределах бюджета":"В этом разделе пока нет покупок",
                748,326,23,Light,true);
            Btn(582,375,332,45,"Показать все модели",()=>ShopFilterBy(0),false,18);
            return;
        }
        if(!ids.Contains(item))item=ids[0];
        Txt("МОДЕЛЬ",329,197,13,Ice);
        Txt(tab==12?"ФУНКЦИИ":tab==11?"СКОРОСТЬ":tab==7?"ФРИКЦИОН / СМОТКА":
            tab==9||tab==10?"МАССА И ХОД":tab==8?"НАГРУЗКА И ОКНО":"НАГРУЗКА",506,197,13,Ice,false,1,169);
        Txt("ЦЕНА",722,197,13,Ice,true);
        // Draw the cart column icon directly (no platform symbol font required).
        Line(779,189,783,189,Ice,2);Line(783,189,786,199,Ice,2);
        Line(784,192,800,192,Ice,2);Line(800,192,798,199,Ice,2);
        Line(786,199,798,199,Ice,2);
        Oval(788,203,3,3,Ice,255,true);Oval(797,203,3,3,Ice,255,true);
        for(int j=0;j<ids.Length;j++){
            int i=ids[j],y=211+34*j;
            bool own=Owns(tab,i);
            bool inCart=shopCart.Contains(ShopId(tab,i));
            Tile(316,y,495,31,i==item?0x355e76:Over(316,y,495,31)?0x2d536a:j%2==0?Ink:0x193b51,255,4);
            Box(319,y+4,4,23,i==item?Gold:tierColor[i]);
            Txt(ItemName(tab,i),331,y+15,16,i==item?Light:Ice,false,1,168);
            Txt(Stat(tab,i),506,y+15,15,Light,false,0,165);
            Txt(own?"Куплено":Cost(tab,i).ToString(),722,y+15,15,own?Aqua:coins>=Cost(tab,i)?Gold:Ice,true,1,83);
            Hit(316,y,495,31,()=>{item=i;shopNote="";});
            if(!own){
                bool over=Over(771,y,40,31);
                Tile(773,y+2,35,27,inCart?Aqua:over?Gold:Blue,255,4);
                int pen=over||inCart?Ink:Light;
                Line(784,y+15,797,y+15,pen,2);
                if(!inCart)Line(790,y+9,790,y+21,pen,2);
                Hit(771,y,40,31,()=>{item=i;ShopToggleCart(tab,i);});
            }
        }
        if(tab==12){
            Tile(316,254,495,296,Ink);
            Txt("Как читать эхолот",336,285,20,Light);
            Txt("Работает подо льдом с мормышкой,",336,324,16,Ice);
            Txt("балансиром или зимней блесной.",336,348,16,Ice);
            Line(338,393,367,393,Aqua,3);Txt("Ваша приманка",381,393,17,Aqua);
            Line(338,427,367,427,Gold,3);Txt("Рыба у дна",381,427,17,Gold);
            Txt("Z    Масштаб     /     V    Взмах",336,499,17,Light);
        }else if(ids.Length<10){
            Txt("Обозначения:   +   в корзину       −   убрать",561,530,15,Ice,true);
        }
        ShopCard();
    }
    void ShopCard(){
        bool has=Owns(tab,item);
        int cost=Cost(tab,item);
        Card(826,146,355,404,Ink,Blue);
        Txt(ItemName(tab,item),1003,171,21,Light,true,2,324);
        GearPicture(1004,243);
        Txt(shopUses[tab],1003,311,16,Aqua,true,1,329);
        Txt(Stat(tab,item),1003,339,20,Light,true,1,326);
        Box(848,360,311,1,Blue);
        int rod=tab<6?tab:RodSlot;
        if(tab<9&&tab!=7){
            int weak=rod;
            double capacity=Rating(rod,tab==rod?item:equipped[rod]);
            foreach(int slot in new[]{6,8}){
                double limitKg=Rating(slot,tab==slot?item:equipped[slot]);
                if(limitKg<capacity){weak=slot;capacity=limitKg;}
            }
            Txt("Пробная сборка   "+N(RigRating(rod))+" → "+N(capacity)+" кг",1003,381,16,Ice,true,1,316);
            Txt("Предел задаёт "+(weak==6?"леска":weak==8?"крючок":"удилище"),1003,404,15,Ice,true);
        }else if(tab==7){
            Txt("Предел комплекта   "+N(RigRating(rod))+" кгс",1003,381,16,Ice,true);
            Txt("Ступень "+DragSetting(item)+"   •   "+DragLabel(item),1003,405,16,
                DragLimit(item)>=RigRating(rod)?Red:Aqua,true);
        }else if(tab==9||tab==10){
            Txt("Сейчас: "+Stat(tab,equipped[tab]),1003,381,16,Ice,true,1,315);
            Txt("Чем тяжелее, тем быстрее погружение",1003,405,15,Ice,true,1,314);
        }else if(tab==11){
            Txt("Выбран: "+ItemName(tab,equipped[tab]),1003,381,16,Ice,true,1,315);
            Txt("Сейчас: "+Stat(tab,equipped[tab]),1003,405,15,Ice,true);
        }else{
            Txt("Зимняя ловля • В лунке",1003,381,16,Ice,true);
            Txt("Не занимает слот удилища",1003,405,15,Ice,true);
        }
        string status=shopNote!=""?shopNote:has?(tab==12?"Эхолот доступен":"Уже в рюкзаке"):
            coins<cost?"Не хватает "+(cost-coins)+" мон.":"После покупки: "+(coins-cost)+" мон.";
        Txt(status,1003,442,16,!has&&coins<cost?Red:Gold,true,1,320);
        if(has){
            Btn(845,469,316,52,"Открыть в рюкзаке",()=>OpenBagFor(tab),false,18);
        }else if(coins>=cost){
            Btn(845,469,316,52,"Купить за "+cost+" мон.",Buy,true,19);
        }else{
            Tile(845,469,316,52,Blue);Txt("Цена: "+cost+" мон.",1003,494,19,Ice,true);
        }
        Txt(tab==12?"Эхолот работает сразу после покупки":"Сборка снасти — в рюкзаке",1003,536,13,Ice,true,1,319);
    }
    void ShopCartView(){
        int count=shopCart.Count;
        if(count==0){
            Tile(96,152,1085,493,Ink);
            Txt(shopNote==""?"Корзина пуста":shopNote,638,295,27,Light,true);
            Txt(shopNote==""?"Добавляйте товары кнопкой «+» у цены.":"Подберите купленные вещи к удилищу в рюкзаке.",638,344,18,Ice,true);
            Btn(467,396,342,51,shopNote==""?"Посмотреть товары":"Открыть рюкзак",
                ()=>{if(shopNote=="")shopCartOpen=false;else PanelMode(5);},true,19);
            return;
        }
        int pages=(count+ShopPageSize-1)/ShopPageSize;
        shopCartPage=Math.Min(shopCartPage,pages-1);
        Txt("РАЗДЕЛ",108,171,14,Ice);Txt("МОДЕЛЬ",276,171,14,Ice);
        Txt("ЦЕНА",661,171,14,Ice,true);Txt("УБРАТЬ",766,171,14,Ice,true);
        for(int row=0;row<ShopPageSize;row++){
            int pos=shopCartPage*ShopPageSize+row;
            if(pos>=count)break;
            int id=shopCart[pos],slot=id/10,level=id%10,y=194+47*row;
            Tile(96,y,715,43,Over(96,y,715,43)?0x355e76:Ink);
            Box(100,y+6,4,31,tierColor[level]);
            Txt(category[slot],112,y+21,16,Ice,false,1,155);
            Txt(ItemName(slot,level),276,y+21,17,Light,false,1,299);
            Txt(Cost(slot,level)+" мон.",661,y+21,16,Gold,true);
            Hit(96,y,715,43,()=>{ShopSelect(slot);item=level;});
            Tile(736,y+4,60,35,Over(736,y,60,43)?Red:Blue,255,4);
            Line(757,y+21,775,y+21,Light,2);
            Hit(736,y,60,43,()=>{ShopToggleCart(slot,level);shopNote="";});
        }
        if(pages>1){
            Btn(97,591,132,43,"Назад",()=>shopCartPage=(shopCartPage+pages-1)%pages,false,16);
            Txt((shopCartPage+1)+" / "+pages,284,612,16,Ice,true);
            Btn(338,591,132,43,"Дальше",()=>shopCartPage=(shopCartPage+1)%pages,false,16);
        }
        Btn(601,591,208,43,"Очистить корзину",()=>{shopCart.Clear();shopNote="";},false,16);
        Card(826,152,355,493,Ink,Blue);
        int due=ShopCartTotal;
        Txt("Ваш заказ",1003,195,26,Light,true,2);
        Txt("Моделей: "+count,1003,236,18,Ice,true);
        Box(848,266,311,1,Blue);
        Txt(due+" мон.",1003,318,32,Gold,true,2);
        Txt(coins>=due?"Остаток: "+(coins-due)+" мон.":"Не хватает "+(due-coins)+" мон.",1003,364,18,coins>=due?Aqua:Red,true,1,320);
        Txt("Вещи появятся в рюкзаке.",1003,432,17,Ice,true);
        Txt("Текущая снасть не изменится.",1003,459,17,Ice,true);
        if(coins>=due)Btn(845,500,316,54,"Купить всё",()=>ShopCheckout(),true,19);
        else{Tile(845,500,316,54,Blue);Txt("Недостаточно монет",1003,526,18,Ice,true);}
        Txt(shopNote==""?"Нажмите на модель для просмотра":shopNote,1003,598,15,Ice,true,1,320);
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
