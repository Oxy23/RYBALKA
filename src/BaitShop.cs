using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

partial class Game {
    bool shopBaitOpen;
    int shopBaitItem=-1,shopBaitFilter,shopBaitSort;
    string shopBaitFamily="";
    static readonly string[] shopBaitPreferredOrder={
        "Вертушки","Колебалки","Воблеры","Силикон","Вибы","Балансиры",
        "Зимние блёсны","Мормышки","Мушки","Пилькеры","Попперы","Спиннербейты","Блёсны"
    };

    void ShopOpenBaits(){
        if(!shopBaitOpen){
            shopBaitFamily="";shopBaitFilter=shopBaitSort=0;shopQuery="";shopOffset=0;
        }
        shopBaitOpen=true;shopBaitItem=-1;shopCartOpen=shopInspect=shopTyping=false;
        shopDropdown=-1;shopNote="";
    }
    void ShopExitBaits(){
        if(shopBaitOpen){shopQuery="";shopOffset=0;}
        shopBaitOpen=false;shopBaitItem=-1;
    }
    static int[] ShopAllArtificialBaits(){
        return Enumerable.Range(0,foods.Length).Where(BaitIsArtificial).ToArray();
    }
    static int ShopBaitFamilyRank(string family){
        int n=Array.IndexOf(shopBaitPreferredOrder,family);
        return n<0?shopBaitPreferredOrder.Length:n;
    }
    int[] ShopBaitProducts(){
        var ids=ShopAllArtificialBaits().AsEnumerable();
        if(shopBaitFamily!="")ids=ids.Where(id=>BaitClass(id)==shopBaitFamily);
        if(shopBaitFilter==1)ids=ids.Where(id=>!OwnsBait(id)&&CatalogBaitPrice(id)<=coins);
        if(shopBaitFilter==2)ids=ids.Where(id=>!OwnsBait(id));
        if(shopBaitFilter==3)ids=ids.Where(OwnsBait);
        string q=shopQuery.Trim().ToLowerInvariant().Replace('ё','е');
        if(q.Length>0)ids=ids.Where(id=>StoreMatch(foods[id],q)||StoreMatch(BaitClass(id),q));
        if(shopBaitSort==1)ids=ids.OrderBy(CatalogBaitPrice).ThenBy(id=>id);
        else if(shopBaitSort==2)ids=ids.OrderBy(BaitWeight).ThenBy(id=>id);
        else if(shopBaitSort==3)ids=ids.OrderBy(id=>foods[id],StringComparer.CurrentCultureIgnoreCase);
        else ids=ids.OrderBy(id=>OwnsBait(id)).ThenBy(id=>ShopBaitFamilyRank(BaitClass(id))).ThenBy(id=>id);
        return ids.ToArray();
    }
    void ShopResetBaitBrowse(){
        shopBaitFamily=shopQuery=shopNote="";shopBaitFilter=0;shopOffset=0;shopTyping=false;
    }
    void ShopBaitSection(){
        if(shopBaitItem>=0){ShopBaitDetail(shopBaitItem);return;}
        ShopBaitRail();
        int[] ids=ShopBaitProducts();
        string[] sort={"Сначала новые","По цене","По весу","По названию"};
        Txt(shopBaitFamily==""?"Искусственные приманки":shopBaitFamily,ShopGridX,124,16,StoreText,false,0,500);
        Txt("Найдено: "+ids.Length,884,124,11,StoreMuted,true);
        Txt("Сортировка: "+sort[shopBaitSort],1159,124,11,StoreMuted,true,0,180);
        Hit(1062,111,181,26,()=>{shopBaitSort=(shopBaitSort+1)%sort.Length;shopOffset=0;shopTyping=false;});
        Box(ShopGridX,141,974,1,StoreRule);
        if(ids.Length==0){
            Txt("Подходящих приманок нет",758,250,18,StoreText,true);
            StoreButton(665,277,187,27,"Сбросить фильтры",ShopResetBaitBrowse,true);
            return;
        }
        double max=ShopMaxOffset(ids.Length);
        shopOffset=Clamp(shopOffset,0,max);
        int start=(int)shopOffset;
        var saved=g.Save();
        g.SetClip(new Rectangle(ShopGridX,ShopGridY,978,720-ShopGridY),CombineMode.Intersect);
        try{
            for(int i=(start/ShopRowStep)*ShopGridCols;i<ids.Length;i++){
                int x=ShopGridX+i%ShopGridCols*ShopColStep,y=ShopGridY+i/ShopGridCols*ShopRowStep-start;
                if(y>=720)break;
                ShopBaitTile(ids[i],x,y);
            }
        }finally{g.Restore(saved);}
        if(max>0){
            const int track=594,y=116;
            int thumb=Math.Max(17,(int)(track*(720-ShopGridY)/(max+720-ShopGridY)));
            Box(1267,y,3,track,0x625e54);
            Box(1267,y+(int)((track-thumb)*shopOffset/max),3,thumb,0xe5e2d9);
            Hit(1260,y,16,track,()=>{shopOffset=max*Clamp((my-y-thumb/2d)/(track-thumb),0,1);});
        }
    }
    void ShopBaitRail(){
        const int x=83;
        ShopSearchField();
        Txt("Тип приманки",x,165,15,StoreText,false,0,138);
        Box(x,185,138,1,StoreRule);Box(237,116,3,592,0x4c4941);
        var families=ShopAllArtificialBaits().GroupBy(BaitClass)
            .OrderBy(f=>ShopBaitFamilyRank(f.Key)).ThenBy(f=>f.Key,StringComparer.CurrentCultureIgnoreCase).ToArray();
        ShopSideChoice(x+3,202,"Все приманки",shopBaitFamily=="",()=>{shopBaitFamily="";shopOffset=0;shopTyping=false;});
        for(int j=0;j<families.Length;j++){
            string key=families[j].Key;
            int y=219+j*17;
            ShopSideChoice(x+3,y,key,shopBaitFamily==key,()=>{shopBaitFamily=key;shopOffset=0;shopTyping=false;});
            Txt(families[j].Count().ToString(),219,y,10,StoreMuted,true);
        }
        int yy=Math.Max(458,237+families.Length*17);
        Txt("Наличие и цена",x,yy,14,StoreText,false,0,138);
        Box(x,yy+13,138,1,StoreRule);
        string[] filters={"Все товары","По карману","Не куплено","В рюкзаке"};
        for(int j=0;j<filters.Length;j++){
            int f=j;
            ShopSideChoice(x+3,yy+28+j*17,filters[j],shopBaitFilter==j,()=>{shopBaitFilter=f;shopOffset=0;shopTyping=false;});
        }
        Txt("Для прежней оснастки",x,yy+110,13,StoreText,false,0,138);
        Box(x,yy+121,138,1,StoreRule);
        ShopSideChoice(x+3,yy+137,"Балансиры (снасти)",false,()=>ShopOpenClassicLure(9));
        ShopSideChoice(x+3,yy+154,"Зимние блёсны (снасти)",false,()=>ShopOpenClassicLure(10));
    }
    void ShopOpenClassicLure(int slot){
        ShopSelect(slot);shopSection=5;
    }
    void ShopBaitTileName(string title,int x,int y){
        const int span=132;
        var state=g.Save();
        g.SetClip(new Rectangle(x-span/2,y-14,span,31),CombineMode.Intersect);
        try{
            if(g.MeasureString(title,Face(12,0)).Width<=span){
                Txt(title,x,y,12,StoreAccent,true,0);
                return;
            }
            int split=title.IndexOf(' ',title.Length/2);
            if(split<0)split=title.LastIndexOf(' ',title.Length/2);
            if(split>0){
                string top=title.Substring(0,split),bottom=title.Substring(split+1);
                Txt(top,x,y-6,11,StoreAccent,true,0,span);
                Txt(bottom,x,y+7,11,StoreAccent,true,0,span);
            }else Txt(title,x,y,11,StoreAccent,true,0,span);
        }finally{g.Restore(state);}
    }
    void ShopBaitTile(int id,int x,int y){
        int hitY=Math.Max(ShopGridY,y),endY=Math.Min(720,y+ShopCardH);
        bool over=Over(x,hitY,ShopCardW,endY-hitY),owns=OwnsBait(id);
        Box(x+1,y+1,ShopCardW,ShopCardH,0x161611,120);
        Box(x,y,ShopCardW,ShopCardH,over?0x55534c:0x4a4741,218);
        Box(x,y,ShopCardW,1,0x756f63,97);
        BaitPortrait(id,x+11,y+10,ShopCardW-22,92);
        Box(x+11,y+110,126,1,StoreRule);
        ShopBaitTileName(foods[id],x+74,y+132);
        Txt(BaitClass(id),x+74,y+160,10,StoreText,true,0,130);
        Txt(BaitWeightText(id),x+74,y+175,11,StoreMuted,true,0,130);
        Box(x+11,y+190,126,1,StoreRule);
        Txt(owns?"В рюкзаке":CatalogBaitPrice(id)+" мон.",x+74,y+203,11,owns?StoreMuted:StoreText,true,1,110);
        if(endY>hitY)Hit(x,hitY,ShopCardW,endY-hitY,()=>{shopTyping=false;shopBaitItem=id;shopNote="";});
    }
    static string ShopBaitMethods(int id,bool sea){
        char code=BaitSymbol(id);
        string[] modes=Enumerable.Range(0,gear.Length).Where(m=>BaitCatalogueOptions(m,sea).IndexOf(code)>=0).Select(m=>gear[m]).ToArray();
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
        bool owns=OwnsBait(id);
        int cost=CatalogBaitPrice(id);
        StoreButton(274,105,143,26,"‹  К приманкам",()=>{shopBaitItem=-1;shopNote="";});
        Txt("Приманки   /   "+BaitClass(id),437,118,12,StoreMuted,false,0,730);
        Box(274,142,974,1,StoreRule);
        Box(274,157,475,390,0x494740,214);
        Box(765,157,483,390,0x34342e,231);
        Txt(foods[id],510,188,23,StoreAccent,true,0,421);
        BaitPortrait(id,302,223,419,237);
        Box(298,486,427,1,StoreRule);
        Txt(BaitClass(id)+"   /   "+BaitWeightText(id),512,513,15,StoreText,true,0,429);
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
            Box(861,476,278,38,0x41403a);
            Txt("Не хватает монет",1000,496,15,StoreLocked,true);
        }
    }
}
