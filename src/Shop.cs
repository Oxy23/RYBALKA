using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

partial class Game{
    int tab,item;
    string shopNote="",shopQuery="";
    int shopFilter,shopSort,shopCartPage,shopMaterial,shopScope,shopBrand=-1,shopDropdown=-1,shopSection;
    bool shopCartOpen,shopInspect,shopTyping;
    double shopPosition,shopTarget,shopWheelFrom,shopWheelAt;
    // Direct navigation (tab, text, rail, scrollbar) cancels any wheel glide.
    double shopOffset {
        get{return shopPosition;}
        set{shopPosition=shopTarget=value;}
    }
    const int ShopPageSize=8,MaxPackOrder=99;
    const int ShopGridX=274,ShopGridY=153,ShopGridCols=6,ShopCardW=148,ShopCardH=215,ShopColStep=164,ShopRowStep=231;
    const int StoreText=ReferenceText,StoreMuted=ReferenceMuted,StoreAccent=ReferenceAccent,StoreRule=ReferenceLine,StoreLocked=0xd6c6b0;
    readonly List<int> shopCart=new List<int>();
    readonly Dictionary<int,int> shopPackQty=new Dictionary<int,int>();

    const int NaturalDepartment=8;
    static readonly string[] shopDepartments={"Все","Новое","Удилища","Катушки","Крючки","Леска","Приманки","Наживка","Оснастка","Аксессуары","Морские снасти"};
    static readonly int[] shopDeptPositions={259,306,380,453,515,570,632,705,778,860,959};
    static readonly int[] shopDeptSizes={40,52,80,64,58,50,72,70,72,88,108};
    static readonly int[] shopDeptKeys={-1,-2,0,1,3,2,4,NaturalDepartment,5,6,7};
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
    static bool ShopValid(int slot,int level){return slot>=0&&slot<category.Length&&level>=0&&level<ShopLimit(slot);}
    // Catalogue IDs exceed 99. Keep them out of the decimal gear-key range.
    static int ShopId(int slot,int level){return slot==BagFood?~level:100*slot+level;}
    static int ShopSlot(int id){return id<0?BagFood:id/100;}
    static int ShopLevel(int id){return id<0?~id:id%100;}
    static bool ShopPack(int slot){return slot==LineSlot||slot==BagFood;}
    int ShopUnitPrice(int slot,int level){return slot==BagFood?CatalogBaitPrice(level):Cost(slot,level);}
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
    void ShopClearCart(){shopCart.Clear();shopPackQty.Clear();shopNote="";}
    int ShopCartQuantity(int slot,int level){
        int id=ShopId(slot,level),qty;
        return ShopPack(slot)?(shopPackQty.TryGetValue(id,out qty)?qty:0):shopCart.Contains(id)?1:0;
    }
    int ShopCartCount {get{return shopCart.Sum(id=>ShopCartQuantity(ShopSlot(id),ShopLevel(id)));}}
    int ShopCartTotal {get{return shopCart.Sum(id=>ShopUnitPrice(ShopSlot(id),ShopLevel(id))*ShopCartQuantity(ShopSlot(id),ShopLevel(id)));}}
    void ShopRemoveCart(int id){shopCart.Remove(id);shopPackQty.Remove(id);}
    bool ShopLevelLocked(int slot,int level){
        // Level is a purchase gate, not a restriction on already held
        // tackle or replenishment of a line model in the backpack.
        return slot!=BagFood&&!Owns(slot,level)&&AnglerLevel<RequiredGearLevel(slot,level);
    }
    string ShopLevelNotice(int slot,int level){return "Требуется уровень "+RequiredGearLevel(slot,level);}
    void ShopChangeLineQuantity(int level,int delta){ShopChangePacks(LineSlot,level,delta);}
    void ShopChangePacks(int slot,int level,int delta){
        bool food=slot==BagFood;
        if(!ShopPack(slot)||(food?!IsNaturalPack(level):!ShopValid(slot,level)))return;
        if(delta>0&&ShopLevelLocked(slot,level)){shopNote=ShopLevelNotice(slot,level);return;}
        int id=ShopId(slot,level),qty=ShopCartQuantity(slot,level)+delta;
        if(qty<=0){ShopRemoveCart(id);shopNote="Убрано из корзины";return;}
        if(qty>MaxPackOrder){shopNote="В заказе до "+MaxPackOrder+" упаковок одной модели";return;}
        if(delta>0&&!(food?CanAddNaturalPacks(level,qty):CanAddLinePacks(level,qty))){
            shopNote="В рюкзаке не хватит места для такого запаса";return;
        }
        if(!shopCart.Contains(id))shopCart.Add(id);
        shopPackQty[id]=qty;
        shopNote="В корзине: "+qty+" уп. / "+(food?qty*baitCatalog[level].Portions+" шт.":qty*LinePackMeters(level)+" м");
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
            if((slot==BagFood?!IsNaturalPack(level):!ShopValid(slot,level))||qty<=0||qty>MaxPackOrder){
                shopNote="Проверьте количество товаров";return false;
            }
            if(ShopLevelLocked(slot,level)){
                shopNote=ItemName(slot,level)+": "+ShopLevelNotice(slot,level);
                return false;
            }
            if(slot==BagFood){
                if(!CanAddNaturalPacks(level,qty)){shopNote="В рюкзаке не помещается наживка из заказа";return false;}
            }else if(slot==LineSlot){
                if(!CanAddLinePacks(level,qty)){shopNote="В рюкзаке не помещается леска из заказа";return false;}
            }else if(qty!=1||Owns(slot,level)){shopNote="Эта модель уже куплена";return false;}
            cost+=ShopUnitPrice(slot,level)*qty;
            count+=qty;
        }
        if(coins<cost){shopNote="Не хватает "+(cost-coins)+" мон.";Sound(4);return false;}
        // Save the entire validated order together; a failed write leaves
        // cash, gear, consumables and the original basket untouched.
        EnsureLineSupply();
        int[] oldGear=(int[])owned.Clone(),oldLine=(int[])looseLine.Clone(),oldStock=(int[])naturalStock.Clone();
        int oldEcho=upgrades[4];
        bool committed=false;
        try{
            coins-=cost;
            foreach(var entry in order){
                int slot=ShopSlot(entry.Key),level=ShopLevel(entry.Key);
                if(slot==BagFood)naturalStock[level]+=entry.Value*baitCatalog[level].Portions;
                else if(slot==LineSlot)AddLinePacks(level,entry.Value);
                else if(slot==12)upgrades[4]=1;
                else owned[slot]|=1<<level;
            }
            committed=Save();
        }finally{
            if(!committed){
                coins+=cost;upgrades[4]=oldEcho;
                oldGear.CopyTo(owned,0);oldLine.CopyTo(looseLine,0);oldStock.CopyTo(naturalStock,0);
                shopNote="Не удалось сохранить заказ. Монеты не списаны.";
            }
        }
        if(!committed)return false;
        foreach(var entry in order){
            int id=entry.Key,slot=ShopSlot(id),level=ShopLevel(id);
            int remain=ShopCartQuantity(slot,level)-entry.Value;
            if(remain>0)shopPackQty[id]=remain;else ShopRemoveCart(id);
        }
        shopNote=shopCartOpen?"Заказ в рюкзаке • "+count+" шт.":
            tab==12?"Эхолот доступен в лунке":tab==LineSlot?"Леска в рюкзаке: "+LineStock(item)+" м":"Покупка в рюкзаке";
        shopFilter=0;
        Sound(3);return true;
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
        // The global search must find the same baits as their dedicated
        // departments. Manufacturer choices are reserved for branded tackle.
        if(applyBrand&&shopScope!=0&&shopBrand<0){
            var baits=Enumerable.Range(0,foods.Length).AsEnumerable();
            if(shopScope==2)baits=baits.Where(i=>IsNaturalPack(i)||BaitIsArtificial(i)&&i>=FreeLegacyBaits);
            if(shopFilter==1)baits=baits.Where(i=>ShopBaitAffordable(i));
            else if(shopFilter==2)baits=baits.Where(OwnsBait);
            if(q.Length>0)baits=baits.Where(i=>ShopBaitMatches(i,q));
            ids=ids.Concat(baits.Select(i=>ShopId(BagFood,i)));
        }
        if(shopSort==0||shopSort==1){
            if(shopSort==1)ids=ids.OrderByDescending(id=>ShopUnitPrice(ShopSlot(id),ShopLevel(id)));
            else if(shopScope==0)ids=ids.OrderBy(id=>Cost(ShopSlot(id),ShopLevel(id)));
        }else ids=ids.OrderBy(id=>BagName(ShopSlot(id),ShopLevel(id)),StringComparer.CurrentCultureIgnoreCase);
        return ids.ToArray();
    }
    double ShopMaxOffset(int n){return Math.Max(0,((n+ShopGridCols-1)/ShopGridCols)*ShopRowStep-(ShopRowStep-ShopCardH)-(720-ShopGridY));}
    void ShopAdvanceScroll(double max,double now){
        if(shopPosition>max||shopTarget>max)shopOffset=Math.Min(max,shopTarget);
        if(shopPosition==shopTarget)return;
        // Fishing time is paused under the shop; use real elapsed time here.
        double left=Clamp(1-(now-shopWheelAt)/.09,0,1);
        shopPosition=shopTarget+(shopWheelFrom-shopTarget)*left*left;
    }
    void ShopBrowseWheel(int delta){
        if(delta==0||shopDropdown>=0)return;
        if(shopCartOpen){
            int pages=(shopCart.Count+ShopPageSize-1)/ShopPageSize;
            shopCartPage=Math.Max(0,Math.Min(pages-1,shopCartPage-Math.Sign(delta)));
        }else if(shopBaitOpen?shopBaitItem<0:!shopInspect){
            double max=ShopMaxOffset(CurrentShopList().ids.Length),now=watch.Elapsed.TotalSeconds;
            ShopAdvanceScroll(max,now);
            double next=Clamp(shopTarget-delta*.68,0,max);
            if(next==shopTarget)return;
            // A notch used to jump 122 pixels in one 1080p frame. Preserve
            // every delta, but cap the trail of fast scrolling at one row.
            if(Math.Abs((double)delta)>480){shopOffset=next;return;}
            shopTarget=next;shopWheelAt=now;
            shopWheelFrom=Clamp(shopPosition,next-ShopRowStep,next+ShopRowStep);
        }
    }
    bool ShopSearchKey(Keys k){
        if(k==Keys.Escape){
            if(shopTyping)shopTyping=false;
            else if(shopDropdown>=0)shopDropdown=-1;
            else if(shopCartOpen){shopCartOpen=false;shopNote="";}
            else if(shopBaitOpen&&shopBaitItem>=0)ShopBackFromBait();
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
        FieldAction(x,y,w,h,label,action,accent,14);
    }
    void StoreTile(int x,int y,bool hover){
        FieldPanel(x,y,ShopCardW,ShopCardH,hover?FieldRaised:FieldSlate,244,10,hover?StoreAccent:0x85918f,hover?220:55);
        FieldPanel(x+5,y+5,ShopCardW-10,101,hover?0x405052:0x324044,210,7);
    }
    // Fit each product name to at most two lines. Keep long, unbreakable
    // names inside the tile rather than drawing over the neighbouring item.
    void StoreTileTitle(string title,int x,int y){
        const int span=132;
        var state0=g.Save();
        g.SetClip(new Rectangle(x-span/2,y-17,span,35),CombineMode.Intersect);
        try{
            int cut=BagNameSplit(title,span,13);
            if(cut==title.Length)Txt(title,x,y,13,StoreText,true,1,span);
            else{
                Txt(title.Substring(0,cut),x,y-8,13,StoreText,true,1,span);
                Txt(title.Substring(cut).TrimStart((char[])null),x,y+8,13,StoreText,true,1,span);
            }
        }finally{g.Restore(state0);}
    }
    void StoreCatalogHeading(string title,int totalFound,string sort,Action sortClick){
        Txt(title,ShopGridX,123,20,StoreText,false,1,455);
        Txt("Найдено: "+totalFound,883,123,13,StoreMuted,true,0,180);
        bool over=Over(1010,103,232,37);
        FieldPanel(1010,105,232,33,over?FieldRaised:FieldInk,207,8);
        Txt(sort,1115,121,13,over?StoreAccent:StoreText,true,1,181);
        Line(1213,118,1217,122,StoreMuted,1.3f);Line(1217,122,1221,118,StoreMuted,1.3f);
        Hit(1010,103,232,37,sortClick);
    }
    void ShopGridScroll(double max){
        if(max<=0)return;
        const int track=594,y=116;
        int thumb=Math.Max(17,(int)(track*(720-ShopGridY)/(max+720-ShopGridY)));
        Box(1264,y,3,track,StoreRule);
        Box(1264,y+(int)((track-thumb)*shopOffset/max),3,thumb,Over(1256,y,18,track)?StoreAccent:StoreMuted);
        Hit(1256,y,18,track,()=>{shopOffset=max*Clamp((my-y-thumb/2d)/(track-thumb),0,1);});
        if(shopDropdown<0)WarmNextShopRow();
    }
    void Shop(){
        shopWarmUntil=Stopwatch.GetTimestamp()+Stopwatch.Frequency/140;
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
            bool current=!shopCartOpen&&(shopBaitOpen?key==(shopNatural?NaturalDepartment:4):!shopInspect&&
                (key==-1?shopScope==1:key==-2?shopScope==2:shopScope==0&&shopSection==key));
            bool open=shopDropdown==key&&key>=0,over=Over(x-w/2,49,w,34);
            int colour=current||open?StoreAccent:over?StoreText:StoreMuted;
            Txt(shopDepartments[j],x,65,13,colour,true,1,w-4);
            if(current||open)Box(x-w/2+6,81,w-12,2,StoreAccent);
            else if(over)Box(x-w/2+6,81,w-12,2,StoreMuted);
            Hit(x-w/2,49,w,34,()=>{
                shopTyping=false;shopInspect=false;shopCartOpen=false;
                if(key==4||key==NaturalDepartment){ShopOpenBaits(key==NaturalDepartment);return;}
                ShopExitBaits();
                if(key<0){ShopChooseScope(key==-1?1:2);return;}
                shopDropdown=shopDropdown==key?-1:key;
            });
        }
        Box(1018,53,1,23,StoreRule);
        int count=ShopCartCount;
        string cart=shopCartOpen?"В магазин":"Корзина"+(count>0?"  "+count:"");
        Txt(cart,1082,65,14,shopCartOpen||count>0||Over(1026,49,112,34)?StoreAccent:StoreText,true,1,109);
        Hit(1026,49,112,34,()=>{shopTyping=false;shopDropdown=-1;shopCartOpen=!shopCartOpen;shopCartPage=0;shopNote="";});
        FieldIcon(FieldGlyph.Bag,1160,65,StoreMuted,17);
        Txt("Рюкзак",1205,65,13,Over(1143,49,111,34)?StoreAccent:StoreText,true);
        Hit(1143,49,111,34,()=>PanelMode(5));
    }
    void ShopDropdown(){
        int section=shopDropdown;
        if(section<0)return;
        int button=Array.IndexOf(shopDeptKeys,section);
        int x=Math.Min(1068,shopDeptPositions[button]-32),y=85;
        int count=section==2?1+lineMaterials.Length:shopDeptTypes[section].Length;
        int row=section==2?25:20,first=section==2?124:114;
        int h=first-y+row*count-row/2+10;
        Hit(0,84,1280,636,()=>shopDropdown=-1);
        FieldPanel(x+2,y+5,198,h,0x000000,87,10);
        FieldPanel(x,y,198,h,0x162023,255,10,0x82928c,185);
        Hit(x,y,198,h,()=>{});
        for(int j=0;j<count;j++){
            int index=j,k=first+j*row;
            int slot=section==2?LineSlot:shopDeptTypes[section][index];
            string label=section==2?(index==0?"Все материалы":lineMaterials[index-1]):category[slot];
            bool marked=shopScope==0&&slot==tab&&(section!=2||shopMaterial==index),over=Over(x+5,k-row/2,188,row);
            if(over)FieldPanel(x+5,k-row/2,188,row,FieldRaised,255,5);
            if(marked)FieldIcon(FieldGlyph.Check,x+15,k,StoreAccent,15);
            Txt(label,x+30,k,13,marked?StoreAccent:StoreText,false,0,161);
            Hit(x+5,k-row/2,188,row,()=>{
                ShopSelect(slot);shopSection=section;shopInspect=false;
                if(section==2)shopMaterial=index;
            });
        }
    }
    void ShopSideChoice(int x,int y,string text,bool active,Action action){
        bool over=Over(x-5,y-8,185,17);
        if(active||over)FieldPanel(x-5,y-8,185,17,active?0x354135:FieldRaised,221,4);
        if(active)Box(x-5,y-6,2,12,StoreAccent);
        Txt(text,x+7,y,12,active?StoreAccent:over?StoreText:StoreMuted,false,0,162);
        Hit(x-5,y-8,185,17,action);
    }
    void ShopSearchField(){
        const int x=46;
        FieldPanel(25,102,220,601,FieldInk,210,14,0xb6c4bd,45);
        FieldPanel(x-3,109,184,34,FieldRaised,247,8,shopTyping?StoreAccent:StoreRule);
        Oval(x+10,124,10,10,StoreMuted,255,false,1.45f);
        Line(x+14,128,x+18,132,StoreMuted,1.45f);
        string label=shopQuery.Length==0&&!shopTyping?"Поиск…":shopQuery+(shopTyping?"|":"");
        while(label.Length>1&&g.MeasureString(label,Face(13,0)).Width>131)label=label.Substring(1);
        Txt(label,x+26,126,13,StoreText,false,0,131);
        Hit(x-3,109,184,34,()=>shopTyping=true);
        if(shopQuery.Length>0)FieldIconButton(x+155,113,26,FieldGlyph.Close,()=>{shopQuery="";shopOffset=0;shopTyping=false;});
    }
    void ShopSideRail(){
        const int x=46;
        ShopSearchField();
        Txt("Производители",x,165,15,StoreText);
        Box(x,185,180,1,StoreRule);
        int[] present=CurrentShopList().makers;
        for(int j=0;j<present.Length;j++){
            int b=present[j],y=202+j*17;
            ShopSideChoice(x+3,y,b<0?"Все":shopMakers[b],b==shopBrand,()=>{shopBrand=b;shopOffset=0;shopTyping=false;});
        }
        int yy=Math.Max(278,217+present.Length*17);
        Txt("Наличие и цена",x,yy,15,StoreText);
        Box(x,yy+13,180,1,StoreRule);
        string[] labels={"Все товары","По карману","Уже куплено"};
        for(int j=0;j<labels.Length;j++){
            int f=j;
            ShopSideChoice(x+3,yy+28+j*17,labels[j],shopFilter==j,()=>{shopFilter=f;shopOffset=0;shopBrand=-1;shopTyping=false;});
        }
        int q=quest%need.Length;
        Txt("Журнал: цены на рыбу",x,yy+91,12,Over(x,yy+80,182,21)?StoreAccent:StoreMuted,false,0,177);
        Hit(x,yy+80,182,21,()=>PanelMode(1));
        Box(x,yy+110,180,1,StoreRule);
        Txt("Задание   "+progress+" / "+need[q]+"    +"+QuestPay+" мон.",x,yy+128,12,StoreAccent,false,1,185);
        Txt(tasks[q],x,yy+147,12,StoreMuted,false,0,185);
    }
    void ShopCatalog(){
        int[] ids=CurrentShopList().ids;
        string title=shopScope==1?"Все товары":shopScope==2?"Новинки":tab==LineSlot&&shopMaterial>0?lineMaterials[shopMaterial-1]:category[tab];
        string sort=shopSort==0?(shopScope==0?"Сначала дешевле":"По каталогу"):shopSort==1?"Сначала дороже":"По названию";
        StoreCatalogHeading(title,ids.Length,sort,()=>{shopSort=(shopSort+1)%3;shopOffset=0;});
        if(ids.Length==0){
            Txt("Подходящих товаров нет",758,250,18,StoreText,true);
            StoreButton(666,277,187,27,"Сбросить фильтры",()=>{shopQuery="";shopFilter=shopMaterial=0;shopBrand=-1;shopOffset=0;},true);
            return;
        }
        double max=ShopMaxOffset(ids.Length);
        ShopAdvanceScroll(max,watch.Elapsed.TotalSeconds);
        int top=(int)shopOffset;
        var state=g.Save();
        g.SetClip(new Rectangle(ShopGridX,ShopGridY,978,720-ShopGridY),CombineMode.Intersect);
        try{
            int from=(top/ShopRowStep)*ShopGridCols;
            for(int i=from;i<ids.Length;i++){
                int x=ShopGridX+i%ShopGridCols*ShopColStep,y=ShopGridY+i/ShopGridCols*ShopRowStep-top;
                if(y>=720)break;
                if(y+ShopCardH<ShopGridY)continue;
                if(ShopSlot(ids[i])==BagFood)ShopBaitTile(ShopLevel(ids[i]),x,y);
                else ShopProductTile(ShopSlot(ids[i]),ShopLevel(ids[i]),x,y);
            }
        }finally{g.Restore(state);}
        ShopGridScroll(max);
    }
    void ShopGearFace(int slot,int id,int x,int y,bool owns,bool locked){
        bool repeat=slot==LineSlot;
        int required=RequiredGearLevel(slot,id);
        ShopDisplayArt(slot,id,x,y,ShopCardW,109);
        StoreTileTitle(ItemName(slot,id),x+74,y+130);
        string meta=repeat?LineMaterial(id)+"  ·  "+LinePackMeters(id)+" м":shopMakers[ShopManufacturer(slot,id)];
        Txt(meta,x+74,y+161,12,StoreMuted,true,0,132);
        if(required>1){
            FieldPanel(x+93,y+8,47,19,FieldInk,224,5);
            Txt("Ур. "+required,x+116,y+17,11,locked?StoreLocked:StoreMuted,true);
        }
        Box(x+11,y+181,126,1,StoreRule);
        Txt(owns&&!repeat?"Куплено":Cost(slot,id)+" мон.",x+74,y+198,13,owns&&!repeat?StoreMuted:locked?StoreLocked:StoreAccent,true,1,124);
    }
    void ShopProductTile(int slot,int id,int x,int y){
        int hitY=Math.Max(ShopGridY,y),endY=Math.Min(720,y+ShopCardH);
        bool over=Over(x,hitY,ShopCardW,endY-hitY),repeat=slot==LineSlot;
        DrawShopProduct(slot,id,x,y,over,Owns(slot,id),ShopLevelLocked(slot,id));
        int qty=ShopCartQuantity(slot,id);
        if(endY>hitY)Hit(x,hitY,ShopCardW,endY-hitY,()=>ShopOpenModel(slot,id));
        if(ShopCanBuy(slot,id)||qty>0){
            int by=y+6,bx=x+7,visible=Math.Max(ShopGridY,by),bottom=Math.Min(720,by+19);
            FieldPanel(bx,by,19,19,FieldInk,over||qty>0?237:153,5);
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
            TackleThumbnail(slot,id,x+9,y+8,w-18,h-16);
            return;
        }
        TackleThumbnail(slot,id,x+9,y+10,w-18,h-18);
    }
    void ShopCard(){
        bool has=Owns(tab,item),isLine=tab==LineSlot,sell=ShopCanBuy(tab,item),locked=ShopLevelLocked(tab,item);
        int required=RequiredGearLevel(tab,item);
        int cost=Cost(tab,item);
        StoreButton(80,104,161,33,"‹  К товарам",()=>{shopInspect=false;shopNote="";});
        Txt(category[tab]+"   /   "+shopMakers[ShopManufacturer(tab,item)],263,120,14,StoreMuted,false,0,550);

        FieldPanel(80,157,669,390,FieldRaised,226,14);
        FieldPanel(765,157,483,390,FieldInk,227,14);
        Txt(ItemName(tab,item),414,188,24,StoreText,true,1,596);
        ShopDisplayArt(tab,item,115,211,600,263);
        Box(106,486,618,1,StoreRule);
        Txt(isLine?LineMaterial(item)+"   /   "+LinePackMeters(item)+" м в уп.":
            tab<6?shopUses[tab]+"   /   Длина "+SpecDecimal(RodLengthCm(tab,item)/100d)+" м":shopUses[tab],
            414,513,15,StoreMuted,true,0,599);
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
            FieldPanel(861,476,278,38,FieldRaised,198,9);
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
        if(ShopPack(slot))ShopChangePacks(slot,level,-1);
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
            FieldPanel(83,y,728,45,Over(83,y,728,45)?FieldRaised:FieldSlate,227,7);
            TackleThumbnail(slot,level,91,y+2,57,38);
            Txt(BagName(slot,level),165,y+14,15,StoreText,false,0,282);
            string subtitle=slot==BagFood?"Наживка  •  "+BaitClass(level)+"  •  "+(qty*baitCatalog[level].Portions)+" шт.":category[slot];
            Txt(locked?subtitle+"   •   "+ShopLevelNotice(slot,level):subtitle,165,y+32,11,locked?StoreLocked:StoreMuted,false,0,282);
            Txt(ShopUnitPrice(slot,level)*qty+" мон.",580,y+21,15,StoreText,true);
            Hit(83,y,728,45,()=>{
                if(slot==BagFood){ShopOpenBaits(true);ShopInspectBait(level);}
                else {ShopSelect(slot);ShopOpenModel(slot,level);}
            });
            StoreButton(647,y+8,43,29,"−",()=>{ShopCartOrRemoveOne(slot,level);shopNote="";});
            Txt(ShopPack(slot)?qty+" уп.":"1 шт.",725,y+21,14,StoreMuted,true);
            if(ShopPack(slot)&&!locked)StoreButton(759,y+8,43,29,"+",()=>ShopChangePacks(slot,level,1));
        }
        if(pages>1){
            StoreButton(83,585,132,34,"Назад",()=>shopCartPage=Math.Max(0,shopCartPage-1));
            Txt((shopCartPage+1)+" / "+pages,266,602,14,StoreMuted,true);
            StoreButton(338,585,132,34,"Дальше",()=>shopCartPage=Math.Min(pages-1,shopCartPage+1));
        }
        StoreButton(601,585,208,34,"Очистить корзину",ShopClearCart);
        FieldPanel(826,153,422,419,FieldInk,222,14,ReferenceLine);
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
