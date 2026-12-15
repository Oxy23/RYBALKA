using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using System.Linq;
partial class Game {
    const int Ink=0x11191b,Light=0xf5f7f3,Gold=0xffcc66,Ice=0xb9c6c6,Aqua=0xc0df68,Red=0xf5826f,Panel=0x182122,Blue=0x283335;
    Graphics g;
    Bitmap[] scenes=new Bitmap[10],fishes=new Bitmap[10];
    Bitmap background,iceArt;
    int bgId=-1;
    Dictionary<int,Font> fonts=new Dictionary<int,Font>();
    readonly StringFormat center=new StringFormat(){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap};
    readonly StringFormat left=new StringFormat(){LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap};
    List<Tuple<Rectangle,Action>> buttons=new List<Tuple<Rectangle,Action>>();
    int mx=-1,my=-1;
    float ratio=1,ox,oy;
    void Art(){
        iceArt=SceneResource("hole.png");
        LoadPanoramaArt();
        for(int i=0;i<10;i++){
            fishes[i]=new Bitmap(Resource(i==0?"fish.png":"fish"+i+".png"));
        }
    }
    void MovePoint(MouseEventArgs e){
        mx=(int)Math.Floor((e.X-ox)/ratio);my=(int)Math.Floor((e.Y-oy)/ratio);
        if(!menu&&!paused&&overlay==0&&(state==Play.Ready||state==Play.Charge)&&OnWater){
            // Opening a rod selector or adjusting tackle must not change the selected cast.
            if(state==Play.Ready&&(OverHudControls||buttons.Exists(b=>b.Item1.Contains(mx,my))))return;
            ax=mx;ay=my;
        }
    }
    bool OnWater{get{return LakeSurface.Contains(mx,my);}}
    void ClickGame(){
        if(LandingActive)return;
        for(int i=buttons.Count-1;i>=0;i--)if(buttons[i].Item1.Contains(mx,my)){
            Sound(0);buttons[i].Item2();Invalidate();return;
        }
        if(menu||paused||overlay!=0||state==Play.Result)return;
        if(state==Play.Ready&&!OnWater){Tell(Winter?"Выберите точку на льду":"Выберите точку на воде");return;}
        Press();
    }
    void Hit(int x,int y,int w,int h,Action a){buttons.Add(Tuple.Create(new Rectangle(x,y,w,h),a));}
    bool Over(int x,int y,int w,int h){return mx>=x&&mx<x+w&&my>=y&&my<y+h;}
    static Color C(int rgb,int alpha=255){return Color.FromArgb(alpha,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
    void Box(int x,int y,int w,int h,int col,int a=255){
        using(var b=new SolidBrush(C(col,a)))g.FillRectangle(b,x,y,w,h);
    }
    void Tile(int x,int y,int w,int h,int col,int a=255,int r=6){
        using(var b=new SolidBrush(C(col,a)))g.FillPolygon(b,new Point[]{new Point(x+r,y),new Point(x+w-r,y),new Point(x+w,y+r),new Point(x+w,y+h-r),new Point(x+w-r,y+h),new Point(x+r,y+h),new Point(x,y+h-r),new Point(x,y+r)});
    }
    // A single antialiased edge shared by the glass HUD and the field notebook.
    // The fill is not painted over an opaque border, so the water stays visible.
    void Glass(int x,int y,int w,int h,int radius,int fill,int opacity,int edge=0xffffff,int edgeAlpha=0){
        if(w<1||h<1)return;
        var mode=g.SmoothingMode;
        if(mode!=SmoothingMode.AntiAlias)g.SmoothingMode=SmoothingMode.AntiAlias;
        int d=Math.Max(1,Math.Min(2*radius,Math.Min(w,h)));
        using(var path=new GraphicsPath()){
            path.AddArc(x,y,d,d,180,90);
            path.AddArc(x+w-d,y,d,d,270,90);
            path.AddArc(x+w-d,y+h-d,d,d,0,90);
            path.AddArc(x,y+h-d,d,d,90,90);
            path.CloseFigure();
            using(var paint=new SolidBrush(C(fill,opacity)))g.FillPath(paint,path);
            if(edgeAlpha>0)using(var pen=new Pen(C(edge,edgeAlpha),1f))g.DrawPath(pen,path);
        }
        if(mode!=SmoothingMode.AntiAlias)g.SmoothingMode=mode;
    }
    void Card(int x,int y,int w,int h,int bg=Panel,int edge=0x536060,int opacity=244){
        int r=h>=80?13:8;
        if(h>=80)Glass(x,y+3,w,h,r,0x040808,58);
        bool accented=edge==Gold||edge==Aqua||edge==Red||edge==Light;
        Glass(x,y,w,h,r,bg,opacity,edge,accented?195:135);
    }
    void Fade(int x,int y,int w,int h,int a,int b,int col=0x07192b){
        using(var brush=new LinearGradientBrush(new Rectangle(x,y,w,h),C(col,a),C(col,b),90f))g.FillRectangle(brush,x,y,w,h);
    }
    void Line(double x,double y,double x2,double y2,int c,float size=2,int a=255){
        using(var pen=new Pen(C(c,a),size))g.DrawLine(pen,(float)x,(float)y,(float)x2,(float)y2);
    }
    void Oval(double x,double y,double w,double h,int c,int a=255,bool fill=false,float width=2){
        RectangleF rect=new RectangleF((float)(x-w/2),(float)(y-h/2),(float)w,(float)h);
        if(fill){using(var brush=new SolidBrush(C(c,a)))g.FillEllipse(brush,rect);}
        else using(var p=new Pen(C(c,a),width))g.DrawEllipse(p,rect);
    }
    Font Face(int size,int bold=1){
        int key=size*4+bold;Font f;
        if(!fonts.TryGetValue(key,out f))fonts[key]=f=new Font(bold==3?"Segoe MDL2 Assets":bold==2?"Segoe UI Black":bold==1&&size<20?"Segoe UI Semibold":"Segoe UI",size,bold==1&&size>=20?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        return f;
    }
    void Txt(string s,int x,int y,int size,int c=Light,bool mid=false,int bold=1,int max=0){
        Font f=Face(size,bold);
        if(max>0)while(size>11&&g.MeasureString(s,f).Width>max)f=Face(--size,bold);
        using(var brush=new SolidBrush(C(c)))g.DrawString(s,f,brush,new PointF(x,y),mid?center:left);
    }
    void IconAt(string s,int x,int y,int size=20,int c=Light){
        // Common controls remain legible on systems without the private MDL2 glyphs.
        int r=Math.Max(4,size/4);
        var mode=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;
        switch(s){
            case "\uE8BB":Line(x-r,y-r,x+r,y+r,c,1.9f);Line(x-r,y+r,x+r,y-r,c,1.9f);break;
            case "\uE73E":Line(x-r-1,y,x-1,y+r,c,1.9f);Line(x-1,y+r,x+r+2,y-r,c,1.9f);break;
            case "\uE76B":case "\uE76C":
                int step=s=="\uE76B"?-1:1;
                Line(x-step*r*.55,y-r*1.3,x+step*r*.65,y,c,1.9f);
                Line(x+step*r*.65,y,x-step*r*.55,y+r*1.3,c,1.9f);break;
            default:Txt(s,x,y,size,c,true,3);break;
        }
        g.SmoothingMode=mode;
    }
    void Btn(int x,int y,int w,int h,string label,Action action,bool gold=false,int size=18,string symbol=""){
        bool over=Over(x,y,w,h),hasIcon=symbol.Length>0,hasText=label.Length>0;
        int color=gold?Ink:over?Aqua:Light;
        Glass(x,y,w,h,Math.Min(10,h/4),gold?(over?0xd4ed94:Aqua):over?0x35463f:Blue,gold?255:234,over?Aqua:Light,over?165:gold?0:42);
        if(hasIcon)IconAt(symbol,hasText?x+21:x+w/2,y+h/2,Math.Min(h-5,hasText?17:21),color);
        if(hasText)Txt(label,x+w/2+(hasIcon?12:0),y+h/2,size,color,true,1,w-(hasIcon?38:14));
        Hit(x,y,w,h,action);
    }
    void Bar(int x,int y,int w,double amount,int color,int h=12){
        Tile(x,y,w,h,0x081c2e,255,3);int len=(int)((w-4)*Clamp(amount,0,1));if(len>3)Box(x+2,y+2,len,h-4,color);
    }
    void View(int id,int s,int x,int y,int w,int h){
        DrawBiomePanorama(id,id==place?waterSector:0,s,new Rectangle(x,y,w,h));
    }
    void FishArt(int id,int x,int y,int w){
        Bitmap b=fishes[id/16];int sw=b.Width/4,sh=b.Height/4;
        g.DrawImage(b,new Rectangle(x-w/2,y-w/3,w,w*2/3),new Rectangle(id%4*sw,(id%16)/4*sh,sw,sh),GraphicsUnit.Pixel);
    }
    Bitmap dialogBase;
    int cachedPanel;
    void BeginViewport(Graphics target,float scale,int x0,int y0,Bitmap source){
        g=target;g.ResetTransform();g.ResetClip();
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        RestoreBackdrop(source);
        g.SetClip(new Rectangle(x0,y0,(int)Math.Round(1280*scale),(int)Math.Round(720*scale)));
        g.TranslateTransform(x0,y0);
        g.ScaleTransform(scale,scale);
    }
    void Render(Graphics gr,int width=1280,int height=720,float scale=1,int x0=0,int y0=0){
        if(overlay==0){
            cachedPanel=0;
            RenderScene(gr,width,height,scale,x0,y0);
            return;
        }
        // Fishing is paused under a dialog. Keep its shaded scene and native-sized
        // illustrations until the page, viewport or selection changes.
        if(dialogBase==null||dialogBase.Width!=width||dialogBase.Height!=height){
            SizeBackdrop(ref dialogBase,ref dialogPixels,width,height);
            cachedPanel=0;
            shopBackdropScene=-1;
        }
        if(overlay==3){
            // The store's opaque panorama covers the fishing scene completely.
            // Don't render a hidden 3D frame or rebuild the same backdrop on B.
            ShopBackdrop(scale,x0,y0);
            cachedPanel=overlay;
        }else if(cachedPanel!=overlay){
            shopBackdropScene=-1;
            using(Graphics layer=Graphics.FromImage(dialogBase)){
                RenderScene(layer,width,height,scale,x0,y0);
                Shade();
                DialogBackdrop();
            }
            cachedPanel=overlay;
        }
        buttons.Clear();
        BeginViewport(gr,scale,x0,y0,dialogBase);
        if(overlay==1)Journal();if(overlay==2)Help();if(overlay==3)Shop();if(overlay==4)Map();if(overlay==5)Inventory();if(overlay==6)ProfileView();if(overlay==7)SectorMap();if(overlay==8)WaterSpeciesView();
    }
    void RenderScene(Graphics gr,int width,int height,float scale,int x0,int y0){
        buttons.Clear();
        int tint=menu?0:weather;
        bool mapVisible=!menu&&!CloseIce&&bathymetry;
        int night=menu?0:(int)((1-Daylight(hour))*145);
        // A translucent chart scaled to the viewport is costly on Windows
        // GDI+. Bake it on top of the tinted scenery even at dawn and dusk.
        // Five slow light steps reuse the same bathymetry raster; the water,
        // cursor, readings, footsteps and snowfall stay live every frame.
        int scene=(place*4+season)*WaterSectorCount+waterSector+(CloseIce?220:0);
        int shadeStep=mapVisible?(night*4+72)/145:night==145?4:0;
        int bakedNight=(shadeStep*145+2)/4;
        int id=scene+512*(tint+(menu?4:mapVisible?8:0)+16*shadeStep);
        int vw=(int)Math.Round(1280*scale),vh=(int)Math.Round(720*scale);
        if(bgId!=id||background==null||background.Width!=width||background.Height!=height){
            SizeBackdrop(ref background,ref scenePixels,width,height);
            using(Graphics tmp=Graphics.FromImage(background)){
                g=tmp;tmp.Clear(C(Ink));
                tmp.InterpolationMode=InterpolationMode.Bilinear;
                tmp.PixelOffsetMode=PixelOffsetMode.Half;
                if(CloseIce)DrawWinterClose(place,waterSector,new Rectangle(x0,y0,vw,vh));
                else View(place,season,x0,y0,vw,vh);
                if(tint>0)Box(x0,y0,vw,vh,0x263552,tint*23);
                if(bakedNight>0)Box(x0,y0,vw,vh,0x06143c,bakedNight);
                tmp.SetClip(new Rectangle(x0,y0,vw,vh));
                tmp.TranslateTransform(x0,y0);tmp.ScaleTransform(scale,scale);
                tmp.InterpolationMode=InterpolationMode.Bilinear;
                tmp.PixelOffsetMode=PixelOffsetMode.Default;
                if(menu)HomeBackdrop();
                if(mapVisible)DrawMapLayer();
            }
            bgId=id;
        }
        BeginViewport(gr,scale,x0,y0,background);
        World(mapVisible||bakedNight>0?0:night);
        if(menu)Home();else if(overlay==0&&!paused&&state!=Play.Result)CinematicHud();
        if(!menu&&state==Play.Result&&!LandingActive){Shade();Result();}
        else if(!menu&&LandingActive){
            Txt("Пробел   Пропустить",41,688,14,HudWhite);
            if(GaffAvailable&&!gaffRequested&&LandingProgress<=.56)
                Txt("G   Подхватить багром",41,658,16,HudWhite);
        }
        if(paused){Shade();PauseScreen();}
        if(notice>0&&!menu&&overlay==0&&!paused&&state!=Play.Result)HudNotice();
    }
    void Shade(){buttons.Clear();Box(0,0,1280,720,0x070d0e,155);}
    void World(int night){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        // Reflections break into fine moving crests instead of opaque square pixels.
        if(!Winter){
            using(var crest=new Pen(C(0xe5f2ee),.85f)){
                for(int i=0;i<65;i++){
                    int y=308+i*131%386;
                    if((menu&&y>=447)||(!menu&&bathymetry))continue;
                    double wave=Math.Sin(clock*(1.15+.09*(i%7))+i*2.42);
                    if(wave<0)continue;
                    float x=(float)(15+i*737%1226+Math.Sin(i*2.6+clock*.45)*9);
                    float w=(float)(5+i%13)*(y-130)/320f;
                    if(!LakeSurface.Contains(x,y)||!LakeSurface.Contains(x+w,y))continue;
                    crest.Color=C(0xe5f2ee,(int)(wave*wave*(menu?42:66)));
                    g.DrawBezier(crest,x,y,x+w*.25f,y-.9f,x+w*.7f,y+.8f,x+w,y-.35f);
                }
            }
        }
        if(!menu){
            if(night>0)Box(0,0,1280,720,0x06143c,night);
            if(weather==2){
                for(int i=0;i<99;i++){
                    double x=(i*347+clock*(wind*16+15)+1280000)%1280;
                    double y=(i*727+clock*(season==3?34+i%41:490))%720;
                    if(season==3){
                        double r=1+(i%6)*.31;
                        Oval(x+Math.Sin(clock+i)*12,y,r,r*1.06,0xf5faff,92+i%5*22,true);
                    }else Line(x,y,x+wind,y+8+(i%8),0xd3e5e9,.85f,60+i%4*11);
                }
            }
        }
        if(season==0||season==2)for(int i=0;i<12;i++){
            double f=(i*73+clock*26)%670;
            double x=(i*353+clock*22+25*Math.Sin(clock+i))%1280;
            if(f<=60||menu&&(f<220||f>=447))continue;
            double a=clock*2.6+i;
            Line(x,f,x+Math.Cos(a)*4.5,f+Math.Sin(a)*2.8,season==0?0xffd9dc:0xdfa25e,1.8f,142);
        }
        if(!menu&&!CloseIce&&bathymetry)ShowMap();
        if(!menu&&!Winter&&!bathymetry){
            for(int i=0;i<3;i++){
                double t=(clock*.54+i*.32)%1;
                double x=spotX+i*19-23,y=spotY+Math.Sin(i*2)*9;
                double w=4+t*64,h=2+t*13;
                Oval(x,y+.9,w,h,0x142129,(int)((1-t)*89),false,1f);
                Oval(x,y,w,h,0xedf6f5,(int)((1-t)*151),false,1.15f);
                if(t<.23)Oval(x,y-Math.Sin(t*13)*4,3.8,2.1,Light,(int)(114*(1-t*4)),true);
            }
        }
        if(!menu&&!CloseIce&&feedLife>0){
            int alpha=(int)(Clamp(feedLife/10,0,1)*90);
            Oval(feedX,feedY,137,32,0xc0ddaa,alpha,false,1f);
            Oval(feedX,feedY,135,30,0x0d1b19,alpha/2,false,.8f);
        }
        View3D trapsView=null;
        if(!menu&&Winter&&!CloseIce)foreach(Hole h in holes){
            Oval(h.x,h.y+1,60,23,0x5d829d,126,true);
            Oval(h.x,h.y,55,21,0xdce9f2,240,true);
            Oval(h.x,h.y-1,46,16,0x132939,246,true);
            Oval(h.x,h.y+1,41,12,0x234556,210,true);
            Line(h.x-12,h.y-2,h.x-.5,h.y-3,0xbae3f0,1f,147);
            if(h.flag>=0){
                int y=(int)h.y,x=(int)h.x;
                int height=h.flag==0?72:31;
                if(trapsView==null)trapsView=BeginTackleView();
                Oval(x-1,y-2,49,10,0x0b181d,155,true);
                RodModel3D.DrawTipUp(trapsView,View3D.At(x,y,SceneDistance(y)),height,clock*(1.3+wind*.18)+h.number,h.flag==0);
                Hole current=h;
                if(state==Play.Ready)Hit(x-6,y-height-4,42,29,()=>VisitTrap(current));

            }
        }
        if(trapsView!=null){
            FinishTackleView(trapsView);
            foreach(Hole h in holes)if(h.flag>=0){
                int y=(int)h.y-(h.flag==0?72:31);
                Txt(h.number.ToString(),(int)h.x+11,y+10,13,h.flag==0?Light:Ink,true);
            }
        }
        if(!menu){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            if(!Winter&&state!=Play.Result&&HasWetParkedRods()){
                var shared=BeginTackleView();
                DrawParkedRods(shared);
                FirstPerson(shared);
                DrawParkedMarkers();
            }else FirstPerson();
        }
        g.SmoothingMode=SmoothingMode.None;
    }
}
