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
    const int BagRefInk=FieldInk,BagRefCard=FieldSlate,BagRefLight=ReferenceText;
    const int BagRefLabel=ReferenceMuted,BagRefLine=ReferenceLine,BagRefActive=ReferenceAccent;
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
                    Txt(bagGroupNames[i],BagBodyX,y+12,18,BagRefLight,false,1);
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
        const int x=43,w=183;
        int total=all.Sum(groupEntries=>groupEntries.Length),matches=filtered.Sum(groupEntries=>groupEntries.Length);
        FieldPanel(25,102,220,601,FieldInk,213,14,0xb6c4bd,48);
        Txt("Предметы",x,134,18,BagRefLight);
        BagRefRight(total+" / ∞",x+w,134,14,BagRefActive);
        FieldPanel(x,162,w,34,FieldRaised,247,8,bagSearchFocus?BagRefActive:BagRefLine);
        Oval(x+14,177,10,10,BagRefLabel,255,false,1.4f);
        Line(x+18,181,x+21,184,BagRefLabel,1.4f);
        string label=bagSearch.Length==0&&!bagSearchFocus?"Поиск…":bagSearch+(bagSearchFocus?"│":"");
        while(label.Length>1&&g.MeasureString(label,Face(13,0)).Width>125)label=label.Substring(1);
        Txt(label,x+28,179,13,BagRefLight,false,0,125);
        Hit(x,162,w,34,()=>bagSearchFocus=true);
        if(bagSearch.Length>0)FieldIconButton(x+w-30,166,26,FieldGlyph.Close,()=>{bagSearch="";bagScroll=0;bagSearchFocus=true;});
        for(int j=-1;j<bagSidebar.Length;j++){
            int categoryFilter=j<0?-1:bagSidebar[j],y=226+(j+1)*29;
            string name=j<0?"Все":categoryFilter==4?"Приманки":bagGroupNames[categoryFilter];
            int count=j<0?matches:categoryFilter==4?filtered[4].Length+filtered.Skip(7).Sum(groupEntries=>groupEntries.Length):filtered[categoryFilter].Length;
            bool on=categoryFilter==bagCategory,hover=Over(x,y-13,w,27);
            if(on||hover)FieldPanel(x,y-13,w,27,on?0x344031:FieldRaised,239,6);
            if(on)Box(x,y-9,3,18,BagRefActive);
            Txt(name,x+12,y,14,on?BagRefActive:hover?BagRefLight:BagRefLabel,false,1,w-53);
            BagRefRight(count.ToString(),x+w-11,y,12,on?BagRefActive:BagRefLabel);
            Hit(x,y-13,w,27,()=>{bagCategory=categoryFilter;bagScroll=0;bagSearchFocus=false;});
        }
        Box(x,488,w,1,BagRefLine);
        BagFlatButton(x,509,w,40,"Сборка снасти",()=>BagOpenAssembly(),true,15);
        BagFlatButton(x,560,w,35,"Магазин    B",()=>PanelMode(3),false,14);
        BagFlatButton(x,604,w,35,"Справка    H",()=>PanelMode(2),false,14);
        Txt("ЛКМ   Осмотреть",x+3,672,12,BagRefLabel,false,0);
    }
    void BagFlatButton(int x,int y,int w,int h,string label,Action action,bool strong=false,int size=12){
        FieldAction(x,y,w,h,label,action,strong,size);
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
        FieldPanel(x,y,BagRefCardW,BagRefCardH,over?FieldRaised:BagRefCard,245,9,
            active?BagRefActive:over?BagRefLight:0x85918f,active||over?213:52);
        FieldPanel(x+4,y+4,BagRefCardW-8,92,over?0x405052:0x324044,211,6);
        DrawBagOverviewIcon(slot,id,x+5,y+5,BagRefCardW-10,90);
        if(active){
            FieldPanel(x+6,y+6,19,19,BagRefActive,246,9);
            FieldIcon(FieldGlyph.Check,x+15,y+15,BagRefInk,14);
        }
        BagCardStats(slot,id,x,y);
        Box(x+7,y+148,BagRefCardW-14,1,BagRefLine,233);
        string group=slot==BagFood?BaitClass(id):category[slot];
        string name=BagCardName(BagName(slot,id),slot,ref group);
        var state0=g.Save();
        try{
            g.SetClip(new Rectangle(x+3,y+151,BagRefCardW-6,50),CombineMode.Intersect);
            Txt(group,x+BagRefCardW/2,y+161,10,BagRefLabel,true,0,BagRefCardW-10);
            int split=BagNameSplit(name,BagRefCardW-9,12);
            if(split<name.Length){
                BagTitleLine(name.Substring(0,split),x+BagRefCardW/2,y+177);
                BagTitleLine(name.Substring(split).TrimStart((char[])null),x+BagRefCardW/2,y+191);
            }else BagTitleLine(name,x+BagRefCardW/2,y+184);
        }finally{g.Restore(state0);}
        if(slot==LineSlot){
            int span=BagRefCardW-14;
            int w=(int)(span*Clamp(LineStock(id)/(double)Math.Max(1,LinePackMeters(id)),0,1));
            Box(x+7,y+BagRefCardH-5,span,2,BagRefLine);
            if(w>0)Box(x+7,y+BagRefCardH-5,w,2,BagRefActive);
        }
        Hit(x,top,BagRefCardW,bottom-top,()=>BagOpenEntry(slot,id));
    }
    static string BagCardName(string name,int slot,ref string group){
        // Keep the lure kind in the category line and its quoted name below.
        int quote=name.IndexOf('«');
        if(slot==BagFood&&quote>0&&quote<14){
            group=name.Substring(0,quote).Trim();
            return name.Substring(quote);
        }
        return name;
    }
    void BagTitleLine(string title,int x,int y){
        const int room=BagRefCardW-9;
        // The narrowest inventory cards also need to fit compound lure names.
        // Measure the actual face (some renderers ignore nonuniform text scaling).
        int size=12;
        while(size>8&&g.MeasureString(title,Face(size,1)).Width>room)size--;
        Txt(title,x,y,size,BagRefLight,true);
    }
    int BagNameSplit(string name,int max,int size){
        var font=Face(size,1);
        if(g.MeasureString(name,font).Width<=max)return name.Length;
        int split=name.Length;
        float narrowest=float.MaxValue;
        for(int i=1;i<name.Length;i++){
            if(!char.IsWhiteSpace(name[i])&&name[i-1]!='-')continue;
            string first=name.Substring(0,i),second=name.Substring(i).TrimStart((char[])null);
            float longest=Math.Max(g.MeasureString(first,font).Width,g.MeasureString(second,font).Width);
            if(longest<narrowest){narrowest=longest;split=i;}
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
            BagCardFact("Запас",BaitIsArtificial(id)?"Без износа":"∞",x,y+134);
        }
    }
    void BagCardFact(string label,string value,int x,int y){
        Txt(label,x+5,y,9,BagRefLabel,false,0,50);
        BagRefRight(value,x+BagRefCardW-6,y,10,BagRefLight);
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
            image=new Bitmap(w*2,h*2,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            Graphics live=g;
            using(var target=Graphics.FromImage(image)){
                g=target;target.ScaleTransform(2,2);
                try{TacklePortrait(slot,id,0,0,w,h);}
                finally{g=live;}
            }
            bagOverviewIcons[key]=image;
        }
        g.DrawImage(image,x,y,w,h);
    }
    void BagOverviewScrollbar(int max,int height){
        const int x=1262,w=3,y=117,h=577;
        Box(x,y,w,h,BagRefLine,200);
        if(max<=0)return;
        int size=Math.Max(17,h*BagBodyH/height),pos=y+(h-size)*bagScroll/max;
        Box(x,pos,w,size,Over(x-6,y,w+12,h)?BagRefActive:BagRefLight);
        Hit(x-7,y,w+14,h,()=>{
            int target=(int)Math.Round((my-y-size/2.0)*max/(h-size));
            BagScrollBy(target-bagScroll);
        });
    }
}
