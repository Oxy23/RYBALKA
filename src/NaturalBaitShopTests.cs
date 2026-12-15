using System;
using System.Collections.Generic;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Windows.Forms;

partial class Game {
    void NaturalShot(string name){
        using(var picture=new Bitmap(ClientSize.Width,ClientSize.Height))
        using(var dst=Graphics.FromImage(picture)){
            OnPaint(new PaintEventArgs(dst,ClientRectangle));dst.Flush();
            // The other calls only refresh the actual WinForms hit regions.
            switch(name){
                case "natural-shop": case "natural-worms": case "natural-two-packs":
                case "natural-bought": case "natural-inspect": case "natural-assembly":
                case "natural-cart": case "natural-marine": case "natural-marine-bag":
                case "natural-backpack": case "natural-global-result": case "natural-scrolled":
                    picture.Save("tests/"+name+".png",ImageFormat.Png);
                    break;
            }
        }
    }
    void NaturalClick(int x,int y){
        var click=new MouseEventArgs(MouseButtons.Left,1,(int)Math.Round(ox+(x+.4f)*ratio),(int)Math.Round(oy+(y+.4f)*ratio),0);
        OnMouseDown(click);OnMouseUp(click);
    }
    void NaturalKey(Keys key){
        OnKeyDown(new KeyEventArgs(key));OnKeyUp(new KeyEventArgs(key));
    }
    void CheckShopCache(StringBuilder log){
        int startTab=tab,startCoins=coins,gearBits=owned[0],startSort=shopSort;
        int pack=Enumerable.Range(0,foods.Length).First(IsNaturalPack),stock=naturalStock[pack];
        try{
            ShopSelect(0);ShopChooseScope(1);shopSort=0;
            using(var capture=new Bitmap(ClientSize.Width,ClientSize.Height,PixelFormat.Format32bppRgb))
            using(var dst=Graphics.FromImage(capture)){
                Func<int,int,int> sample=delegate(int left,int top){
                    using(var paint=new PaintEventArgs(dst,ClientRectangle))OnPaint(paint);
                    dst.Flush();
                    int stamp=0;
                    for(int y=top;y<top+22;y++)for(int x=left;x<left+120;x+=2)
                        stamp=unchecked(stamp*31+capture.GetPixel((int)(ox+x*ratio),(int)(oy+y*ratio)).ToArgb());
                    return stamp;
                };
                int col=ShopGridX+ShopColStep+12;
                mx=my=-1;
                int normal=sample(col,ShopGridY+50);
                mx=col;my=ShopGridY+50;
                Check(normal!=sample(col,my),"hover changes a cached card");
                mx=my=-1;
                Check(normal==sample(col,ShopGridY+50),"no ghost highlight after pointer leaves");
                int price=sample(col,ShopGridY+186);
                owned[0]|=1<<1;
                Check(price!=sample(col,ShopGridY+186),"owned stamp replaces price on the next paint");
                owned[0]=gearBits;
                Check(price==sample(col,ShopGridY+186),"price restored after inventory reload");
                int purse=sample(1060,15);
                coins=12345;
                Check(purse!=sample(1060,15),"balance never baked into the store");
            }
            double max=ShopMaxOffset(CurrentShopList().ids.Length);
            ShopBrowseWheel(-120);
            ShopAdvanceScroll(max,shopWheelAt+.045);
            Check(shopOffset>0&&shopOffset<81.6,"wheel eases over several frames");
            ShopAdvanceScroll(max,shopWheelAt+.10);
            Check(Math.Abs(shopOffset-81.6)<.01,"wheel lands on the original target");
            ShopBrowseWheel(-120);ShopChooseScope(1);ShopAdvanceScroll(max,shopWheelAt+.10);
            Check(shopOffset==0,"changing tabs cancels wheel motion");
            shopSort=2;shopFilter=1;
            var before=CurrentShopList();
            Check(before==CurrentShopList()&&before.ids.SequenceEqual(ShopVisibleProducts()),"stable sorted shop view");
            coins=0;
            Check(CurrentShopList()!=before&&CurrentShopList().ids.SequenceEqual(ShopVisibleProducts()),"price filter refreshed");
            ShopOpenBaits(true);shopBaitFilter=3;
            Check(!CurrentShopList().ids.Contains(pack),"empty pack is not in the owned filter");
            naturalStock[pack]=1;
            Check(CurrentShopList().ids.Contains(pack),"stock update refreshes the owned filter");
            Check(thumbnailBytes<=ThumbnailBudget,"shop shares the thumbnail budget");
            log.AppendLine("Shop cache / Full HD hover, ownership, balance, sorted filters and stock refresh OK");
        }finally{
            naturalStock[pack]=stock;owned[0]=gearBits;coins=startCoins;shopSort=startSort;ShopSelect(startTab);
        }
    }
    void NaturalBaitShopTests(StringBuilder log){
        savePath=Path.GetFullPath("tests/natural-bait-fixture.txt");
        string[] extras={"",".baits",".baits.tmp",".tmp",".kits",".reels",".angler",".waters",".sectors"};
        try{
            foreach(string extra in extras)File.Delete(savePath+extra);
            FormBorderStyle=FormBorderStyle.None;ClientSize=new Size(1920,1080);
            for(int j=0;j<shopDepartments.Length;j++){
                int edge=j==0?206:shopDeptPositions[j-1]+shopDeptSizes[j-1]/2;
                Check(shopDeptPositions[j]-shopDeptSizes[j]/2>=edge&&shopDeptPositions[j]+shopDeptSizes[j]/2<=1018,
                    "shop tab cannot overlap neighbours: "+shopDepartments[j]);
            }
            season=1;SelectWater(0);StartTrip();SetGear(0);
            int start=coins,prior=bait;
            NaturalKey(Keys.B);
            Check(overlay==3,"B opens store");
            CheckShopCache(log);
            NaturalShot("natural-entry");
            Check(frame.Width==1920&&frame.Height==1080,"Full HD native shop");
            NaturalClick(705,65);
            var all=ShopBaitProducts();
            int[] packs=all.Where(IsNaturalPack).ToArray();
            Check(shopBaitOpen&&shopNatural&&all.Length==92&&all.All(i=>!BaitIsArtificial(i))&&
                  packs.Length==30&&all.GroupBy(BaitClass).Count()==6,"distinct natural bait department");
            Check(all.Count(OwnsBait)==62&&all.Where(i=>!IsNaturalPack(i)).All(i=>OwnsBait(i)&&CatalogBaitPrice(i)==0),
                "all classic natural baits remain unmetered");
            Check(packs.All(i=>!OwnsBait(i)&&CatalogBaitPrice(i)>0&&baitCatalog[i].Portions>0&&
                ShopLevel(ShopId(BagFood,i))==i&&ShopSlot(ShopId(BagFood,i))==BagFood),"new paid pack IDs and prices");
            NaturalShot("natural-shop");
            NaturalClick(110,229);
            Check(ShopBaitProducts().Length==16&&ShopBaitProducts().All(i=>BaitClass(i)=="Черви"),"16 distinct worms");
            NaturalShot("natural-worms");
            NaturalClick(337,221);
            int worm=shopBaitItem;
            Check(worm==packs[0]&&BaitBase(worm)==0&&!BagValid(0,BagFood,worm),"first worm opens in store");
            NaturalShot("natural-detail");
            NaturalClick(948,388);
            Check(shopBaitPacks==2,"quantity button selects 2");
            NaturalShot("natural-two-packs");
            NaturalClick(858,485);
            int price=2*CatalogBaitPrice(worm),qty=2*baitCatalog[worm].Portions;
            Check(coins==start-price&&naturalStock[worm]==qty&&bait==prior,"two packs only debit once, without equipping");
            NaturalShot("natural-bought");
            NaturalKey(Keys.I);NaturalShot("natural-bag");
            NaturalClick(85,429);
            Check(bagOverview&&bagCategory==6&&BagCollection(true)[6][0].id==worm,"I and natural filter display purchase");
            NaturalShot("natural-backpack");
            NaturalClick(320,220);NaturalShot("natural-inspect");
            Check(!bagOverview&&bagSlot==BagFood&&bagInspect==worm,"inspect owned bait from pack");
            NaturalClick(1160,130);
            Check(bagDraft[BagFood]==worm&&bait==prior&&naturalStock[worm]==qty,"draft neither equips nor spends");
            NaturalShot("natural-assembly");
            NaturalClick(1100,660);
            Check(overlay==0&&method==0&&bait==worm&&naturalStock[worm]==qty,"take completed rod with natural bait");
            LoadProfile();StartTrip();
            Check(bait==worm&&naturalStock[worm]==qty&&coins==start-price,"new stock, profile and rod survive reload");
            string unspent=File.ReadAllText(savePath);
            NaturalKey(Keys.I);NaturalShot("natural-idle");NaturalShot("natural-idle");NaturalKey(Keys.I);
            Check(File.ReadAllText(savePath)==unspent&&naturalStock[worm]==qty,"rendering does not consume stock");

            // The first valid cast uses one portion. A cast onto a parked
            // line is rejected; selecting or waiting never takes a second one.
            Press();Step(Goal/1.03);Release();Step(.61);
            Check(state==Play.Wait&&naturalStock[worm]==qty-1,"one portion on cast");
            double x=px,y=py;
            NaturalKey(Keys.F6);px=x;py=y;BeginWait();
            Check(SelectedRodStation==1&&state==Play.Ready&&naturalStock[worm]==qty-1,"overlap rejected before bait use");
            px=x+156;py=y;BeginWait();
            for(int i=0;i<90;i++)Step(.02);
            NaturalKey(Keys.F5);
            Check(state==Play.Wait&&naturalStock[worm]==qty-2,"two rods, two casts; parked rod never recharged");
            ClearRodStations();LoadProfile();
            Check(naturalStock[worm]==qty-2,"used portions persist");

            // Verify shared cart, material lines and paid baits together.
            NaturalKey(Keys.B);NaturalShot("natural-reentry");NaturalClick(705,65);
            NaturalShot("natural-shopping");
            NaturalClick(290,169);NaturalClick(290,169);
            Check(ShopCartQuantity(BagFood,worm)==2,"quick add individual packs");
            int line=1;
            ShopChangeLineQuantity(line,1);
            NaturalClick(1090,65);
            Check(shopCartOpen&&ShopCartTotal==price+Cost(LineSlot,line)&&ShopCartCount==3,"mixed basket exact total");
            NaturalShot("natural-cart");
            int before=LineStock(line);
            int due=ShopCartTotal;coins=due-1;
            Check(!ShopCheckout()&&coins==due-1&&naturalStock[worm]==qty-2&&LineStock(line)==before&&ShopCartCount==3,
                "insufficient funds leave both stocks and basket intact");
            coins=due;NaturalShot("natural-exact-cart");NaturalClick(1035,526);
            Check(coins==0&&naturalStock[worm]==2*qty-2&&LineStock(line)==before+LinePackMeters(line)&&ShopCartCount==0,
                "mixed-area checkout debits and credits exactly");
            LoadProfile();
            Check(coins==0&&naturalStock[worm]==2*qty-2&&LineStock(line)==before+LinePackMeters(line),
                "line stock and portions share one persisted purchase");
            coins=12000;
            Check(!ShopPurchase(new Dictionary<int,int>{{ShopId(BagFood,worm),100}})&&
                !ShopPurchase(new Dictionary<int,int>{{ShopId(BagFood,0),1}})&&
                !ShopPurchase(new Dictionary<int,int>{{ShopId(BagFood,8),1}})&&coins==12000,
                "reject bad quantities, free bait and artificial bait in pack checkout");
            naturalStock[worm]=MaxNaturalStock-1;
            Check(!ShopPurchase(new Dictionary<int,int>{{ShopId(BagFood,worm),1}})&&coins==12000&&
                naturalStock[worm]==MaxNaturalStock-1,"no stock overflow");

            // Search and tab isolation, including Russian е/ё.
            NaturalShot("natural-cart-done");NaturalClick(705,65);NaturalShot("natural-filter-entry");NaturalClick(80,125);
            foreach(char c in "зеленый червь")OnKeyPress(new KeyPressEventArgs(c));
            NaturalKey(Keys.Enter);
            Check(ShopBaitProducts().Length==1&&foods[ShopBaitProducts()[0]]=="Зелёный червь","natural text search normalizes ё");
            NaturalShot("natural-search");NaturalClick(632,65);
            Check(!shopNatural&&ShopBaitProducts().Length==161&&ShopBaitProducts().All(BaitIsArtificial),"lure tab resets natural filters");
            NaturalShot("natural-lures");NaturalClick(705,65);
            ShopBrowseWheel(-4320);
            Check(shopOffset>0,"natural aisle scrolls");
            NaturalShot("natural-scrolled");
            // The same listing also appears in global search. Back keeps
            // this result; opening the assembly drafts it without a charge.
            naturalStock[worm]=2*qty-2;
            NaturalClick(260,65);NaturalShot("natural-all");NaturalClick(80,125);
            foreach(char c in "тигровый червь")OnKeyPress(new KeyPressEventArgs(c));
            NaturalKey(Keys.Enter);
            Check(ShopVisibleProducts().SequenceEqual(new[]{ShopId(BagFood,worm)}),"global natural search");
            NaturalShot("natural-global-result");NaturalClick(340,222);
            Check(shopBaitItem==worm&&shopBaitFromCatalog,"global card opens proper bait");
            NaturalKey(Keys.Escape);
            Check(!shopBaitOpen&&shopScope==1&&shopQuery=="тигровый червь","global search retained on return");
            NaturalShot("natural-global-return");NaturalClick(340,222);
            NaturalShot("natural-direct-button");NaturalClick(860,615);
            Check(overlay==5&&!bagOverview&&bagDraft[BagFood]==worm&&naturalStock[worm]==2*qty-2,"direct to assembly with no use");
            NaturalKey(Keys.I);NaturalKey(Keys.B);
            NaturalShot("natural-store-again");NaturalClick(705,65);NaturalShot("natural-all-again");
            NaturalClick(105,359);NaturalShot("natural-marine");
            NaturalClick(335,231);
            int marine=shopBaitItem;
            Check(IsNaturalPack(marine)&&BaitBase(marine)==10&&NaturalBaitMethod(marine)<0,"sea packs identified at lake");
            NaturalShot("natural-marine-detail");NaturalClick(865,485);
            NaturalShot("natural-marine-bought");NaturalClick(1105,617);NaturalShot("natural-marine-bag");
            Check(overlay==5&&bagOverview&&BagCollection(true)[6].Any(e=>e.id==marine)&&!BagValid(0,BagFood,marine),
                "marine pack remains visible but cannot equip in freshwater");
            PanelMode(0);SelectWater(9);StartTrip();SetGear(0);
            Check(OwnsBait(marine)&&BagValid(0,BagFood,marine)&&NaturalBaitMethod(marine)==0,
                "same pack fits the marine float rod");
            bait=marine;px=640;py=550;BeginWait();
            Check(state==Play.Wait&&naturalStock[marine]==baitCatalog[marine].Portions-1,"one portion on marine cast");
            ResetRod();
            foreach(int id in packs){
                bool authorized=false,bites=false;
                foreach(int water in new[]{0,9})foreach(int time in new[]{1,3}){
                    season=time;SelectWater(water);
                    int candidate=NaturalBaitMethod(id);
                    if(candidate<0)continue;
                    authorized=true;SetGear(candidate);
                    if(local[place].Any(speciesId=>Chance(speciesId,700,460,id,2)>0))bites=true;
                }
                Check(authorized&&bites,"each pack works on a real rig with eligible fish: "+foods[id]);
            }
            PanelMode(0);
            int live=packs.First(i=>BaitBase(i)==5);
            season=3;SelectWater(0);StartTrip();SetGear(8);
            Check(ShopPurchase(new Dictionary<int,int>{{ShopId(BagFood,live),1}}),"buy live bait");
            bait=live;px=feetX=ax=760;py=feetY=ay=385;
            holes.Add(new Hole(ax,ay));Press();Release();
            Check(TrapCount==1&&holes[0].trapBait==live&&naturalStock[live]==baitCatalog[live].Portions-1,"one portion for trap placement");
            Press();Release();
            Check(TrapCount==0&&naturalStock[live]==baitCatalog[live].Portions-1,"removing trap does not charge");
            SetGear(6);bait=worm;naturalStock[worm]=1;
            Press();Release();
            Check(state==Play.Wait&&!OwnsBait(worm)&&bait==worm,"last portion stays on hook");
            ResetRod();Press();Release();
            Check(state==Play.Ready&&naturalStock[worm]==0&&OwnsBait(bait)&&!IsNaturalPack(bait),
                "no negative stock or phantom cast when depleted");
            Press();Release();
            Check(state==Play.Wait&&OwnsBait(bait)&&!IsNaturalPack(bait),"free alternative is immediately usable");

            // The old profile has no natural extension and may have a legacy
            // .baits list with an artificial purchase which must be preserved.
            File.WriteAllText(savePath,string.Join(" ",unspent.Split(' ').Take(LineBaseFields+LineProfileFields)));
            File.WriteAllText(savePath+".baits","78 79");
            LoadProfile();
            Check(naturalStock.All(n=>n==0)&&OwnsBait(78)&&OwnsBait(79)&&all.Count(OwnsBait)==62,
                "legacy paid lures, all old free bait and starter kits survive");
            log.AppendLine("Natural shop: Full HD B / 92 baits, 30 packs, 16 worms / 2 packs / I / equip / cart & profile / parked rod / tip-up / last portion OK");
        }finally{
            foreach(string extra in extras)File.Delete(savePath+extra);
        }
    }
}
