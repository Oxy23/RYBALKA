using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

partial class Game {
    bool shopBaitOpen,shopNatural,shopBaitFromCatalog;
    int shopBaitPacks=1;
    int shopBaitItem=-1,shopBaitFilter,shopBaitSort;
    string shopBaitFamily="";
    static readonly string[] shopBaitPreferredOrder={
        "Вертушки","Колебалки","Воблеры","Силикон","Вибы","Балансиры",
        "Зимние блёсны","Мормышки","Мушки","Пилькеры","Попперы","Спиннербейты","Блёсны",
        "Черви","Личинки","Насекомые","Растительные","Живцы","Морские наживки"
    };

    void ShopOpenBaits(bool natural=false){
        if(!shopBaitOpen||shopBaitFromCatalog||natural!=shopNatural){
            shopBaitFamily="";shopBaitFilter=shopBaitSort=0;shopQuery="";shopOffset=0;
        }
        shopBaitFromCatalog=false;shopNatural=natural;shopBaitOpen=true;shopBaitItem=-1;shopCartOpen=shopInspect=shopTyping=false;
        shopDropdown=-1;shopNote="";
    }
    void ShopInspectBait(int id){
        if(!shopBaitOpen){
            shopBaitFromCatalog=true;shopBaitOpen=true;shopNatural=!BaitIsArtificial(id);
        }
        shopTyping=false;shopBaitItem=id;shopBaitPacks=1;shopNote="";
    }
    void ShopBackFromBait(){
        shopBaitItem=-1;shopNote="";
        if(shopBaitFromCatalog)shopBaitOpen=shopNatural=shopBaitFromCatalog=false;
    }
    void ShopExitBaits(){
        if(shopBaitOpen){shopQuery="";shopOffset=0;}
        shopBaitOpen=shopNatural=shopBaitFromCatalog=false;shopBaitItem=-1;
    }
    int[] ShopBaitRange(){
        return Enumerable.Range(0,foods.Length).Where(id=>BaitIsArtificial(id)!=shopNatural).ToArray();
    }
    static int ShopBaitFamilyRank(string family){
        int n=Array.IndexOf(shopBaitPreferredOrder,family);
        return n<0?shopBaitPreferredOrder.Length:n;
    }
    bool ShopBaitAffordable(int id){
        return (IsNaturalPack(id)?CanAddNaturalPacks(id,1):!OwnsBait(id))&&CatalogBaitPrice(id)<=coins;
    }
    static bool ShopBaitMatches(int id,string q){
        return StoreMatch(foods[id],q)||StoreMatch(BaitClass(id),q)||
            StoreMatch(BaitIsArtificial(id)?"Приманки":"Наживка",q)||
            (q=="червь"&&BaitClass(id)=="Черви");
    }
    int[] ShopBaitProducts(){
        var ids=ShopBaitRange().AsEnumerable();
        if(shopBaitFamily!="")ids=ids.Where(id=>BaitClass(id)==shopBaitFamily);
        if(shopBaitFilter==1)ids=ids.Where(ShopBaitAffordable);
        if(shopBaitFilter==2)ids=ids.Where(id=>!OwnsBait(id));
        if(shopBaitFilter==3)ids=ids.Where(OwnsBait);
        if(shopBaitFilter==4)ids=ids.Where(id=>!IsNaturalPack(id));
        if(shopBaitFilter==5)ids=ids.Where(id=>BagFoods(ShopCurrentMethod).IndexOf(BaitSymbol(id))>=0);
        if(shopBaitFilter==6)ids=ids.Where(IsNaturalPack);
        string q=shopQuery.Trim().ToLowerInvariant().Replace('ё','е');
        if(q.Length>0)ids=ids.Where(id=>ShopBaitMatches(id,q));
        if(shopBaitSort==1)ids=ids.OrderBy(CatalogBaitPrice).ThenBy(id=>id);
        else if(shopBaitSort==2)ids=ids.OrderBy(BaitWeight).ThenBy(id=>id);
        else if(shopBaitSort==3)ids=ids.OrderBy(id=>foods[id],StringComparer.CurrentCultureIgnoreCase);
        else if(shopNatural)ids=ids.OrderByDescending(IsNaturalPack).ThenBy(id=>ShopBaitFamilyRank(BaitClass(id))).ThenBy(id=>id);
        else ids=ids.OrderBy(id=>OwnsBait(id)).ThenBy(id=>ShopBaitFamilyRank(BaitClass(id))).ThenBy(id=>id);
        return ids.ToArray();
    }
    void ShopResetBaitBrowse(){
        shopBaitFamily=shopQuery=shopNote="";shopBaitFilter=0;shopOffset=0;shopTyping=false;
    }
    void ShopBaitSection(){
        if(shopBaitItem>=0){ShopBaitDetail(shopBaitItem);return;}
        ShopBaitRail();
        int[] ids=CurrentShopList().ids;
        string[] sort={shopNatural?"Сначала упаковки":"Сначала новые","По цене","По весу","По названию"};
        StoreCatalogHeading(shopBaitFamily==""?(shopNatural?"Наживка":"Искусственные приманки"):shopBaitFamily,ids.Length,
            sort[shopBaitSort],()=>{shopBaitSort=(shopBaitSort+1)%sort.Length;shopOffset=0;shopTyping=false;});
        if(ids.Length==0){
            Txt(shopNatural?"Подходящей наживки нет":"Подходящих приманок нет",758,250,18,StoreText,true);
            StoreButton(665,277,187,27,"Сбросить фильтры",ShopResetBaitBrowse,true);
            return;
        }
        double max=ShopMaxOffset(ids.Length);
        ShopAdvanceScroll(max,watch.Elapsed.TotalSeconds);
        int start=(int)shopOffset;
        var saved=g.Save();
        g.SetClip(new Rectangle(ShopGridX,ShopGridY,978,720-ShopGridY),CombineMode.Intersect);
        try{
            for(int i=(start/ShopRowStep)*ShopGridCols;i<ids.Length;i++){
                int x=ShopGridX+i%ShopGridCols*ShopColStep,y=ShopGridY+i/ShopGridCols*ShopRowStep-start;
                if(y>=720)break;
                if(y+ShopCardH<ShopGridY)continue;
                ShopBaitTile(ids[i],x,y);
            }
        }finally{g.Restore(saved);}
        ShopGridScroll(max);
    }
    void ShopBaitRail(){
        const int x=46;
        ShopSearchField();
        Txt(shopNatural?"Тип наживки":"Тип приманки",x,165,15,StoreText);
        Box(x,185,180,1,StoreRule);
        var families=CurrentShopList().families;
        ShopSideChoice(x+3,202,shopNatural?"Вся наживка":"Все приманки",shopBaitFamily=="",()=>{shopBaitFamily="";shopOffset=0;shopTyping=false;});
        for(int j=0;j<families.Length;j++){
            string key=families[j].Key;
            int y=shopNatural?229+j*26:219+j*17;
            ShopSideChoice(x+3,y,key,shopBaitFamily==key,()=>{shopBaitFamily=key;shopOffset=0;shopTyping=false;});
            Txt(families[j].Count().ToString(),211,y,11,StoreMuted,true);
        }
        if(shopNatural){ShopNaturalFilters();return;}
        int yy=Math.Max(458,237+families.Length*17);
        Txt("Наличие и цена",x,yy,15,StoreText);
        Box(x,yy+13,180,1,StoreRule);
        string[] filters={"Все товары","По карману","Не куплено","В рюкзаке"};
        for(int j=0;j<filters.Length;j++){
            int f=j;
            ShopSideChoice(x+3,yy+28+j*17,filters[j],shopBaitFilter==j,()=>{shopBaitFilter=f;shopOffset=0;shopTyping=false;});
        }
        Txt("Для прежней оснастки",x,yy+110,14,StoreText,false,1,181);
        Box(x,yy+121,180,1,StoreRule);
        ShopSideChoice(x+3,yy+137,"Балансиры (снасти)",false,()=>ShopOpenClassicLure(9));
        ShopSideChoice(x+3,yy+154,"Зимние блёсны (снасти)",false,()=>ShopOpenClassicLure(10));
    }
    void ShopOpenClassicLure(int slot){
        ShopSelect(slot);shopSection=5;
    }
    void ShopBaitFace(int id,int x,int y,bool owns){
        TackleThumbnail(BagFood,id,x+11,y+10,ShopCardW-22,92);
        StoreTileTitle(foods[id],x+74,y+130);
        bool pack=IsNaturalPack(id);
        string info=pack?baitCatalog[id].Portions+" шт.":BaitWeightText(id);
        string kind=BaitClass(id)=="Морские наживки"?"Морские":BaitClass(id);
        Txt(kind+"  ·  "+info,x+74,y+161,12,StoreMuted,true,0,134);
        Box(x+11,y+181,126,1,StoreRule);
        string label=pack||!owns?CatalogBaitPrice(id)+" мон.":!BaitIsArtificial(id)?"Безлимитно":"В рюкзаке";
        Txt(label,x+74,y+198,13,pack||!owns?StoreAccent:StoreMuted,true,1,127);
    }
    void ShopBaitTile(int id,int x,int y){
        int hitY=Math.Max(ShopGridY,y),endY=Math.Min(720,y+ShopCardH);
        bool over=Over(x,hitY,ShopCardW,endY-hitY);
        DrawShopProduct(BagFood,id,x,y,over,OwnsBait(id),false);
        if(endY>hitY)Hit(x,hitY,ShopCardW,endY-hitY,()=>ShopInspectBait(id));
        if(IsNaturalPack(id))ShopNaturalTileActions(id,x,y,over);
    }
    static string ShopBaitMethods(int id,bool sea){
        char code=BaitSymbol(id);
        string[] modes=Enumerable.Range(0,gear.Length).Where(m=>(sea?methods[9].IndexOf((char)('0'+m))>=0:m!=9)&&BaitCatalogueOptions(m,sea).IndexOf(code)>=0).Select(m=>gear[m]).ToArray();
        return modes.Length==0?"—":string.Join(", ",modes);
    }
    void ShopBuyBait(int id){
        if(!ValidBait(id)||!BaitIsArtificial(id)||OwnsBait(id))return;
        int cost=CatalogBaitPrice(id);
        if(coins<cost){
            shopNote="Не хватает "+(cost-coins)+" мон.";Sound(4);
            return;
        }
        if(!BuyCatalogBait(id)){shopNote="Не удалось купить приманку";return;}
        shopNote="Куплено: приманка уже в рюкзаке";
        Sound(3);
    }
    void ShopBaitDetail(int id){
        if(shopNatural){ShopNaturalDetail(id);return;}
        bool owns=OwnsBait(id);
        int cost=CatalogBaitPrice(id);
        StoreButton(80,104,161,33,shopBaitFromCatalog?"‹  К товарам":"‹  К приманкам",ShopBackFromBait);
        Txt("Приманки   /   "+BaitClass(id),263,120,14,StoreMuted,false,0,730);

        FieldPanel(80,157,669,390,FieldRaised,226,14);
        FieldPanel(765,157,483,390,FieldInk,227,14);
        Txt(foods[id],414,188,24,StoreText,true,1,596);
        TackleThumbnail(BagFood,id,118,211,593,261);
        Box(106,486,618,1,StoreRule);
        Txt(BaitClass(id)+"   /   "+BaitWeightText(id),414,513,15,StoreMuted,true,0,599);
        Txt("Совместимые снасти",789,186,19,StoreText,false,0,423);
        Box(789,208,433,1,StoreRule);
        Txt("Пресная вода и лёд",790,241,14,StoreMuted);
        Txt(ShopBaitMethods(id,false),790,264,16,StoreText,false,0,426);
        Txt("Морская ловля",790,296,14,StoreMuted);
        Txt(ShopBaitMethods(id,true),790,319,16,StoreText,false,0,426);
        Txt("Меняйте приманку в сборке подходящей снасти.",790,357,13,StoreMuted,false,0,426);
        Box(789,384,433,1,StoreRule);
        Txt(owns?"Уже в рюкзаке":"Цена: "+cost+" мон.",790,406,18,StoreText);
        Txt(shopNote!=""?shopNote:owns?"Повторная покупка не требуется":
            coins<cost?"Не хватает "+(cost-coins)+" мон.":"После покупки: "+(coins-cost)+" мон.",
            790,443,15,owns?StoreAccent:coins<cost?StoreLocked:StoreMuted,false,0,421);
        if(owns)StoreButton(861,476,278,38,"Открыть рюкзак",()=>PanelMode(5));
        else if(coins>=cost)StoreButton(861,476,278,38,"Купить приманку",()=>ShopBuyBait(id),true);
        else{
            FieldPanel(861,476,278,38,FieldRaised,198,9);
            Txt("Не хватает монет",1000,496,15,StoreLocked,true);
        }
    }
}
