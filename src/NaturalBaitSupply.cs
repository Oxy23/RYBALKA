using System;
using System.Collections.Generic;
using System.Linq;

partial class Game {
    const int NaturalProfileTag=721404,MaxNaturalStock=9999;
    readonly int[] naturalStock=new int[foods.Length];

    static bool IsNaturalPack(int id){
        return ValidBait(id)&&!BaitIsArtificial(id)&&baitCatalog[id].Portions>0;
    }
    string BaitStockText(int id){
        return !ValidBait(id)?"—":IsNaturalPack(id)?naturalStock[id]+" шт.":BaitIsArtificial(id)?"Без износа":"∞";
    }
    bool CanAddNaturalPacks(int id,int qty){
        return IsNaturalPack(id)&&qty>0&&(long)qty*baitCatalog[id].Portions<=MaxNaturalStock-naturalStock[id];
    }

    // Only the transition into a successful cast, drop or trap installation
    // uses a portion. A parked rod, failed cast, inspection, bite or loss of
    // focus must never be treated as another cast.
    bool LoadHookPortion(){
        if(!IsNaturalPack(bait))return true;
        if(naturalStock[bait]==0){
            // A station can still hold a preset whose last portion was used
            // by another rod. Let the player see the change before recasting.
            int basic=BaitBase(bait);
            bait=BagValid(method,BagFood,basic)?basic:FoodId(FoodOptions[0]);
            Tell("Наживка кончилась. Выбрано: "+foods[bait]+". Повторите заброс.");
            return false;
        }
        naturalStock[bait]--;
        if(!Save()){
            naturalStock[bait]++;
            Tell("Не удалось сохранить расход наживки. Повторите заброс.");
            return false;
        }
        return true;
    }

    // Coins, line and hook portions are part of the same atomic replacement.
    // Append only populated pairs. Legacy profiles and the .baits file
    // (permanent artificial unlocks) remain untouched.
    IEnumerable<int> NaturalBaitProfile(){
        bool started=false;
        for(int i=0;i<naturalStock.Length;i++)if(naturalStock[i]>0){
            if(!started){yield return NaturalProfileTag;started=true;}
            yield return i;yield return naturalStock[i];
        }
    }
    string[] ReadNaturalBaitProfile(string[] raw){
        int start=LineBaseFields+LineProfileFields;
        if(raw.Length<=start||raw[start]!=NaturalProfileTag.ToString())return raw;
        for(int i=start+1;i+1<raw.Length;i+=2){
            int id,quantity;
            if(int.TryParse(raw[i],out id)&&IsNaturalPack(id)&&int.TryParse(raw[i+1],out quantity)
                &&quantity>0&&quantity<=MaxNaturalStock)naturalStock[id]=quantity;
        }
        return raw.Take(start).ToArray();
    }
}
