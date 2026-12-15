using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Security.Cryptography;
using System.Text;
using System.Linq;
using System.Windows.Forms;
partial class Game {
    void CommerceTests(StringBuilder log){
        // A separate profile keeps these cases isolated from the existing simulation suite.
        savePath=Path.GetFullPath("tests/commerce-profile.txt");
        try{
            foreach(string extra in new[]{"",".reels",".kits",".waters",".tmp"})File.Delete(savePath+extra);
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
            ShopChangeLineQuantity(2,1);ShopToggleCart(8,3);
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
            Check(overlay==5&&bagOverview,"open backpack overview from game");
            Shot("collection-empty");
            BagOpenAssembly();BagMethod(0);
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
            log.AppendLine("shop / atomic basket / owned items / assembly / blocked swap / quick slots / inventory save OK");
            SpoolAndRangeTests(log);
        }finally{
            foreach(string extra in new[]{"",".reels",".kits",".waters",".tmp"})File.Delete(savePath+extra);
        }
    }
    void SpoolAndRangeTests(StringBuilder log){
        int count=Enumerable.Range(0,category.Length).Sum(i=>ShopLimit(i));
        Check(count>=210&&ShopLimit(LineSlot)>=28,"expanded catalog size");
        var rodNames=Enumerable.Range(0,6).SelectMany(f=>Enumerable.Range(0,ShopLimit(f)).Select(i=>ItemName(f,i))).ToArray();
        Check(rodNames.Length>=96&&rodNames.Distinct().Count()==rodNames.Length,"unique rod names");
        for(int s=0;s<category.Length;s++)for(int i=0;i<ShopLimit(s);i++){
            Check(ItemName(s,i).Length>=3&&!string.IsNullOrEmpty(Stat(s,i))&&Cost(s,i)>=0,"valid extended catalog "+s+" "+i);
            if(s<GearKinds)Check(GearTier(s,i)>=0&&GearTier(s,i)<=9,"physical gear tier range "+s+" "+i);
        }

        menu=false;overlay=0;state=Play.Ready;season=1;SelectWater(0);SetGear(0);
        xp=(int)AnglerXPFor(12);
        PanelMode(3);ShopSelect(LineSlot);Shot("store-top-categories");
        mx=413;my=66;ClickGame();
        Check(shopDropdown==0,"top rod department opens a dropdown");
        Shot("store-rod-types");
        mx=450;my=190;ClickGame();
        Check(tab==4&&shopDropdown==-1,"choose winter rods from the dropdown");
        Shot("store-winter-models");
        int firstRod=item;
        mx=510;my=236;ClickGame();
        Check(item!=firstRod&&shopInspect,"select a rod by the preview tile");
        Shot("store-rod-tile-selection");
        mx=1000;my=572;ClickGame();
        Check(ShopCartQuantity(4,item)==1,"add a rod from its tile");
        ShopToggleCart(4,item);
        mx=564;my=66;ClickGame();
        Check(shopDropdown==2,"top line department opens material choices");
        Shot("store-line-types");
        mx=586;my=126;ClickGame();
        Check(tab==LineSlot&&shopDropdown==-1,"choose all line materials from the dropdown");
        const int family=1;
        int line=ShopLimit(LineSlot)-1,rod=ShopLimit(family)-1;
        int pack=LinePackMeters(line),mount=LineMetersForRod(family);
        coins=100000;
        PanelMode(3);ShopSelect(family);item=rod;Buy();
        Check(Owns(family,rod)&&FittedLineId(family,rod)==-1,"new rod has no pre-fitted line");
        Shot("rod-extended");
        ShopSelect(LineSlot);item=line;
        int cash=coins;
        Buy();Buy();
        Check(LineStock(line)==pack*2&&coins==cash-2*Cost(LineSlot,line),"same line pack can be bought repeatedly");
        ShopChangeLineQuantity(line,3);
        Check(ShopCartQuantity(LineSlot,line)==3&&ShopCartTotal==3*Cost(LineSlot,line),"basket holds multiple packs of one model");
        shopCartOpen=true;Shot("line-basket");shopCartOpen=false;
        cash=coins;coins=ShopCartTotal-1;
        Check(!ShopCheckout()&&LineStock(line)==2*pack&&ShopCartQuantity(LineSlot,line)==3,"funding failure changes neither stock nor basket");
        coins=cash;
        Check(ShopCheckout()&&LineStock(line)==5*pack&&coins==cash-3*Cost(LineSlot,line),"bulk checkout credits exact metres once");
        ShopSelect(LineSlot);item=line;Shot("line-extended");

        PanelMode(5);BagOpenAssembly();BagMethod(0);Check(BagPick(family,rod)&&BagPick(LineSlot,line),"pick expanded rod and line");
        Check(FittedLineId(family,rod)==-1&&LineStock(line)==5*pack,"draft is free until rod is taken");
        Shot("gear-grid");
        Check(BagPin(1)&&FittedLineId(family,rod)==-1&&LineStock(line)==5*pack,"pin draft without charging it");
        Check(BagTake()&&FittedLineId(family,rod)==line&&FittedLineMeters(family,rod)==mount,"first winding records the requested metres against the selected rod");
        Check(LineStock(line)==5*pack-mount,"first winding consumes stock");
        Check(BagQuick(1)&&LineStock(line)==5*pack-mount,"taking the same fitted line twice consumes nothing");
        Check(FittedLineId(family,2)!=line,"second rod remains independent");

        PanelMode(5);BagOpenAssembly();BagMethod(0);Check(BagPick(family,2)&&BagPick(LineSlot,line),"pick second owned rod");
        int stock=LineStock(line);
        looseLine[line]=mount-1;
        Check(!BagTake()&&FittedLineId(family,2)!=line&&equipped[family]==rod&&LineStock(line)==mount-1,"not enough metres cannot change the active rod");
        looseLine[line]=stock;
        Check(BagTake()&&FittedLineId(family,2)==line&&FittedLineId(family,rod)==line&&LineStock(line)==5*pack-2*mount,"winding a second rod spends separate stock");
        Save();LoadProfile();
        Check(Owns(family,rod)&&FittedLineId(family,2)==line&&FittedLineId(family,rod)==line&&LineStock(line)==5*pack-2*mount,"expanded ownership, per-rod line and stock persist");
        int baseCash=coins;
        string originalProfile=File.ReadAllText(savePath);
        File.WriteAllText(savePath,originalProfile+" BAD-LINE-SUFFIX");
        LoadProfile();
        Check(coins==baseCash&&Owns(family,rod),"unrecognized spool block must not erase cash or purchases");
        File.WriteAllText(savePath,originalProfile);LoadProfile();
        for(int variant=0;variant<6;variant++)if(!Owns(4,variant)){
            PanelMode(3);ShopSelect(4);item=variant;Buy();
        }
        season=3;SelectWater(0);state=Play.Ready;PanelMode(5);
        Shot("collection-full");
        mx=800;my=390;BagBrowseWheel(-540);
        Shot("collection-scrolled");
        BagOpenAssembly();BagMethod(6);
        Shot("rod-grid");
        Key(Keys.Escape);Check(overlay==5&&bagOverview,"escape returns from assembly to backpack overview");
        RodArtTests(log,rodNames.Length);
        log.AppendLine(count+" catalog SKUs / "+rodNames.Length+" unique rods / "+ShopLimit(LineSlot)+" line variants");
        log.AppendLine("repeat packs / bulk checkout / separate windings / zero double spend / reload / legacy profile safe OK");
    }

    string ProductSilhouette(int family,int id,SHA256 sha){
        using(var bitmap=new Bitmap(112,126,PixelFormat.Format32bppArgb)){
            using(var draw=Graphics.FromImage(bitmap)){
                g=draw;g.Clear(Color.Transparent);
                if(family==LineSlot)LinePortrait(id,4,4,104,118);else RodPortrait(family,id,4,4,104,118);
            }
            byte[] mask=new byte[112*126];
            for(int y=0;y<126;y++)for(int x=0;x<112;x++)
                mask[y*112+x]=(byte)(bitmap.GetPixel(x,y).A>90?1:0);
            Check(mask.Count(v=>v!=0)>30,"artwork must not be blank");
            return Convert.ToBase64String(sha.ComputeHash(mask));
        }
    }

    void RodArtTests(StringBuilder log,int expected){
        var rods=new HashSet<string>();
        var spools=new HashSet<string>();
        var old=g;
        try{
            using(var sha=SHA256.Create()){
                for(int family=0;family<6;family++)
                    for(int id=0;id<ShopLimit(family);id++)
                        Check(rods.Add(ProductSilhouette(family,id,sha)),"duplicate uncolored rod shape "+family+"/"+id);
                for(int id=0;id<ShopLimit(LineSlot);id++)
                    Check(spools.Add(ProductSilhouette(LineSlot,id,sha)),"duplicate uncolored spool shape "+id);
            }
            using(var sheet=new Bitmap(1550,1050)){
                using(var draw=Graphics.FromImage(sheet)){
                    g=draw;g.Clear(Color.FromArgb(37,36,33));
                    Txt("Тихая заводь   /   Геометрия снастей",36,37,29,ReferenceText);
                    Txt("18 из "+expected+" удилищ и 15 из "+ShopLimit(LineSlot)+" упаковок лески. Кадры из игры.",38,76,15,ReferenceMuted);
                    for(int family=0;family<6;family++){
                        int x=36+249*family;
                        Txt(category[family],x,115,16,ReferenceAccent);
                        for(int row=0;row<3;row++){
                            int y=135+185*row,id=(row*7+family*2)%ShopLimit(family);
                            Box(x,y,228,169,0x4b4945);
                            RodPortrait(family,id,x+9,y+8,209,111);
                            Line(x+11,y+129,x+216,y+129,ReferenceLine,.8f);
                            Txt(ItemName(family,id),x+114,y+149,15,ReferenceText,true,1,206);
                        }
                    }
                    Txt("Разные формы намотки и упаковки",38,707,17,ReferenceAccent);
                    for(int k=0;k<15;k++){
                        int x=36+99*k,y=744,id=(k*7)%ShopLimit(LineSlot);
                        Box(x,y,92,245,0x4b4945);
                        LinePortrait(id,x+3,y+22,86,125);
                        Line(x+6,y+156,x+86,y+156,ReferenceLine,.8f);
                        Txt(LineMaterial(id),x+46,y+175,11,ReferenceAccent,true,0,85);
                        Txt(LineDiameterUm(id)/1000d+" мм",x+46,y+198,11,ReferenceText,true,0,85);
                        Txt(LinePackMeters(id)+" м",x+46,y+220,11,ReferenceMuted,true,0,85);
                    }
                }
                sheet.Save("tests/rod-models.png",ImageFormat.Png);
            }
        }finally{g=old;}
        Check(rods.Count==expected,"all rod shapes are unique");
        log.AppendLine(rods.Count+" distinct uncolored rod silhouettes / "+spools.Count+" distinct spool packages OK");
    }

}
