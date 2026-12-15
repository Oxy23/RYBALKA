using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

partial class Game {
    const int BagPageSize=6;
    int bagPage,bagInspect=-1,bagViewSlot=-1,bagViewMethod=-1;
    int[] bagViewDraft;
    const int BagDeep=FieldInk,BagTile=0x324044,BagRim=ReferenceLine,BagMuted=ReferenceMuted;
    void BagDetailBox(int x,int y,int w,int h,int color,int alpha=255,int radius=8){FieldPanel(x,y,w,h,color,alpha,radius);}

    void Inventory(){
        ReferenceShell(bagOverview?"Рюкзак":"Сборка снасти",false);
        if(bagOverview){InventoryOverview();return;}
        BagFlatButton(97,98,142,31,"‹   К предметам",()=>BagBackToOverview());
        Txt("Выберите способ ловли, затем проверьте оснастку.",287,114,14,BagRefLabel,false,0,555);
        BagFlatButton(869,98,137,31,"Профиль",()=>PanelMode(6));
        BagFlatButton(1017,98,165,31,"B   Магазин",()=>PanelMode(3));
        int[] ids=BagVisibleIds();
        BagInspectContext(ids);
        BagMethodsView();
        BagGridView(ids);
        BagDetailsView();
        BagControls();
    }

    int[] BagVisibleIds(){
        if(bagSlot==BagFood)return BagFoods(bagMethod).Select(FoodId).Where(OwnsBait).ToArray();
        return Enumerable.Range(0,ShopLimit(bagSlot)).Where(i=>Owns(bagSlot,i)).ToArray();
    }
    void BagInspectContext(int[] ids){
        if(bagMethod!=bagViewMethod||bagSlot!=bagViewSlot||bagViewDraft!=bagDraft){
            bagViewMethod=bagMethod;bagViewSlot=bagSlot;bagViewDraft=bagDraft;
            bagInspect=bagDraft[bagSlot];
            bagPage=Math.Max(0,Array.IndexOf(ids,bagInspect)/BagPageSize);
        }
        if(!ids.Contains(bagInspect))bagInspect=ids.Length==0?-1:ids[Math.Min(bagPage*BagPageSize,ids.Length-1)];
        bagPage=Math.Min(bagPage,Math.Max(0,(ids.Length-1)/BagPageSize));
    }

    void BagMethodsView(){
        Txt("СПОСОБ ЛОВЛИ",100,157,14,BagRefLabel);
        for(int j=0;j<gear.Length;j++){
            int m=j,y=178+j*30;
            bool available=BagAvailable(m),on=bagMethod==m;
            BagDetailBox(96,y,178,27,on?BagRefActive:Over(96,y,178,27)?FieldRaised:BagDeep,255,4);
            Oval(110,y+13,7,7,on?BagDeep:available?BagRefActive:0x69787b,255,available);
            Txt(gear[m],122,y+13,15,on?BagDeep:available?BagRefLight:BagMuted,false,1,141);
            if(m==method&&!menu){Box(261,y+6,3,14,on?BagDeep:BagRefActive);Box(257,y+9,3,8,on?BagDeep:BagRefActive);}
            Hit(96,y,178,27,()=>{if(bagMethod!=m)BagMethod(m);});
        }
        Oval(105,550,8,8,BagRefActive,255,true);
        Txt("Доступно на водоёме",115,550,14,BagRefLabel,false,1,153);
    }

    void BagGridView(int[] ids){
        int slot=bagSlot;
        Txt("ПРЕДМЕТЫ   /   "+(slot==BagFood?BagLabel(slot).ToUpperInvariant():category[slot].ToUpperInvariant()),288,157,14,BagRefLabel,false,1,419);
        Txt(ids.Length+" вид.",795,157,14,BagRefActive,true,1,68);
        Txt("Выберите карточку, затем установите предмет в сборку",289,179,14,BagMuted,false,1,536);
        int pages=Math.Max(1,(ids.Length+BagPageSize-1)/BagPageSize);
        int rodFamily=rodSlot[bagMethod],rodModel=bagDraft[rodFamily];
        int wound=slot==6&&rodModel>=0?FittedLineId(rodFamily,rodModel):-1;
        for(int j=0;j<BagPageSize;j++){
            int x=287+j%3*181,y=198+j/3*149;
            int k=bagPage*BagPageSize+j;
            bool has=k<ids.Length;
            int id=has?ids[k]:-1;
            bool selected=has&&id==bagInspect,chose=has&&bagDraft[slot]==id,hover=has&&Over(x,y,172,140);
            BagDetailBox(x,y,172,140,selected?BagRefActive:chose?0x6f8350:has?BagRim:0x354044,255,6);
            BagDetailBox(x+1,y+1,170,138,selected?0x354233:hover?FieldRaised:has?BagDeep:FieldSlate,255,5);
            if(!has){
                if(ids.Length!=0){Line(x+80,y+67,x+92,y+67,0x656858,1.3f);}
                continue;
            }
            BagDetailBox(x+6,y+5,160,79,selected?0x435039:BagTile,255,5);
            TackleThumbnail(slot,id,x+9,y+8,154,70);
            if(chose||id==wound){
                BagDetailBox(x+8,y+7,71,20,0x233326,244,4);
                Txt(slot==12?"Есть":id==wound?"Намотана":"В наборе",x+43,y+16,12,BagRefActive,true);
            }
            Txt(BagName(slot,id),x+85,y+96,16,BagRefLight,true,1,158);
            Txt(slot==BagFood?BaitDetail(id):Stat(slot,id),x+85,y+116,13,BagRefLabel,true,1,160);
            if(slot==6)Txt(LineStock(id)+" м в запасе",x+85,y+132,12,LineStock(id)>0?BagRefActive:BagMuted,true,1,159);
            else if(slot<6){
                int code=GearTier(slot,id);
                int tone=tierColor[Math.Max(0,Math.Min(tierColor.Length-1,code))];
                Line(x+65,y+130,x+105,y+130,tone,1.5f,211);
            }
            Hit(x,y,172,140,()=>{bagInspect=id;bagNote="";});
        }
        if(ids.Length==0){
            FieldPanel(287,198,534,289,FieldSlate,255,9);
            Txt(slot==12?"Эхолот ещё не куплен":"Здесь пока пусто",556,286,23,BagRefLight,true);
            Txt("Загляните в магазин снастей",556,328,16,BagRefLabel,true);
        }
        int page=bagPage;
        if(page>0)BagFlatButton(287,514,45,33,"‹",()=>BagSetPage(page-1,ids),false,24);
        else{BagDetailBox(287,514,45,33,BagDeep);Txt("‹",309,530,24,0x7d8b8d,true);}
        Txt((page+1)+" / "+pages,370,530,15,BagRefLabel,true,1,51);
        if(page+1<pages)BagFlatButton(407,514,45,33,"›",()=>BagSetPage(page+1,ids),false,24);
        else{BagDetailBox(407,514,45,33,BagDeep);Txt("›",429,530,24,0x7d8b8d,true);}
        if(slot!=BagFood)
            BagFlatButton(550,510,271,39,"В магазин: "+category[slot],()=>{PanelMode(3);ShopSelect(slot);},false,15);
        else Txt("Наживки не расходуются",695,530,15,BagRefLabel,true,1,246);
    }
    void BagSetPage(int page,int[] ids){
        if(page<0||page*BagPageSize>=ids.Length)return;
        bagPage=page;
        bagInspect=ids[page*BagPageSize];
        bagNote="";
    }
    void BagBrowseWheel(int delta){
        if(overlay!=5||delta==0)return;
        if(bagOverview){
            if(Over(76,BagBodyY,1204,BagBodyH))BagScrollBy(-Math.Sign(delta)*Math.Max(1,Math.Abs(delta)/120)*66);
            return;
        }
        if(!Over(287,148,535,400))return;
        int[] ids=BagVisibleIds();
        BagInspectContext(ids);
        BagSetPage(bagPage-Math.Sign(delta),ids);
        Invalidate();
    }

    void BagDetailsView(){
        int slot=bagSlot,id=bagInspect;
        BagDetailBox(838,146,344,409,BagDeep,255,7);
        Box(850,165,3,70,BagRefActive);
        if(id>=0){
            Txt(BagName(slot,id),861,166,19,BagRefLight,false,1,304);
            TackleThumbnail(slot,id,864,177,294,68);
            string stat=slot==BagFood?BaitDetail(id):Stat(slot,id);
            Txt(stat,1010,255,14,BagRefActive,true,1,313);
            if(slot==6){
                int family=rodSlot[bagMethod],model=bagDraft[family];
                bool wound=model>=0&&FittedLineId(family,model)==id;
                string stock=LineStock(id)+" м в запасе   /   "+(wound?
                    "намотано "+FittedLineMeters(family,model)+" м":"нужно "+LineMetersForRod(family)+" м");
                Txt(stock,1010,276,14,wound?BagRefActive:BagRefLabel,true,1,316);
            }
        }else{
            int rod=rodSlot[bagMethod],fitted=bagDraft[rod];
            Txt(slot==12?"Эхолот необязателен":"Выберите предмет",860,166,18,BagRefLight,false,1,304);
            if(fitted>=0)TackleThumbnail(rod,fitted,865,177,292,70);
        }

        bool mounted=id>=0&&id==bagDraft[slot];
        if(id>=0&&!mounted&&slot!=12&&!BagLocked)
            BagFlatButton(852,290,196,30,"Установить",()=>BagPick(slot,id),true,15);
        else{
            BagDetailBox(852,290,196,30,0x2d393b,255,4);
            Txt(slot==12?id>=0?"Активен в лунке":"Необязательно":mounted?"Выбран для сборки":"Установить",950,304,14,mounted||slot==12?BagRefActive:BagMuted,true);
        }
        if(slot!=12&&!BagLocked&&bagDraft[slot]>=0)BagFlatButton(1057,290,108,30,"Снять",()=>BagRemove(slot),false,14);
        Txt("СБОРКА   /   "+gear[bagMethod].ToUpperInvariant(),850,338,13,BagRefLabel,false,1,313);

        int[] slots=BagSlots(bagMethod);
        int pitch=slots.Length>=8?22:25;
        for(int j=0;j<slots.Length;j++){
            int s=slots[j],choice=bagDraft[s],y=350+pitch*j;
            bool on=s==bagSlot,present=BagValid(bagMethod,s,choice);
            BagDetailBox(850,y,317,pitch-2,on?0x354233:Over(850,y,317,pitch-2)?FieldRaised:FieldSlate,255,3);
            Txt(BagLabel(s),858,y+11,13,on?BagRefActive:BagRefLabel,false,1,105);
            Txt(present?BagName(s,choice):s==12?"Не куплен":"Выберите предмет",
                977,y+11,13,present?BagRefLight:s==12?BagRefLabel:BagRefActive,false,1,166);
            Txt("›",1156,y+10,18,on?BagRefActive:BagRefLabel,true);
            Hit(850,y,317,pitch-2,()=>{bagSlot=s;bagNote="";});
        }
        int missing=BagMissing(bagMethod,bagDraft);
        if(missing<0){
            int weak=rodSlot[bagMethod];
            foreach(int s in new[]{6,8})if(Rating(s,bagDraft[s])<Rating(weak,bagDraft[weak]))weak=s;
            Txt("Нагрузка "+N(Rating(weak,bagDraft[weak]))+" кг   /   предел: "+BagLabel(weak).ToLowerInvariant(),1009,540,14,BagRefActive,true,1,314);
        }else Txt("Не хватает: "+BagLabel(missing).ToLowerInvariant(),1009,540,14,BagRefActive,true,1,314);
    }

    void BagControls(){
        BagDetailBox(96,572,1086,74,BagDeep);
        Txt("ЗАКРЕПИТЬ СБОРКУ   /   НА ВОДЕ: 1–3",109,588,13,BagRefLabel);
        for(int j=0;j<3;j++){
            int i=j,x=108+149*j;
            string label=(i+1)+"   "+(quickKits[i]==null?"пусто":gear[quickMethod[i]]);
            BagFlatButton(x,601,142,34,label,()=>BagPin(i),false,15);
        }
        string why=BagReason(false),lineInfo=bagSlot==6?BagLineNote():"";
        string message=why!=""?why:bagNote!=""?bagNote:lineInfo!=""?lineInfo:"Выберите предмет, затем возьмите снасть";
        Txt(message,728,597,15,BagRefActive,true,1,324);
        Txt("Esc   Назад к предметам",728,622,14,BagRefLabel,true,1,324);
        string action=menu?"Взять на выезд":"Взять в руки";
        if(why=="")BagFlatButton(904,584,267,49,action+"   [Enter]",()=>BagTake(),true,18);
        else{BagDetailBox(904,584,267,49,BagRim);Txt(action,1037,608,18,0xb6c4c6,true);}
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
