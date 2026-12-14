using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Windows.Forms;
partial class Game {
    void CommerceTests(StringBuilder log){
        // A separate profile keeps these cases isolated from the existing simulation suite.
        savePath=Path.GetFullPath("tests/commerce-profile.txt");
        try{
            foreach(string extra in new[]{"",".reels",".kits",".tmp"})File.Delete(savePath+extra);
            menu=true;season=1;SelectWater(0);state=Play.Ready;SetGear(0);
            coins=0;PanelMode(3);ShopSelect(1);item=2;
            Buy();Check(!Owns(1,2)&&coins==0,"cannot buy an unaffordable rod");
            coins=1000;
            int price=Cost(1,2);
            state=Play.Wait;menu=false;
            Buy();
            Check(Owns(1,2)&&equipped[1]==0&&coins==1000-price&&state==Play.Wait,"buy while fishing without replacing active rod");
            Buy();Check(coins==1000-price,"repeat click does not charge for an owned rod");
            state=Play.Ready;
            ShopToggleCart(6,2);ShopToggleCart(8,3);
            int checkout=Cost(6,2)+Cost(8,3);
            Check(shopCart.Count==2&&ShopCartTotal==checkout,"basket totals");
            coins=checkout-1;
            Check(!ShopCheckout()&&!Owns(6,2)&&!Owns(8,3)&&coins==checkout-1&&shopCart.Count==2,"failed purchase leaves basket, coins and ownership unchanged");
            ShopToggleCart(8,3);Check(shopCart.Count==1&&!Owns(8,3),"remove from basket");
            ShopToggleCart(8,3);coins=checkout;
            shopCartOpen=true;Shot("new-basket");
            Check(ShopCheckout()&&coins==0&&Owns(6,2)&&Owns(8,3)&&shopCart.Count==0&&equipped[6]==0&&equipped[8]==0,"basket purchase is atomic and never equips");
            coins=365;
            ShopSelect(6);item=4;Shot("new-shop");

            Key(Keys.I);
            Check(overlay==5,"open backpack from game");
            BagMethod(0);
            Check(!BagPick(1,8),"unowned item cannot be fitted");
            Check(!BagPick(5,0),"rod for the wrong technique cannot be fitted");
            Check(BagPick(1,2)&&BagPick(6,2)&&BagPick(8,3),"assemble bought rod and components");
            BagRemove(6);
            Check(!BagTake()&&equipped[1]==0,"incomplete kit cannot be held");
            Key(Keys.B);
            Check(overlay==3,"backpack can open the store");
            Key(Keys.I);
            Check(overlay==5&&bagDraft[6]==-1&&bagDraft[1]==2,"visiting the store preserves the unfinished assembly");
            Check(BagPick(6,2),"restore required line");
            state=Play.Wait;
            Check(!BagTake()&&state==Play.Wait&&equipped[1]==0,"cannot take another rod with line out");
            state=Play.Ready;
            Check(BagPin(0),"assign quick slot");
            Shot("new-inventory");
            Key(Keys.Enter);
            Check(equipped[1]==2&&equipped[6]==2&&equipped[8]==3&&overlay==0,"explicitly held rod updates fishing equipment");
            Save();
            LoadProfile();
            Check(Owns(1,2)&&Owns(6,2)&&equipped[1]==2,"ownership and active gear survive reload");
            SetGear(1);
            Check(equipped[6]==0,"other method keeps its own line");
            state=Play.Ready;
            Check(BagQuick(0)&&method==0&&equipped[6]==2,"quick slot restores its own kit after reload");
            File.WriteAllText(savePath+".kits","invalid test data");
            LoadProfile();
            Check(Owns(1,2)&&Owns(6,2)&&Owns(8,3)&&coins==365,"broken kit sidecar must not erase the base profile");
            log.AppendLine("shop / atomic basket / owned items / assembly / blocked swap / quick slots / legacy-safe inventory save OK");
        }finally{
            foreach(string extra in new[]{"",".reels",".kits",".tmp"})File.Delete(savePath+extra);
        }
    }
}
