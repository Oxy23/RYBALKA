using System;
using System.IO;
using System.Linq;
using System.Text;
partial class Game {
    void LureSetTests(StringBuilder log){
        Check(foods.Length>=220&&foods.Distinct().Count()==foods.Length,"expanded catalogue uses individually named baits");
        Check(Enumerable.Range(0,foods.Length).All(i=>BaitId(BaitSymbol(i))==i&&BaitWeight(i)>0
            &&!char.IsWhiteSpace(BaitSymbol(i))&&!char.IsSurrogate(BaitSymbol(i))),"old and extended bait IDs round trip");
        string[] families={"Вертушки","Колебалки","Воблеры","Силикон","Вибы","Балансиры","Зимние блёсны","Мормышки","Мушки","Пилькеры","Попперы","Спиннербейты"};
        foreach(string cls in families){
            int min=cls=="Вертушки"||cls=="Колебалки"?20:cls=="Вибы"?16:10;
            int[] ids=Enumerable.Range(0,foods.Length).Where(i=>BaitClass(i)==cls).OrderBy(BaitWeight).ToArray();
            Check(ids.Length>=min&&ids.Select(BaitWeight).Distinct().Count()>=min-2,cls+" has a real range of weighted options");
            if(cls=="Вертушки"||cls=="Колебалки"||cls=="Воблеры"||cls=="Силикон")
                Check(BaitSinkModifier(ids[0])<BaitSinkModifier(ids[ids.Length-1]),cls+" heavy version sinks more readily");
        }
        Check(Enumerable.Range(0,foods.Length).Count(i=>!BaitIsArtificial(i))>=60,"natural bait variety");
        int[] vibs=Enumerable.Range(0,foods.Length).Where(i=>BaitClass(i)=="Вибы").ToArray();
        Check(vibs.All(i=>BaitCatalogueOptions(7,false).IndexOf(BaitSymbol(i))>=0
            &&BaitCatalogueOptions(2,false).IndexOf(BaitSymbol(i))>=0),"vibs fit vertical and cast presentations");
        Check(ShopLimit(9)>=10&&ShopLimit(10)>=10,"winter metal lure categories remain separate");

        int bream=Array.FindIndex(fish,name=>name=="Лещ");
        Check(bream>=0&&!Eats(bream,5)&&Eats(bream,2),"bream accepts maggot but never live fish");
        int liveAlt=Enumerable.Range(12,foods.Length-12).First(i=>BaitBase(i)==5);
        Check(!Eats(bream,liveAlt)&&Eats(5,liveAlt),"all live bait variants follow predator diet");
        for(int p=0;p<places.Length;p++)for(int s=0;s<4;s++){
            season=s;SelectWater(p);
            Check(Chance(bream,760,450,5,3)==0,"live bait not eligible for bream anywhere");
        }

        string[] extras={"",".reels",".kits",".angler",".waters",".baits",".baits.tmp",".tmp"};
        savePath=Path.GetFullPath("tests/lure-fixture.txt");
        try{
            foreach(string extra in extras)File.Delete(savePath+extra);
            season=1;SelectWater(0);StartTrip();SetGear(3);
            int soft=Enumerable.Range(78,foods.Length-78).Last(i=>BaitClass(i)=="Силикон"&&BaitCatalogueOptions(3,false).IndexOf(BaitSymbol(i))>=0);
            int before=coins;
            Check(!OwnsBait(soft)&&!BagValid(3,BagFood,soft),"new catalogue lure requires purchase");
            coins=0;Check(!BuyCatalogBait(soft)&&!OwnsBait(soft),"no negative balance or failed unlock");
            coins=before+700;int debit=CatalogBaitPrice(soft),balance=coins;
            Check(BuyCatalogBait(soft)&&OwnsBait(soft)&&coins==balance-debit,"buy exactly one named artificial");
            Check(!BuyCatalogBait(soft)&&coins==balance-debit,"cannot debit already owned artificial");
            OpenBagFor(BagFood);BagMethod(3);
            Check(BagPick(BagFood,soft),"new above-ASCII variant available for jig assembly");
            Shot("new-bait-assembly");
            Check(BagTake()&&bait==soft,"fitting silicone changes the lure actually worked");
            Save();LoadProfile();StartTrip();
            Check(method==3&&bait==soft,"saved jig bait uses stable IDs above former alphabet");
            PanelMode(5);
            bagSearch="вертушки";
            Shot("new-spinner-collection");
            bagSearch="личинки";
            Shot("new-maggot-collection");
            bagSearch="";
            season=3;SelectWater(0);StartTrip();SetGear(7);
            int vib=vibs[vibs.Length-1];
            OpenBagFor(BagFood);BagMethod(7);
            Check(BuyCatalogBait(vib),"buy a separate winter vib in the expanded catalogue");
            Check(BagSlots(7).Contains(BagFood)&&BagPick(BagFood,vib)&&BagTake()&&VibIce,
                "choose a winter vib in the existing balance rig");
            Check(bait==vib&&Math.Abs(LureMass-BaitWeight(vib))<.001,"installed vib mass has real effect");
            Save();LoadProfile();StartTrip();
            Check(method==7&&bait==vib&&VibIce,"saved winter vib reapplies after reload");
            PanelMode(5);bagSearch="вибы";bagCategory=13;
            Shot("new-vib-collection");
        }finally{
            foreach(string extra in extras)File.Delete(savePath+extra);
        }
        var csv=new StringBuilder("Название;Группа;Вес (г);Пресная вода;Море;Цена или доступ;Порций в упаковке\n");
        for(int i=0;i<foods.Length;i++){
            int id=i;
            var land=Enumerable.Range(0,gear.Length).Where(m=>BaitCatalogueOptions(m,false).IndexOf(BaitSymbol(id))>=0).Select(m=>gear[m]);
            var salt=Enumerable.Range(0,gear.Length).Where(m=>m==0||m==2||m==9||m==10).Where(m=>BaitCatalogueOptions(m,true).IndexOf(BaitSymbol(id))>=0).Select(m=>gear[m]);
            string access=IsNaturalPack(id)?CatalogBaitPrice(id)+" мон. за уп.":!BaitIsArtificial(id)?"Безлимитно":id<FreeLegacyBaits?"В рюкзаке":CatalogBaitPrice(id)+" мон.";
            string portions=IsNaturalPack(id)?baitCatalog[id].Portions.ToString():"";
            csv.AppendLine(foods[id]+";"+BaitClass(id)+";"+BaitWeight(id).ToString("0.###",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+";"+string.Join(", ",land)+";"+string.Join(", ",salt)+";"+access+";"+portions);
        }
        File.WriteAllText("tests/baits.csv",csv.ToString(),Encoding.UTF8);
        log.AppendLine(foods.Length+" bait IDs / 20 spinners & spoons each, 12 expanded families, winter vibs / saved IDs / diet OK");
    }
}
