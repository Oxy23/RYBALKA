using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

partial class Game{
    int tab,item;
    string shopNote="",shopQuery="";
    int shopFilter,shopSort,shopCartPage,shopMaterial,shopScope,shopBrand=-1,shopDropdown=-1,shopSection;
    bool shopCartOpen,shopInspect,shopTyping;
    double shopOffset;
    const int ShopPageSize=8,MaxLineOrder=99;
    const int ShopGridX=274,ShopGridY=153,ShopGridCols=6,ShopCardW=148,ShopCardH=215,ShopColStep=164,ShopRowStep=231;
    const int StoreText=0xeeeae6,StoreMuted=0xbeb9b1,StoreAccent=0xc4cd65,StoreRule=0xcec9bf,StoreLocked=0xe9b38d;
    readonly List<int> shopCart=new List<int>();
    readonly Dictionary<int,int> shopLineQty=new Dictionary<int,int>();

    static readonly string[] shopDepartments={"Все","Новое","Удилища","Катушки","Крючки","Леска","Приманки","Оснастка","Аксессуары","Морские снасти"};
    static readonly int[] shopDeptPositions={325,365,413,466,518,564,617,676,740,829};
    static readonly int[] shopDeptSizes={30,43,54,51,48,38,58,53,70,97};
    static readonly int[] shopDeptKeys={-1,-2,0,1,3,2,4,5,6,7};
    static readonly int[][] shopDeptTypes={
        new[]{0,1,2,3,4,5},new[]{7},new[]{LineSlot},new[]{8},new[]{9,10},new[]{8,9,10},new[]{11,12},new[]{5}
    };
    static readonly string[] shopMakers={"Арктика","Бережок","Верховье","Глубина","Дальний мыс","Зимник","Ивовый берег","Клёвый ход",
        "Ладожская снасть","Медный крючок","На перекате","Озёрная мастерская","Поворот реки","Северный створ","Тихий плёс","Фарватер","Чёрный комель","Янтарная бухта"};
    static readonly string[] shopUses={
        "Спиннинг и джиг","Поплавок и живцовая ловля","Донная ловля с кормушкой",
        "Нахлыст на мушку","Ловля со льда","Пилькер и морская донка",
        "Сглаживает рывки рыбы","Фрикцион и скорость подмотки","Запас времени на подсечку",
        "Уходит в сторону и возвращается","Покачивается на свободном падении",
        "Сокращает время бурения","Показывает рыбу под лункой"
    };
    static int ShopDefaultSection(int slot){return slot<6?0:slot==7?1:slot==LineSlot?2:slot==8?3:slot<11?4:6;}
    static int ShopManufacturer(int slot,int level){return (slot*5+level*7)%shopMakers.Length;}
    static bool ShopValid(int slot,int level){return level>=0&&level<ShopLimit(slot);}
    static int ShopId(int slot,int level){return 100*slot+level;}
    static int ShopSlot(int id){return id/100;}
    static int ShopLevel(int id){return id%100;}
    void ShopSelect(int slot){
        if(!ShopValid(slot,0))return;
        ShopExitBaits();
        tab=slot;item=slot==12?0:equipped[slot];
        shopScope=0;shopSection=ShopDefaultSection(slot);shopMaterial=0;shopBrand=-1;shopFilter=0;
        shopNote=shopQuery="";shopOffset=0;
        shopCartOpen=false;shopDropdown=-1;shopTyping=false;shopInspect=slot==12;
    }
    void ShopChooseScope(int scope){
        ShopExitBaits();
        shopScope=scope;shopDropdown=-1;shopBrand=-1;shopMaterial=0;shopFilter=0;
        shopOffset=0;shopInspect=false;shopCartOpen=false;shopNote="";
    }
    void ShopOpenModel(int slot,int id){
        tab=slot;item=id;shopInspect=true;shopCartOpen=false;shopTyping=false;shopDropdown=-1;shopNote="";
    }
    void ShopClearCart(){shopCart.Clear();shopLineQty.Clear();shopNote="";}
    int ShopCartQuantity(int slot,int level){
        int id=ShopId(slot,level),qty;
        return slot==LineSlot?(shopLineQty.TryGetValue(id,out qty)?qty:0):shopCart.Contains(id)?1:0;
    }
    int ShopCartCount {get{return shopCart.Sum(id=>ShopCartQuantity(ShopSlot(id),ShopLevel(id)));}}
    int ShopCartTotal {get{return shopCart.Sum(id=>Cost(ShopSlot(id),ShopLevel(id))*ShopCartQuantity(ShopSlot(id),ShopLevel(id)));}}
    void ShopRemoveCart(int id){shopCart.Remove(id);shopLineQty.Remove(id);}
    bool ShopLevelLocked(int slot,int level){
        // Level is a purchase gate, not a restriction on already held
        // tackle or replenishment of a line model in the backpack.
        return !Owns(slot,level)&&AnglerLevel<RequiredGearLevel(slot,level);
    }
    string ShopLevelNotice(int slot,int level){return "Требуется уровень "+RequiredGearLevel(slot,level);}
    void ShopChangeLineQuantity(int level,int delta){
        if(!ShopValid(LineSlot,level))return;
        if(delta>0&&ShopLevelLocked(LineSlot,level)){shopNote=ShopLevelNotice(LineSlot,level);return;}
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
        else if(ShopLevelLocked(slot,level))shopNote=ShopLevelNotice(slot,level);
        else if(slot==LineSlot)ShopChangeLineQuantity(level,1);
        else if(!Owns(slot,level)){shopCart.Add(id);shopNote="В корзине • "+ShopCartTotal+" мон.";}
    }
    bool ShopCanBuy(int slot,int level){
        return !ShopLevelLocked(slot,level)&&(slot==LineSlot?CanAddLinePacks(level,1):!Owns(slot,level));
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
            if(ShopLevelLocked(slot,level)){
                shopNote=ItemName(slot,level)+": "+ShopLevelNotice(slot,level);
                return false;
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
        Sound(3);Save();
        return true;
    }
    bool ShopCheckout(){return ShopPurchase(shopCart.ToDictionary(id=>id,id=>ShopCartQuantity(ShopSlot(id),ShopLevel(id))));}
    void Buy(){
        if(ShopValid(tab,item))ShopPurchase(new Dictionary<int,int>{{ShopId(tab,item),1}});
    }
    static bool StoreMatch(string value,string query){
        return value.ToLowerInvariant().Replace('ё','е').Contains(query);
    }
    int[] ShopVisibleProducts(bool applyBrand=true){
        IEnumerable<int> slots=shopScope==0?new[]{tab}:Enumerable.Range(0,category.Length);
        IEnumerable<int> ids=slots.SelectMany(s=>Enumerable.Range(0,ShopLimit(s)).Select(i=>ShopId(s,i)));
        if(shopScope==2)ids=ids.Where(id=>ShopLevel(id)>=10);
        if(shopMaterial>0&&shopScope==0&&tab==LineSlot)ids=ids.Where(id=>LineKind(ShopLevel(id))==shopMaterial-1);
        if(applyBrand&&shopBrand>=0)ids=ids.Where(id=>ShopManufacturer(ShopSlot(id),ShopLevel(id))==shopBrand);
        if(shopFilter==1)ids=ids.Where(id=>ShopCanBuy(ShopSlot(id),ShopLevel(id))&&Cost(ShopSlot(id),ShopLevel(id))<=coins);
        if(shopFilter==2)ids=ids.Where(id=>Owns(ShopSlot(id),ShopLevel(id)));
        string q=shopQuery.Trim().ToLowerInvariant().Replace('ё','е');
        if(q.Length>0)ids=ids.Where(id=>StoreMatch(ItemName(ShopSlot(id),ShopLevel(id)),q)||
            StoreMatch(category[ShopSlot(id)],q)||StoreMatch(shopMakers[ShopManufacturer(ShopSlot(id),ShopLevel(id))],q));
        if(shopSort==0||shopSort==1){
            if(shopSort==1)ids=ids.OrderByDescending(id=>Cost(ShopSlot(id),ShopLevel(id)));
            else if(shopScope==0)ids=ids.OrderBy(id=>Cost(ShopSlot(id),ShopLevel(id)));
        }else ids=ids.OrderBy(id=>ItemName(ShopSlot(id),ShopLevel(id)),StringComparer.CurrentCultureIgnoreCase);
        return ids.ToArray();
    }
    double ShopMaxOffset(int n){return Math.Max(0,((n+ShopGridCols-1)/ShopGridCols)*ShopRowStep-(ShopRowStep-ShopCardH)-(720-ShopGridY));}
    void ShopBrowseWheel(int delta){
        if(delta==0||shopDropdown>=0)return;
        if(shopCartOpen){
            int pages=(shopCart.Count+ShopPageSize-1)/ShopPageSize;
            shopCartPage=Math.Max(0,Math.Min(pages-1,shopCartPage-Math.Sign(delta)));
        }else if(shopBaitOpen){
            if(shopBaitItem<0)shopOffset=Clamp(shopOffset-delta*.68,0,ShopMaxOffset(ShopBaitProducts().Length));
        }else if(!shopInspect){
            shopOffset=Clamp(shopOffset-delta*.68,0,ShopMaxOffset(ShopVisibleProducts().Length));
        }
    }
    bool ShopSearchKey(Keys k){
        if(k==Keys.Escape){
            if(shopTyping)shopTyping=false;
            else if(shopDropdown>=0)shopDropdown=-1;
            else if(shopCartOpen){shopCartOpen=false;shopNote="";}
            else if(shopBaitOpen&&shopBaitItem>=0){shopBaitItem=-1;shopNote="";}
            else if(shopInspect){shopInspect=false;shopNote="";}
            else return false;
            Invalidate();return true;
        }
        if(!shopTyping)return false;
        if(k==Keys.Enter)shopTyping=false;
        if(k==Keys.Back&&shopQuery.Length>0){
            shopQuery=shopQuery.Substring(0,shopQuery.Length-1);shopOffset=0;
        }
        Invalidate();return true;
    }
    bool ShopSearchChar(char c){
        if(!shopTyping)return false;
        if(!char.IsControl(c)&&shopQuery.Length<35){
            shopQuery+=c;shopOffset=0;Invalidate();
        }
        return true;
    }
    void StoreButton(int x,int y,int w,int h,string label,Action action,bool accent=false){
        bool over=Over(x,y,w,h);
        Box(x,y,w,h,accent?(over?0xcad875:0xb4bf60):over?0x5d5a50:0x45443e);
        Box(x,y+h-1,w,1,accent?0xd4db93:0x858174);
        Txt(label,x+w/2,y+h/2,14,accent?0x202218:StoreText,true,1,w-9);
        Hit(x,y,w,h,action);
    }
    void Shop(){
        ReferenceShell(shopCartOpen?"Корзина":"Рыболовный магазин",true);
        ShopTopNavigation();
        if(shopCartOpen){ShopCartView();return;}
        if(shopBaitOpen){ShopBaitSection();return;}
        if(shopInspect){ShopCard();return;}
        ShopSideRail();
        ShopCatalog();
        ShopDropdown();
    }
    void ShopTopNavigation(){
        for(int j=0;j<shopDepartments.Length;j++){
            int key=shopDeptKeys[j],x=shopDeptPositions[j],w=shopDeptSizes[j];
            bool current=!shopCartOpen&&(shopBaitOpen?key==4:!shopInspect&&
                (key==-1?shopScope==1:key==-2?shopScope==2:shopScope==0&&shopSection==key));
            bool open=shopDropdown==key&&key>=0,over=Over(x-w/2,52,w,30);
            Txt(shopDepartments[j],x,66,11,current||open||over?0xf9f8f6:0x0d0e0c,true,0,w);
            Hit(x-w/2,52,w,30,()=>{
                shopTyping=false;shopInspect=false;shopCartOpen=false;
                if(key==4){ShopOpenBaits();return;}
                ShopExitBaits();
                if(key<0){ShopChooseScope(key==-1?1:2);return;}
                shopDropdown=shopDropdown==key?-1:key;
            });
        }
        Txt(shopCartOpen?"В магазин":"Корзина "+(ShopCartCount>0?ShopCartCount.ToString():""),1103,65,11,0x11110f,true,1,94);
        Hit(1056,51,94,32,()=>{shopTyping=false;shopDropdown=-1;shopCartOpen=!shopCartOpen;shopCartPage=0;shopNote="";});
        Txt("Рюкзак",1181,65,11,0x11110f,true);
        Hit(1148,51,68,31,()=>PanelMode(5));
    }
    void ShopDropdown(){
        int section=shopDropdown;
        if(section<0)return;
        int button=Array.IndexOf(shopDeptKeys,section);
        int x=Math.Min(1114,shopDeptPositions[button]-23),y=84;
        int count=section==2?1+lineMaterials.Length:shopDeptTypes[section].Length;
        int h=34+count*16+8;
        Hit(0,84,1280,636,()=>shopDropdown=-1);
        Box(x+2,y,156,h+2,0x101010,112);
        Box(x,y,156,h,0xa5a39e);
        Box(x+1,y+1,154,h-2,0x595958);
        Hit(x,y,156,h,()=>{});
        Txt(shopDepartments[button],x+18,y+23,12,StoreText,false,1,128);
        for(int j=0;j<count;j++){
            int index=j,k=y+42+j*16;
            int slot=section==2?LineSlot:shopDeptTypes[section][index];
            string label=section==2?(index==0?"Все материалы":lineMaterials[index-1]):category[slot];
            bool marked=shopScope==0&&slot==tab&&(section!=2||shopMaterial==index),over=Over(x+3,k-8,150,16);
            if(over)Box(x+3,k-8,150,16,0x77766f);
            Txt(label,x+30,k,11,over||marked?0xf6f1c7:0xf4f3ef,false,0,120);
            Hit(x+3,k-8,150,16,()=>{
                ShopSelect(slot);shopSection=section;shopInspect=false;
                if(section==2)shopMaterial=index;
            });
        }
    }
    void ShopSideChoice(int x,int y,string text,bool active,Action action){
        bool over=Over(x-5,y-8,141,16);
        if(active){
            Line(x,y-4,x+4,y,StoreAccent,1.2f);
            Line(x+4,y,x,y+4,StoreAccent,1.2f);
        }
        Txt(text,x+14,y,11,active||over?StoreText:StoreMuted,false,0,119);
        Hit(x-5,y-8,141,16,action);
    }
    void ShopSearchField(){
        const int x=83;
        Box(x,117,138,22,shopTyping?0xc3ca8d:0x858077);
        Box(x+1,118,136,20,0x292a22);
        Oval(x+9,126,6,6,0xcac9c0,255,false,1.3f);
        Line(x+11,128,x+14,131,0xcac9c0,1.1f);
        Txt(shopQuery.Length==0&&!shopTyping?"Поиск…":shopQuery+(shopTyping?"|":""),x+18,128,11,StoreText,false,0,shopQuery.Length>0?103:115);
        Hit(x,117,138,22,()=>shopTyping=true);
        if(shopQuery.Length>0){
            Txt("×",x+128,127,13,StoreMuted,true);
            Hit(x+118,117,20,22,()=>{shopQuery="";shopOffset=0;shopTyping=false;});
        }
    }
    void ShopSideRail(){
        const int x=83;
        ShopSearchField();
        Txt("Производители",x,165,15,StoreText,false,0,138);
        Box(x,185,138,1,StoreRule);
        Box(237,116,3,592,0x4c4941);
        Box(237,116,3,157,0xd7d4ca);
        int[] present=new[]{-1}.Concat(ShopVisibleProducts(false).Select(id=>ShopManufacturer(ShopSlot(id),ShopLevel(id))).Distinct().OrderBy(i=>i)).ToArray();
        for(int j=0;j<present.Length;j++){
            int b=present[j],y=202+j*17;
            ShopSideChoice(x+3,y,b<0?"Все":shopMakers[b],b==shopBrand,()=>{shopBrand=b;shopOffset=0;shopTyping=false;});
        }
        int yy=Math.Max(546,214+present.Length*17);
        Txt("Наличие и цена",x,yy,14,StoreText,false,0,138);
        Box(x,yy+13,138,1,StoreRule);
        string[] labels={"Все товары","По карману","Уже куплено"};
        for(int j=0;j<labels.Length;j++){
            int f=j;
            ShopSideChoice(x+3,yy+28+j*17,labels[j],shopFilter==j,()=>{shopFilter=f;shopOffset=0;shopBrand=-1;shopTyping=false;});
        }
        Txt("Журнал: цены на рыбу",x,yy+95,11,StoreMuted,false,0,138);
        Hit(x,yy+84,138,20,()=>PanelMode(1));
        int q=quest%need.Length;
        Txt("Задание: "+progress+" / "+need[q]+"    +"+QuestPay+" мон.",x,yy+120,11,StoreAccent,false,0,138);
        Txt(tasks[q],x,yy+139,11,StoreMuted,false,0,138);
    }
    void ShopCatalog(){
        int[] ids=ShopVisibleProducts();
        string title=shopScope==1?"Все товары":shopScope==2?"Новинки":tab==LineSlot&&shopMaterial>0?lineMaterials[shopMaterial-1]:category[tab];
        Txt(title,ShopGridX,124,16,StoreText,false,0,390);
        Txt("Найдено: "+ids.Length,884,124,11,StoreMuted,true);
        string sort=shopSort==0?(shopScope==0?"Сначала дешевле":"По каталогу"):shopSort==1?"Сначала дороже":"По названию";
        Txt("Сортировка: "+sort,1159,124,11,StoreMuted,true,0,180);
        Hit(1062,111,181,26,()=>{shopSort=(shopSort+1)%3;shopOffset=0;});
        Box(ShopGridX,141,974,1,StoreRule);
        if(ids.Length==0){
            Txt("Подходящих товаров нет",758,250,18,StoreText,true);
            StoreButton(666,277,187,27,"Сбросить фильтры",()=>{shopQuery="";shopFilter=shopMaterial=0;shopBrand=-1;shopOffset=0;},true);
            return;
        }
        double max=ShopMaxOffset(ids.Length);
        shopOffset=Clamp(shopOffset,0,max);
        int top=(int)shopOffset;
        var state=g.Save();
        g.SetClip(new Rectangle(ShopGridX,ShopGridY,978,720-ShopGridY),CombineMode.Intersect);
        try{
            int from=(top/ShopRowStep)*ShopGridCols;
            for(int i=from;i<ids.Length;i++){
                int x=ShopGridX+i%ShopGridCols*ShopColStep,y=ShopGridY+i/ShopGridCols*ShopRowStep-top;
                if(y>=720)break;
                ShopProductTile(ShopSlot(ids[i]),ShopLevel(ids[i]),x,y);
            }
        }finally{g.Restore(state);}
        if(max>0){
            const int track=594,topTrack=116;
            int thumb=Math.Max(17,(int)(track*(720-ShopGridY)/(max+720-ShopGridY)));
            Box(1267,topTrack,3,track,0x625e54);
            Box(1267,topTrack+(int)((track-thumb)*shopOffset/max),3,thumb,0xe5e2d9);
            Hit(1260,topTrack,16,track,()=>{shopOffset=max*Clamp((my-topTrack-thumb/2d)/(track-thumb),0,1);});
        }
    }
    void ShopProductTile(int slot,int id,int x,int y){
        int hitY=Math.Max(ShopGridY,y),endY=Math.Min(720,y+ShopCardH);
        bool over=Over(x,hitY,ShopCardW,endY-hitY);
        Box(x+1,y+1,ShopCardW,ShopCardH,0x161611,120);
        Box(x,y,ShopCardW,ShopCardH,over?0x55534c:0x4a4741,218);
        Box(x,y,ShopCardW,1,0x756f63,97);
        bool owns=Owns(slot,id),repeat=slot==LineSlot,locked=ShopLevelLocked(slot,id);
        int required=RequiredGearLevel(slot,id);
        int qty=ShopCartQuantity(slot,id);
        ShopDisplayArt(slot,id,x,y,ShopCardW,109);
        Box(x+11,y+110,126,1,StoreRule);
        Txt(ItemName(slot,id),x+74,y+132,12,StoreAccent,true,0,132);
        string meta=repeat?LineMaterial(id)+"  ·  "+LinePackMeters(id)+" м":shopMakers[ShopManufacturer(slot,id)];
        Txt(meta,x+74,y+162,10,StoreText,true,0,130);
        if(required>1){
            Box(x+98,y+7,42,18,locked?0x584333:0x34362a);
            Txt("Ур. "+required,x+119,y+16,10,locked?StoreLocked:StoreMuted,true);
        }
        Box(x+11,y+190,126,1,StoreRule);
        Txt(owns&&!repeat?"Куплено":Cost(slot,id)+" мон.",x+74,y+203,11,StoreText,true,1,110);
        if(endY>hitY)Hit(x,hitY,ShopCardW,endY-hitY,()=>ShopOpenModel(slot,id));
        if(ShopCanBuy(slot,id)||qty>0){
            int by=y+6,bx=x+7,visible=Math.Max(ShopGridY,by),bottom=Math.Min(720,by+19);
            if(over||qty>0)Box(bx,by,19,19,0x34362a);
            if(qty>0)Txt(qty.ToString(),bx+9,by+9,10,StoreAccent,true);
            else{
                Line(bx+4,by+8,bx+14,by+8,StoreMuted,1.1f);
                Line(bx+9,by+3,bx+9,by+13,StoreMuted,1.1f);
            }
            if(bottom>visible)Hit(bx,visible,19,bottom-visible,()=>{
                shopTyping=false;
                if(repeat)ShopChangeLineQuantity(id,1);else ShopToggleCart(slot,id);
            });
        }
    }
    void ShopDisplayArt(int slot,int id,int x,int y,int w,int h){
        if(slot<6){
            RodPortrait(slot,id,x+9,y+8,w-18,h-16);
            return;
        }
        TacklePortrait(slot,id,x+9,y+10,w-18,h-18);
    }
    void ShopCard(){
        bool has=Owns(tab,item),isLine=tab==LineSlot,sell=ShopCanBuy(tab,item),locked=ShopLevelLocked(tab,item);
        int required=RequiredGearLevel(tab,item);
        int cost=Cost(tab,item);
        StoreButton(274,105,143,26,"‹  К товарам",()=>{shopInspect=false;shopNote="";});
        Txt(category[tab]+"   /   "+shopMakers[ShopManufacturer(tab,item)],437,118,12,StoreMuted,false,0,550);
        Box(274,142,974,1,StoreRule);
        Box(274,157,475,390,0x494740,214);
        Box(765,157,483,390,0x34342e,231);
        Txt(ItemName(tab,item),510,188,23,StoreAccent,true,0,420);
        ShopDisplayArt(tab,item,305,218,413,255);
        Box(298,486,427,1,StoreRule);
        Txt(isLine?LineMaterial(item)+"   /   "+LinePackMeters(item)+" м в уп.":
            tab<6?shopUses[tab]+"   /   Длина "+SpecDecimal(RodLengthCm(tab,item)/100d)+" м":shopUses[tab],
            512,513,15,StoreText,true,0,429);
        Txt("Характеристики",789,186,19,StoreText,false,0,423);
        Box(789,208,433,1,StoreRule);
        Txt(Stat(tab,item),790,233,19,StoreAccent,false,1,412);
        int rod=tab<6?tab:RodSlot;
        if(tab<9&&tab!=7){
            int weak=rod;
            double capacity=Rating(rod,tab==rod?item:equipped[rod]);
            foreach(int slot in new[]{LineSlot,8}){
                double limitKg=Rating(slot,tab==slot?item:equipped[slot]);
                if(limitKg<capacity){weak=slot;capacity=limitKg;}
            }
            Txt("Пробная сборка: "+N(RigRating(rod))+" → "+N(capacity)+" кг",790,266,16,StoreText);
            Txt("Предел задаёт "+(weak==LineSlot?"леска":weak==8?"крючок":"удилище"),790,292,15,StoreMuted);
            if(isLine){
                Txt("Запас в рюкзаке: "+LineStock(item)+" м",790,321,15,StoreText);
                Txt("Пополняйте запас упаковками по "+LinePackMeters(item)+" м.",790,346,14,StoreMuted);
            }
        }else if(tab==7){
            Txt("Предел комплекта: "+N(RigRating(rod))+" кгс",790,266,16,StoreText);
            Txt("Фрикцион: ступень "+DragSetting(item)+"   •   "+DragLabel(item),790,292,15,StoreMuted);
        }else if(tab==9||tab==10){
            Txt("Текущая приманка: "+Stat(tab,equipped[tab]),790,266,16,StoreText);
            Txt("Чем тяжелее, тем быстрее погружение",790,292,15,StoreMuted);
        }else if(tab==11){
            Txt("Текущий ледобур: "+ItemName(tab,equipped[tab]),790,266,16,StoreText);
            Txt("Скорость: "+Stat(tab,equipped[tab]),790,292,15,StoreMuted);
        }else{
            Txt("Подлёдная ловля с мормышкой, балансиром и блесной.",790,266,15,StoreText,false,0,418);
            Txt("Масштаб: Z    /    Показать взмах: V",790,292,15,StoreMuted);
        }
        Box(789,384,433,1,StoreRule);
        Txt("Цена: "+cost+" мон.",790,406,18,StoreText);
        if(required>1)Txt("Ур. "+required+"  •  У вас "+AnglerLevel,1132,406,14,locked?StoreLocked:StoreMuted,true,0,174);
        if(locked)Txt(ShopLevelNotice(tab,item),790,443,15,StoreLocked,false,0,421);
        else{
            string info=shopNote!=""?shopNote:!sell?(isLine?"Запас этой лески заполнен":tab==12?"Эхолот доступен в лунке":"Эта модель уже куплена"):
                coins<cost?"Не хватает "+(cost-coins)+" мон.":"После покупки: "+(coins-cost)+" мон.";
            Txt(info,790,443,15,coins<cost&&sell?0xe9ad97:StoreMuted,false,0,421);
        }
        if(!isLine&&has)StoreButton(861,476,278,38,"Открыть в рюкзаке",()=>OpenBagFor(tab));
        else if(sell&&coins>=cost)StoreButton(861,476,278,38,isLine?"Купить 1 упаковку":"Купить",Buy,true);
        else{
            Box(861,476,278,38,0x41403a);
            Txt(locked?"Откроется на ур. "+required:"Покупка недоступна",1000,496,15,locked?StoreLocked:StoreMuted,true);
        }
        int qty=ShopCartQuantity(tab,item);
        if(isLine){
            if(qty>0)StoreButton(788,558,40,28,"−",()=>ShopChangeLineQuantity(item,-1));
            Txt("В корзине: "+qty+" уп.",912,572,14,StoreText,true);
            if(sell)StoreButton(1000,558,40,28,"+",()=>ShopChangeLineQuantity(item,1));
            StoreButton(1063,558,161,28,"В рюкзак",()=>OpenBagFor(LineSlot));
        }else if(sell||qty>0)StoreButton(888,558,224,28,qty==0?"Добавить в корзину":"Убрать из корзины",()=>ShopToggleCart(tab,item));
    }
    void ShopCartOrRemoveOne(int slot,int level){
        if(slot==LineSlot)ShopChangeLineQuantity(level,-1);
        else ShopRemoveCart(ShopId(slot,level));
    }
    void ShopCartView(){
        int count=shopCart.Count;
        Txt("Ваш заказ",83,123,18,StoreText);
        Box(83,141,1165,1,StoreRule);
        if(count==0){
            Txt(shopNote==""?"Корзина пуста":shopNote,648,290,24,StoreText,true);
            StoreButton(547,327,202,34,shopNote==""?"Посмотреть каталог":"Открыть рюкзак",
                ()=>{if(shopNote==""){shopCartOpen=false;shopInspect=false;}else PanelMode(5);},true);
            return;
        }
        int pages=(count+ShopPageSize-1)/ShopPageSize;
        bool lockedOrder=shopCart.Any(id=>ShopLevelLocked(ShopSlot(id),ShopLevel(id)));
        shopCartPage=Math.Min(shopCartPage,pages-1);
        Txt("МОДЕЛЬ",165,165,11,StoreMuted);
        Txt("СУММА",580,165,11,StoreMuted,true);
        Txt("КОЛ-ВО",725,165,11,StoreMuted,true);
        for(int row=0;row<ShopPageSize;row++){
            int pos=shopCartPage*ShopPageSize+row;
            if(pos>=count)break;
            int id=shopCart[pos],slot=ShopSlot(id),level=ShopLevel(id),y=180+48*row;
            int qty=ShopCartQuantity(slot,level);
            bool locked=ShopLevelLocked(slot,level);
            Box(83,y,728,45,Over(83,y,728,45)?0x55524a:0x44423b,216);
            TacklePortrait(slot,level,91,y+2,57,38);
            Txt(ItemName(slot,level),165,y+14,15,StoreText,false,0,282);
            Txt(locked?category[slot]+"   •   "+ShopLevelNotice(slot,level):category[slot],165,y+32,11,locked?StoreLocked:StoreMuted,false,0,282);
            Txt(Cost(slot,level)*qty+" мон.",580,y+21,15,StoreText,true);
            Hit(83,y,728,45,()=>{ShopSelect(slot);ShopOpenModel(slot,level);});
            StoreButton(647,y+8,43,29,"−",()=>{ShopCartOrRemoveOne(slot,level);shopNote="";});
            Txt(slot==LineSlot?qty+" уп.":"1 шт.",725,y+21,14,StoreMuted,true);
            if(slot==LineSlot&&!locked)StoreButton(759,y+8,43,29,"+",()=>ShopChangeLineQuantity(level,1));
        }
        if(pages>1){
            StoreButton(83,585,132,34,"Назад",()=>shopCartPage=Math.Max(0,shopCartPage-1));
            Txt((shopCartPage+1)+" / "+pages,266,602,14,StoreMuted,true);
            StoreButton(338,585,132,34,"Дальше",()=>shopCartPage=Math.Min(pages-1,shopCartPage+1));
        }
        StoreButton(601,585,208,34,"Очистить корзину",ShopClearCart);
        Box(826,153,422,419,0x3e3b33,233);
        int due=ShopCartTotal;
        Txt("Итог",1037,192,24,StoreText,true);
        Txt("Позиций: "+count+"   •   Товаров: "+ShopCartCount,1037,233,17,StoreMuted,true,0,391);
        Box(851,262,372,1,StoreRule);
        Txt(due+" мон.",1037,310,30,StoreAccent,true);
        Txt(coins>=due?"Остаток: "+(coins-due)+" мон.":"Не хватает "+(due-coins)+" мон.",1037,358,16,coins>=due?StoreText:0xe9ad97,true,0,384);
        Txt(shopNote==""?"Снасти появятся в рюкзаке.":shopNote,1037,426,14,StoreMuted,true,0,374);
        if(lockedOrder)Txt("Уберите товары с ограничением уровня",1037,525,15,StoreLocked,true);
        else if(coins>=due)StoreButton(865,504,345,42,"Купить всё",()=>ShopCheckout(),true);
        else Txt("Недостаточно монет",1037,525,17,StoreMuted,true);
    }
}
