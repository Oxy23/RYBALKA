using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Game {
    const int ReferenceText=0xf5f7f3, ReferenceMuted=0xb9c6c6;
    const int ReferenceAccent=0xc0df68, ReferenceLine=0x465253;
    const int FieldInk=0x101719, FieldSlate=0x202a2d, FieldRaised=0x2d393b, FieldFog=0xabb9ba;
    Bitmap referenceBackdrop;
    int fieldBackdropKey=-1;

    // Silhouettes, controls and cards use the same material at all resolutions.
    // Avoid font-dependent private characters (older Windows font packs).
    static GraphicsPath FieldPath(int x,int y,int w,int h,int radius){
        int d=Math.Max(1,Math.Min(2*radius,Math.Min(w,h)));
        var p=new GraphicsPath();
        p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
        p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();
        return p;
    }
    void FieldPanel(int x,int y,int w,int h,int tint,int alpha=235,int radius=9,int border=-1,int edgeAlpha=130){
        if(w<=0||h<=0)return;
        var mode=g.SmoothingMode;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=FieldPath(x,y,w,h,radius)){
            if(alpha>0)using(var b=new SolidBrush(C(tint,alpha)))g.FillPath(b,path);
            if(border>=0)using(var p=new Pen(C(border,edgeAlpha),1))g.DrawPath(p,path);
        }
        g.SmoothingMode=mode;
    }
    void FieldAction(int x,int y,int w,int h,string label,Action action,bool strong=false,int size=14){
        bool over=Over(x,y,w,h);
        FieldPanel(x,y,w,h,strong?(over?0xd4f391:ReferenceAccent):(over?0x405052:FieldRaised),
            strong?255:234,Math.Min(9,h/4),strong?-1:over?ReferenceAccent:0x738281,over?206:85);
        Txt(label,x+w/2,y+h/2-1,size,strong?FieldInk:ReferenceText,true,1,w-12);
        Hit(x,y,w,h,action);
    }

    enum FieldGlyph { Pin, Clock, Book, Bag, Shop, Person, Close, FullScreen, Sound, Muted, Help, Map, Arrow, Check, Back, Next, Lock, Spring, Summer, Autumn, Snow, Coins, Menu }
    void FieldIcon(FieldGlyph glyph,int x,int y,int c,float size=20){
        var v=g.Save();
        try{
            g.SmoothingMode=SmoothingMode.AntiAlias;g.TranslateTransform(x,y);g.ScaleTransform(size/24f,size/24f);
            using(var p=new Pen(C(c),1.85f)){
                p.StartCap=LineCap.Round;p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
                switch(glyph){
                    case FieldGlyph.Pin:
                        g.DrawArc(p,-7,-10,14,14,32,296);
                        g.DrawBezier(p,-6,1,-5,3,-2,7,0,10);g.DrawBezier(p,6,1,5,3,2,7,0,10);g.DrawEllipse(p,-2.5f,-5.5f,5,5);break;
                    case FieldGlyph.Clock:
                        g.DrawEllipse(p,-9,-9,18,18);g.DrawLine(p,0,-5,0,0);g.DrawLine(p,0,0,4,2);break;
                    case FieldGlyph.Book:
                        g.DrawRectangle(p,-8,-9,16,18);g.DrawLine(p,-4,-9,-4,9);g.DrawLine(p,0,-4,5,-4);g.DrawLine(p,0,0,4,0);break;
                    case FieldGlyph.Bag:
                        g.DrawArc(p,-3,-10,6,5,180,180);
                        using(var path=FieldPath(-8,-7,16,16,5))g.DrawPath(p,path);
                        g.DrawLine(p,-5,1,5,1);g.DrawLine(p,-5,5,5,5);g.DrawLine(p,-5,1,-5,5);g.DrawLine(p,5,1,5,5);break;
                    case FieldGlyph.Shop:
                        g.DrawLines(p,new[]{new Point(-10,-2),new Point(-7,-8),new Point(7,-8),new Point(10,-2)});
                        g.DrawLine(p,-9,-2,9,-2);g.DrawLine(p,-7,1,-7,8);g.DrawLine(p,7,1,7,8);g.DrawLine(p,-7,8,7,8);
                        g.DrawLine(p,-2,8,-2,2);g.DrawLine(p,-2,2,2,2);g.DrawLine(p,2,2,2,8);break;
                    case FieldGlyph.Person:
                        g.DrawEllipse(p,-4,-9,8,8);g.DrawArc(p,-8,2,16,13,180,180);break;
                    case FieldGlyph.Close:g.DrawLine(p,-6,-6,6,6);g.DrawLine(p,-6,6,6,-6);break;
                    case FieldGlyph.FullScreen:
                        for(int i=0;i<4;i++){g.DrawLine(p,3,-8,8,-8);g.DrawLine(p,8,-8,8,-3);g.RotateTransform(90);}break;
                    case FieldGlyph.Sound:case FieldGlyph.Muted:
                        g.DrawPolygon(p,new[]{new Point(-9,-3),new Point(-5,-3),new Point(0,-8),new Point(0,8),new Point(-5,3),new Point(-9,3)});
                        if(glyph==FieldGlyph.Muted){g.DrawLine(p,4,-3,10,3);g.DrawLine(p,4,3,10,-3);}
                        else {g.DrawArc(p,-2,-5,8,10,-55,110);g.DrawArc(p,-6,-9,16,18,-50,100);}break;
                    case FieldGlyph.Help:g.DrawEllipse(p,-9,-9,18,18);g.DrawArc(p,-3,-5,6,6,180,270);g.DrawLine(p,0,1,0,2);g.DrawLine(p,0,5,.3f,5);break;
                    case FieldGlyph.Map:
                        g.DrawPolygon(p,new[]{new Point(-10,-6),new Point(-3,-9),new Point(3,-6),new Point(10,-9),new Point(10,6),new Point(3,9),new Point(-3,6),new Point(-10,9)});
                        g.DrawLine(p,-3,-9,-3,6);g.DrawLine(p,3,-6,3,9);break;
                    case FieldGlyph.Arrow:g.DrawLine(p,-9,0,8,0);g.DrawLine(p,2,-6,8,0);g.DrawLine(p,2,6,8,0);break;
                    case FieldGlyph.Check:g.DrawLine(p,-7,0,-2,5);g.DrawLine(p,-2,5,7,-5);break;
                    case FieldGlyph.Back:case FieldGlyph.Next:
                        if(glyph==FieldGlyph.Back)g.RotateTransform(180);
                        g.DrawLine(p,-3,-6,3,0);g.DrawLine(p,3,0,-3,6);break;
                    case FieldGlyph.Lock:g.DrawArc(p,-4,-9,8,10,180,180);g.DrawLine(p,-4,-2,-4,-5);g.DrawLine(p,4,-2,4,-5);g.DrawRectangle(p,-7,-2,14,10);g.DrawLine(p,0,2,0,4);break;
                    case FieldGlyph.Spring:
                        g.DrawBezier(p,-1,0,-10,0,-9,-3,-9,-7);g.DrawBezier(p,-9,-7,-4,-7,-2,-6,-1,0);
                        g.DrawBezier(p,-1,4,0,-6,3,-6,9,-7);g.DrawBezier(p,9,-7,9,0,4,3,-1,4);g.DrawLine(p,-1,0,-1,9);break;
                    case FieldGlyph.Summer:
                        g.DrawEllipse(p,-4,-4,8,8);for(int i=0;i<8;i++){g.DrawLine(p,0,-8,0,-10);g.RotateTransform(45);}break;
                    case FieldGlyph.Autumn:
                        g.DrawBezier(p,-5,5,-12,-6,2,-6,8,-9);g.DrawBezier(p,8,-9,10,1,2,10,-5,5);g.DrawLine(p,-9,9,3,-3);break;
                    case FieldGlyph.Snow:
                        for(int i=0;i<6;i++){g.DrawLine(p,0,0,0,10);g.DrawLine(p,0,6,-2,8);g.DrawLine(p,0,6,2,8);g.RotateTransform(60);}break;
                    case FieldGlyph.Coins:
                        g.DrawEllipse(p,-8,-8,16,6);g.DrawLine(p,-8,-5,-8,5);g.DrawLine(p,8,-5,8,5);
                        g.DrawArc(p,-8,-3,16,6,0,180);g.DrawArc(p,-8,2,16,6,0,180);break;
                    case FieldGlyph.Menu:for(int j=-1;j<2;j++)g.DrawLine(p,-8,j*5,8,j*5);break;
                }
            }
        }finally{g.Restore(v);}
    }
    void FieldIconButton(int x,int y,int w,FieldGlyph glyph,Action action){
        bool over=Over(x,y,w,w);
        if(over)FieldPanel(x,y,w,w,FieldRaised,243,8);
        FieldIcon(glyph,x+w/2,y+w/2,over?ReferenceAccent:ReferenceText,Math.Min(23,w-8));
        Hit(x,y,w,w,action);
    }
    void FieldProfile(int x,int y){
        bool over=Over(x,y-26,176,52);
        int level=AnglerLevel;
        double start=AnglerXPFor(level);
        double fraction=Clamp((xp-start)/(AnglerXPFor(level+1)-start),0,1);
        var mode=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;
        Oval(x+22,y,41,41,0x697975,197,false,2.1f);
        if(fraction>0)using(var p=new Pen(C(ReferenceAccent),2.3f))g.DrawArc(p,x+2,y-20,40,40,-90,(float)(360*fraction));
        g.SmoothingMode=mode;
        Txt(level.ToString(),x+22,y-1,18,ReferenceAccent,true,1,32);
        Txt("Рыболов",x+56,y-10,16,over?ReferenceAccent:ReferenceText);
        Txt("Профиль   K",x+56,y+10,12,ReferenceMuted,false,0);
        Hit(x,y-26,176,52,()=>PanelMode(6));
    }
    void ReferenceShell(string title,bool shop){
        // Contents are rendered on a cached, softened panorama of the active sector.
        Box(0,0,1280,84,FieldInk,224);
        Box(0,83,1280,1,ReferenceLine,164);
        FieldProfile(30,41);
        Txt(title,640,shop?25:32,shop?23:25,ReferenceText,true,1,600);
        if(!shop)Txt(places[place]+"    /    "+seasons[season],640,59,13,ReferenceMuted,true,0,580);
        ReferenceAmount(coins,1124,shop?25:42);
        FieldIconButton(1223,shop?7:22,38,FieldGlyph.Close,()=>PanelMode(0));
    }
    void ReferenceAmount(int amount,int x,int y){
        string s=amount.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+" мон.";
        int w=Math.Max(86,(int)g.MeasureString(s,Face(14,1)).Width+32);
        FieldIcon(FieldGlyph.Coins,x-w/2+12,y,ReferenceAccent,18);
        Txt(s,x+11,y,14,ReferenceText,true);
    }
    // Render only once per overlay/sector. Drawing a small defocused copy avoids
    // ghost HUD text from a live game behind the open pack or store.
    void FieldBackdrop(){
        int key=(place*4+season)*WaterSectorCount+waterSector;
        if(referenceBackdrop==null||key!=fieldBackdropKey){
            if(referenceBackdrop!=null)referenceBackdrop.Dispose();
            referenceBackdrop=new Bitmap(240,135);
            var original=g;
            using(var layer=Graphics.FromImage(referenceBackdrop)){
                try{g=layer;View(place,season,0,0,240,135);}
                finally{g=original;}
            }
            fieldBackdropKey=key;
        }
        var state0=g.Save();
        try{
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.DrawImage(referenceBackdrop,new Rectangle(0,0,1280,720),new Rectangle(1,1,238,133),GraphicsUnit.Pixel);
        }finally{g.Restore(state0);}
        Box(0,0,1280,720,FieldInk,188);
        Fade(0,160,1280,560,5,143,FieldInk);
    }
}
