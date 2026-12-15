using System;
using System.IO;
using System.Linq;
using System.Text;

partial class Game {
    void BaitShopRegressionTests(StringBuilder log){
        savePath=Path.GetFullPath("tests/bait-shop-fixture.txt");
        string[] extras={"",".baits",".baits.tmp",".tmp",".kits",".reels",".angler",".waters"};
        try{
            foreach(string extra in extras)File.Delete(savePath+extra);
            coins=550;season=3;SelectWater(0);StartTrip();SetGear(7);int priorBait=bait;
            PanelMode(3);Shot("bait-shop-entry");
            mx=617;my=66;ClickGame();
            Check(shopBaitOpen&&ShopBaitProducts().Length==161&&ShopBaitProducts().All(BaitIsArtificial),"shop top category exposes all artificial models");
            Shot("bait-shop-new-collection");
            mx=150;my=287;ClickGame();
            var vibIds=ShopBaitProducts();
            Check(shopBaitFamily=="Вибы"&&vibIds.Length==16,"winter vib shop family");
            Shot("bait-shop-vibs");
            mx=340;my=218;ClickGame();
            int id=shopBaitItem;
            Check(id>=0&&BaitClass(id)=="Вибы"&&!OwnsBait(id),"vib product details");
            Shot("bait-shop-vib-detail");int cost=CatalogBaitPrice(id),before=coins;
            mx=1000;my=496;ClickGame();
            Check(OwnsBait(id)&&coins==before-cost&&priorBait==bait,"real click debits and unlocks without swapping");
            LoadProfile();
            Check(OwnsBait(id)&&coins==before-cost&&BagValid(7,BagFood,id),"purchased bait and price survive reload");
            log.AppendLine("161 artificial store models / 16 vibs filtered / click purchase / persistence and equip compatibility OK");
        }finally{
            foreach(string extra in extras)File.Delete(savePath+extra);
        }
    }
}
