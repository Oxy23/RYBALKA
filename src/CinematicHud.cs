using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Game {
    // All geometry lives in the same 1280 × 720 frame as MovePoint / ClickGame;
    // popovers consume clicks only while visible. The centre is for the water.
    const int HudWhite=0xf8faf9,HudLime=0xc4e45f,HudAmber=0xffb426,HudGraphite=0x141c20;
    bool hudTray,hudEquipment,hudTrayGear;
    // Reserve room for the temporary third line so that repeated + / − clicks
    // never fall through to a different setting as its readout appears.
    const int GearHeight=278,GearTop=702-96-GearHeight-8;
    bool OverHudControls{get{return OverRodRack||hudEquipment&&Over(16,GearTop,296,GearHeight);}}
    int hudLastBrake=-1,hudLastMethod=-1,hudLastRod=-1;
    double hudBrakeUntil,hudDepthUntil,hudPrevDepth=-1;
    Play hudLastState;
    void CinematicHud(){
        var mode=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;
        int brake=DragSetting(Reel);
        if(hudLastState==state&&hudLastMethod==method&&hudLastRod==rodStationIndex){
            if(brake!=hudLastBrake)hudBrakeUntil=clock+1.6;
            if(CanDepth&&Math.Abs(depth-hudPrevDepth)>.0001)hudDepthUntil=clock+1.25;
        }else hudDepthUntil=hudBrakeUntil=0;
        hudLastState=state;hudLastMethod=method;hudLastRod=rodStationIndex;
        hudLastBrake=brake;hudPrevDepth=depth;
        if(!Winter)DrawRodStations();
        else if(TrapCount>0||method==8&&!CloseIce)HudTraps();
        if(IceJig&&FishingNow&&upgrades[4]>0)Sonar();
        if(state==Play.Ready||state==Play.Charge)HudAim();
        if(state==Play.Fight)HudFight();
        else{
            if(Surveying)hudEquipment=false;
            else HudTackle();
            HudRetrieve();
            HudAction();
        }
        HudHeader();
        if(FishingNow&&MetalIce&&showStroke&&!hudTray)HudStroke();
        g.SmoothingMode=mode;
    }
    void HudNotice(){
        int w=Math.Min(598,(int)Math.Ceiling(g.MeasureString(note,Face(15)).Width)+36);
        Glass(640-w/2,17,w,33,12,HudGraphite,218,HudWhite,34);
        Txt(note,640,33,15,HudWhite,true,1,w-24);
    }
    void HudPin(int x,int y,int c,bool solid){
        using(var path=new GraphicsPath()){
            path.AddBezier(x,y+9,x-2,y+5,x-7,y+1,x-7,y-3);
            path.AddArc(x-7,y-10,14,14,180,180);
            path.AddBezier(x+7,y-3,x+7,y+1,x+2,y+5,x,y+9);
            path.CloseFigure();
            if(solid){
                using(var brush=new SolidBrush(C(c)))g.FillPath(brush,path);
            }else using(var pen=new Pen(C(c),1.6f))g.DrawPath(pen,path);
        }
        Oval(x,y-3,5,5,solid?HudGraphite:c,255,true);
    }
    void HudSky(int x,int y,int c){
        if(Daylight(hour)<.25){
            using(var path=new GraphicsPath()){
                path.AddBezier(x+2,y-9,x-12,y-8,x-10,y+12,x+3,y+8);
                path.AddBezier(x+3,y+8,x+6,y+7,x+8,y+5,x+9,y+3);
                path.AddBezier(x+9,y+3,x,y+4,x-2,y-3,x+2,y-9);
                using(var pen=new Pen(C(c),1.55f))g.DrawPath(pen,path);
            }
        }else if(weather>0){
            using(var path=new GraphicsPath()){
                path.AddBezier(x-6,y+3,x-12,y+3,x-11,y-5,x-6,y-5);
                path.AddBezier(x-6,y-5,x-3,y-12,x+5,y-10,x+6,y-4);
                path.AddBezier(x+6,y-4,x+12,y-3,x+11,y+3,x+7,y+3);
                path.CloseFigure();
                using(var pen=new Pen(C(c),1.5f))g.DrawPath(pen,path);
            }
            if(weather==2)for(int j=-1;j<2;j++)Line(x+5*j,y+6,x+5*j-1,y+9,c,1.35f);
        }else{
            Oval(x,y,10.5,10.5,c,255,false,1.5f);
            for(int j=0;j<8;j++){
                double a=j*Math.PI/4,xx=Math.Cos(a),yy=Math.Sin(a);
                Line(x+xx*7.7,y+yy*7.7,x+xx*11,y+yy*11,c,1.5f);
            }
        }
    }
    void HudHeader(){
        int nameWidth=(int)Math.Ceiling(g.MeasureString(places[place],Face(17)).Width);
        int split=16+Math.Min(233,Math.Max(159,nameWidth+49));
        int right=Winter?split:split+105;
        int trayY=Winter?78:60;
        if(Over(16,14,right-16,trayY-22)&&!held)hudTray=true;
        else if(!Over(8,7,Math.Max(right,316),trayY+GearHeight)||held)hudTray=false;
        if(!hudTray)hudTrayGear=false;
        if(Winter){
            // Contrast fades away over the ice, rather than wrapping each line in a box.
            using(var shade=new GraphicsPath()){
                shade.AddEllipse(-split,-63,2*split+100,210);
                using(var brush=new PathGradientBrush(shade)){
                    brush.CenterPoint=new PointF(58,38);
                    brush.CenterColor=C(0x0a1016,145);
                    brush.SurroundColors=new[]{C(0x0a1016,0)};
                    g.FillPath(brush,shade);
                }
            }
            HudPin(34,32,HudWhite,true);
            Oval(34,59,16,16,HudWhite,255,false,1.7f);
            Line(34,59,34,53,HudWhite,1.6f);Line(34,59,38,61,HudWhite,1.6f);
            Txt(places[place],50,31,17,HudWhite,false,1,split-44);
            Txt(TimeString,50,58,18,HudWhite);
            Hit(16,14,split-16,30,()=>OpenSectorMap(place,false));
            Hit(16,45,split-16,27,HudAdvance);
        }else{
            Glass(16,16,right-16,36,15,HudGraphite,hudTray?225:188,HudWhite,28);
            HudPin(35,34,HudLime,false);
            Txt(places[place],50,33,17,HudWhite,false,1,split-57);
            Line(split,24,split,44,HudWhite,1,107);
            HudSky(split+29,34,HudLime);
            Txt(TimeString,split+45,33,17,HudWhite);
            Hit(16,16,split-16,36,()=>OpenSectorMap(place,false));
            Hit(split,16,105,36,HudAdvance);
        }
        if(!hudTray)return;
        if(hudTrayGear){HudGearPanel(16,trayY,true);return;}
        int y=trayY;
        Glass(16,y,296,261,13,HudGraphite,239,HudWhite,46);
        Hit(16,y,296,261,delegate{});
        Txt(SectorName(place,waterSector),27,y+18,16,HudWhite,false,1,273);
        Txt(seasons[season]+" · "+WeatherName+" · "+Temperature+" °C  ·  "+(wind>=0?"→ ":"← ")+N(Math.Abs(wind))+" м/с",27,y+40,13,Ice,false,1,272);
        string info=Sea?(CurrentSpeed>=0?"Прилив":"Отлив"):waterTips[place];
        Txt(info+" · "+DayPart,27,y+59,13,Ice,false,1,272);
        y+=76;
        HudMini(26,y,133,"N   Карта",()=>OpenSectorMap(place,false));
        HudMini(166,y,135,state==Play.Ready?"T   Вперёд на 3 ч":"T   Время",HudAdvance);
        y+=30;
        HudMini(26,y,133,"I   Рюкзак",()=>PanelMode(5));
        HudMini(166,y,135,"Снасть  ›",()=>hudTrayGear=true,true);
        y+=30;
        HudMini(26,y,133,"B   "+coins+" мон.",()=>PanelMode(3));
        HudMini(166,y,135,"K   Профиль",()=>PanelMode(6));
        y+=30;
        HudMini(26,y,133,"J   Журнал",()=>PanelMode(1));
        HudMini(166,y,135,"H   Управление",()=>PanelMode(2));
        y+=30;
        HudMini(26,y,133,muted?"M   Без звука":"M   Звук",ToggleSound);
        HudMini(166,y,135,full?"F11   В окно":"F11   На весь экран",FullScreen);
        y+=30;
        HudMini(26,y,133,"P   Пауза",()=>{paused=true;held=false;});
        HudMini(166,y,135,state==Play.Ready?"В меню":"R   Смотать",()=>{if(state==Play.Ready)GoHome();else ResetRod();});
    }
    void HudAdvance(){
        if(state==Play.Ready)PassTime();else Tell("Сначала смотайте снасть.");
    }
    void HudMini(int x,int y,int w,string s,Action action,bool selected=false){
        bool over=Over(x,y,w,26);
        Glass(x,y,w,26,6,over?0x435044:selected?0x343f2f:0x2b3539,236,HudLime,over?122:0);
        Txt(s,x+w/2,y+13,13,selected||over?HudLime:HudWhite,true,1,w-7);
        Hit(x,y,w,26,action);
    }
    void HudGearPanel(int x,int y,bool top){
        Glass(x,y,296,GearHeight,13,HudGraphite,240,HudWhite,46);
        Hit(x,y,296,GearHeight,delegate{});
        int l=x+10,r=x+251;
        HudMini(l,y+9,35,"‹",()=>CycleGear(-1));
        HudMini(r,y+9,35,"›",()=>CycleGear(1));
        Txt(gear[method]+"   Q / E",x+148,y+22,15,HudWhite,true,1,197);
        HudMini(l,y+40,276,ItemName(RodSlot,RodTier)+"  ·  "+N(RigRating(RodSlot))+" кг",()=>OpenBagFor(RodSlot));
        HudMini(l,y+71,276,MetalIce?WinterLureTitle():BaitLabelWithWeight(bait),()=>OpenBagFor(BagFood),true);
        if(CanDepth){
            HudMini(l,y+102,35,"−",()=>ChangeDepth(Winter&&FishingNow?1:-1));
            HudMini(r,y+102,35,"+",()=>ChangeDepth(Winter&&FishingNow?-1:1));
            Txt(Winter&&depth>=11.9?"Спуск до дна":"Спуск  "+N(depth)+" м",x+148,y+115,14,HudWhite,true);
        }else Txt(method==4?"По поверхности":method==2?"Проводка":"У дна",x+148,y+115,14,Ice,true);
        HudMini(l,y+132,35,"−",()=>AdjustDrag(-1));
        HudMini(r,y+132,35,"+",()=>AdjustDrag(1));
        Txt("Фрикцион  "+DragSetting(Reel)+" · "+DragLabel(Reel),x+148,y+145,14,DragLimit(Reel)>=RigRating(RodSlot)?Red:HudLime,true,1,199);
        Hit(l+38,y+132,200,26,()=>OpenBagFor(7));
        HudMini(l,y+163,135,"F   Прикорм ×"+feedCount,Feed);
        if(CloseIce)HudMini(x+151,y+163,135,"Z   Масштаб",SwitchZoom);
        else HudMini(x+151,y+163,135,"G   Глубины",()=>bathymetry=!bathymetry,bathymetry);
        if(state==Play.Ready&&!Winter&&method!=9)HudMini(l,y+194,135,lowCast?"C   Низкий":"C   Высокий",()=>lowCast=!lowCast);
        else if(MetalIce)HudMini(l,y+194,135,"V   Взмах",()=>showStroke=!showStroke,showStroke);
        else HudMini(l,y+194,135,"I   Рюкзак",()=>PanelMode(5));
        if(top)HudMini(x+151,y+194,135,"‹   Назад",()=>hudTrayGear=false);
        else HudMini(x+151,y+194,135,state==Play.Ready?"В меню":"R   Смотать",()=>{if(state==Play.Ready)GoHome();else ResetRod();});
        Txt(ItemName(7,Reel)+"  ·  "+N(ReelBrake(Reel))+" кгс",x+148,y+230,12,Ice,true,1,274);
        string tip=tips[method];
        int split=tip.IndexOf(' ',tip.Length/2);
        if(split>0){
            Txt(tip.Substring(0,split),x+148,y+247,13,HudWhite,true,0,274);
            Txt(tip.Substring(split+1),x+148,y+263,13,HudWhite,true,0,274);
        }
    }
    void HudAim(){
        if(!Winter&&!OnWater&&state!=Play.Charge&&!bathymetry)return;
        int x=(int)ax,y=(int)ay;
        if(state==Play.Ready&&OverHudControls)return;
        double z=LakeDepth(ax,ay);
        Hole hole=Winter?Near(ax,ay):null;
        if(state==Play.Ready&&hole==null){
            Oval(x,y,31,11,0x151b1c,157,false,2.4f);
            Oval(x,y,31,11,HudWhite,200,false,1.05f);
            Oval(x,y,4,3,HudLime,255,true);
        }
        if(!Winter&&!bathymetry)return;
        string label=BottomName(HabitatAt(ax,ay,z))+" · "+N(z)+" м";
        if(Winter){
            double walk=Distance(feetX,feetY,ax,ay);
            string move=walk>26?"Идти "+(int)(walk*.24)+" м":hole==null?"Бурить":hole.flag<0?"Лунка":hole.flag==0?"Поднять":"Жерлица";
            label+=" · "+move;
        }
        int width=(int)g.MeasureString(label,Face(14)).Width+24;
        x=(int)Clamp(x,16+width/2,1264-width/2);
        int baseline=y-(hole!=null&&hole.flag>=0?100:38);
        Glass(x-width/2,baseline-14,width,28,10,HudGraphite,199);
        Txt(label,x,baseline,14,HudWhite,true);
    }
    void HudTraps(){
        // Retain the five original number-button centres, also for off-sector traps.
        Glass(943,96,301,41,12,HudGraphite,196,HudWhite,34);
        Txt("Жерлицы",954,116,15,HudWhite);
        for(int j=1;j<=TrapLimit;j++){
            Hole trap=Trap(j);
            int x=1050+38*(j-1);
            bool raised=trap!=null&&trap.flag==0;
            bool hot=trap!=null&&Over(x,100,33,34)&&state==Play.Ready;
            if(raised||hot||trap!=null)Glass(x,101,32,31,8,raised?HudAmber:hot?HudLime:0x455356,raised||hot?249:191);
            Txt(j.ToString(),x+16,116,15,raised||hot?Ink:trap!=null?Light:0x98a0a4,true);
            if(trap!=null&&state==Play.Ready)Hit(x,100,33,34,()=>VisitTrap(trap));
        }
    }
    void HudTackle(){
        // The ice view is intentionally bare with the fish finder switched on.
        // Changes to drag/drop still get immediate visual feedback.
        bool close=CloseIce&&IceJig;
        bool hasFinder=close&&upgrades[4]>0&&sonarOn;
        bool brakeInfo=clock<hudBrakeUntil,depthInfo=clock<hudDepthUntil;
        if(hasFinder&&!brakeInfo&&!depthInfo){hudEquipment=false;return;}
        string depthName=close?"Приманка:":"Глубина:";
        double bottom=close?baseDepth:FishingNow?LakeDepth(px,py):LakeDepth(ax,ay);
        string depthValue=N(close?lureDepth:bottom)+" м";
        bool artificial=MetalIce||BaitIsArtificial(bait);
        string baitName=close?"Дно:":artificial?"Приманка:":"Наживка:";
        string baitValue=close?N(bottom)+" м":BaitLabelWithWeight(bait);
        if(!close&&!artificial&&baitValue.Length>0)baitValue=char.ToLowerInvariant(baitValue[0])+baitValue.Substring(1);
        int a=31+(int)g.MeasureString(depthName,Face(18,0)).Width;
        int b=31+(int)g.MeasureString(baitName,Face(18,0)).Width;
        int width=Math.Max(a+(int)g.MeasureString(depthValue,Face(18)).Width,b+(int)g.MeasureString(baitValue,Face(18)).Width);
        width=Math.Max(162,Math.Min(358,width));
        bool lineInfo=!close&&FishingNow&&(ActiveLure||held||lineLeft<.98);
        string extra="";
        if(brakeInfo)extra="Фрикцион  "+DragSetting(Reel)+" · "+DragLabel(Reel);
        else if(close&&upgrades[4]==0)extra="B   Эхолот в магазине";
        else if(depthInfo)extra="Спуск  "+N(depth)+" м";
        else if(lineInfo)extra=method==4?"Слабина  "+(int)(slack*100)+"%":"Приманка  "+N(lureDepth)+" м   ·   Леска  "+(int)(lineLeft*100)+"%";
        int h=extra.Length>0?96:70;
        // Winter overview: keep the clickable tackle above the ice. A hover
        // over a near-shore point must never open the settings drawer.
        bool overIce=Winter&&!CloseIce;
        int y=overIce?85:702-h;
        if(extra.Length>0)width=Math.Max(width,(int)g.MeasureString(extra,Face(14)).Width+24);
        if(Over(16,y,width,h)&&!held)hudEquipment=true;
        else if(!Over(8,GearTop-5,314,712-GearTop)||held)hudEquipment=false;
        if(close||overIce)hudEquipment=false;
        if(overIce&&hudTray)return;
        Glass(16,y,width,h,14,HudGraphite,hudEquipment?221:178,HudWhite,19);
        Txt(depthName,26,y+19,18,HudWhite,false,0);
        Txt(depthValue,a,y+19,18,HudLime);
        Txt(baitName,26,y+49,18,HudWhite,false,0);
        Txt(baitValue,b,y+49,18,HudLime,false,1,16+width-b-9);
        if(!close){
            Hit(16,y,width,34,()=>PanelMode(5));
            Hit(16,y+34,width,36,()=>OpenBagFor(BagFood));
        }
        if(extra.Length>0){
            bool buy=close&&upgrades[4]==0&&!brakeInfo;
            Txt(extra,26,y+77,14,buy?HudLime:brakeInfo&&DragLimit(Reel)>=RigRating(RodSlot)?Red:HudWhite,false,1,width-18);
            if(lineInfo&&!brakeInfo&&!depthInfo)HudMeter(27,y+88,width-22,method==4?slack:lineLeft,method==4?HudAmber:HudLime,3);
            if(buy)Hit(16,y+62,width,34,()=>PanelMode(3));
        }
        if(hudEquipment)HudGearPanel(16,GearTop,false);
    }
    void HudMeter(int x,int y,int width,double value,int tint,int thickness){
        int size=(int)Math.Round(width*Clamp(value,0,1));
        Glass(x,y,width,thickness,thickness/2,0xffffff,34);
        if(size>=2)Glass(x,y,size,thickness,thickness/2,tint,255);
    }
    void HudAction(){
        if(state==Play.Bite){
            // A short strike reminder only while the real hook window is open.
            Glass(516,630,248,55,14,HudGraphite,224,HudAmber,89);
            Oval(538,652,9,9,HudAmber,255,true);
            Txt("Поклёвка  ·  ПКМ",651,651,18,HudWhite,true);
            HudMeter(533,669,214,1-elapsed/Math.Max(.01,biteTime),HudAmber,4);
            Hit(516,630,248,55,Twitch);
            return;
        }
        if(state==Play.Walk||state==Play.Air){
            string move=state==Play.Walk?"Идём по льду · "+(int)(Distance(feetX,feetY,px,py)*.24)+" м   /   R   Стоп":perfect?"Точный заброс":"Заброс";
            int w=(int)g.MeasureString(move,Face(15)).Width+38;
            Glass(640-w/2,655,w,37,12,HudGraphite,207);
            Txt(move,640,673,15,HudWhite,true);
            if(state==Play.Walk)Hit(640-w/2,655,w,37,ResetRod);
            return;
        }
        if(state==Play.Charge||state==Play.Drill){
            const int x=475,w=330;
            int y=(state==Play.Drill?py:ay)>543?192:672;
            Glass(x-17,y-49,w+34,75,14,HudGraphite,226,HudWhite,39);
            if(state==Play.Charge){
                Txt((lowCast?"Низкий":"Высокий")+" заброс · отпустите в зелёной зоне",640,y-27,15,HudWhite,true,1,w);
                Glass(x,y,w,8,4,0x596566,227);
                double tolerance=lowCast?.064:.096;
                int leftX=x+(int)(w*(Goal-tolerance));
                Glass(leftX,y,(int)(w*tolerance*2),8,4,HudLime,255);
                int marker=x+(int)(power*w);
                Glass(marker-2,y-6,4,20,2,HudWhite,255);
            }else{
                Txt("Бурение  "+(int)(drilled*100)+"%",x,y-27,16,HudWhite);
                Txt(heat>.76?"Отпустите ЛКМ":"Нагрев бура",x+245,y-27,15,heat>.76?Red:Ice,true);
                HudMeter(x,y,w,heat,heat>.76?Red:HudLime,7);
            }
        }
    }
    void HudFight(){
        const int x=16,y=579;
        int warning=tension>.85?Red:tension>.67?HudAmber:HudLime;
        double remaining=startDistance+reserve-distance;
        bool slip=spoolSpeed>.06;
        string spool=slip?"Отдача  "+N(spoolSpeed)+" м/с":reelSpeed>.06?(ReelPace>1?"Быстро  ":"Подмотка  ")+N(reelSpeed)+" м/с":"ЛКМ · мотать";
        Glass(x,y,412,126,14,HudGraphite,223,HudWhite,60);
        Txt("Натяжение",x+13,y+19,16,HudWhite);
        Txt(N(lineForce)+" / "+N(rigLimit)+" кгс",x+171,y+19,15,warning,true,1,125);
        HudMeter(x+14,y+35,218,tension,warning,6);
        if(DragLimit(Reel)<rigLimit){
            int marker=x+14+(int)(218*DragLimit(Reel)/rigLimit);
            Line(marker,y+32,marker,y+44,HudWhite,1.4f);
        }
        Txt(Winter?"До лунки":"До берега",x+13,y+57,14,Ice);
        Txt(N(distance)+" м",x+184,y+57,15,HudWhite,true);
        Txt("Силы рыбы",x+13,y+80,14,Ice);
        HudMeter(x+112,y+78,120,stamina,HudAmber,5);
        Txt("Леска  "+N(remaining)+" м",x+13,y+105,14,remaining<reserve*.2?Red:Ice,false,1,117);
        HudMeter(x+133,y+103,99,remaining/Math.Max(.01,startDistance+reserve),remaining<reserve*.2?Red:Ice,5);
        Line(x+245,y+14,x+245,y+112,HudWhite,.9f,60);
        Txt("Фрикцион  "+DragSetting(Reel),x+328,y+18,15,HudWhite,true);
        HudMini(x+256,y+31,28,"−",()=>AdjustDrag(-1));
        HudMini(x+370,y+31,28,"+",()=>AdjustDrag(1));
        Txt(DragLabel(Reel),x+327,y+44,14,DragLimit(Reel)>=rigLimit?Red:HudLime,true,1,80);
        Txt("A / D  ·  колесо",x+327,y+73,13,Ice,true);
        Txt(spool,x+327,y+102,14,slip?HudAmber:HudWhite,true,1,148);
        if(rodJolt>.35){
            Glass(39,y-37,351,30,10,HudGraphite,219);
            Txt("Не дёргайте удилище: скачок нагрузки",214,y-22,14,HudAmber,true,1,333);
        }
    }
    void HudStroke(){
        // Optional telemetry stays clear of the glove, hole, sounder and bite alert.
        string label=descending?"Погружение":rest>.15?"Пауза  "+N(rest)+" с":
            VibIce?(vibPulse>.16&&vSpeed<-.09?"Подъём · вибрация":vSpeed>.075?"Ровный спуск":vSpeed<-.14?"Подъём":"Под лункой"):
            vSpeed<-.14?"Подъём":Balance?(across*hSpeed<0?"Возврат":"Уход в сторону"):"Осыпание";
        Glass(16,87,244,126,12,HudGraphite,212,HudWhite,41);
        Txt(label,29,106,16,HudWhite,false,1,192);
        Txt("V",238,106,14,HudLime,true);
        Hit(220,88,39,34,()=>showStroke=false);
        Txt("Взмах",29,130,14,Ice);
        Txt((int)Math.Round(strokeSize*100)+" см",203,130,15,HudWhite,true);
        Txt("Пик скорости",29,153,14,Ice);
        Txt(N(strokePeak)+" м/с",203,153,15,HudWhite,true);
        Txt("Смещение",29,176,14,Ice);
        Txt((int)Math.Round(across*100)+" см",203,176,15,HudWhite,true);
        Line(31,197,245,197,HudWhite,1,87);Line(138,193,138,201,HudWhite,1.2f,179);
        Oval(138+104*Clamp(across/1.2,-1,1),197,7,7,HudLime,255,true);
    }
}
