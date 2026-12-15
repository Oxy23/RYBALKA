using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

partial class Game {
    const int RigWarning=0xffc478;

    void Inventory(){
        ReferenceShell(bagOverview?"Рюкзак":"Сборка снасти",false);
        if(bagOverview){InventoryOverview();return;}
        string[] families;
        BagEntry[] items=AssemblyItems(out families);
        BagMethodsView();
        AssemblyDiagram();
        BagGridView(items,families);
        BagControls();
    }

    // Same sidebar and materials as the backpack. The first list contains
    // only methods that can actually be used at this water in this season.
    void BagMethodsView(){
        FieldPanel(25,102,220,601,FieldInk,224,14,0xb6c4bd,48);
        BagFlatButton(42,119,186,35,"‹   В рюкзак    Esc",()=>BagBackToOverview(),false,14);
        Txt("Способ ловли",43,182,18,BagRefLight);
        int y=205;
        for(int pass=0;pass<2;pass++){
            if(pass==1){
                Box(43,y+3,184,1,BagRefLine);
                Txt("Не для этого выезда",43,y+24,14,BagRefLabel);
                y+=41;
            }
            for(int j=0;j<gear.Length;j++){
                int m=j;
                bool available=BagAvailable(m);
                if(available!=(pass==0))continue;
                bool on=bagMethod==m,hover=Over(42,y,186,30);
                int tone=on?(available?BagRefActive:RigWarning):hover||available?BagRefLight:FieldFog;
                if(on||hover)FieldPanel(42,y,186,30,on?(available?0x344031:0x49382b):FieldRaised,239,6);
                if(on)Box(42,y+5,3,20,tone);
                Txt(gear[m],54,y+15,available?16:14,tone,false,1,145);
                if(!available)FieldIcon(FieldGlyph.Lock,212,y+15,tone,15);
                else if(on)FieldIcon(FieldGlyph.Check,211,y+15,tone,19);
                Hit(42,y,186,30,()=>{if(bagMethod!=m)BagMethod(m);});
                y+=available?34:31;
            }
        }
        BagFlatButton(42,650,186,36,"Магазин    B",()=>PanelMode(3),false,14);
    }

    void AssemblyDiagram(){
        FieldPanel(260,102,400,492,FieldInk,224,14,0xb6c4bd,48);
        int[] rows=AssemblyRows();
        int needed=rows.Count(s=>s!=12),filled=rows.Count(s=>s!=12&&AssemblyReady(s));
        bool ready=filled==needed,available=BagAvailable(bagMethod);
        Txt(gear[bagMethod],280,130,21,BagRefLight,false,1,232);
        if(ready)FieldIcon(FieldGlyph.Check,566,130,BagRefActive,18);
        BagRefRight(filled+" из "+needed,639,130,15,ready?BagRefActive:RigWarning);
        Txt(available?"Выберите часть снасти для замены":AssemblyWaterHint(bagMethod),280,157,14,available?BagRefLabel:RigWarning,false,0,361);
        int pitch=402/rows.Length;
        int start=179;
        Line(294,start+pitch/2,294,start+pitch/2+pitch*(needed-1),BagRefLine,1.5f);
        for(int j=0;j<rows.Length;j++){
            int row=rows[j],slot=AssemblyFitted(row),id=bagDraft[slot];
            int y=start+j*pitch,h=pitch-6,cy=y+h/2;
            bool on=AssemblyRow(bagSlot)==row,hover=Over(272,y,374,h);
            bool optional=row==12,have=BagValid(bagMethod,slot,id),ok=AssemblyReady(row);
            int tone=!ok&&!optional?RigWarning:on?BagRefActive:BagRefLabel;
            FieldPanel(281,cy-13,26,26,on?tone:FieldSlate,255,13,tone,on?255:154);
            if(optional)Txt("+",294,cy-1,18,on?FieldInk:tone,true);
            else Txt((j+1).ToString(),294,cy,14,on?FieldInk:tone,true);
            FieldPanel(318,y,325,h,on?(ok||optional?0x323f32:0x40362c):hover?FieldRaised:FieldSlate,251,9,
                on||hover||!ok&&!optional?tone:BagRefLine,on?250:128);
            if(have)TackleThumbnail(slot,id,324,cy-Math.Min(30,h/2-3),71,Math.Min(60,h-6));
            else{
                FieldPanel(335,cy-15,44,30,FieldRaised,175,6);
                if(optional)FieldIcon(FieldGlyph.Shop,357,cy,tone,18);
                else Txt("+",357,cy-1,21,tone,true);
            }
            string title=AssemblyLabel(row);
            if(optional)title+="  ·  по желанию";
            if(row==LineSlot&&have&&AssemblyLineShort(id)>0)title+="  ·  нужно ещё "+AssemblyLineShort(id)+" м";
            string name=have?BagName(slot,id):optional?"Не куплен":"Выбрать предмет";
            Txt(title,404,cy-10,13,tone,false,0,208);
            Txt(name,404,cy+10,16,have?BagRefLight:tone,false,1,211);
            FieldIcon(FieldGlyph.Next,626,cy,tone,18);
            Hit(272,y,374,h,()=>AssemblySelect(row));
        }
    }

    string AssemblyTip(int row){
        if(BagLocked)return BagBusyNote();
        if(row==12)return Owns(12,0)?"Включается в лунке автоматически.":"Показывает рельеф дна, приманку и рыбу подо льдом.";
        if(row==LineSlot)return BagLineNote();
        if(row==11)return "Для бурения лунок. Нажмите на нужный ледобур.";
        if(row==8)return "Крепится к леске. Выберите крючок из рюкзака.";
        if(row==ReelSlot)return "Крепится к удилищу. Выберите катушку из рюкзака.";
        if(row==BagFood)return AssemblyMetal>=0?"Выберите одну приманку для ловли со льда.":
            bagMethod==0||bagMethod==1||bagMethod==10||bagMethod==5||bagMethod==8?
                "Нажмите на наживку, чтобы насадить её на крючок.":"Выберите приманку из рюкзака.";
        return "У каждого удилища своя леска. Нажмите на нужную модель.";
    }
    void BagGridView(BagEntry[] items,string[] families){
        FieldPanel(675,102,580,492,FieldInk,224,14,0xb6c4bd,48);
        int row=AssemblyRow(bagSlot),fitted=AssemblyFitted(row);
        bool preview=bagInspect>=0&&!AssemblyChosen(new BagEntry(bagSlot,bagInspect));
        bool shortLine=preview&&bagSlot==LineSlot&&AssemblyLineShort(bagInspect)>0;
        string tip=AssemblyTip(row);
        Txt(AssemblyLabel(row),693,130,20,BagRefLight,false,1,357);
        if(preview&&!BagLocked){
            var e=new BagEntry(bagSlot,bagInspect);
            tip=shortLine?"Не хватает "+AssemblyLineShort(e.id)+" м для этой удочки.":"Осмотр: "+BagName(e.slot,e.id);
            if(!shortLine)BagFlatButton(1085,113,152,34,"Поставить",()=>AssemblyPlace(e),true,15);
        }else if(!BagLocked&&row!=12&&bagDraft[fitted]>=0){
            BagFlatButton(1140,113,97,34,"Снять",()=>{BagRemove(row);AssemblySelect(row);},false,14);
        }
        Txt(tip,693,157,14,shortLine?RigWarning:BagRefLabel,false,0,544);
        int top=179;
        if(families.Length>1){
            int count=families.Length+1,rows=(count+4)/5,cols=(count+rows-1)/rows;
            for(int i=0;i<count;i++){
                string family=i==0?"":families[i-1];
                int x=693+i%cols*550/cols,y=top+i/cols*31,w=550/cols-6;
                bool on=assemblyFilter==family;
                FieldPanel(x,y,w,26,on?0x384833:Over(x,y,w,26)?FieldRaised:FieldSlate,245,6,on?BagRefActive:BagRefLine);
                Txt(i==0?"Все":family,x+w/2,y+13,13,on?BagRefActive:BagRefLight,true,1,w-5);
                Hit(x,y,w,26,()=>{assemblyFilter=family;bagPage=0;bagInspect=-1;bagNote="";});
            }
            top+=rows*31+2;
        }
        int columns=Math.Min(3,items.Length),height=528-top;
        if(items.Length>3)height=(height-10)/2;
        for(int j=0;j<BagPageSize&&bagPage*BagPageSize+j<items.Length;j++){
            int x=693+j%columns*554/columns,y=top+j/columns*(height+10);
            AssemblyCard(items[bagPage*BagPageSize+j],x,y,554/columns-10,height);
        }
        if(items.Length==0){
            if(row==12)TackleThumbnail(12,0,812,221,306,174);
            Txt(row==12?"Можно ловить и без эхолота":"Нет подходящих предметов",965,431,18,BagRefLight,true);
            Txt("Можно купить в магазине",965,461,15,BagRefLabel,true);
        }
        int pages=Math.Max(1,(items.Length+BagPageSize-1)/BagPageSize);
        if(pages>1){
            if(bagPage>0)FieldIconButton(691,543,36,FieldGlyph.Back,()=>AssemblyPage(-1));
            else FieldIcon(FieldGlyph.Back,709,561,BagRefLine,21);
            Txt((bagPage+1)+" / "+pages,761,561,15,BagRefLabel,true);
            if(bagPage+1<pages)FieldIconButton(796,543,36,FieldGlyph.Next,()=>AssemblyPage(1));
            else FieldIcon(FieldGlyph.Next,814,561,BagRefLine,21);
        }else if(items.Length>0)Txt("В рюкзаке: "+items.Length,694,561,14,BagRefLabel,false,0,179);
        if(row==BagFood){
            bool natural=BagFoods(bagMethod).Any(c=>!BaitIsArtificial(FoodId(c)));
            bool artificial=BagFoods(bagMethod).Any(c=>BaitIsArtificial(FoodId(c)));
            if(natural&&artificial){
                FieldIcon(FieldGlyph.Shop,899,561,BagRefLabel,22);
                BagFlatButton(923,543,152,36,"Наживка",()=>AssemblyShop(row,true),false,14);
                BagFlatButton(1085,543,152,36,"Приманки",()=>AssemblyShop(row,false),false,14);
            }else BagFlatButton(976,543,261,36,"В магазин: "+(natural?"Наживка":"Приманки"),()=>AssemblyShop(row,natural),false,14);
        }else BagFlatButton(976,543,261,36,"В магазин: "+category[row],()=>AssemblyShop(row,false),false,14);
    }
    string AssemblyStats(BagEntry e){
        int slot=e.slot,id=e.id;
        if(slot<6)return SpecDecimal(RodLengthCm(slot,id)/100d)+" м   ·   "+Stat(slot,id);
        if(slot==BagFood)return BaitDetail(id);
        if(slot==ReelSlot)return N(ReelBrake(id))+" кгс   ·   +"+(int)Math.Round(GearTier(slot,id)*5.8)+"% к скорости";
        if(slot==8)return N(Rating(slot,id))+" кг   ·   +"+SpecDecimal(GearTier(slot,id)*.093)+" с к подсечке";
        return Stat(slot,id);
    }
    string AssemblyStock(BagEntry e){
        int slot=e.slot,id=e.id;
        if(slot==LineSlot){
            int family=rodSlot[bagMethod],rod=bagDraft[family];
            if(AssemblyLineShort(id)>0)return "Не хватает "+AssemblyLineShort(id)+" м";
            return FittedLineId(family,rod)==id?"На удочке: "+FittedLineMeters(family,rod)+" м":"В запасе: "+LineStock(id)+" м";
        }
        if(slot<6){
            int line=FittedLineId(slot,id);
            return line<0?"Нужно "+LineMetersForRod(slot)+" м лески":"Намотано "+FittedLineMeters(slot,id)+" м";
        }
        return "";
    }
    void AssemblyCard(BagEntry e,int x,int y,int w,int h){
        bool on=AssemblyChosen(e),preview=e.id==bagInspect&&e.slot==bagSlot&&!on;
        bool shortLine=e.slot==LineSlot&&AssemblyLineShort(e.id)>0;
        bool hover=!BagLocked&&Over(x,y,w,h),large=h>230;
        int tone=shortLine?RigWarning:on?BagRefActive:preview?0xa9d9f4:hover?BagRefLight:BagRefLine;
        int body=large?100:64,cy=y+h-body,cx=x+w/2;
        FieldPanel(x,y,w,h,hover?FieldRaised:FieldSlate,249,10,tone,on||preview||hover||shortLine?249:167);
        FieldPanel(x+5,y+5,w-10,h-body-8,shortLine?0x473b2f:on?0x344331:0x314043,255,7);
        TackleThumbnail(e.slot,e.id,x+10,y+9,w-20,h-body-17);
        if(e.slot<6)Box(cx-21,cy-5,42,2,tierColor[GearTier(e.slot,e.id)],224);
        if(e.slot==BagFood&&!BaitIsArtificial(e.id)){
            bool pack=IsNaturalPack(e.id);
            int width=pack?75:29;
            FieldPanel(x+w-width-9,y+8,width,21,FieldInk,217,7);
            Txt(BaitStockText(e.id),x+w-width/2-9,y+18,pack?13:17,pack?BagRefActive:BagRefLabel,true,1,width-4);
        }
        if(on||preview){
            // A filtered family of exactly three uses tall but narrow cards.
            // Leave room for the quantity badge even on those cards.
            if(large&&w>=210){
                FieldPanel(x+11,y+11,102,25,FieldInk,242,7);
                Txt(shortLine?"Мало лески":on?"В снасти":"Осмотр",x+62,y+23,14,tone,true);
            }else{
                FieldPanel(x+9,y+8,20,20,tone,255,10);
                if(shortLine)Txt("!",x+19,y+18,14,FieldInk,true);
                else if(on)FieldIcon(FieldGlyph.Check,x+19,y+18,FieldInk,16);
                else Txt("i",x+19,y+18,14,FieldInk,true);
            }
        }
        string stock=AssemblyStock(e),name=BagName(e.slot,e.id);
        int step=large?25:18;
        int title=cy+body/2-(stock!=""?step:step/2);
        int split=stock==""?BagNameSplit(name,w-12,13):name.Length;
        if(split<name.Length){
            title=cy+body/2;
            Txt(name.Substring(0,split),cx,title-step,large?17:14,BagRefLight,true,1,w-12);
            name=name.Substring(split).TrimStart();
        }
        Txt(name,cx,title,large?19:15,BagRefLight,true,1,w-12);
        Txt(AssemblyStats(e),cx,title+step,large?16:13,BagRefLabel,true,0,w-10);
        if(stock!="")Txt(stock,cx,title+2*step,large?15:13,shortLine?RigWarning:on?BagRefActive:BagRefLabel,true,0,w-10);
        if(!BagLocked&&!shortLine&&e.slot!=12)Hit(x,y,w,h,()=>AssemblyPlace(e));
    }

    void BagControls(){
        FieldPanel(260,609,995,94,FieldInk,233,14,0xb6c4bd,48);
        int gap=AssemblyMissing();
        bool available=BagAvailable(bagMethod),canPin=BagReason(true)=="";
        Txt("Закрепить за клавишей",278,631,14,BagRefLabel);
        for(int j=0;j<3;j++){
            int i=j,x=278+124*j;
            string label=(i+1)+"   "+(quickKits[i]==null?"пусто":gear[quickMethod[i]]);
            if(canPin)BagFlatButton(x,648,117,37,label,()=>BagPin(i),false,14);
            else{
                FieldPanel(x,648,117,37,FieldSlate,228,7);
                Txt(label,x+58,666,14,FieldFog,true,1,107);
            }
        }
        string top="",sub="",action=menu?"Взять на выезд":"Взять в руки";
        Action click=null;
        if(BagLocked||LoanerRodSelected){
            top=LoanerRodSelected?"Это снасть базы":"Снасть занята";
            sub=LoanerRodSelected?"На водоёме переключитесь на F5":BagBusyNote();
        }else if(gap>=0){
            bool noLine=gap==LineSlot&&!AssemblyLineInStock();
            top=gap==LineSlot&&AssemblyLineShort(bagDraft[LineSlot])>0?BagReason(true):"Не выбрано: "+AssemblyLabel(gap).ToLowerInvariant();
            sub=noLine?"В запасе нет подходящей намотки":"Выберите замену или дополните комплект";
            if(noLine){action="Купить леску";click=()=>AssemblyShop(LineSlot,false);}
            else{action="Дополнить из рюкзака";click=AssemblyFill;}
        }else if(!available){
            top=AssemblyWaterHint(bagMethod);sub="Можно сохранить на другой выезд";
        }else{
            int family=rodSlot[bagMethod],weak=family;
            foreach(int s in new[]{LineSlot,8})if(Rating(s,bagDraft[s])<Rating(weak,bagDraft[weak]))weak=s;
            int metres=MetresToFit(family,bagDraft[family],bagDraft[LineSlot]);
            top=bagNote!=""?bagNote:"Снасть готова   ·   "+N(Rating(weak,bagDraft[weak]))+" кг";
            sub=metres>0?"При намотке спишется "+metres+" м лески":"Слабое звено: "+BagLabel(weak).ToLowerInvariant();
            action+="    Enter";click=()=>BagTake();
        }
        Txt(top,818,644,16,available&&gap<0&&!BagLocked&&!LoanerRodSelected?BagRefActive:RigWarning,true,1,320);
        Txt(sub,818,669,14,BagRefLabel,true,0,322);
        if(click!=null)BagFlatButton(996,630,241,51,action,click,true,17);
        else{
            FieldPanel(996,630,241,51,FieldRaised,217,9);
            Txt(action,1116,655,17,FieldFog,true);
        }
    }

    // Small standalone equipment thumbnails make every category recognizable
    // without borrowing store UI state or depending on artwork from another game.
    void TacklePortrait(int slot,int id,int x,int y,int w,int h){
        if(slot<6){RodPortrait(slot,id,x,y,w,h);return;}
        if(slot==LineSlot){LinePortrait(id,x,y,w,h);return;}
        if(slot==BagFood){BaitPortrait(id,x,y,w,h);return;}
        if(slot==9||slot==10){IceTacklePortrait(slot,id,x,y,w,h);return;}
        GraphicsState saved=g.Save();
        try{
            g.SetClip(new Rectangle(x,y,w,h),CombineMode.Intersect);
            g.TranslateTransform(x+w*.5f,y+h*.51f);
            float s=Math.Min(w/114f,h/70f);
            g.ScaleTransform(s,s);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            int tone=portraitInlays[(id%portraitInlays.Length+slot*7)%portraitInlays.Length];
            Oval(0,29,79,6,0x080c10,99,true);
            if(slot==7)FieldReelPortrait(id,tone);
            else if(slot==8)FieldHookPortrait(id);
            else if(slot==11)FieldAugerPortrait(id,tone);
            else if(slot==12)FieldSounderPortrait();
            else {
                if(id==0||id==9){
                    using(var pen=new Pen(C(id==0?0xd98972:0xd9584a),6f)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;g.DrawBezier(pen,-21,8,-10,-20,6,20,24,-8);}
                }else if(id==1||id==2||id==3){
                    for(int i=0;i<6;i++)Oval(-21+8*i,Math.Sin(i*2.7)*7,18,13,id==1?0xf9c564:0xf1dfb3,241,true);
                }else{
                    Oval(2,1,45,13,tone,255,true);
                    Line(-15,0,-28,-8,tone,3);Line(-15,0,-27,8,tone,3);
                    Oval(19,0,6,6,Light,255,true);Oval(20,0,2.5,2.5,Ink,255,true);
                }
            }
        }finally{g.Restore(saved);}
    }

    // Shared across the shop, backpack and assembly view. Draw in local units
    // so the same metal, line and rubber details survive a full-size inspection.
    static LinearGradientBrush TackleMetal(RectangleF bounds,int tint,float angle){
        var b=new LinearGradientBrush(bounds,C(tint),C(0x12161a),angle);
        b.InterpolationColors=new ColorBlend{
            Positions=new[]{0f,.18f,.31f,.58f,.91f,1f},
            Colors=new[]{C(PortraitBlend(tint,0x070b0d,.38)),C(PortraitBlend(tint,0xffffff,.38)),
                C(PortraitBlend(tint,0xfffaeb,.15)),C(tint),C(PortraitBlend(tint,0x090d13,.65)),C(tint)}
        };
        return b;
    }
    void TacklePlate(int tint,params PointF[] points){
        using(var path=new GraphicsPath()){
            path.AddPolygon(points);
            using(var paint=TackleMetal(path.GetBounds(),tint,84))g.FillPath(paint,path);
            using(var pen=new Pen(C(0x0d1114,211),.65f))g.DrawPath(pen,path);
        }
    }
    void TackleHub(float x,float y,float w,float h,int tint){
        var bounds=new RectangleF(x-w*.5f,y-h*.5f,w,h);
        using(var paint=TackleMetal(bounds,tint,75))g.FillEllipse(paint,bounds);
        using(var pen=new Pen(C(0x0c1015,200),.62f))g.DrawEllipse(pen,bounds);
    }
    void TackleArm(int x,int y,int length,int angle,int trim,bool heavy){
        var saved=g.Save();
        g.TranslateTransform(x,y);g.RotateTransform(angle);
        TacklePlate(0x7d8a91,new PointF(-2,-3),new PointF(length-3,-2),new PointF(length,1),
            new PointF(length-5,2),new PointF(0,3));
        Line(3,-1,length-5,-.5,0xe7eeed,.7f,211);
        TackleHub(0,0,9,9,0x22292c);TackleHub(0,0,6.6f,6.6f,trim);TackleHub(0,0,3.8f,3.8f,0x72787a);
        g.TranslateTransform(length,0);g.RotateTransform(35-angle);
        TackleHub(0,0,heavy?11:8,heavy?15:13,0x252c2e);
        TackleHub(-1,-1,heavy?7:4,heavy?11:8,0x444b50);
        Line(-1,-2,.5,-3,trim,1.3f);
        g.Restore(saved);
    }
    void FieldReelPortrait(int id,int trim){
        int body=handleFinish[(id*3+1)%handleFinish.Length],steel=0xa7b0b2;
        if(id==3||id==7||id==10||id==19){
            // Open, ported drums with independently spaced vent slots.
            int vents=id==3?7:id==7?9:id==10?5:12;
            g.RotateTransform(id==7?-9:id==10?-3:id==19?11:5);
            RoundSegment(-24,17,-28,-28,1.5,1.8,steel,0x0f181a);
            TacklePlate(body,new PointF(-16,-28),new PointF(9,-28),new PointF(14,-16),new PointF(-12,-19));
            TackleHub(-7,1,51,53,body);TackleHub(1,1,48,53,trim);
            TackleHub(2,1,44,49,0x21292d);TackleHub(3,1,41,46,body);
            var view=g.Save();
            g.TranslateTransform(3,1);g.ScaleTransform(.9f,1);
            for(int i=0;i<vents;i++){
                g.RotateTransform(360f/vents);
                Oval(0,-15,vents>=9?4.7:8,id==10?11:8,0x0b1215,255,true);
                Line(-1.5,-18,1,-18,0xedf6f7,.65f,166);
            }
            g.Restore(view);
            TackleHub(3,1,16,16,trim);TackleHub(3,1,10,10,steel);
            TackleArm(3,1,id==7?27:id==10?23:18,id==19?-23:id==10?35:19,trim,id==7);
            return;
        }
        if(id==9||id==16||id==17){
            // Twin cheek plates, a wide level-wind spool and a power crank.
            g.RotateTransform(id==9?-16:id==16?6:-4);
            RoundSegment(-24,25,-20,-20,1.7,1.9,steel,0x142024);
            TackleHub(-23,2,21,41,body);
            RoundSegment(-23,15,2,2,16,16,trim,0x14191c);
            for(int j=-18;j<10;j+=2)Line(j,-12,j,15,0x1d2732,.7f,120);
            RoundSegment(-23,11,-14,-14,2,2,steel,0x171b1e);
            TackleHub(12,2,26,43,body);TackleHub(14,2,21,38,trim);
            TackleHub(15,2,18,33,0x32383b);TackleHub(16,2,13,22,steel);
            TackleArm(16,2,22,id==9?-27:id==16?36:4,trim,true);
            return;
        }
        // Fixed spool: stem and foot behind the rotor, line wraps, wire bail,
        // varying drum width, lip perforations and folding handle.
        int rim=12+id%4,front=-30-id%6,angle=(id*7)%28-18+(id>10?3:0);
        bool longCast=id==2||id==6||id==12||id==15;
        if(longCast)front-=4;
        g.RotateTransform(angle);
        RoundSegment(id%3==2?-13:-8,id%2==0?25:31,-24,-24,1.7,1.2,steel,0x1b2326);
        TacklePlate(body,new PointF(1,-23),new PointF(11,-23),new PointF(11,-13),
            new PointF(22,-3),new PointF(11,5),new PointF(3,-11));
        TacklePlate(0x313a3d,new PointF(-12,-7),new PointF(6,-11),new PointF(26,-2),
            new PointF(31,8),new PointF(22,16),new PointF(-7,13));
        TackleHub(8,5,30,27,body);TackleHub(9,5,24,21,trim);TackleHub(9,5,21,19,0x364043);
        RoundSegment(front,-8,3,3,rim-3,rim-4,id%3==1?0xcbb078:0x9ca589,0x192129);
        for(int i=front+1;i<-10;i+=2)Line(i,6-rim,i,rim-2,0x14221c,.62f,117);
        TackleHub(front,3,10,rim*2,steel);TackleHub(front-2,3,8,rim*1.65f,0x3c474a);
        TackleHub(front-5,3,6,rim*.9f,trim);
        RoundSegment(-16,-6,3,3,rim,rim+1,body,0x0f1518);
        for(int i=0;i<4;i++)Oval(-11,10-rim+i*5,4,2.1,0x161e23,255,true);
        TackleHub(-6,3,7,rim*2+2,trim);
        using(var p=new Pen(C(0xdce5e3),1.25f)){
            g.DrawBezier(p,-6,4-rim,front-3,-20,front-10,23,-7,rim+1);
        }
        TackleHub(-5,5-rim,6,6,steel);
        if(longCast){
            Line(front+3,4-rim*.75,-16,4-rim*.75,trim,1.1f,191);
            Line(front+4,3+rim*.68,-16,3+rim*.68,trim,1.1f,175);
        }
        if(id==2||id==8||id==11||id==15){
            TackleArm(9,5,18,221,trim,false);
            TackleArm(9,5,20,41,trim,false);
        }else TackleArm(9,5,23+id%6,id%3==0?22:-18,trim,id%2==0);
    }
    void FieldHookPortrait(int id){
        // Eye, shank, bend, point and narrow barb have separate profiles.
        int[] finishes={0xbfc6c9,0xce934f,0x899093,0xd39872,0xb1b5b4,0x828e94,0xce5748,0xb6b9b1,0xbb9762,0xd8dcd9};
        int metal=finishes[id%10];
        bool circle=id==6||id==12||id==13||id==17, paired=id==5||id==14||id==19;
        int radius=10+(id*3)%8,shank=5+(id*5)%9;
        float gauge=1.6f+GearTier(8,id)*.21f;
        g.RotateTransform((id%4)*5+13);
        g.TranslateTransform(paired?0:-radius*.83f,0);
        if(paired)g.ScaleTransform(.85f,.88f);
        if(id==1||id==10||id==11)Line(-3,-25,3,-25,metal,3.4f);
        else{
            Oval(0,-24,7.8,8,0x101619,255,false,gauge+1);
            Oval(0,-24,7.8,8,metal,255,false,gauge);
            Line(-1,-28,1,-28,0xfff9df,1.1f,193);
        }
        for(int side=0;side<(paired?2:1);side++){
            var flip=g.Save();
            if(side==1)g.ScaleTransform(-1,1);
            float top=id%3==0?-5:1,far=radius*2,tip=far-(circle?9:2),turn=circle?0:shank;
            using(var line=new GraphicsPath()){
                line.AddLine(0,id==1||id==10||id==11?-24:-20,0,shank);
                line.AddBezier(0,shank,0,27,far,32,far,turn);
                line.AddBezier(far,turn,far,top+4,tip+2,top+2,tip,top);
                using(var dark=new Pen(C(0x0d1215),gauge+1.5f))
                using(var brush=TackleMetal(line.GetBounds(),metal,42))
                using(var paint=new Pen(brush,gauge)){
                    dark.LineJoin=paint.LineJoin=LineJoin.Round;
                    g.DrawPath(dark,line);g.DrawPath(paint,line);
                    var shine=g.Save();g.TranslateTransform(-gauge*.21f,0);
                    using(var glint=new Pen(C(0xfff3dd,181),.65f))g.DrawPath(glint,line);
                    g.Restore(shine);
                }
            }
            ProductPolygon(metal,new PointF(tip-1.6f,top-5),new PointF(tip+gauge*.62f,top+1),
                new PointF(tip,top+1.6f),new PointF(tip-2.7f,top+4));
            g.Restore(flip);
        }
        if(id%3!=0){
            int bands=id%4+3;
            for(int n=0;n<bands;n++)Line(-gauge,-18+n*1.25,gauge,-18+n*1.25,
                n%2==1?0x302725:id==11?0xd14236:portraitInlays[id%portraitInlays.Length],1.3f);
        }
        if(id==2||id==7||id==11||id==19){
            ProductPolygon(metal,new PointF(-1,-4),new PointF(-5,-1),new PointF(0,-2));
            ProductPolygon(metal,new PointF(-1,1),new PointF(-5,4),new PointF(0,3));
        }
    }
    void FieldAugerPortrait(int id,int trim){
        int paint=PortraitBlend(trim,0x245365,.42),steel=0xc6ceca;
        int blade=8+id%4,step=7+id%5,offset=8+id%6;
        g.RotateTransform(-22-id%4);
        RoundSegment(-45,20,0,0,2.2,1.7,steel,0x182628);
        // The underside of each turn stays dark; the upper edge catches the light.
        for(int x=-41;x<-2;x+=step){
            int span=Math.Min(step,4-x);
            using(var curl=new GraphicsPath()){
                curl.AddBezier(x,-blade,x+span,-blade,x+span*.43f,blade,x+span,blade);
                curl.AddLine(x+span,blade,x+span-4,blade);
                curl.AddBezier(x+span-4,blade,x+span*.2f,blade,x+span*.3f,-blade,x-4,-blade);
                curl.CloseFigure();
                using(var glaze=TackleMetal(curl.GetBounds(),paint,98))g.FillPath(glaze,curl);
                using(var rim=new Pen(C(0xdbeaea,201),.64f))g.DrawPath(rim,curl);
            }
        }
        TacklePlate(steel,new PointF(-47,-blade),new PointF(-42,-blade+2),
            new PointF(-41,blade),new PointF(-45,blade-1),new PointF(-47,1));
        TackleHub(-44,0,3.4f,3.4f,0x303638);
        RoundSegment(6,14,0,0,3,3,paint,0x16292e);
        Line(20,0,25,-offset,steel,2.8f);
        Line(25,-offset,32,-offset,steel,2.8f);
        Line(32,-offset,38,offset,steel,2.8f);
        Line(38,offset,49,offset,steel,2.8f);
        RoundSegment(23,33,-offset,-offset,3,3.1,0x1d2527,0x121a1c);
        RoundSegment(38,50,offset,offset,3.4,3.2,0x1d2527,0x121a1c);
        Line(39,offset-2,39,offset+2,trim,1.3f);
        Line(24,-offset-2,24,-offset+2,trim,1.3f);
    }
    void FieldSounderPortrait(){
        // Product illustration only: independent of the live acoustic buffer.
        using(var lead=new Pen(C(0x111618),2.1f)){
            g.DrawBezier(lead,16,6,57,-14,47,24,39,19);
        }
        RoundSegment(30,47,19,19,4,6,0x434a4d,0x14191b);
        var saved=g.Save();
        g.TranslateTransform(-6,0);g.RotateTransform(6);
        FieldPanel(-31,-27,65,56,0x080d11,255,7,0x161d24);
        FieldPanel(-34,-29,65,55,0x1f282d,255,7,0xb2beba);
        FieldPanel(-29,-24,55,35,0x101d30,255,4,0x090e12);
        for(int i=0;i<5;i++)Line(-26,-21+i*7,23,-21+i*7,0x4c758a,.4f,85);
        Line(-27,-17,24,-17,0x65ecee,1.2f);
        Oval(0,-17,2,2,0xe5feff,251,true);
        for(int i=0;i<49;i++)Line(-26+i,6+Math.Sin(i*.46),-26+i,9,0xe5a137,.85f,210);
        using(var p=new Pen(C(0xf6c14f),1.2f))g.DrawBezier(p,-26,1,-11,5,-12,-12,1,-11);
        for(int i=-1;i<2;i++){
            int x=-2+16*i;
            FieldPanel(x-6,14,12,9,0x0d1318,255,2,0x626e74);
            if(i==0){Oval(x,18.55,4,4,0xabbbbd,255,false,.75f);Line(x,15.7,x,18,0xf5f9ec,.85f);}
            else ProductPolygon(0xa6b8bf,new PointF(x+i*2,18.5f),new PointF(x-i*1.7f,16.3f),new PointF(x-i*1.7f,20.7f));
        }
        g.Restore(saved);
    }
}
