using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

partial class Game {
    const int FreeLegacyBaits=78;
    readonly HashSet<int> catalogBaitOwned=new HashSet<int>();
    bool baitStockChanged;
    bool OwnsBait(int id){
        return ValidBait(id)&&(id<FreeLegacyBaits||(BaitIsArtificial(id)?catalogBaitOwned.Contains(id):!IsNaturalPack(id)||naturalStock[id]>0));
    }
    int CatalogBaitPrice(int id){
        if(IsNaturalPack(id))return baitCatalog[id].PackPrice;
        if(!ValidBait(id)||!BaitIsArtificial(id))return 0;
        double basePrice;
        switch(BaitClass(id)){
            case "Вибы":basePrice=34;break;
            case "Воблеры":basePrice=37;break;
            case "Попперы":basePrice=26;break;
            case "Спиннербейты":basePrice=22;break;
            case "Пилькеры":basePrice=41;break;
            case "Балансиры":basePrice=24;break;
            case "Силикон":basePrice=13;break;
            case "Мормышки":case "Мушки":basePrice=9;break;
            default:basePrice=18;break;
        }
        // Light starter lures remain affordable even on a fresh profile.
        return (int)Math.Round(basePrice+Math.Sqrt(BaitWeight(id))*4.2+id%9);
    }
    bool BuyCatalogBait(int id){
        if(!ValidBait(id)||!BaitIsArtificial(id)||OwnsBait(id))return false;
        int cost=CatalogBaitPrice(id);
        if(coins<cost)return false;
        coins-=cost;catalogBaitOwned.Add(id);baitStockChanged=true;
        Save();
        return true;
    }
    void ReadBaitStock(){
        catalogBaitOwned.Clear();baitStockChanged=false;
        Array.Clear(naturalStock,0,naturalStock.Length);
        try{
            string path=savePath+".baits";
            if(!File.Exists(path))return;
            foreach(string word in File.ReadAllText(path).Split((char[])null,StringSplitOptions.RemoveEmptyEntries)){
                int id;
                if(int.TryParse(word,out id)&&id>=FreeLegacyBaits&&ValidBait(id)&&BaitIsArtificial(id))catalogBaitOwned.Add(id);
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void WriteBaitStock(){
        if(!baitStockChanged)return;
        string path=savePath+".baits", temp=path+".tmp";
        File.WriteAllText(temp,string.Join(" ",catalogBaitOwned.OrderBy(id=>id)));
        if(File.Exists(path))File.Replace(temp,path,null,true);else File.Move(temp,path);
        baitStockChanged=false;
    }
}
