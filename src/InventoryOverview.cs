using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

partial class Game {
    bool bagOverview=true,bagSearchFocus;
    int bagCategory=-1,bagScroll;
    string bagSearch="";
    const int BagBodyX=315,BagBodyY=153,BagBodyW=852,BagBodyH=471,BagColumns=5;
    static readonly string[] bagGroupNames={"Удилища","Катушки","Лески","Крючки","Балансиры и блёсны","Инструменты","Наживки"};
    static readonly int[][] bagGroupSlots={new[]{0,1,2,3,4,5},new[]{7},new[]{6},new[]{8},new[]{9,10},new[]{11,12},new[]{BagFood}};
    readonly Dictionary<int,Bitmap> bagOverviewIcons=new Dictionary<int,Bitmap>();
    struct BagEntry {
        public int slot,id;
        public BagEntry(int s,int i){slot=s;id=i;}
    }

    void BagOpenOverview(){
        bagOverview=true;bagCategory=-1;bagScroll=0;bagSearch="";bagSearchFocus=false;
    }
    void BagOpenAssembly(){
        bagOverview=false;bagSearchFocus=false;
        bagViewMethod=-1;
    }
    bool BagBackToOverview(){
        if(overlay!=5)return false;
        if(!bagOverview){bagOverview=true;Invalidate();return true;}
        if(bagSearchFocus){bagSearchFocus=false;Invalidate();return true;}
        return false;
    }
    bool BagSearchKey(Keys k){
        if(!bagOverview||!bagSearchFocus)return false;
        if(k==Keys.Escape||k==Keys.Enter){bagSearchFocus=false;Invalidate();return true;}
        if(k==Keys.Back){
            if(bagSearch.Length>0)bagSearch=bagSearch.Substring(0,bagSearch.Length-1);
            bagScroll=0;Invalidate();
        }
        // While editing, letters/digits must not leak into game shortcuts.
        return true;
    }
    bool BagSearchChar(char c){
        if(!bagOverview||!bagSearchFocus)return false;
        if(!char.IsControl(c)&&bagSearch.Length<36){bagSearch+=c;bagScroll=0;Invalidate();}
        return true;
    }
    bool BagEntryFits(int m,int slot,int id){
        return BagSlots(m).Contains(slot)&&BagValid(m,slot,id);
    }
    void BagOpenEntry(int slot,int id){
        if(!BagEntryFits(bagMethod,slot,id)){
            int first=-1;
            for(int m=0;m<gear.Length;m++){
                if(!BagEntryFits(m,slot,id))continue;
                if(first<0)first=m;
                if(BagAvailable(m)){first=m;break;}
            }
            if(first<0)return;
            BagMethod(first);
        }
        BagOpenAssembly();
        bagSlot=slot;
        int pos=Array.IndexOf(BagVisibleIds(),id);
        bagViewMethod=bagMethod;bagViewSlot=slot;bagViewDraft=bagDraft;
        bagInspect=id;bagPage=Math.Max(0,pos/BagPageSize);
        bagNote="";
    }
    BagEntry[][] BagCollection(bool filter){
        string query=bagSearch.Trim().ToLowerInvariant().Replace('ё','е');
        bool search=filter&&query.Length>0;
        var groups=new BagEntry[bagGroupSlots.Length][];
        for(int i=0;i<groups.Length;i++){
            var items=new List<BagEntry>();
            foreach(int s in bagGroupSlots[i]){
                int limit=s==BagFood?foods.Length:ShopLimit(s);
                for(int id=0;id<limit;id++){
                    bool have=s==BagFood?Enumerable.Range(0,gear.Length).Any(m=>BagEntryFits(m,s,id)):Owns(s,id);
                    if(!have)continue;
                    if(search){
                        string label=BagName(s,id)+(s==BagFood?"":(" "+category[s]))+" "+bagGroupNames[i];
                        if(!label.ToLowerInvariant().Replace('ё','е').Contains(query))continue;
                    }
                    items.Add(new BagEntry(s,id));
                }
            }
            groups[i]=items.ToArray();
        }
        return groups;
    }
    int BagExtent(BagEntry[][] groups){
        int height=0;
        for(int i=0;i<groups.Length;i++){
            if(bagCategory>=0&&i!=bagCategory||groups[i].Length==0)continue;
            height+=30+118*(int)Math.Ceiling(groups[i].Length/(double)BagColumns)+8;
        }
        return height;
    }
    void BagScrollBy(int delta){
        int max=Math.Max(0,BagExtent(BagCollection(true))-BagBodyH);
        bagScroll=Math.Max(0,Math.Min(max,bagScroll+delta));
        Invalidate();
    }

    void InventoryOverview(){
        BagEntry[][] all=BagCollection(false),groups=bagSearch.Trim().Length==0?all:BagCollection(true);
        BagOverviewSidebar(all,groups);
        int height=BagExtent(groups),max=Math.Max(0,height-BagBodyH);
        bagScroll=Math.Max(0,Math.Min(max,bagScroll));
        Tile(BagBodyX,BagBodyY,BagBodyW,BagBodyH,BagDeep,255,6);
        GraphicsState saved=g.Save();
        try{
            g.SetClip(new Rectangle(BagBodyX,BagBodyY,BagBodyW,BagBodyH),CombineMode.Intersect);
            int y=BagBodyY-bagScroll;
            for(int i=0;i<groups.Length;i++){
                var items=groups[i];
                if((bagCategory>=0&&i!=bagCategory)||items.Length==0)continue;
                if(y>=BagBodyY-28&&y<BagBodyY+BagBodyH){
                    Box(BagBodyX+11,y+12,3,13,Aqua);
                    Txt(bagGroupNames[i].ToUpperInvariant(),BagBodyX+22,y+19,14,Light,false,1,430);
                    Txt(items.Length.ToString(),BagBodyX+BagBodyW-27,y+19,14,BagMuted,true);
                }
                y+=31;
                for(int j=0;j<items.Length;j++){
                    int cellY=y+j/BagColumns*118;
                    if(cellY+110<=BagBodyY||cellY>=BagBodyY+BagBodyH)continue;
                    BagOverviewCard(items[j],BagBodyX+9+j%BagColumns*167,cellY);
                }
                y+=118*(int)Math.Ceiling(items.Length/(double)BagColumns)+7;
            }
            if(height==0){
                Txt(bagSearch.Trim().Length>0?"Ничего не найдено":"Нет предметов в разделе",740,340,21,Light,true);
                Txt(bagSearch.Trim().Length>0?"Попробуйте другое название или категорию":"Новые покупки появятся здесь",740,373,15,Ice,true);
            }
        }finally{g.Restore(saved);}
        BagOverviewScrollbar(max,height);
        int found=bagCategory<0?groups.Sum(x=>x.Length):groups[bagCategory].Length;
        Txt("Предметов: "+found,324,642,14,Ice);
        Txt("ЛКМ  Осмотреть предмет     •     Колесо  Прокрутка",744,642,14,BagMuted,true);
        Txt("Esc  Закрыть",1163,642,14,Ice,true,1,132);
    }
    void BagOverviewSidebar(BagEntry[][] all,BagEntry[][] filtered){
        int x=96,w=208;
        Tile(x,BagBodyY,w,BagBodyH,BagDeep,255,6);
        Txt("ФИЛЬТРЫ",x+13,172,13,Ice);
        Tile(x+11,190,w-22,36,bagSearchFocus?0x2d594f:BagTile,255,5);
        Oval(x+26,205,10,10,BagMuted,255,false,1.3f);
        Line(x+30,209,x+33,212,BagMuted,1.4f);
        string label=bagSearch.Length==0&&!bagSearchFocus?"Поиск по названию":bagSearch+(bagSearchFocus?"│":"");
        if(bagSearch.Length>0)while(label.Length>1&&g.MeasureString(label,Face(14)).Width>128)label=label.Substring(1);
        Txt(label,x+40,207,14,bagSearch.Length==0&&!bagSearchFocus?BagMuted:Light,false,1,128);
        Hit(x+11,190,w-50,36,()=>{bagSearchFocus=true;});
        if(bagSearch.Length>0){
            Txt("×",x+w-24,207,19,Light,true);
            Hit(x+w-37,190,25,36,()=>{bagSearch="";bagScroll=0;bagSearchFocus=true;});
        }else Hit(x+w-37,190,25,36,()=>{bagSearchFocus=true;});
        if(bagSearchFocus){Box(x+16,224,w-34,1,Aqua);Txt("Enter   Готово",x+14,237,12,Aqua);}
        int total=all.Sum(g=>g.Length),matches=filtered.Sum(g=>g.Length);
        for(int i=-1;i<bagGroupNames.Length;i++){
            int categoryFilter=i,y=251+(i+1)*32;
            string name=i<0?"Все предметы":bagGroupNames[i];
            int count=i<0?matches:filtered[i].Length;
            bool on=i==bagCategory;
            Tile(x+11,y,w-22,29,on?0x2b5b67:Over(x+11,y,w-22,29)?BagRim:0x142f46,255,4);
            if(on)Box(x+12,y+4,3,21,Aqua);
            Txt(name,x+20,y+14,15,on?Light:Ice,false,1,142);
            Txt(count.ToString(),x+w-29,y+14,14,on?Aqua:BagMuted,true,1,38);
            Hit(x+11,y,w-22,29,()=>{bagCategory=categoryFilter;bagScroll=0;bagSearchFocus=false;});
        }
        Box(x+12,520,w-24,1,BagRim);
        Txt("В рюкзаке: "+total+" видов",x+14,538,13,BagMuted);
        Btn(x+11,559,w-22,44,"Текущая сборка",()=>BagOpenAssembly(),false,15);
    }
    void BagOverviewCard(BagEntry entry,int x,int y){
        int slot=entry.slot,id=entry.id;
        bool active=slot==BagFood?id==bait:
            slot==12?IceJig&&Owns(slot,id):BagSlots(method).Contains(slot)&&equipped[slot]==id;
        bool over=Over(x,Math.Max(y,BagBodyY),159,Math.Min(y+110,BagBodyY+BagBodyH)-Math.Max(y,BagBodyY));
        Tile(x,y,159,110,over?Gold:active?0x38766d:BagRim,255,5);
        Tile(x+1,y+1,157,108,over?0x264858:0x132f45,255,4);
        Tile(x+4,y+4,151,64,over?0x284e5d:BagTile,255,4);
        DrawBagOverviewIcon(slot,id,x+6,y+5);
        if(active){Tile(x+8,y+7,49,17,0x14505a,237,4);Txt("Снасть",x+32,y+15,11,Aqua,true);}
        Txt(BagName(slot,id),x+79,y+80,14,Light,true,1,151);
        string fact=slot==BagFood?"Стартовый запас":slot==6?LineStock(id)+" м в запасе":Stat(slot,id);
        Txt(fact,x+79,y+99,12,slot==6?Aqua:Ice,true,1,151);
        int top=Math.Max(y,BagBodyY),bottom=Math.Min(y+110,BagBodyY+BagBodyH);
        Hit(x,top,159,bottom-top,()=>BagOpenEntry(slot,id));
    }
    void DrawBagOverviewIcon(int slot,int id,int x,int y){
        int key=slot*40+id;
        Bitmap image;
        if(!bagOverviewIcons.TryGetValue(key,out image)){
            if(bagOverviewIcons.Count==0)
                Disposed+=(sender,args)=>{
                    foreach(var icon in bagOverviewIcons.Values)icon.Dispose();
                    bagOverviewIcons.Clear();
                };
            // Cache only visible models as they are browsed; full-resolution
            // vectors are still drawn in the inspection window.
            image=new Bitmap(147,61,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            Graphics live=g;
            using(var target=Graphics.FromImage(image)){
                g=target;
                try{TacklePortrait(slot,id,0,0,147,61);}
                finally{g=live;}
            }
            bagOverviewIcons[key]=image;
        }
        g.DrawImage(image,x,y,147,61);
    }
    void BagOverviewScrollbar(int max,int height){
        const int x=1175,w=8,y=BagBodyY,h=BagBodyH;
        Tile(x,y,w,h,0x0d2539,255,2);
        if(max<=0)return;
        int size=Math.Max(32,h*BagBodyH/height),pos=y+(h-size)*bagScroll/max;
        Tile(x,pos,w,size,Over(x-5,y,w+10,h)?Aqua:0x678e9d,255,2);
        Hit(x-3,y,w+13,h,()=>{
            int target=(int)Math.Round((my-y-size/2.0)*max/(h-size));
            BagScrollBy(target-bagScroll);
        });
    }
}
