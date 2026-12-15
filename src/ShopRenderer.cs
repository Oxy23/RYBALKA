using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;

partial class Game {
    int shopBackdropScene=-1;
    Rectangle shopViewport;
    void ShopBackdrop(float scale,int x0,int y0){
        int scene=(place*4+season)*WaterSectorCount+waterSector;
        var viewport=new Rectangle(x0,y0,(int)Math.Round(1280*scale),(int)Math.Round(720*scale));
        if(shopBackdropScene==scene&&shopViewport==viewport)return;
        using(var layer=Graphics.FromImage(dialogBase)){
            g=layer;g.Clear(C(Ink));
            g.SetClip(viewport);g.TranslateTransform(x0,y0);g.ScaleTransform(scale,scale);
            FieldBackdrop();
        }
        shopBackdropScene=scene;shopViewport=viewport;
    }

    // The catalogues are immutable, but the filtered order is player-specific.
    // Compare the actual inputs (not a lossy hash or just the item count).
    // The latest result serves both the wheel event and the subsequent paint.
    sealed class ShopList {
        internal int[] ids,makers;
        internal IGrouping<string,int>[] families;
        internal int nextRow=-1,nextItem,cardWidth;
        int tab,scope,filter,sort,brand,material,coins,level,sonar;
        bool bait,natural;
        string query,family,options;
        int[] owned,line,stock;
        HashSet<int> lures;
        static bool Equal(int[] a,int[] b){
            for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
            return true;
        }
        internal bool Matches(Game s){
            return tab==s.tab&&scope==s.shopScope&&brand==s.shopBrand&&material==s.shopMaterial&&
                query==s.shopQuery&&bait==s.shopBaitOpen&&natural==s.shopNatural&&family==s.shopBaitFamily&&
                filter==(bait?s.shopBaitFilter:s.shopFilter)&&sort==(bait?s.shopBaitSort:s.shopSort)&&
                options==s.BagFoods(s.ShopCurrentMethod)&&coins==s.coins&&level==s.AnglerLevel&&
                sonar==s.upgrades[4]&&Equal(owned,s.owned)&&Equal(line,s.looseLine)&&
                Equal(stock,s.naturalStock)&&lures.SetEquals(s.catalogBaitOwned);
        }
        internal ShopList(Game s){
            tab=s.tab;scope=s.shopScope;brand=s.shopBrand;material=s.shopMaterial;
            query=s.shopQuery;bait=s.shopBaitOpen;natural=s.shopNatural;family=s.shopBaitFamily;
            filter=bait?s.shopBaitFilter:s.shopFilter;sort=bait?s.shopBaitSort:s.shopSort;
            options=s.BagFoods(s.ShopCurrentMethod);coins=s.coins;level=s.AnglerLevel;sonar=s.upgrades[4];
            ids=bait?s.ShopBaitProducts():s.ShopVisibleProducts();
            if(bait){
                families=s.ShopBaitRange().GroupBy(BaitClass)
                    .OrderBy(f=>ShopBaitFamilyRank(f.Key)).ThenBy(f=>f.Key,StringComparer.CurrentCultureIgnoreCase).ToArray();
            }else{
                var gear=brand>=0?s.ShopVisibleProducts(false):ids.Where(id=>id>=0);
                makers=new[]{-1}.Concat(gear.Select(id=>ShopManufacturer(ShopSlot(id),ShopLevel(id)))
                    .Distinct().OrderBy(i=>i)).ToArray();
            }
            owned=(int[])s.owned.Clone();line=(int[])s.looseLine.Clone();stock=(int[])s.naturalStock.Clone();
            lures=new HashSet<int>(s.catalogBaitOwned);
        }
    }
    ShopList lastShopList;
    ShopList CurrentShopList(){
        if(lastShopList==null||!lastShopList.Matches(this))lastShopList=new ShopList(this);
        return lastShopList;
    }

    // A clipped row is still painted in full in its cache. Two shared skins
    // carry hover; the portrait/label layer varies only by id, ownership and
    // level lock. Quantity, stock and every click target stay live.
    const int ShopPad=2;
    bool ShopCardSize(out int w,out int h){
        w=(int)Math.Ceiling((ShopCardW+2*ShopPad)*ratio);
        h=(int)Math.Ceiling((ShopCardH+2*ShopPad)*ratio);
        // Always leave room for four visible rows, both skins and a spare row.
        return g==surface&&w>0&&h>0&&(long)w*h*4<=ThumbnailBudget/32;
    }
    void PaintShopProduct(int slot,int id,int x,int y,bool owns,bool locked){
        if(slot==BagFood)ShopBaitFace(id,x,y,owns);
        else ShopGearFace(slot,id,x,y,owns,locked);
    }
    Bitmap ShopCardLayer(int slot,int id,int w,int h,bool owns,bool locked){
        // Negative logical width distinguishes a layer from a bag thumbnail.
        var key=Tuple.Create(slot,id,-1-(owns?1:0)-(locked?2:0),(int)Math.Round(ratio*10000),w,h);
        Bitmap image=FindThumbnail(key);
        if(image!=null)return image;
        image=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
        var live=g;
        try{
            using(var target=Graphics.FromImage(image)){
                g=target;g.ScaleTransform(ratio,ratio);g.TextRenderingHint=live.TextRenderingHint;
                if(slot<0)StoreTile(ShopPad,ShopPad,id!=0);
                else PaintShopProduct(slot,id,ShopPad,ShopPad,owns,locked);
            }
        }catch{image.Dispose();throw;}
        finally{g=live;}
        StoreThumbnail(key,image);
        return image;
    }
    void DrawShopProduct(int slot,int id,int x,int y,bool over,bool owns,bool locked){
        int w,h;
        if(!ShopCardSize(out w,out h)){
            StoreTile(x,y,over);PaintShopProduct(slot,id,x,y,owns,locked);
            return;
        }
        Bitmap skin=ShopCardLayer(-1,over?1:0,w,h,false,false);
        Bitmap face=ShopCardLayer(slot,id,w,h,owns,locked);
        int dx=(int)Math.Round((x-ShopPad)*ratio+ox),dy=(int)Math.Round((y-ShopPad)*ratio+oy);
        var saved=g.Save();
        try{g.ResetTransform();g.DrawImageUnscaled(skin,dx,dy);g.DrawImageUnscaled(face,dx,dy);}
        finally{g.Restore(saved);}
    }

    // At most one extra row. A fast wheel can admit six expensive rods at
    // once; use spare frame time to spread that work across preceding paints.
    // GDI+ stays on the UI thread, no queue or worker survives a tab switch.
    long shopWarmUntil;
    void WarmNextShopRow(){
        int w,h;
        if(!ShopCardSize(out w,out h)||Stopwatch.GetTimestamp()>=shopWarmUntil)return;
        var list=lastShopList;
        int row=(((int)shopOffset+720-ShopGridY+ShopRowStep-1)/ShopRowStep)*ShopGridCols;
        if(row!=list.nextRow||list.cardWidth!=w){
            list.nextItem=list.nextRow=row;list.cardWidth=w;
        }
        int end=Math.Min(list.ids.Length,Math.Min(row+ShopGridCols,list.nextItem+3));
        while(list.nextItem<end&&Stopwatch.GetTimestamp()<shopWarmUntil){
            int key=list.ids[list.nextItem++];
            int slot=shopBaitOpen?BagFood:ShopSlot(key),id=shopBaitOpen?key:ShopLevel(key);
            ShopCardLayer(slot,id,w,h,slot==BagFood?OwnsBait(id):Owns(slot,id),ShopLevelLocked(slot,id));
        }
    }
}
