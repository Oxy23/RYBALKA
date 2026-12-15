using System;
using System.Collections.Generic;
using System.Linq;

partial class Game {
    int ShopCurrentMethod {get{return returnToBag&&!bagOverview?bagMethod:method;}}
    void ShopNaturalFilters(){
        const int x=46;
        Txt("Наличие и цена",x,398,15,StoreText);
        Box(x,415,180,1,StoreRule);
        string[] labels={"Все товары","По карману","Не куплено","В рюкзаке","Безлимитные","Подходит: "+gear[ShopCurrentMethod],"В упаковках"};
        int[] order={0,6,4,1,2,3,5};
        for(int j=0;j<order.Length;j++){
            int f=order[j];
            ShopSideChoice(x+3,437+j*24,labels[f],shopBaitFilter==f,()=>{shopBaitFilter=f;shopOffset=0;shopTyping=false;});
        }
        Box(x,606,180,1,StoreRule);
        Txt("Расход наживки",x,626,14,StoreText);
        Txt("1 шт. за заброс, спуск",x,648,13,StoreMuted,false,0,181);
        Txt("или установку жерлицы.",x,665,13,StoreMuted,false,0,181);
        Txt("Безлимитные остаются.",x,682,13,StoreAccent,false,0,181);
    }
    void ShopNaturalTileActions(int id,int x,int y,bool over){
        int qty=ShopCartQuantity(BagFood,id);
        int px=x+7,py=y+7,top=Math.Max(ShopGridY,py),bottom=Math.Min(720,py+23);
        FieldPanel(px,py,23,23,FieldInk,over||qty>0?247:185,6);
        if(qty>0)Txt(qty.ToString(),px+11,py+11,12,StoreAccent,true);
        else{
            Line(px+6,py+11,px+16,py+11,StoreMuted,1.3f);
            Line(px+11,py+6,px+11,py+16,StoreMuted,1.3f);
        }
        if(bottom>top)Hit(px,top,23,bottom-top,()=>{shopTyping=false;ShopChangePacks(BagFood,id,1);});
        if(naturalStock[id]>0){
            FieldPanel(x+75,py,66,21,FieldInk,224,5);
            Txt(BaitStockText(id),x+108,py+10,11,StoreAccent,true,0,61);
        }
    }

    int NaturalBaitMethod(int id){
        int m=ShopCurrentMethod;
        char code=BaitSymbol(id);
        if(BagAvailable(m)&&BagFoods(m).IndexOf(code)>=0)return m;
        foreach(char option in Options){
            int candidate=option-'0';
            if(BagFoods(candidate).IndexOf(code)>=0)return candidate;
        }
        return -1;
    }
    void NaturalBaitAssembly(int id){
        int m=NaturalBaitMethod(id);
        if(!OwnsBait(id)||m<0||BagLocked)return;
        PanelMode(5);
        if(bagMethod!=m)BagMethod(m);
        BagOpenEntry(BagFood,id);
        BagPick(BagFood,id);
    }
    void ShopBuyPacks(int id){
        if(!IsNaturalPack(id))return;
        int n=shopBaitPacks;
        if(!ShopPurchase(new Dictionary<int,int>{{ShopId(BagFood,id),n}}))return;
        shopNote="Куплено: "+n+" уп.   •   В рюкзаке "+BaitStockText(id);
        shopBaitPacks=1;
    }
    void AdjustBaitPacks(int delta){
        shopBaitPacks=Math.Max(1,Math.Min(MaxPackOrder,shopBaitPacks+delta));
        shopNote="";
    }
    void ShopNaturalDetail(int id){
        BaitSpec product=baitCatalog[id];
        bool pack=IsNaturalPack(id),have=OwnsBait(id);
        int m=NaturalBaitMethod(id),qty=shopBaitPacks;
        int due=qty*product.PackPrice,portions=qty*product.Portions;
        bool room=CanAddNaturalPacks(id,qty);
        StoreButton(80,104,161,33,shopBaitFromCatalog?"‹  К товарам":"‹  К наживке",ShopBackFromBait);
        Txt("Наживка   /   "+product.Kind,263,120,14,StoreMuted,false,0,730);
        FieldPanel(80,157,624,418,FieldRaised,226,14);
        FieldPanel(720,157,528,418,FieldInk,227,14);
        Txt(product.Name,392,190,24,StoreText,true,1,575);
        TackleThumbnail(BagFood,id,100,215,584,270);
        Box(106,504,572,1,StoreRule);
        Txt(product.Kind+"     /     "+BaitWeightText(id)+" на крючке",392,536,16,StoreMuted,true,0,551);

        Txt("Подходящие снасти",746,188,19,StoreText);
        Box(746,208,475,1,StoreRule);
        string freshwater=ShopBaitMethods(id,false),saltwater=ShopBaitMethods(id,true);
        bool sea=freshwater=="—";
        Txt(sea||Sea&&saltwater!="—"?saltwater:freshwater,746,234,17,StoreText,false,1,468);
        string water=sea?"Морская ловля":saltwater!="—"?"Пресная вода и море":"Пресная вода";
        string current=m>=0?"Для сборки: "+gear[m]:sea!=Sea?(sea?"Выберите Северное море":"Выберите пресный водоём"):
            "Выберите другой сезон или водоём";
        Txt(water+"   •   "+current,746,261,14,m>=0?StoreAccent:StoreLocked,false,0,476);
        Box(746,284,475,1,StoreRule);
        Txt("В рюкзаке: "+(pack?BaitStockText(id):"без ограничений"),746,310,16,StoreText);
        if(pack){
            Txt(product.Portions+" шт. в упаковке   •   "+product.PackPrice+" мон.",746,340,15,StoreMuted);
            Txt("Упаковок",746,388,15,StoreText);
            StoreButton(841,369,39,37,"−",()=>AdjustBaitPacks(-1));
            Txt(qty.ToString(),905,387,19,StoreText,true);
            StoreButton(929,369,39,37,"+",()=>AdjustBaitPacks(1));
            Txt(portions+" шт.   /   "+due+" мон.",1097,388,17,StoreAccent,true,1,226);
            string hint=shopNote!=""?shopNote:!room?"Столько наживки не поместится в рюкзак.":
                coins<due?"Не хватает "+(due-coins)+" мон.":"После покупки останется "+(coins-due)+" мон.";
            Txt(hint,746,432,15,!room||coins<due?StoreLocked:StoreMuted,false,0,474);
            if(coins>=due&&room)StoreButton(746,466,229,40,"Купить   /   "+due+" мон.",()=>ShopBuyPacks(id),true);
            else{
                FieldPanel(746,466,229,40,FieldRaised,211,8);
                Txt(room?"Не хватает монет":"Запас заполнен",860,486,15,StoreLocked,true);
            }
            int inCart=ShopCartQuantity(BagFood,id);
            StoreButton(988,466,233,40,inCart>0?"В корзине: "+inCart+" уп.   +"+qty:"В корзину",
                ()=>ShopChangePacks(BagFood,id,shopBaitPacks));
            Txt("1 шт. за заброс, спуск или установку жерлицы.",746,541,14,StoreMuted,false,0,476);
        }else{
            Txt("Эта наживка уже есть у вас.",746,357,18,StoreAccent);
            Txt("Покупка не нужна, запас не ограничен.",746,386,15,StoreMuted);
        }
        if(have&&m>=0&&!BagLocked&&!LoanerRodSelected)
            StoreButton(720,596,258,41,"В сборку: "+gear[m],()=>NaturalBaitAssembly(id),true);
        else if(have&&m>=0)Txt(LoanerRodSelected?"Своя снасть: F5":"Сначала смотайте снасть",849,617,14,StoreLocked,true,0,254);
        if(have)StoreButton(990,596,258,41,returnToBag&&!bagOverview?"Вернуться к сборке":"Открыть рюкзак",()=>{
            PanelMode(5);
            if(bagOverview){bagCategory=6;bagSearch=foods[id];bagScroll=0;}
        });
    }
}
