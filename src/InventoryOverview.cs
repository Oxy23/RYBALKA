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
    const int BagBodyX=273,BagBodyY=92,BagBodyW=970,BagBodyH=628,BagColumns=8;
    const int BagRefInk=0x262724,BagRefCard=0x464642,BagRefLight=0xf5f4ee;
    const int BagRefLabel=0xd4d3cb,BagRefLine=0xc6c6bf,BagRefActive=0xc0cf43;
    const int BagRefCardW=107,BagRefCardH=207,BagRefPitchX=123,BagRefPitchY=223;
    static readonly int[] bagOrder={0,1,3,2,7,8,9,10,13,4,11,14,15,16,17,18,12,6,5};
    static readonly int[] bagSidebar={0,1,3,2,4,13,6,5};
    static readonly string[] bagGroupNames={"Удилища","Катушки","Леска","Крючки","Балансиры","Инструменты","Наживка","Вертушки","Колебалки","Воблеры","Силикон","Зимние блёсны","Другие приманки","Вибы","Мормышки","Мушки","Пилькеры","Попперы" ,"Спиннербейты"};
    static readonly int[][] bagGroupSlots=BuildBagGroupSlots();
    static int[][] BuildBagGroupSlots(){
        var slots=new int[bagGroupNames.Length][];
        for(int i=0;i<slots.Length;i++)slots[i]=new[]{BagFood};
        slots[0]=new[]{0,1,2,3,4,5};slots[1]=new[]{7};slots[2]=new[]{6};slots[3]=new[]{8};
        slots[4]=new[]{9,BagFood};slots[5]=new[]{11,12};slots[11]=new[]{10,BagFood};
        return slots;
    }
    static int BagFoodGroup(int id){
        if(!BaitIsArtificial(id))return 6;
        string family=BaitClass(id);
        if(family=="Раттлины")return 13;
        int n=Array.IndexOf(bagGroupNames,family);
        return n==4||n>=7?n:12;
    }
    bool BagCategoryIncludes(int cat){return bagCategory<0||bagCategory==cat||bagCategory==4&&(cat==4||cat>=7);}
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
    bool BaitPresentInWater(int id){
        char symbol=BaitSymbol(id);for(int m=0;m<gear.Length;m++)if(BagFoods(m).IndexOf(symbol)>=0)return true;
        return false;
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
                    if(s==BagFood&&BagFoodGroup(id)!=i)continue;
                    bool have=s==BagFood?OwnsBait(id)&&BaitPresentInWater(id):Owns(s,id);
                    if(!have)continue;
                    if(search){
                        string label=BagName(s,id)+(s==BagFood?" "+BaitClass(id):(" "+category[s]))+" "+bagGroupNames[i];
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
        int height=20;
        foreach(int i in bagOrder){
            if(!BagCategoryIncludes(i)||groups[i].Length==0)continue;
            height+=40+BagRefPitchY*(int)Math.Ceiling(groups[i].Length/(double)BagColumns)+13;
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
        GraphicsState saved=g.Save();
        try{
            g.SetClip(new Rectangle(BagBodyX,BagBodyY,BagBodyW,BagBodyH),CombineMode.Intersect);
            int y=BagBodyY+20-bagScroll;
            foreach(int i in bagOrder){
                var items=groups[i];
                if(!BagCategoryIncludes(i)||items.Length==0)continue;
                if(y>=BagBodyY-28&&y<BagBodyY+BagBodyH){
                    Txt(bagGroupNames[i],BagBodyX,y+12,16,BagRefLight,false,0);
                    Box(BagBodyX,y+30,BagBodyW-1,1,BagRefLine,232);
                }
                y+=40;
                for(int j=0;j<items.Length;j++){
                    int cellY=y+j/BagColumns*BagRefPitchY;
                    if(cellY+BagRefCardH<=BagBodyY||cellY>=BagBodyY+BagBodyH)continue;
                    BagOverviewCard(items[j],BagBodyX+j%BagColumns*BagRefPitchX,cellY);
                }
                y+=BagRefPitchY*(int)Math.Ceiling(items.Length/(double)BagColumns)+13;
            }
            if(height==20){
                Txt(bagSearch.Trim().Length>0?"Ничего не найдено":"Нет предметов в разделе",740,300,17,BagRefLight,true);
                Txt(bagSearch.Trim().Length>0?"Попробуйте другое название":"Новые покупки появятся здесь",740,324,13,BagRefLabel,true);
            }
        }finally{g.Restore(saved);}
        BagOverviewScrollbar(max,height);
    }
    void BagOverviewSidebar(BagEntry[][] all,BagEntry[][] filtered){
        const int x=82,w=138;
        int total=all.Sum(groupEntries=>groupEntries.Length),matches=filtered.Sum(groupEntries=>groupEntries.Length);
        BagRefRail(130,0,false,()=>PanelMode(3));
        BagRefRail(169,1,true,()=>{bagCategory=-1;bagScroll=0;bagSearchFocus=false;});
        BagRefRail(208,2,false,()=>PanelMode(6));
        BagRefRail(247,3,false,()=>BagOpenAssembly());
        BagRefRail(688,4,false,()=>PanelMode(2));

        Box(236,116,3,522,BagRefLine);
        Txt("Ёмкость",x,124,16,BagRefLight,false,0);
        Box(x,141,w,1,BagRefLine);
        Box(x,153,w,11,0x53544b,216);
        Txt("∞",x+w/2,158,15,BagRefLight,true);
        Txt(total.ToString(),x,177,11,BagRefLight,false,0);

        Box(x,203,w,22,bagSearchFocus?BagRefActive:0x9b9b92,235);
        Box(x+1,204,w-2,20,BagRefInk,255);
        Oval(x+9,212,7,7,BagRefLabel,255,false,1.3f);
        Line(x+12,215,x+14,217,BagRefLabel,1.4f);
        string label=bagSearch.Length==0&&!bagSearchFocus?"Поиск…":bagSearch+(bagSearchFocus?"│":"");
        if(bagSearch.Length>0)while(label.Length>1&&g.MeasureString(label,Face(11)).Width>108)label=label.Substring(1);
        Txt(label,x+18,213,11,BagRefLight,false,0,108);
        Hit(x,202,w-19,24,()=>{bagSearchFocus=true;});
        if(bagSearch.Length>0){
            Txt("×",x+w-9,213,15,BagRefLight,true);
            Hit(x+w-19,201,21,26,()=>{bagSearch="";bagScroll=0;bagSearchFocus=true;});
        }else Hit(x+w-19,201,21,26,()=>{bagSearchFocus=true;});

        Txt("Предметы",x,253,16,BagRefLight,false,0);
        Box(x,271,w,1,BagRefLine);
        for(int j=-1;j<bagSidebar.Length;j++){
            int categoryFilter=j<0?-1:bagSidebar[j],y=304+(j+1)*20;
            string name=j<0?"Все":categoryFilter==4?"Приманки":bagGroupNames[categoryFilter];
            int count=j<0?matches:categoryFilter==4?filtered[4].Length+filtered.Skip(7).Sum(groupEntries=>groupEntries.Length):filtered[categoryFilter].Length;
            bool on=categoryFilter==bagCategory,hover=Over(x,y-9,w,19);
            if(on)BagRefArrow(x+3,y,BagRefActive);
            Txt(name,x+17,y,12,on||hover?BagRefLight:BagRefLabel,false,0,w-33);
            if(on||hover||bagSearch.Length>0)BagRefRight(count.ToString(),x+w,y,10,on?BagRefActive:BagRefLabel);
            Hit(x,y-9,w,19,()=>{bagCategory=categoryFilter;bagScroll=0;bagSearchFocus=false;});
        }
        BagFlatButton(x,486,w,25,"Текущая сборка",()=>BagOpenAssembly());
        BagFlatButton(x,519,w,25,"Магазин",()=>PanelMode(3));
        BagFlatButton(x,552,w,25,"Профиль",()=>PanelMode(6));
        Txt("Колесо   Прокрутка",x,632,10,BagRefLabel,false,0);
        Txt("ЛКМ   Осмотреть",x,650,10,BagRefLabel,false,0);
    }
    void BagRefArrow(int x,int y,int c){
        using(var b=new SolidBrush(C(c)))g.FillPolygon(b,new[]{new Point(x,y-5),new Point(x+5,y),new Point(x,y+5)});
    }
    void BagRefRail(int y,int kind,bool active,Action action){
        const int x=42;
        int color=active?BagRefActive:Over(x-17,y-17,34,34)?BagRefLight:0xbdbeb6;
        Oval(x,y,24,24,color,255,false,2.2f);
        if(kind==0){
            Line(x-7,y-1,x+7,y-1,color,1.4f);Line(x-7,y-1,x-5,y+5,color,1.4f);
            Line(x+7,y-1,x+5,y+5,color,1.4f);Line(x-5,y+5,x+5,y+5,color,1.4f);Line(x-4,y-5,x+4,y-5,color,1.4f);
        }else if(kind==1){
            Box(x-5,y-4,10,9,color);Box(x-3,y-6,6,4,color);Box(x-3,y,6,1,BagRefInk);
        }else if(kind==2){
            Oval(x,y-3,6,6,color,255,true);Oval(x,y+4,11,5,color,255,true);
        }else if(kind==3){
            Line(x-5,y+6,x+6,y-6,color,1.7f);Line(x-6,y+3,x+3,y-6,color,.9f);
            Oval(x-1,y+2,4,4,color,255,false,1.0f);
        }else Txt("?",x,y,16,color,true);
        Hit(x-16,y-16,32,32,action);
    }
    void BagFlatButton(int x,int y,int w,int h,string label,Action action,bool strong=false,int size=12){
        bool over=Over(x,y,w,h);
        Box(x,y,w,h,strong?BagRefActive:over?BagRefLine:0x65655c,230);
        Box(x+1,y+1,w-2,h-2,strong?0xa9b63b:over?0x56574c:0x35362f,255);
        Txt(label,x+w/2,y+h/2,size,strong?0x1b2011:BagRefLight,true,1,w-10);
        Hit(x,y,w,h,action);
    }
    void BagRefRight(string s,int right,int y,int size,int c){
        using(var f=new StringFormat(StringFormat.GenericTypographic)){
            f.Alignment=StringAlignment.Far;f.LineAlignment=StringAlignment.Center;f.FormatFlags=StringFormatFlags.NoWrap;
            using(var b=new SolidBrush(C(c)))g.DrawString(s,Face(size,0),b,new PointF(right,y),f);
        }
    }
    void BagOverviewCard(BagEntry entry,int x,int y){
        int slot=entry.slot,id=entry.id;
        bool active=slot==BagFood?id==bait:
            slot==12?IceJig&&Owns(slot,id):BagSlots(method).Contains(slot)&&equipped[slot]==id;
        int top=Math.Max(y,BagBodyY),bottom=Math.Min(y+BagRefCardH,BagBodyY+BagBodyH);
        bool over=Over(x,top,BagRefCardW,bottom-top);
        Box(x,y,BagRefCardW,BagRefCardH,over?0x575751:BagRefCard,208);
        DrawBagOverviewIcon(slot,id,x+5,y+5,BagRefCardW-10,94);
        Oval(x+14,y+14,10,10,BagRefLight,255,false,1.0f);
        Txt("i",x+14,y+13,9,BagRefLight,true,1);
        if(active){
            for(int j=0;j<3;j++){
                Box(x+9+j*2,y+22+j*2,7,1,BagRefActive);
                Box(x+9+j*2,y+22+j*2,1,7,BagRefActive);
            }
            Box(x+13,y+32,7,1,BagRefActive);Box(x+19,y+26,1,7,BagRefActive);
        }
        BagCardStats(slot,id,x,y);
        Box(x+5,y+150,BagRefCardW-10,1,BagRefLine,233);
        string group=slot==BagFood?BaitClass(id):category[slot];
        Txt(group,x+BagRefCardW/2,y+168,9,BagRefLight,true,1,BagRefCardW-10);
        string name=BagName(slot,id);
        int split=BagNameSplit(name,BagRefCardW-9,11);
        if(split<name.Length){
            Txt(name.Substring(0,split),x+BagRefCardW/2,y+181,11,BagRefLight,true,1,BagRefCardW-8);
            Txt(name.Substring(split).TrimStart((char[])null),x+BagRefCardW/2,y+194,11,BagRefLight,true,1,BagRefCardW-8);
        }else Txt(name,x+BagRefCardW/2,y+185,11,BagRefLight,true,1,BagRefCardW-8);
        if(slot<6||slot==6||slot==7){
            int w=slot==6?(int)(BagRefCardW*Clamp(LineStock(id)/(double)Math.Max(1,LinePackMeters(id)),0,1)):BagRefCardW;
            Box(x,y+BagRefCardH-4,BagRefCardW,4,0xa0a194);
            if(w>0)Box(x,y+BagRefCardH-4,w,4,BagRefActive);
        }
        if(over){
            Box(x,y,BagRefCardW,1,BagRefLight);Box(x,y+BagRefCardH-1,BagRefCardW,1,BagRefLight);
            Box(x,y,1,BagRefCardH,BagRefLight);Box(x+BagRefCardW-1,y,1,BagRefCardH,BagRefLight);
        }
        Hit(x,top,BagRefCardW,bottom-top,()=>BagOpenEntry(slot,id));
    }
    int BagNameSplit(string name,int max,int size){
        if(g.MeasureString(name,Face(size,1)).Width<=max)return name.Length;
        int split=name.IndexOf(' ');
        if(split<=0)return name.Length;
        for(int next=name.IndexOf(' ',split+1);next>0;next=name.IndexOf(' ',next+1)){
            if(g.MeasureString(name.Substring(0,next),Face(size,1)).Width>max)break;
            split=next;
        }
        return split;
    }
    void BagCardStats(int s,int id,int x,int y){
        if(s<6){
            BagCardFact("Длина",SpecDecimal(RodLengthCm(s,id)/100d)+" м",x,y+108);
            BagCardFact("Нагрузка",N(Rating(s,id))+" кг",x,y+121);
            BagCardFact("Намотка",LineMetersForRod(s)+" м",x,y+134);
        }else if(s==6){
            BagCardFact("Диаметр",SpecDecimal(LineDiameterUm(id)/1000d)+" мм",x,y+108);
            BagCardFact("Нагрузка",N(Rating(s,id))+" кг",x,y+121);
            BagCardFact("Остаток",LineStock(id)+" м",x,y+134);
        }else if(s==7){
            BagCardFact("Фрикцион",N(ReelBrake(id))+" кгс",x,y+121);
            BagCardFact("Подмотка","+"+(int)Math.Round(GearTier(s,id)*5.8)+"%",x,y+134);
        }else if(s==8){
            BagCardFact("Нагрузка",N(Rating(s,id))+" кг",x,y+121);
            BagCardFact("Подсечка","+"+SpecDecimal(GearTier(s,id)*.093)+" с",x,y+134);
        }else if(s==9||s==10){
            BagCardFact("Масса",LureWeight(s,id)+" г",x,y+121);
            BagCardFact("Ход","×"+SpecDecimal(LureSweep(s,id)),x,y+134);
        }else if(s==11)BagCardFact("Бурение","+"+(10*GearTier(s,id))+"%",x,y+134);
        else if(s==12)BagCardFact("Режим","Подо льдом",x,y+134);
        else{
            if(BaitWeight(id)>0)BagCardFact("Масса",BaitWeightText(id),x,y+121);
            BagCardFact(BaitIsArtificial(id)?"Тип":"Запас",BaitIsArtificial(id)?"многоразовая":"∞",x,y+134);
        }
    }
    void BagCardFact(string label,string value,int x,int y){
        Txt(label,x+5,y,9,BagRefLight,false,0,54);
        BagRefRight(value,x+BagRefCardW-6,y,9,BagRefLight);
    }
    void DrawBagOverviewIcon(int slot,int id,int x,int y){
        DrawBagOverviewIcon(slot,id,x,y,147,61);
    }
    void DrawBagOverviewIcon(int slot,int id,int x,int y,int w,int h){
        int key=((slot*128+id)*1024+w)*1024+h;
        Bitmap image;
        if(!bagOverviewIcons.TryGetValue(key,out image)){
            if(bagOverviewIcons.Count==0)
                Disposed+=(sender,args)=>{
                    foreach(var icon in bagOverviewIcons.Values)icon.Dispose();
                    bagOverviewIcons.Clear();
                };
            image=new Bitmap(w,h,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            Graphics live=g;
            using(var target=Graphics.FromImage(image)){
                g=target;
                try{TacklePortrait(slot,id,0,0,w,h);}
                finally{g=live;}
            }
            bagOverviewIcons[key]=image;
        }
        g.DrawImage(image,x,y,w,h);
    }
    void BagOverviewScrollbar(int max,int height){
        const int x=1262,w=3,y=117,h=577;
        Box(x,y,w,h,0x9b9b91,90);
        if(max<=0)return;
        int size=Math.Max(17,h*BagBodyH/height),pos=y+(h-size)*bagScroll/max;
        Box(x,pos,w,size,Over(x-6,y,w+12,h)?BagRefActive:BagRefLight);
        Hit(x-7,y,w+14,h,()=>{
            int target=(int)Math.Round((my-y-size/2.0)*max/(h-size));
            BagScrollBy(target-bagScroll);
        });
    }
}
