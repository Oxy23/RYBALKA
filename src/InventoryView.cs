using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

partial class Game {
    const int BagPageSize=6;
    int bagPage,bagInspect=-1,bagViewSlot=-1,bagViewMethod=-1;
    int[] bagViewDraft;
    const int BagDeep=0x32342f,BagTile=0x3e403a,BagRim=0x616359,BagMuted=0xa9aba0;
    void BagDetailBox(int x,int y,int w,int h,int color,int alpha=255,int radius=0){Box(x,y,w,h,color,alpha);}

    void Inventory(){
        ReferenceShell(bagOverview?"Рюкзак":"Сборка снасти",false);
        if(bagOverview){InventoryOverview();return;}
        BagFlatButton(97,98,142,31,"‹   К предметам",()=>BagBackToOverview());
        Txt(places[place]+"   /   "+seasons[season],287,114,13,BagRefLabel,false,0,410);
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
        if(bagSlot==BagFood)return BagFoods(bagMethod).Select(FoodId).ToArray();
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
            BagDetailBox(96,y,178,27,on?BagRefActive:Over(96,y,178,27)?0x535748:BagDeep,255,4);
            Oval(110,y+13,7,7,on?BagDeep:available?BagRefActive:0x757768,255,available);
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
            BagDetailBox(x,y,172,140,selected?BagRefActive:chose?0x828a4b:has?BagRim:0x47493f,255,6);
            BagDetailBox(x+1,y+1,170,138,selected?0x484b3d:hover?0x424538:has?BagDeep:0x31332b,255,5);
            if(!has){
                if(ids.Length!=0){Line(x+80,y+67,x+92,y+67,0x656858,1.3f);}
                continue;
            }
            BagDetailBox(x+6,y+5,160,79,selected?0x4a4b3d:BagTile,255,5);
            TacklePortrait(slot,id,x+9,y+8,154,70);
            if(chose||id==wound){
                BagDetailBox(x+8,y+7,71,20,0x444922,244,4);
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
            Txt(slot==12?"Эхолот ещё не куплен":"Здесь пока пусто",556,286,23,BagRefLight,true);
            Txt("Загляните в магазин снастей",556,328,16,BagRefLabel,true);
        }
        int page=bagPage;
        if(page>0)BagFlatButton(287,514,45,33,"‹",()=>BagSetPage(page-1,ids),false,24);
        else{BagDetailBox(287,514,45,33,BagDeep);Txt("‹",309,530,24,0x787b6f,true);}
        Txt((page+1)+" / "+pages,370,530,15,BagRefLabel,true,1,51);
        if(page+1<pages)BagFlatButton(407,514,45,33,"›",()=>BagSetPage(page+1,ids),false,24);
        else{BagDetailBox(407,514,45,33,BagDeep);Txt("›",429,530,24,0x787b6f,true);}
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
            TacklePortrait(slot,id,864,177,294,68);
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
            if(fitted>=0)RodPortrait(rod,fitted,865,177,292,70);
        }

        bool mounted=id>=0&&id==bagDraft[slot];
        if(id>=0&&!mounted&&slot!=12&&!BagLocked)
            BagFlatButton(852,290,196,30,"Установить",()=>BagPick(slot,id),true,15);
        else{
            BagDetailBox(852,290,196,30,0x3f4339,255,4);
            Txt(slot==12?id>=0?"Активен в лунке":"Необязательно":mounted?"Выбран для сборки":"Установить",950,304,14,mounted||slot==12?BagRefActive:BagMuted,true);
        }
        if(slot!=12&&!BagLocked&&bagDraft[slot]>=0)BagFlatButton(1057,290,108,30,"Снять",()=>BagRemove(slot),false,14);
        Txt("СБОРКА   /   "+gear[bagMethod].ToUpperInvariant(),850,338,13,BagRefLabel,false,1,313);

        int[] slots=BagSlots(bagMethod);
        for(int j=0;j<slots.Length;j++){
            int s=slots[j],choice=bagDraft[s],y=350+25*j;
            bool on=s==bagSlot,present=BagValid(bagMethod,s,choice);
            BagDetailBox(850,y,317,23,on?0x494e3b:Over(850,y,317,23)?0x45473c:0x3b3e35,255,3);
            Txt(BagLabel(s),858,y+11,13,on?BagRefActive:BagRefLabel,false,1,105);
            Txt(present?BagName(s,choice):s==12?"Не куплен":"Выберите предмет",
                977,y+11,13,present?BagRefLight:s==12?BagRefLabel:BagRefActive,false,1,166);
            Txt("›",1156,y+10,18,on?BagRefActive:BagRefLabel,true);
            Hit(850,y,317,23,()=>{bagSlot=s;bagNote="";});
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
        Txt(message,728,597,15,why!=""?BagRefActive:BagRefActive,true,1,324);
        Txt("Esc   Назад к предметам",728,622,14,BagRefLabel,true,1,324);
        string action=menu?"Взять на выезд":"Взять в руки";
        if(why=="")BagFlatButton(904,584,267,49,action+"   [Enter]",()=>BagTake(),true,18);
        else{BagDetailBox(904,584,267,49,BagRim);Txt(action,1037,608,18,0xb5b7a9,true);}
    }

    // Small standalone equipment thumbnails make every category recognizable
    // without borrowing store UI state or depending on artwork from another game.
    void TacklePortrait(int slot,int id,int x,int y,int w,int h){
        if(slot<6){RodPortrait(slot,id,x,y,w,h);return;}
        if(slot==LineSlot){LinePortrait(id,x,y,w,h);return;}
        if(slot==BagFood){BaitPortrait(id,x,y,w,h);return;}
        GraphicsState saved=g.Save();
        try{
            g.SetClip(new Rectangle(x,y,w,h),CombineMode.Intersect);
            g.TranslateTransform(x+w*.5f,y+h*.51f);
            float s=Math.Min(w/114f,h/70f);
            g.ScaleTransform(s,s);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            int tone=portraitInlays[(id%portraitInlays.Length+slot*7)%portraitInlays.Length];
            int shade=PortraitBlend(tone,0x142632,.69);
            Oval(0,28,95,5,0x051525,115,true);
            if(slot==7){
                g.RotateTransform(-18f);
                Box(-22,-7,44,23,shade);Oval(-11,5,55,43,shade,255,true);
                Oval(-11,5,52,40,tone,242,false,2.1f);Oval(-14,4,34,32,0x304b60,255,true);
                Oval(-14,4,24,20,0xa8c1c5,255,true);Oval(-14,4,12,13,shade,255,true);
                Oval(-9,-12,73,28,0xc0e2e8,246,false,2.2f);
                Line(13,-6,38,7,0xb3d2db,3);Line(34,7,50,12,0x111f2a,7);
                Line(-16,21,-4,30,0x839caa,5);Line(-19,30,7,30,0x90aeba,4);
            }else if(slot==8){
                g.RotateTransform(20f);
                Oval(-16,-23,10,10,tone,255,false,2.3f);
                using(var pen=new Pen(C(0xcfdbda),2.6f))
                    g.DrawBezier(pen,-16,-18,-10,4,-20,42,15,22);
                Line(15,22,23,8,0xcfdbda,2.6f);Line(22,9,16,12,0xcfdbda,2.2f);
                Line(-17,5,-11,12,tone,1);
            }else if(slot==9||slot==10){
                g.RotateTransform(-14f+id%4*6);
                if(slot==9){
                    Oval(0,0,68,16,shade,255,true);Oval(-1,-3,64,10,tone,255,true);
                    Line(-29,-4,-42,-11,0xdfd5ad,3);Line(-42,-11,-38,3,0xdfd5ad,2);
                    Line(34,0,42,5,0xc9dce1,2.3f);Line(42,5,46,-1,0xc9dce1,1.6f);
                    Oval(22,-3,6,6,Light,255,true);Oval(23,-3,2.7,2.7,Ink,255,true);
                    Line(0,8,1,18,Ice,1.8f);Line(1,18,-6,12,Ice,1.8f);
                    Line(1,18,8,12,Ice,1.8f);
                }else {
                    Oval(3,0,59,15,shade,255,true);Oval(5,-3,54,9,tone,255,true);
                    Oval(-31,0,10,8,Ice,255,false,1.4f);
                    Line(32,0,40,1,Ice,2);Line(40,1,43,8,Ice,2);Line(43,8,36,12,Ice,2);
                }
            }else if(slot==11){
                g.RotateTransform(34f);
                Line(-3,-34,-3,31,0xb6d5de,3);
                Line(-3,-32,7,-24,tone,5);
                Line(7,-24,7,-14,0x62777c,4);
                for(int i=-12;i<=25;i+=7)Line(-13,i+5,7,i,tone,3);
                Line(-9,27,3,34,Ice,2.3f);
            }else if(slot==12){
                Tile(-36,-27,72,48,shade,255,6);
                Tile(-29,-22,58,27,0x0e2b3c,255,3);
                Line(-26,-13,28,-13,0x31596f,1);
                Line(-26,-4,28,-4,0x517883,1);
                Line(-26,0,-12,-6,Aqua,1.5f);Line(-12,-6,-2,-1,Aqua,1.5f);
                Line(-2,-1,4,-10,Gold,1.5f);Line(4,-10,11,-4,Gold,1.5f);Line(11,-4,28,-5,Aqua,1.5f);
                Oval(-11,13,9,9,Ice,255,true);Oval(12,13,9,9,Aqua,255,true);
                Line(30,19,45,29,shade,3);
            }else {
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
}
