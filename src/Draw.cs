using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using System.Linq;
partial class Game {
    const int Ink=0x102438,Light=0xfff6d8,Gold=0xffca57,Ice=0xbcdeee,Aqua=0x66e8c1,Red=0xff775c,Panel=0x132f45,Blue=0x214760;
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
        iceArt=new Bitmap(Resource("hole.png"));
        for(int i=0;i<10;i++){
            scenes[i]=new Bitmap(Resource(i==0?"lake.png":"scene"+i+".png"));
            fishes[i]=new Bitmap(Resource(i==0?"fish.png":"fish"+i+".png"));
        }
    }
    void MovePoint(MouseEventArgs e){
        mx=(int)((e.X-ox)/ratio);my=(int)((e.Y-oy)/ratio);
        if(!menu&&!paused&&overlay==0&&(state==Play.Ready||state==Play.Charge)&&OnWater){ax=mx;ay=my;}
    }
    bool OnWater{get{return mx>=109&&mx<=1171&&my>=366&&my<=572;}}
    void ClickGame(){
        for(int i=buttons.Count-1;i>=0;i--)if(buttons[i].Item1.Contains(mx,my)){
            Sound(0);buttons[i].Item2();Invalidate();return;
        }
        if(menu||paused||overlay!=0||state==Play.Result)return;
        if(state==Play.Ready&&!OnWater){Tell("Выберите точку ближе к центру водоёма");return;}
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
    void Card(int x,int y,int w,int h,int bg=Panel,int edge=0x507088,int opacity=244){
        Tile(x,y+5,w,h,0x081b2d,127);Tile(x,y,w,h,edge);Tile(x+2,y+2,w-4,h-4,bg,opacity,5);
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
    void IconAt(string s,int x,int y,int size=20,int c=Light){Txt(s,x,y,size,c,true,3);}
    void Btn(int x,int y,int w,int h,string label,Action action,bool gold=false,int size=18,string symbol=""){
        bool over=Over(x,y,w,h);
        int color=gold?Ink:over?Gold:Light;
        Card(x,y,w,h,gold?(over?0xffe98d:Gold):(over?0x305b74:Panel),gold?0xffed9a:over?Gold:0x52768d,255);
        if(gold){Box(x+5,y+h-5,w-10,4,0xd78b32);Box(x+6,y+2,w-12,3,0xffe598);}
        if(symbol!="")IconAt(symbol,label.Length>0?x+25:x+w/2,y+h/2,label.Length>0?19:21,color);
        Txt(label,x+w/2+(symbol!=""?10:0),y+h/2-1,size,color,true,gold?2:1,w-(symbol!=""?46:10));
        Hit(x,y,w,h,action);
    }
    void Bar(int x,int y,int w,double amount,int color,int h=12){
        Tile(x,y,w,h,0x081c2e,255,3);int len=(int)((w-4)*Clamp(amount,0,1));if(len>3)Box(x+2,y+2,len,h-4,color);
    }
    void View(int id,int s,int x,int y,int w,int h){
        Bitmap b=scenes[id];int sw=b.Width/2,sh=b.Height/2;
        g.DrawImage(b,new Rectangle(x,y,w,h),new Rectangle((s%2)*sw+3,(s/2)*sh+3,sw-6,sh-6),GraphicsUnit.Pixel);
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
        g.CompositingMode=CompositingMode.SourceCopy;
        g.DrawImageUnscaled(source,0,0);
        g.CompositingMode=CompositingMode.SourceOver;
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
            if(dialogBase!=null)dialogBase.Dispose();
            dialogBase=new Bitmap(width,height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            cachedPanel=0;
        }
        if(cachedPanel!=overlay){
            using(Graphics layer=Graphics.FromImage(dialogBase)){
                RenderScene(layer,width,height,scale,x0,y0);
                Shade();
                DialogBackdrop();
            }
            cachedPanel=overlay;
        }
        buttons.Clear();
        BeginViewport(gr,scale,x0,y0,dialogBase);
        if(overlay==1)Journal();if(overlay==2)Help();if(overlay==3)Shop();if(overlay==4)Map();if(overlay==5)Inventory();if(overlay==6)ProfileView();
    }
    void RenderScene(Graphics gr,int width,int height,float scale,int x0,int y0){
        buttons.Clear();
        int tint=menu?0:weather;
        bool mapVisible=!menu&&!CloseIce&&bathymetry;
        int night=menu?0:(int)(Clamp(Math.Max(6-hour,hour-19)/2,0,1)*145);
        // Keep constant night lighting in the scenery. Dawn and dusk remain animated.
        int scene=CloseIce?44:place*4+season;
        int id=scene+64*(tint+(menu?4:mapVisible?8:0)+(night==145?16:0));
        int vw=(int)Math.Round(1280*scale),vh=(int)Math.Round(720*scale);
        if(bgId!=id||background==null||background.Width!=width||background.Height!=height){
            if(background!=null)background.Dispose();
            background=new Bitmap(width,height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using(Graphics tmp=Graphics.FromImage(background)){
                g=tmp;tmp.Clear(C(Ink));
                tmp.InterpolationMode=InterpolationMode.Bilinear;
                tmp.PixelOffsetMode=PixelOffsetMode.Half;
                if(CloseIce)tmp.DrawImage(iceArt,x0,y0,vw,vh);
                else View(place,season,x0,y0,vw,vh);
                if(tint>0)Box(x0,y0,vw,vh,0x263552,tint*23);
                if(night==145)Box(x0,y0,vw,vh,0x06143c,night);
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
        World(night==145?0:night);
        if(menu)Home();else Hud();
        if(!menu&&state==Play.Result){Shade();Result();}
        if(paused){Shade();PauseScreen();}
        if(notice>0&&overlay==0&&!paused){
            int w=Math.Min(840,(int)g.MeasureString(note,Face(18)).Width+46);
            Tile(640-w/2,102,w,42,Ink,248);Txt(note,640,122,18,Gold,true);
        }
    }
    void Shade(){buttons.Clear();Box(0,0,1280,720,0x061629,169);}
    void World(int night){
        if(!Winter)for(int i=0;i<90;i++){
            int x=60+i*737%1160,y=368+i*133%310;
            double f=Math.Sin(clock*2.7+i*2.42);
            if(menu&&y>=447||!menu&&bathymetry&&y<=573)continue;
            if(f>0)Box(x+(int)(f*7),y,5+i%23,2,0xffffea,(int)(f*f*112));
        }
        if(!menu){
            if(night>0){
                if(!CloseIce&&bathymetry){
                    Box(0,0,1280,366,0x06143c,night);Box(0,573,1280,147,0x06143c,night);
                    Box(0,366,109,207,0x06143c,night);Box(1172,366,108,207,0x06143c,night);
                }else Box(0,0,1280,720,0x06143c,night);
            }
            if(weather==2)for(int i=0;i<130;i++){
                double x=(i*347+clock*(wind*16+15)+1280000)%1280,y=(i*727+clock*(season==3?47+i%47:485))%720;
                if(season==3)Box((int)(x+Math.Sin(clock+i)*12),(int)y,3,3,Light,205);
                else Line(x,y,x+wind,y+12,Ice,1,125);
            }
        }
        for(int i=0;i<20;i++){
            double f=(i*73+clock*26)%670;
            int x=(int)((i*353+clock*22+25*Math.Sin(clock+i))%1280);
            if(menu&&(f<220||f>=447))continue;
            if(season!=1&&f>60)Box(x,(int)f,5,season==2?4:3,new[]{0xffbcce,Light,0xff9a32,0xffffff}[season],198);
        }
        if(!menu&&!CloseIce&&bathymetry)ShowMap();
        if(!menu&&!Winter){
            for(int i=0;i<4;i++){
                double t=(clock*.74+i*.23)%1;
                Oval(spotX+i*22-34,spotY+Math.Sin(i*2)*14,4+t*85,2+t*19,0xffffff,(int)((1-t)*222));
                if(t<.32)Box((int)spotX+i*22-34,(int)(spotY+Math.Sin(i*2)*14-Math.Sin(t*10)*10),5,4,Light);
            }
        }
        if(!menu&&!CloseIce&&feedLife>0)Oval(feedX,feedY,164,45,Gold,190);
        if(!menu&&Winter&&!CloseIce)foreach(Hole h in holes){
            Oval(h.x,h.y,60,24,0xd4faff,255,true);Oval(h.x,h.y-2,49,17,0x173451,255,true);
            if(h.flag>=0){
                int y=(int)h.y,x=(int)h.x;
                int height=h.flag==0?72:31;
                Box(x-21,y-6,42,6,Ink);Box(x-3,y-height,5,height,Ink);
                Tile(x-1,y-height-2,33,24,Ink,255,3);
                Tile(x+1,y-height,29,20,h.flag==0?0xff422f:Gold,255,2);
                Txt(h.number.ToString(),x+15,y-height+9,15,h.flag==0?Light:Ink,true);
                Oval(x-9,y-11,19,19,Ink,255,true);
                Oval(x-9,y-11,12,12,Ice,255,false,3);
                Hole current=h;
                if(state==Play.Ready)Hit(x-6,y-height-4,42,29,()=>VisitTrap(current));

            }
        }
        if(!menu){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            FirstPerson();
            g.SmoothingMode=SmoothingMode.None;
        }
    }
}