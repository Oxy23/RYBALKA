using System;
using System.IO;
using System.Linq;
using System.Text;
partial class Game {
    void LureSetTests(StringBuilder log){
        Check(foods.Length==78&&foods.Distinct().Count()==78,"78 individually named baits");
        Check(Enumerable.Range(0,foods.Length).All(i=>BaitId(BaitSymbol(i))==i&&BaitWeight(i)>0),"all old and expanded IDs round trip as valid bait");
        foreach(string cls in new[]{"Вертушки","Колебалки","Воблеры","Силикон"}){
            int[] ids=Enumerable.Range(12,foods.Length-12).Where(i=>BaitClass(i)==cls).ToArray();
            Check(ids.Length==10&&ids.Select(BaitWeight).Distinct().Count()==10,cls+" has ten weighted options");
            Check(BaitSinkModifier(ids[0])<BaitSinkModifier(ids[9]),cls+" heavy version sinks more readily");
        }
        Check(ShopLimit(9)>=10&&ShopLimit(10)>=10,"winter metal lure categories remain separate");

        int bream=Array.FindIndex(fish,name=>name=="Лещ");
        Check(bream>=0&&!Eats(bream,5)&&Eats(bream,2),"bream accepts maggot but never live fish");
        int liveAlt=Enumerable.Range(12,foods.Length-12).First(i=>BaitBase(i)==5);
        Check(!Eats(bream,liveAlt)&&Eats(5,liveAlt),"all live bait variants follow predator diet");
        for(int p=0;p<places.Length;p++)for(int s=0;s<4;s++){
            season=s;SelectWater(p);
            Check(Chance(bream,760,450,5,3)==0,"live bait not eligible for bream anywhere");
        }

        string[] extras={"",".reels",".kits",".angler",".waters",".tmp"};
        savePath=Path.GetFullPath("tests/lure-fixture.txt");
        try{
            foreach(string extra in extras)File.Delete(savePath+extra);
            season=1;SelectWater(0);StartTrip();SetGear(3);
            int soft=Enumerable.Range(64,10).Last(i=>BaitClass(i)=="Силикон");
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
        }finally{
            foreach(string extra in extras)File.Delete(savePath+extra);
        }
        var csv=new StringBuilder("Название;Группа;Вес (г);Пресная вода;Море\n");
        for(int i=0;i<foods.Length;i++){
            int id=i;
            var land=Enumerable.Range(0,gear.Length).Where(m=>BaitCatalogueOptions(m,false).IndexOf(BaitSymbol(id))>=0).Select(m=>gear[m]);
            var salt=Enumerable.Range(0,gear.Length).Where(m=>m==0||m==2||m==9||m==10).Where(m=>BaitCatalogueOptions(m,true).IndexOf(BaitSymbol(id))>=0).Select(m=>gear[m]);
            csv.AppendLine(foods[id]+";"+BaitClass(id)+";"+BaitWeight(id).ToString("0.###",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+";"+string.Join(", ",land)+";"+string.Join(", ",salt));
        }
        File.WriteAllText("tests/baits.csv",csv.ToString(),Encoding.UTF8);
        log.AppendLine(foods.Length+" bait IDs / 10 models each of spinner, spoon, wobbler, silicone / stable saved variants / bream excludes live fish OK");
    }
}
