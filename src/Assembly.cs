using System;
using System.Linq;
using System.Windows.Forms;

partial class Game {
    const int BagPageSize=6;
    int bagPage,bagInspect=-1,bagViewSlot=-1,bagViewMethod=-1;
    int[] bagViewDraft;
    string assemblyFilter="";

    // The original winter kits store a tackle model (9/10) AND a bait ID.
    // 8/7 means "use that model"; a bought lure replaces it, not a second
    // hook. Show a single row and keep both old save fields intact.
    int AssemblyMetal {get{
        int slot=bagMethod==7?9:bagMethod==11?10:-1;
        return slot>=0&&BagFoods(bagMethod).Contains(BaitSymbol(AssemblyClassic(slot)))?slot:-1;
    }}
    int AssemblyClassic(int slot){return slot==9?8:7;}
    int AssemblyRow(int slot){return slot==AssemblyMetal&&slot>=0?BagFood:slot;}
    int AssemblyFitted(int row){
        int metal=AssemblyMetal;
        return row==BagFood&&metal>=0&&bagDraft[BagFood]==AssemblyClassic(metal)?metal:row;
    }
    int[] AssemblyRows(){
        int metal=AssemblyMetal;
        return BagSlots(bagMethod).Where(s=>s!=metal).ToArray();
    }
    string AssemblyLabel(int row){
        if(row==BagFood&&bagMethod==6)return "Наживка или мормышка";
        if(row==BagFood&&bagMethod==4)return "Мушка или насекомое";
        return BagLabel(row);
    }
    string AssemblyWaterHint(int m){
        if(BagAvailable(m))return "";
        if(BagWinter(m))return Sea?"На море нет льда":"Нужен зимний водоём";
        if(m==9)return "Пилькер доступен в море";
        if(Winter)return "Нужна открытая вода";
        return "Выберите другой водоём";
    }
    int AssemblyLineShort(int id){
        int family=rodSlot[bagMethod],rod=bagDraft[family];
        if(id<0||rod<0)return 0;
        return Math.Max(0,MetresToFit(family,rod,id)-LineStock(id));
    }
    int AssemblyMissing(){
        int missing=BagMissing(bagMethod,bagDraft);
        return missing>=0?AssemblyRow(missing):AssemblyLineShort(bagDraft[LineSlot])>0?LineSlot:-1;
    }
    bool AssemblyReady(int row){
        int slot=AssemblyFitted(row);
        return BagValid(bagMethod,slot,bagDraft[slot])&&(slot!=LineSlot||AssemblyLineShort(bagDraft[slot])==0);
    }
    bool AssemblyChosen(BagEntry e){
        return e.slot==AssemblyFitted(AssemblyRow(e.slot))&&bagDraft[e.slot]==e.id;
    }
    void AssemblySelect(int row){
        bagSlot=AssemblyFitted(row);bagViewSlot=-1;bagNote="";Invalidate();
    }
    void AssemblyPlace(BagEntry e){
        int family=rodSlot[bagMethod],oldRod=bagDraft[family];
        if(e.slot==LineSlot&&AssemblyLineShort(e.id)>0){
            bagNote="Не хватает "+AssemblyLineShort(e.id)+" м. Выберите другую леску.";return;
        }
        if(!BagPick(e.slot,e.id))return;
        if(e.slot==family&&oldRod!=e.id){
            // Selecting a rod should not inadvertently overwrite its own winding.
            int fitted=FittedLineId(family,e.id);
            if(fitted>=0)bagDraft[LineSlot]=fitted;
        }
        if(e.slot==AssemblyMetal)bagDraft[BagFood]=AssemblyClassic(e.slot);
        if(e.slot==BagFood&&AssemblyMetal>=0&&bagDraft[AssemblyMetal]<0)bagDraft[AssemblyMetal]=0;
        bagInspect=-1;bagViewSlot=e.slot;bagNote="";Invalidate();
    }
    // Repair just the gaps. Never buy, take, save, change the live rig or
    // debit a spool on this path. Retain all the user's compatible choices.
    void AssemblyFill(){
        if(BagLocked)return;
        int family=rodSlot[bagMethod];
        int[] preset=BagPreset(bagMethod);
        foreach(int s in BagSlots(bagMethod)){
            if(s==12||s==LineSlot||BagValid(bagMethod,s,bagDraft[s]))continue;
            bagDraft[s]=preset[s];
        }
        int mounted=FittedLineId(family,bagDraft[family]);
        if(!BagValid(bagMethod,LineSlot,bagDraft[LineSlot])||AssemblyLineShort(bagDraft[LineSlot])>0){
            if(mounted>=0)bagDraft[LineSlot]=mounted;
            else{
                int candidate=preset[LineSlot];
                if(!BagValid(bagMethod,LineSlot,candidate)||AssemblyLineShort(candidate)>0)
                    candidate=Enumerable.Range(0,ShopLimit(LineSlot)).Where(i=>Owns(LineSlot,i)&&AssemblyLineShort(i)==0).DefaultIfEmpty(-1).First();
                if(candidate>=0)bagDraft[LineSlot]=candidate;
            }
        }
        int gap=AssemblyMissing();
        AssemblySelect(gap<0?AssemblyRow(bagSlot):gap);
        if(gap<0)bagNote="Комплект дополнен из рюкзака";
    }
    bool AssemblyLineInStock(){
        return Enumerable.Range(0,ShopLimit(LineSlot)).Any(i=>Owns(LineSlot,i)&&AssemblyLineShort(i)==0);
    }

    int[] BagVisibleIds(){
        if(bagViewMethod<0)assemblyFilter="";
        if(bagSlot==BagFood)return BagFoods(bagMethod).Select(FoodId).Where(OwnsBait).OrderByDescending(IsNaturalPack).ToArray();
        return Enumerable.Range(0,ShopLimit(bagSlot)).Where(i=>Owns(bagSlot,i)).ToArray();
    }
    string AssemblyFamily(BagEntry e){
        return e.slot==BagFood?BaitClass(e.id):e.slot==LineSlot?LineMaterial(e.id):category[e.slot];
    }
    BagEntry[] AssemblyItems(out string[] filters){
        int row=AssemblyRow(bagSlot),metal=AssemblyMetal;
        bool reset=bagMethod!=bagViewMethod||bagSlot!=bagViewSlot||bagViewDraft!=bagDraft;
        if(reset){
            bagViewMethod=bagMethod;bagViewSlot=bagSlot;bagViewDraft=bagDraft;
            bagInspect=-1;assemblyFilter="";bagPage=0;
        }
        // Open a backpack item for inspection, not implicit replacement.
        if(row==BagFood&&metal>=0&&bagSlot==BagFood&&bagInspect==AssemblyClassic(metal)){
            bagSlot=bagViewSlot=metal;bagInspect=bagDraft[metal];
        }
        BagEntry[] items;
        if(row==BagFood&&metal>=0){
            var models=Enumerable.Range(0,ShopLimit(metal)).Where(id=>Owns(metal,id)).Select(id=>new BagEntry(metal,id));
            var lures=BagFoods(bagMethod).Select(FoodId).Where(id=>id!=AssemblyClassic(metal)&&OwnsBait(id)).Select(id=>new BagEntry(BagFood,id));
            items=lures.Concat(models).ToArray();
        }else items=BagVisibleIds().Select(id=>new BagEntry(row,id)).ToArray();

        filters=items.Length>BagPageSize?items.Select(AssemblyFamily).Distinct().OrderBy(ShopBaitFamilyRank).ToArray():new string[0];
        if(filters.Length<=1||!filters.Contains(assemblyFilter))assemblyFilter="";
        if(assemblyFilter!="")items=items.Where(e=>AssemblyFamily(e)==assemblyFilter).ToArray();
        if(reset||bagInspect>=0){
            int index=Array.FindIndex(items,e=>bagInspect>=0?e.slot==bagSlot&&e.id==bagInspect:AssemblyChosen(e));
            bagPage=Math.Max(0,index/BagPageSize);
            if(index<0)bagInspect=-1;
        }
        bagPage=Math.Min(bagPage,Math.Max(0,(items.Length-1)/BagPageSize));
        return items;
    }
    void AssemblyPage(int step){
        string[] ignored;
        int total=AssemblyItems(out ignored).Length,next=bagPage+step;
        if(next<0||next*BagPageSize>=total)return;
        bagPage=next;bagInspect=-1;bagNote="";Invalidate();
    }
    void BagBrowseWheel(int delta){
        if(overlay!=5||delta==0)return;
        if(bagOverview){
            if(Over(76,BagBodyY,1204,BagBodyH))BagScrollBy(-Math.Sign(delta)*Math.Max(1,Math.Abs(delta)/120)*66);
            return;
        }
        if(Over(675,102,580,492))AssemblyPage(-Math.Sign(delta));
    }
    bool AssemblyKey(Keys key){
        if(key==Keys.Tab){
            int[] rows=AssemblyRows();
            int pos=Array.IndexOf(rows,AssemblyRow(bagSlot));
            AssemblySelect(rows[(pos+rows.Length+(ShiftHeld?-1:1))%rows.Length]);return true;
        }
        if(key==Keys.PageDown||key==Keys.PageUp){AssemblyPage(key==Keys.PageDown?1:-1);return true;}
        return false;
    }
    void AssemblyShop(int slot,bool natural){
        PanelMode(3);
        if(slot!=BagFood){ShopSelect(slot);return;}
        ShopOpenBaits(natural);
        if(natural)shopBaitFilter=5; // "Подходит" for the current draft.
    }
}
