using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Game {
    const int ReferencePaper=0x9b9b97, ReferenceText=0xecebe6, ReferenceMuted=0xc2c0b9;
    const int ReferenceAccent=0xc4c96a, ReferenceLine=0xa9a7a3, ReferenceBody=0x262524;
    Bitmap referenceBackdrop;

    void ReferenceShell(string title,bool shop){
        if(referenceBackdrop==null)referenceBackdrop=BuildReferenceBackdrop();
        g.DrawImageUnscaled(referenceBackdrop,0,0);
        Box(0,0,1280,84,ReferencePaper);
        Box(0,83,1280,1,0xdedbd6);
        Txt(title,640,28,26,0x151514,true,1);
        // Original fictional angler badge: no borrowed account avatar or artwork.
        Oval(39,42,55,55,0x333632,255,true);
        Oval(39,42,50,50,0x6a784d,255,false,1.3f);
        using(var metal=new Pen(C(0xd0d5a5),1.9f)){
            g.DrawArc(metal,22,32,28,19,30,290);
            g.DrawLine(metal,47,38,53,33);
            g.DrawLine(metal,53,33,53,48);
            g.DrawLine(metal,53,48,47,43);
        }
        Oval(31,40,2.4,2.4,0xd9ddb0,255,true);
        Txt("● "+AnglerLevel,79,25,13,0x454b29);
        Txt("Рыболов",79,46,19,0xf5f2eb);
        Txt("Профиль  [K]",79,65,11,0x515543);
        Hit(10,9,175,68,()=>PanelMode(6));
        ReferenceAmount(coins,1134,27);
        int close=Over(1241,11,31,34)?0x454133:0x151513;
        Line(1251,20,1265,34,close,2.8f);Line(1265,20,1251,34,close,2.8f);
        Hit(1240,7,40,40,()=>PanelMode(0));
    }
    void ReferenceAmount(int amount,int x,int y){
        string s=amount.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+" мон.";
        int w=Math.Max(88,(int)g.MeasureString(s,Face(13,1)).Width+32);
        Box(x-w/2,y-11,w,22,0x7d7e78);
        int dx=x-w/2+13;
        Oval(dx,y-4,9,4,0xdfded4,255,false,1.2f);
        Oval(dx,y-1,9,4,0xdfded4,255,false,1.2f);
        Oval(dx,y+2,9,4,0xdfded4,255,false,1.2f);
        Txt(s,x+7,y,13,0xf4f3ed,true);
    }
    Bitmap BuildReferenceBackdrop(){
        var surface=new Bitmap(1280,720);
        using(Graphics paint=Graphics.FromImage(surface)){
            using(var baseTint=new LinearGradientBrush(new Rectangle(0,0,1280,720),C(0x302f2a),C(0x1d1c1b),28f))paint.FillRectangle(baseTint,0,0,1280,720);
            // Out-of-focus neutral/olive ambient light, authored for this game.
            ReferenceLight(paint,new Rectangle(-390,-252,1250,970),new PointF(121,254),0x6b6d59,116);
            ReferenceLight(paint,new Rectangle(40,153,1080,860),new PointF(518,571),0x92918a,90);
            ReferenceLight(paint,new Rectangle(540,230,940,688),new PointF(900,600),0x71624b,74);
            ReferenceLight(paint,new Rectangle(468,-244,1150,660),new PointF(940,99),0x141412,106);
        }
        return surface;
    }
    void ReferenceLight(Graphics target,Rectangle bounds,PointF focus,int tint,int alpha){
        using(var path=new GraphicsPath()){
            path.AddEllipse(bounds);
            using(var glow=new PathGradientBrush(path)){
                glow.CenterPoint=focus;
                glow.CenterColor=C(tint,alpha);
                glow.SurroundColors=new[]{C(tint,0)};
                target.FillPath(glow,path);
            }
        }
    }
}
