using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;

partial class Game {
    // Owned pieces are reusable. A saved rig is a recipe, not another purchase.
    // The draft is separate: cancelling it never changes the rod on the water.
    const int BagFood = 13, BagWidth = 14;
    readonly int[][] savedKits = new int[12][];
    readonly int[][] quickKits = new int[3][];
    readonly int[] quickMethod = {-1,-1,-1};
    int preferredMethod = -1;
    int bagMethod,bagSlot;
    int[] bagDraft = new int[BagWidth];
    readonly int[][] bagSessionKits=new int[gear.Length][];
    readonly int[] bagSessionSlots=new int[gear.Length];
    string bagNote = "";
    bool BagLocked {get{return paused || !menu && state!=Play.Ready;}}
    bool BagAvailable(int m){return m>=0&&m<gear.Length&&Options.IndexOf((char)('0'+m))>=0;}
    bool BagWinter(int m){return m==6||m==7||m==8||m==11;}
    string BagFoods(int m){
        // A locked method is available for planning another trip. Preview its
        // actual inland baits, not the sea fallback of shrimp and live bait.
        return BaitCatalogueOptions(m,Sea&&BagAvailable(m));
    }
    int[] BagSlots(int m){
        int r=rodSlot[m];
        if(!BagWinter(m))return new[]{r,7,6,8,BagFood};
        int end=m==7?9:m==11?10:BagFood;
        return m==8?new[]{r,7,6,8,end,11}:m==7||m==11?new[]{r,7,6,8,end,BagFood,11,12}:new[]{r,7,6,8,end,11,12};
    }
    string BagLabel(int slot){
        switch(slot){
            case 6:return "Леска";
            case 7:return "Катушка";
            case 8:return "Крючок";
            case 9:return "Балансир";
            case 10:return "Зимняя блесна";
            case 11:return "Ледобур";
            case 12:return "Эхолот";
            case BagFood:return bagMethod==2||bagMethod==3||bagMethod==4||bagMethod==7||bagMethod==9||bagMethod==11?"Приманка":"Наживка";
            default:return "Удилище";
        }
    }
    string BagName(int slot,int id){return slot==BagFood?foods[id]:ItemName(slot,id);}
    bool BagValid(int m,int slot,int id){
        if(slot==BagFood)return OwnsBait(id)&&BagFoods(m).IndexOf(BaitSymbol(id))>=0;
        if(slot==12)return id==0&&Owns(12,0);
        return slot>=0&&slot<GearKinds&&id>=0&&id<ShopLimit(slot)&&Owns(slot,id);
    }
    int[] BagDefault(int m){
        var a=new int[BagWidth];
        for(int i=0;i<GearKinds;i++)a[i]=BagValid(m,i,equipped[i])?equipped[i]:0;
        a[12]=0;
        int family=rodSlot[m],mounted=FittedLineId(family,a[family]);
        if(mounted>=0)a[LineSlot]=mounted;
        a[BagFood]=FoodId(BagFoods(m)[0]);
        return a;
    }
    int[] BagPreset(int m){
        int[] a=savedKits[m]==null?BagDefault(m):(int[])savedKits[m].Clone();
        // Keep the inland selection in the stored rig when fishing at sea.
        if(!BagValid(m,BagFood,a[BagFood]))a[BagFood]=FoodId(BagFoods(m)[0]);
        return a;
    }
    int BagMissing(int m,int[] kit){
        foreach(int s in BagSlots(m))
            if(s!=12&&!BagValid(m,s,kit[s]))return s;
        return -1;
    }
    void BagMethod(int m){
        if(m<0||m>=gear.Length)return;
        if(bagSessionKits[bagMethod]==bagDraft)bagSessionSlots[bagMethod]=bagSlot;
        if(bagSessionKits[m]==null){
            int[] draft=BagPreset(m);
            // Different techniques can use the same physical rod. Show its
            // current winding rather than charging for a stale saved line.
            int family=rodSlot[m],mounted=FittedLineId(family,draft[family]);
            if(mounted>=0)draft[LineSlot]=mounted;
            // Tab may have changed the bait after this rig was selected.
            if(m==method&&BagValid(m,BagFood,bait)&&!menu)draft[BagFood]=bait;
            bagSessionKits[m]=draft;bagSessionSlots[m]=rodSlot[m];
        }
        bagMethod=m;bagSlot=bagSessionSlots[m];bagDraft=bagSessionKits[m];bagNote="";
    }
    void BagStart(){
        // Switching techniques inside one visit must not discard unfinished
        // work. Closing the backpack still cancels unconfirmed changes.
        Array.Clear(bagSessionKits,0,bagSessionKits.Length);
        int m=menu&&BagAvailable(preferredMethod)?preferredMethod:method;
        BagMethod(BagAvailable(m)?m:Options[0]-'0');
    }
    void OpenBagFor(int slot){
        PanelMode(5);
        if(!BagSlots(bagMethod).Contains(slot)){
            int best=-1;
            for(int m=0;m<gear.Length;m++){
                if(!BagSlots(m).Contains(slot))continue;
                if(best<0)best=m;
                if(BagAvailable(m)){best=m;break;}
            }
            if(best>=0)BagMethod(best);
        }
        if(BagSlots(bagMethod).Contains(slot))bagSlot=slot;
        BagOpenAssembly();
    }
    bool BagPick(int slot,int level){
        if(BagLocked){bagNote=BagBusyNote();return false;}
        if(!BagSlots(bagMethod).Contains(slot)||!BagValid(bagMethod,slot,level)){
            bagNote="Предмет не куплен или не подходит";return false;
        }
        if(slot==12){bagNote="Эхолот включается в лунке";return true;}
        bagSlot=slot;bagDraft[slot]=level;bagNote="Выбрано: "+BagName(slot,level);
        return true;
    }
    void BagRemove(int slot){
        if(BagLocked){bagNote=BagBusyNote();return;}
        if(slot==12||!BagSlots(bagMethod).Contains(slot))return;
        bagSlot=slot;bagDraft[slot]=-1;bagNote="Выберите замену справа";
    }
    string BagBusyNote(){
        if(state==Play.Result)return "Сначала продайте или отпустите улов";
        return "Сейчас снасть занята. Закройте рюкзак и нажмите R";
    }
    string BagReason(bool pin){
        if(BagLocked)return BagBusyNote();
        if(!pin&&!BagAvailable(bagMethod))return "На этом водоёме сейчас недоступно";
        int missing=BagMissing(bagMethod,bagDraft);
        if(missing>=0)return "Не установлен компонент: "+BagLabel(missing).ToLowerInvariant();
        int family=rodSlot[bagMethod],line=bagDraft[LineSlot];
        int use=MetresToFit(family,bagDraft[family],line);
        if(use>LineStock(line))return "На намотку не хватает "+(use-LineStock(line))+" м лески";
        return "";
    }
    void ApplyKit(int m,int[] a){
        foreach(int slot in BagSlots(m))
            if(slot<GearKinds)equipped[slot]=a[slot];
        bait=BagValid(m,BagFood,a[BagFood])?a[BagFood]:FoodId(BagFoods(m)[0]);
    }
    void ApplySavedKit(int m){
        int family=rodSlot[m];
        if(savedKits[m]==null){
            int mounted=FittedLineId(family,equipped[family]);
            if(mounted>=0)equipped[LineSlot]=mounted;
            return;
        }
        int[] a=BagPreset(m);
        if(BagMissing(m,a)<0){
            int fitted=FittedLineId(family,a[family]);
            // Q/E only picks a ready rod. It must not spend any metres.
            if(fitted>=0){a[LineSlot]=fitted;ApplyKit(m,a);}
        }
    }
    bool BagTake(){
        if(LoanerRodSelected){bagNote="Снасть базы фиксирована. Для своей оснастки переключитесь на F5.";return false;}
        string reason=BagReason(false);
        if(reason!=""){bagNote=reason;return false;}
        // Seed all other presets *before* changing the live reel/line. Older
        // players therefore keep their inherited kit in every fishing style.
        for(int m=0;m<gear.Length;m++)if(savedKits[m]==null)savedKits[m]=BagDefault(m);
        int family=rodSlot[bagMethod];
        if(!MountLine(family,bagDraft[family],bagDraft[LineSlot])){
            bagNote="Не удалось намотать леску";return false;
        }
        savedKits[bagMethod]=(int[])bagDraft.Clone();
        preferredMethod=bagMethod;
        SetGear(bagMethod);
        PanelMode(0);
        Tell((menu?"На выезд: ":"В руках: ")+gear[method]+"   /   "+ItemName(RodSlot,RodTier));
        Save();return true;
    }
    bool BagPin(int index){
        if(index<0||index>=quickKits.Length)return false;
        string reason=BagReason(true);
        if(reason!=""){bagNote=reason;return false;}
        quickKits[index]=(int[])bagDraft.Clone();quickMethod[index]=bagMethod;
        bagNote="Комплект закреплён за клавишей "+(index+1);Save();return true;
    }
    bool BagQuick(int index){
        if(index<0||index>=quickKits.Length||menu||overlay!=0||paused)return false;
        if(BagLocked){Tell(BagBusyNote());return false;}
        if(quickKits[index]==null){Tell("Сначала закрепите комплект в рюкзаке [I]");return false;}
        int m=quickMethod[index];
        if(!BagAvailable(m)){Tell("Этот способ не подходит для водоёма или сезона");return false;}
        bagMethod=m;bagDraft=(int[])quickKits[index].Clone();
        if(!BagValid(m,BagFood,bagDraft[BagFood]))bagDraft[BagFood]=FoodId(BagFoods(m)[0]);
        if(BagTake())return true;
        Tell(bagNote);return false;
    }

    // Versioned sidecar, like the reel dials. Old game versions can still
    // read the 356-value base profile. Invalid presets never erase progress.
    string KitRow(int m,int[] a){
        return a==null?"-":m+" "+string.Join(" ",a);
    }
    void WriteKits(){
        if(preferredMethod<0&&quickKits.All(q=>q==null))return;
        try{
            string path=savePath+".kits";
            var rows=new List<string>{"KITS1",preferredMethod.ToString()};
            for(int i=0;i<savedKits.Length;i++)rows.Add(KitRow(i,savedKits[i]));
            for(int i=0;i<quickKits.Length;i++)rows.Add(KitRow(quickMethod[i],quickKits[i]));
            File.WriteAllLines(path+".tmp",rows.ToArray());
            if(File.Exists(path))File.Replace(path+".tmp",path,null,true);else File.Move(path+".tmp",path);
        }catch(Exception e){
            if(test)throw new IOException("kit save failed",e);
            Tell("Не удалось записать сборки снастей");
        }
    }
    void ReadKits(){
        preferredMethod=-1;
        Array.Clear(savedKits,0,savedKits.Length);
        Array.Clear(quickKits,0,quickKits.Length);
        for(int i=0;i<quickMethod.Length;i++)quickMethod[i]=-1;
        string path=savePath+".kits";
        if(!File.Exists(path))return;
        try{
            string[] rows=File.ReadAllLines(path);
            if(rows.Length!=2+savedKits.Length+quickKits.Length||rows[0]!="KITS1")return;
            for(int i=0;i<savedKits.Length+quickKits.Length;i++){
                string[] cells=rows[2+i].Split(new[]{' '});
                int m;
                if(cells.Length!=BagWidth+1||!int.TryParse(cells[0],out m)||m<0||m>=gear.Length)continue;
                int[] a=new int[BagWidth];bool valid=true;
                for(int s=0;s<BagWidth;s++)if(!int.TryParse(cells[s+1],out a[s]))valid=false;
                if(!valid)continue;
                int f=a[BagFood];
                if(f<0||f>=foods.Length||(BaitCatalogueOptions(m,false).IndexOf(BaitSymbol(f))<0&&BaitCatalogueOptions(m,true).IndexOf(BaitSymbol(f))<0))continue;
                if(BagSlots(m).Any(s=>s<GearKinds&&!BagValid(m,s,a[s])))continue;
                if(i<savedKits.Length){if(i==m)savedKits[i]=a;}
                else {int pos=i-savedKits.Length;quickMethod[pos]=m;quickKits[pos]=a;}
            }
            int preferred;
            if(int.TryParse(rows[1],out preferred)&&preferred>=0&&preferred<savedKits.Length&&savedKits[preferred]!=null)
                preferredMethod=preferred;
        }catch(IOException){Tell("Не удалось загрузить сохранённые сборки");}
        catch(UnauthorizedAccessException){Tell("Нет доступа к сохранённым сборкам");}
    }
}
