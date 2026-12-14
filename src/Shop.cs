using System;
using System.Collections.Generic;
using System.Linq;

partial class Game{
    int tab,item;
    string shopNote="";
    int shopFilter,shopSort,shopCartPage,shopCatalogPage,shopMaterial;
    bool shopCartOpen,shopInspect;
    int shopDropdown=-1;
    const int ShopPageSize=8;
    // A cart is a pending selection, not another ownership mask. It is
    // session-local: switching between the shop and bag keeps it intact.
    readonly List<int> shopCart=new List<int>();
    readonly Dictionary<int,int> shopLineQty=new Dictionary<int,int>();
    const int MaxLineOrder=99;
    static readonly string[] shopSections={"Удилища","Катушки","Лески","Оснастка","Лёд и приборы"};
    static readonly string[] shopSectionNotes={"Спиннинг, фидер, поплавок","Фрикцион и подмотка","Монофил, флюор, шнур","Крючки и приманки","Ледобуры и эхолот"};
    static readonly int[][] shopSectionTypes={
        new[]{0,1,2,3,4,5},new[]{7},new[]{LineSlot},new[]{8,9,10},new[]{11,12}
    };
    static readonly string[] shopTypeTitles={"ТИП УДИЛИЩА","КАТУШКИ","МАТЕРИАЛ ЛЕСКИ","ТИП ОСНАСТКИ","ОБОРУДОВАНИЕ"};
    static int ShopGroup(int slot){return slot<6?0:slot==7?1:slot==LineSlot?2:slot<11?3:4;}
    static readonly string[] shopUses={
        "Спиннинг и джиг","Поплавок и живцовая ловля","Донная ловля с кормушкой",
        "Нахлыст на мушку","Ловля со льда","Пилькер и морская донка",
        "Сглаживает рывки рыбы","Фрикцион и скорость подмотки","Запас времени на подсечку",
        "Уходит в сторону и возвращается","Покачивается на свободном падении",
        "Сокращает время бурения","Показывает рыбу под лункой"
    };
    static bool ShopValid(int slot,int level){return level>=0&&level<ShopLimit(slot);}
    static int ShopId(int slot,int level){return 100*slot+level;}
    static int ShopSlot(int id){return id/100;}
    static int ShopLevel(int id){return id%100;}
    int ShopCatalogPageSize {get{return shopInspect?6:10;}}
    void ShopSelect(int slot){
        if(!ShopValid(slot,0))return;
        tab=slot;
        item=slot==12?0:equipped[slot];
        shopFilter=0;
        shopMaterial=0;
        shopNote="";
        shopCartOpen=false;shopDropdown=-1;shopInspect=slot==12;
        ShopLocateItem();
    }
    void ShopClearCart(){shopCart.Clear();shopLineQty.Clear();shopNote="";}
    int ShopCartQuantity(int slot,int level){
        int id=ShopId(slot,level),qty;
        return slot==LineSlot?(shopLineQty.TryGetValue(id,out qty)?qty:0):shopCart.Contains(id)?1:0;
    }
    int ShopCartCount {get{return shopCart.Sum(id=>ShopCartQuantity(ShopSlot(id),ShopLevel(id)));}}
    int ShopCartTotal {get{return shopCart.Sum(id=>Cost(ShopSlot(id),ShopLevel(id))*ShopCartQuantity(ShopSlot(id),ShopLevel(id)));}}
    void ShopRemoveCart(int id){shopCart.Remove(id);shopLineQty.Remove(id);}
    void ShopChangeLineQuantity(int level,int delta){
        if(!ShopValid(LineSlot,level))return;
        int id=ShopId(LineSlot,level),qty=ShopCartQuantity(LineSlot,level)+delta;
        if(qty<=0){ShopRemoveCart(id);shopNote="Убрано из корзины";return;}
        if(qty>MaxLineOrder){shopNote="В заказе до "+MaxLineOrder+" упаковок одной модели";return;}
        if(delta>0&&!CanAddLinePacks(level,qty)){shopNote="В рюкзаке не хватит места для такого запаса";return;}
        if(!shopCart.Contains(id))shopCart.Add(id);
        shopLineQty[id]=qty;
        shopNote="В корзине: "+qty+" уп. / "+(qty*LinePackMeters(level))+" м";
    }
    void ShopToggleCart(int slot,int level){
        if(!ShopValid(slot,level))return;
        int id=ShopId(slot,level);
        if(shopCart.Contains(id)){ShopRemoveCart(id);shopNote="Убрано из корзины";}
        else if(slot==LineSlot)ShopChangeLineQuantity(level,1);
        else if(!Owns(slot,level)){shopCart.Add(id);shopNote="В корзине • "+ShopCartTotal+" мон.";}
    }
    bool ShopCanBuy(int slot,int level){
        return slot==LineSlot?CanAddLinePacks(level,1):!Owns(slot,level);
    }
    // Shared direct/batch validation. Nothing is debited or equipped until
    // every line quantity and one-time item in the transaction is valid.
    bool ShopPurchase(Dictionary<int,int> order){
        if(order.Count==0){shopNote="Корзина пуста";return false;}
        int cost=0,count=0;
        foreach(var entry in order){
            int slot=ShopSlot(entry.Key),level=ShopLevel(entry.Key),qty=entry.Value;
            if(!ShopValid(slot,level)||qty<=0||qty>MaxLineOrder){
                shopNote="Проверьте количество товаров";return false;
            }
            if(slot==LineSlot){
                if(!CanAddLinePacks(level,qty)){shopNote="В рюкзаке не помещается леска из заказа";return false;}
            }else if(qty!=1||Owns(slot,level)){shopNote="Эта модель уже куплена";return false;}
            cost+=Cost(slot,level)*qty;
            count+=qty;
        }
        if(coins<cost){shopNote="Не хватает "+(cost-coins)+" мон.";Sound(4);return false;}
        coins-=cost;
        foreach(var entry in order){
            int id=entry.Key,slot=ShopSlot(id),level=ShopLevel(id);
            if(slot==LineSlot){
                AddLinePacks(level,entry.Value);
                int remain=ShopCartQuantity(slot,level)-entry.Value;
                if(remain>0)shopLineQty[id]=remain;else ShopRemoveCart(id);
            }else{
                if(slot==12)upgrades[4]=1;
                else owned[slot]|=1<<level;
                ShopRemoveCart(id);
            }
        }
        shopNote=shopCartOpen?"Заказ в рюкзаке • "+count+" шт.":
            tab==12?"Эхолот доступен в лунке":tab==LineSlot?"Леска в рюкзаке: "+LineStock(item)+" м":"Покупка в рюкзаке";
        shopFilter=0; // keep the purchased row visible even in the budget filter
        ShopLocateItem();
        Sound(3);Save();
        return true;
    }
    bool ShopCheckout(){return ShopPurchase(shopCart.ToDictionary(id=>id,id=>ShopCartQuantity(ShopSlot(id),ShopLevel(id))));}
    void Buy(){
        if(ShopValid(tab,item))ShopPurchase(new Dictionary<int,int>{{ShopId(tab,item),1}});
    }
    int[] ShopRows(){
        IEnumerable<int> ids=Enumerable.Range(0,ShopLimit(tab));
        if(tab==LineSlot&&shopMaterial>0)ids=ids.Where(i=>LineKind(i)==shopMaterial-1);
        if(shopFilter==1)ids=ids.Where(i=>ShopCanBuy(tab,i)&&Cost(tab,i)<=coins);
        if(shopFilter==2)ids=ids.Where(i=>Owns(tab,i));
        if(shopSort==1)ids=ids.OrderByDescending(i=>Cost(tab,i));
        else if(shopSort==2)ids=ids.OrderBy(i=>ItemName(tab,i),StringComparer.CurrentCultureIgnoreCase);
        else if(shopSort==3)ids=(tab<9&&tab!=7?ids.OrderByDescending(i=>Rating(tab,i)):
            tab==7?ids.OrderByDescending(i=>ReelBrake(i)):ids.OrderByDescending(i=>GearTier(tab,i)));
        else ids=ids.OrderBy(i=>Cost(tab,i));
        return ids.ToArray();
    }
    void ShopLocateItem(){
        int[] rows=ShopRows();
        int at=Array.IndexOf(rows,item);
        if(at<0&&rows.Length>0){item=rows[0];at=0;}
        shopCatalogPage=Math.Max(0,at)/ShopCatalogPageSize;
    }
    void ShopFilterBy(int filter){shopFilter=filter;shopNote="";ShopLocateItem();}
    void ShopPage(int direction){
        int[] rows=ShopRows();
        int pageSize=ShopCatalogPageSize,pages=(rows.Length+pageSize-1)/pageSize;
        if(pages<2)return;
        shopCatalogPage=Math.Max(0,Math.Min(pages-1,shopCatalogPage+direction));
        item=rows[pageSize*shopCatalogPage];
        shopNote="";
    }
    void ShopBrowseWheel(int delta){
        if(delta==0||shopDropdown>=0)return;
        int direction=delta>0?-1:1;
        if(shopCartOpen){
            int pages=(shopCart.Count+ShopPageSize-1)/ShopPageSize;
            shopCartPage=Math.Max(0,Math.Min(pages-1,shopCartPage+direction));
        }else ShopPage(direction);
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
            "Корзина  "+ShopCartCount+"   /   "+ShopCartTotal+" мон.",
            ()=>{shopCartOpen=!shopCartOpen;shopDropdown=-1;shopCartPage=0;shopNote="";},false,17);
        Btn(941,73,183,42,"Рюкзак",()=>PanelMode(5),false,18);
        if(shopCartOpen){ShopCartView();return;}
        ShopSections();
        ShopCategories();
        ShopCatalog();
        int q=quest%need.Length;
        Tile(96,567,1086,78,Ink);
        Txt("ЗАДАНИЕ   •   +"+QuestPay+" МОНЕТ",115,587,14,Gold);
        Txt(tasks[q]+"    "+progress+" / "+need[q],115,617,18);
        Btn(845,584,317,42,"Цены на рыбу в журнале",()=>PanelMode(1),false,17);
        ShopDropdown();
    }
    void ShopSections(){
        int group=ShopGroup(tab),y=146;
        for(int j=0;j<shopSections.Length;j++){
            int i=j,x=96+218*i;
            bool on=i==group,over=Over(x,y,212,59),opened=shopDropdown==i;
            Tile(x,y,212,59,opened?0x426478:on?0x365e75:over?0x294e65:Ink,255,6);
            Box(x+8,y+56,196,3,on||opened?Gold:Blue);
            Txt(shopSections[i],x+99,y+20,19,on||opened?Gold:Light,true,1,179);
            Txt(opened?"▴":"▾",x+194,y+20,14,on||opened?Gold:Ice,true);
            Txt(shopSectionNotes[i],x+103,y+42,13,on?Light:Ice,true,1,194);
            Hit(x,y,212,59,()=>{shopDropdown=shopDropdown==i?-1:i;});
        }
    }
    void ShopDropdown(){
        int section=shopDropdown;
        if(section<0)return;
        int x=Math.Min(946,96+218*section),y=205;
        int count=section==2?1+lineMaterials.Length:shopSectionTypes[section].Length;
        int height=38+count*32+8;
        Card(x,y,235,height,0x243b4c,0x739bb0,255);
        Hit(x,y,235,height,()=>{});
        Txt(shopTypeTitles[section],x+15,y+20,13,Ice);
        for(int j=0;j<count;j++){
            int index=j,k=y+35+j*32;
            int slot=section==2?LineSlot:shopSectionTypes[section][index];
            string label=section==2?(index==0?"Все материалы":lineMaterials[index-1]):category[slot];
            bool marked=slot==tab&&(section!=2||shopMaterial==index);
            bool over=Over(x+7,k,220,28);
            Tile(x+7,k,220,28,over?0x4b6d79:marked?0x36596b:0x263e50,255,3);
            Txt(label,x+17,k+13,15,marked?Gold:Light,false,1,174);
            int items=section==2&&index>0?Enumerable.Range(0,ShopLimit(slot)).Count(id=>LineKind(id)==index-1):ShopLimit(slot);
            Txt(items.ToString(),x+207,k+13,13,Ice,true);
            Hit(x+7,k,220,28,()=>{
                ShopSelect(slot);
                if(section==2){shopMaterial=index;ShopLocateItem();}
            });
        }
    }
    void ShopTypeButton(int y,string label,int count,bool on,Action action){
        bool over=Over(102,y,192,34);
        Tile(102,y,192,34,on?Gold:over?0x355d72:0x193b51,255,4);
        Txt(label,110,y+16,16,on?Ink:Light,false,1,146);
        Txt(count.ToString(),276,y+16,14,on?Ink:Ice,true);
        Hit(102,y,192,34,action);
    }
    void ShopCategories(){
        int group=ShopGroup(tab),y=255;
        Tile(96,218,204,332,Ink);
        Txt(shopTypeTitles[group],109,234,13,Ice);
        if(tab==LineSlot){
            for(int j=0;j<=lineMaterials.Length;j++){
                int m=j,count=m==0?ShopLimit(tab):Enumerable.Range(0,ShopLimit(tab)).Count(i=>LineKind(i)==m-1);
                ShopTypeButton(y,m==0?"Все материалы":lineMaterials[m-1],count,shopMaterial==m,()=>{
                    shopMaterial=m;shopNote="";ShopLocateItem();
                });
                y+=40;
            }
        }else foreach(int slot in shopSectionTypes[group]){
            int type=slot;
            ShopTypeButton(y,category[type],ShopLimit(type),tab==type,()=>ShopSelect(type));
            y+=40;
        }
        Box(109,500,174,1,Blue);
        Txt("Моделей в разделе",110,522,14,Ice);
        Txt(shopSectionTypes[group].Sum(ShopLimit).ToString(),273,522,15,Aqua,true);
    }
    void ShopCatalog(){
        ShopPill(316,218,69,"Все",shopFilter==0,()=>ShopFilterBy(0));
        ShopPill(391,218,130,"По карману",shopFilter==1,()=>ShopFilterBy(1));
        ShopPill(527,218,113,"Куплено",shopFilter==2,()=>ShopFilterBy(2));
        string sortLabel=shopSort==0?"Сначала дешевле":shopSort==1?"Сначала дороже":
            shopSort==2?"По названию":tab<=8?"По прочности":"По классу";
        ShopPill(646,218,165,sortLabel,false,()=>{shopSort=(shopSort+1)%4;shopNote="";ShopLocateItem();});
        int[] ids=ShopRows();
        if(ids.Length==0){
            Tile(316,257,865,293,Ink);
            Txt(shopFilter==1?"Нет моделей в пределах бюджета":"В этом разделе пока нет покупок",
                748,326,23,Light,true);
            Btn(582,375,332,45,"Показать все модели",()=>{shopMaterial=0;ShopFilterBy(0);},false,18);
            return;
        }
        int size=ShopCatalogPageSize,pages=(ids.Length+size-1)/size;
        int selected=Array.IndexOf(ids,item);
        if(selected>=0)shopCatalogPage=selected/size;
        shopCatalogPage=Math.Max(0,Math.Min(pages-1,shopCatalogPage));
        int start=shopCatalogPage*size,stop=Math.Min(start+size,ids.Length);
        if(selected<0)item=ids[start];

        int columns=shopInspect?3:5;
        int width=shopInspect?161:165;
        int stride=shopInspect?167:174;
        for(int j=start;j<stop;j++){
            int i=ids[j],local=j-start,x=316+stride*(local%columns),y=259+130*(local/columns);
            bool on=shopInspect&&item==i,own=Owns(tab,i),line=tab==LineSlot;
            int qty=ShopCartQuantity(tab,i);
            Card(x,y,width,122,on?0x2d5668:Over(x,y,width,122)?0x23495d:0x193b51,on?Gold:Blue);
            DrawBagOverviewIcon(tab,i,x+(width-147)/2,y+2);
            Txt(ItemName(tab,i),x+width/2,y+66,15,on?Light:Ice,true,1,width-10);
            string stat=tab<6?SpecDecimal(RodLengthCm(tab,i)/100d)+" м  •  "+Stat(tab,i):
                line?LineMaterial(i)+"  •  "+LinePackMeters(i)+" м":Stat(tab,i);
            Txt(stat,x+width/2,y+84,13,Ice,true,1,width-10);
            Txt(own&&!line?"В рюкзаке":Cost(tab,i)+" мон.",x+9,y+106,13,own&&!line?Aqua:coins>=Cost(tab,i)?Gold:Ice,false,1,width-54);
            Hit(x,y,width,122,()=>{item=i;shopNote="";shopDropdown=-1;shopInspect=true;ShopLocateItem();});
            if((!own||line)&&ShopCanBuy(tab,i)){
                int bx=x+width-39;
                Tile(bx,y+93,32,23,qty>0?Aqua:Over(bx,y+93,32,23)?Gold:Blue,255,4);
                Txt(line&&qty>0?qty.ToString():qty>0?"−":"+",bx+16,y+103,16,qty>0?Ink:Light,true);
                Hit(bx,y+93,32,23,()=>{if(line)ShopChangeLineQuantity(i,1);else ShopToggleCart(tab,i);});
            }
        }
        int right=shopInspect?691:1060,center=shopInspect?563:749;
        if(shopCatalogPage>0)Btn(316,522,120,28,"Назад",()=>ShopPage(-1),false,14);
        Txt((shopCatalogPage+1)+" / "+pages+"   •   "+ids.Length+" шт.",center,536,15,Ice,true);
        if(shopCatalogPage+1<pages)Btn(right,522,120,28,"Дальше",()=>ShopPage(1),false,14);
        if(shopInspect)ShopCard();
    }
    void ShopCard(){
        bool has=Owns(tab,item);
        int cost=Cost(tab,item);
        Card(826,218,355,332,Ink,Blue);
        Txt(ItemName(tab,item),988,242,20,Light,true,2,303);
        Btn(1148,225,25,24,"×",()=>{shopInspect=false;ShopLocateItem();},false,15);
        TacklePortrait(tab,item,844,260,319,81);
        Txt(tab==LineSlot?LineMaterial(item)+"   •   "+LinePackMeters(item)+" м в уп.":
            tab<6?shopUses[tab]+"   •   "+SpecDecimal(RodLengthCm(tab,item)/100d)+" м":shopUses[tab],1003,353,16,Aqua,true,1,329);
        Txt(Stat(tab,item),1003,375,20,Light,true,1,326);
        Box(848,393,311,1,Blue);
        int rod=tab<6?tab:RodSlot;
        if(tab<9&&tab!=7){
            int weak=rod;
            double capacity=Rating(rod,tab==rod?item:equipped[rod]);
            foreach(int slot in new[]{6,8}){
                double limitKg=Rating(slot,tab==slot?item:equipped[slot]);
                if(limitKg<capacity){weak=slot;capacity=limitKg;}
            }
            Txt("С текущей снастью: "+N(RigRating(rod))+" → "+N(capacity)+" кг",1003,409,16,Ice,true,1,316);
            string limit="Предел: "+(weak==6?"леска":weak==8?"крючок":"удилище");
            Txt(tab==LineSlot?"Запас: "+LineStock(item)+" м   •   "+limit:limit,1003,428,15,Ice,true,1,322);
        }else if(tab==7){
            Txt("Предел комплекта   "+N(RigRating(rod))+" кгс",1003,409,16,Ice,true);
            Txt("Ступень "+DragSetting(item)+"   •   "+DragLabel(item),1003,428,16,
                DragLimit(item)>=RigRating(rod)?Red:Aqua,true);
        }else if(tab==9||tab==10){
            Txt("Сейчас: "+Stat(tab,equipped[tab]),1003,409,16,Ice,true,1,315);
            Txt("Чем тяжелее, тем быстрее погружение",1003,428,15,Ice,true,1,314);
        }else if(tab==11){
            Txt("Выбран: "+ItemName(tab,equipped[tab]),1003,409,16,Ice,true,1,315);
            Txt("Сейчас: "+Stat(tab,equipped[tab]),1003,428,15,Ice,true);
        }else{
            Txt("Зимняя ловля • В лунке",1003,409,16,Ice,true);
            Txt("Не занимает слот удилища",1003,428,15,Ice,true);
        }
        bool isLine=tab==LineSlot;
        bool sell=ShopCanBuy(tab,item);
        string status=shopNote!=""?shopNote:!sell?(isLine?"Запас этой лески заполнен":tab==12?"Эхолот доступен":"Уже в рюкзаке"):
            coins<cost?"Не хватает "+(cost-coins)+" мон.":"После покупки: "+(coins-cost)+" мон.";
        Txt(status,1003,453,16,sell&&coins<cost?Red:Gold,true,1,320);
        if(!isLine&&has){
            Btn(845,469,316,52,"Открыть в рюкзаке",()=>OpenBagFor(tab),false,18);
        }else if(sell&&coins>=cost){
            Btn(845,469,316,52,isLine?"Купить 1 уп. за "+cost+" мон.":"Купить за "+cost+" мон.",Buy,true,19);
        }else{
            Tile(845,469,316,52,Blue);Txt("Цена: "+cost+" мон.",1003,494,19,Ice,true);
        }
        if(isLine){
            int qty=ShopCartQuantity(tab,item);
            if(qty>0)Btn(845,524,37,23,"−",()=>ShopChangeLineQuantity(item,-1),false,14);
            Txt("В корзине: "+qty+" уп.",948,536,14,Ice,true);
            if(sell)Btn(1014,524,37,23,"+",()=>ShopChangeLineQuantity(item,1),false,14);
            Btn(1063,524,98,23,"В рюкзак",()=>OpenBagFor(LineSlot),false,13);
        }else Txt(tab==12?"Эхолот работает сразу после покупки":"Сборка снасти — в рюкзаке",1003,536,13,Ice,true,1,319);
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
        Txt("РАЗДЕЛ",108,171,14,Ice);Txt("МОДЕЛЬ",244,171,14,Ice);
        Txt("СУММА",580,171,14,Ice,true);Txt("КОЛ-ВО",725,171,14,Ice,true);
        for(int row=0;row<ShopPageSize;row++){
            int pos=shopCartPage*ShopPageSize+row;
            if(pos>=count)break;
            int id=shopCart[pos],slot=ShopSlot(id),level=ShopLevel(id),y=194+47*row;
            int qty=ShopCartQuantity(slot,level);
            Tile(96,y,715,43,Over(96,y,715,43)?0x355e76:Ink);
            Box(100,y+6,4,31,tierColor[GearTier(slot,level)]);
            Txt(category[slot],112,y+21,15,Ice,false,1,125);
            Txt(ItemName(slot,level),244,y+21,17,Light,false,1,267);
            Txt(Cost(slot,level)*qty+" мон.",580,y+21,16,Gold,true);
            Hit(96,y,715,43,()=>{ShopSelect(slot);item=level;ShopLocateItem();});
            Btn(647,y+5,43,33,"−",()=>{ShopToggleCartOrRemoveOne(slot,level);shopNote="";},false,15);
            Txt(slot==LineSlot?qty+" уп.":"1 шт.",725,y+21,16,Ice,true);
            if(slot==LineSlot)
                Btn(759,y+5,43,33,"+",()=>ShopChangeLineQuantity(level,1),false,15);
        }
        if(pages>1){
            Btn(97,591,132,43,"Назад",()=>shopCartPage=(shopCartPage+pages-1)%pages,false,16);
            Txt((shopCartPage+1)+" / "+pages,284,612,16,Ice,true);
            Btn(338,591,132,43,"Дальше",()=>shopCartPage=(shopCartPage+1)%pages,false,16);
        }
        Btn(601,591,208,43,"Очистить корзину",ShopClearCart,false,16);
        Card(826,152,355,493,Ink,Blue);
        int due=ShopCartTotal;
        Txt("Ваш заказ",1003,195,26,Light,true,2);
        Txt("Позиций: "+count+"   •   Товаров: "+ShopCartCount,1003,236,18,Ice,true,1,322);
        Box(848,266,311,1,Blue);
        Txt(due+" мон.",1003,318,32,Gold,true,2);
        Txt(coins>=due?"Остаток: "+(coins-due)+" мон.":"Не хватает "+(due-coins)+" мон.",1003,364,18,coins>=due?Aqua:Red,true,1,320);
        Txt("Вещи появятся в рюкзаке.",1003,432,17,Ice,true);
        Txt("Текущая снасть не изменится.",1003,459,17,Ice,true);
        if(coins>=due)Btn(845,500,316,54,"Купить всё",()=>ShopCheckout(),true,19);
        else{Tile(845,500,316,54,Blue);Txt("Недостаточно монет",1003,526,18,Ice,true);}
        Txt(shopNote==""?"Нажмите на модель для просмотра":shopNote,1003,598,15,Ice,true,1,320);
    }
    void ShopToggleCartOrRemoveOne(int slot,int level){
        if(slot==LineSlot)ShopChangeLineQuantity(level,-1);
        else ShopRemoveCart(ShopId(slot,level));
    }
}
