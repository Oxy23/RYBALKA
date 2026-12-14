using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

partial class Game {
    void ProgressionTests(StringBuilder log){
        savePath=Path.GetFullPath("tests/progression-fixture.txt");
        string[] extras={"",".reels",".kits",".angler",".waters",".tmp"};
        try{
            foreach(string extra in extras)File.Delete(savePath+extra);
            Check(AnglerXPFor(1)==0&&AnglerXPFor(2)==100&&AnglerXPFor(3)==280&&AnglerXPFor(4)==540,"progression gates 0, 100, 280 and 540 XP");
            long prev=0;
            for(int level=2;level<=30;level++){
                long step=AnglerXPFor(level)-AnglerXPFor(level-1);
                Check(step>prev,"progression needs more XP each level");
                prev=step;
            }
            xp=99;Check(AnglerLevel==1,"99 XP stays at level one");
            xp=100;Check(AnglerLevel==2&&WaterOpen(3),"100 XP unlocks level two and Birch Pond");
            xp=0;season=1;SelectWater(0);
            Check(WaterOpen(0)&&WaterOpen(1)&&!WaterOpen(3)&&!TrySelectWater(9)&&place==0,"locked water does not become active");
            PanelMode(4);Shot("progress-map");
            mx=960;my=542;ClickGame();Check(overlay==4&&place==0,"click does not enter locked sea");
            Check(!WaterOpen(9),"sea is a later unlock");
            xp=(int)AnglerXPFor(waterLevel[9])-1;Check(!WaterOpen(9),"sea remains locked until exact XP");
            xp++;Check(TrySelectWater(9)&&place==9,"sea unlocks at its exact threshold");

            const int rod=9,family=1;
            xp=0;coins=50000;
            PanelMode(3);ShopSelect(family);ShopOpenModel(family,rod);Shot("progress-locked-rod");
            Buy();ShopToggleCart(family,rod);
            Check(!Owns(family,rod)&&coins==50000&&ShopCartQuantity(family,rod)==0,"level gate covers purchase and cart");
            xp=(int)AnglerXPFor(RequiredGearLevel(family,rod))-1;
            Buy();Check(!Owns(family,rod),"rod remains locked one XP before its level");
            xp++;Buy();Check(Owns(family,rod)&&coins==50000-Cost(family,rod),"rod opens exactly at its level");
            xp=0;season=1;SelectWater(0);PanelMode(5);BagOpenAssembly();BagMethod(0);
            Check(BagPick(family,rod),"already owned gear remains usable below the purchase level");

            int sample=CatchExperience(0,350,false);
            int weighted=CatchExperience(0,680,false);
            Check(weighted>sample&&ReleaseExperience(sample)>sample,"weight and release change XP");
            Check(CatchExperience(5,3500,false)>sample,"species and fight complexity affect XP");
            Check(CatchExperience(6,trophyAt[6],false)>CatchExperience(6,trophyAt[6]-1,false),"trophy gives additional experience");
            SelectWater(9);Save();File.Delete(savePath+".waters");
            xp=0;LoadProfile();
            Check(place==9&&WaterOpen(9),"preserve the last visited place on old profiles");
            Save();SelectWater(0);xp=0;LoadProfile();
            Check(WaterOpen(9)&&!WaterOpen(8),"keep grandfathered place without unlocking the rest of the map");
            Key(Keys.K);Shot("progress-level-profile");
            log.AppendLine("progression / 100→180→260 additional XP / species and weight XP / shop and map requirements / legacy access OK");
        }finally{
            foreach(string extra in extras)File.Delete(savePath+extra);
        }
    }
}
