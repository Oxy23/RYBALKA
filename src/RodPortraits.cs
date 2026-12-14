using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Game {
    // Product line art, not a reskinned copy of one image. Each family has a
    // different blank/handle geometry; model IDs select real changes to grip,
    // taper, guides, tip, fittings and winding in a deterministic way.
    static readonly int[] portraitEnds={0x4af0c6,0xffdb82,0xed9b68,0x88bcf3,0xbaeafd,0xffa16c};
    static readonly int[] portraitCoats={0x258c91,0x8c704a,0x8c5245,0x536e98,0x458cb4,0x59598e};
    static readonly int[] portraitInlays={0xf2bc74,0xcf866b,0x67d9b7,0xb1a1f4,0xaecbf2,0xf1a58f,0x91ce7e,0x88aefa,0xf49c7a};
    static int PortraitBlend(int c,int d,double k){
        int r=(int)((c>>16)* (1-k)+(d>>16)*k);
        int gg=(int)(((c>>8)&255)*(1-k)+((d>>8)&255)*k);
        int b=(int)((c&255)*(1-k)+(d&255)*k);
        return (r<<16)|(gg<<8)|b;
    }
    void RodPortrait(int slot,int level,int x,int y,int w,int h){
        if(slot<0||slot>=6||level<0||w<12||h<8)return;
        GraphicsState saved=g.Save();
        try{
            g.SetClip(new Rectangle(x,y,w,h),CombineMode.Intersect);
            // Keep a useful angle both in tiny cards and an expanded inspection.
            float scale=Math.Min(w/310f,h/(slot==4?83f:68f));
            g.TranslateTransform(x+w*.5f,y+h*.54f);
            g.ScaleTransform(scale,scale);
            g.RotateTransform(slot==4?-8f:-(float)Clamp(5+11*h/(double)w,7,15));
            g.SmoothingMode=SmoothingMode.AntiAlias;
            int accent=PortraitBlend(portraitEnds[slot],portraitInlays[(level*5+slot*2)%portraitInlays.Length],level==0?.08:.72);
            int coat=PortraitBlend(portraitCoats[slot],portraitInlays[(level+slot*4)%portraitInlays.Length],level%4*.11);
            if(slot==4)DrawPocketRod(level,coat,accent);else DrawLongRod(slot,level,coat,accent);
        }finally{g.Restore(saved);}
    }

    void RodMesh(int x1,int x2,double y1,double y2,double r1,double r2,int lo,int hi){
        var points=new[]{new PointF(x1,(float)(y1-r1)),new PointF(x2,(float)(y2-r2)),
            new PointF(x2,(float)(y2+r2)),new PointF(x1,(float)(y1+r1))};
        using(var path=new GraphicsPath()){
            path.AddPolygon(points);
            RectangleF bounds=path.GetBounds();
            using(var paint=new LinearGradientBrush(bounds,C(hi),C(lo),90f))g.FillPath(paint,path);
            using(var pen=new Pen(C(0x0b1c2a),1.0f))g.DrawPath(pen,path);
        }
    }
    void RodGrip(int from,int to,int radius,int material,int style,int hue){
        if(to<=from)return;
        int top=material==0?0xcfa872:material==1?0x71868b:0xab987b;
        int lower=material==0?0x624638:material==1?0x1a232c:0x413b3c;
        RodMesh(from,to,0,0,radius,radius-.6,lower,top);
        if(material==0||material==2){
            for(int i=from+3;i<to-2;i+=2){
                int mul=i*7+style*17;
                if((mul&7)==0)Line(i,-radius*.6,i,radius*.62,0x5d4838,1,145);
                else Line(i,mul%13/1.6-radius*.64,i+1,mul%13/1.6-radius*.64,0xddb785,1,160);
            }
        }else for(int i=from+5;i<to-2;i+=4)Line(i,-radius*.53,i+1,radius*.61,0x9cafb9,.65f,112);
        Line(from+2,-radius*.58,to-1,-radius*.58,0xffefd0,.8f,material==1?86:135);
        Line(from+1,-radius+.55,from+1,radius-.55,hue,2,225);
        Line(to-1,-radius+.65,to-1,radius-1,hue,1.8f,210);
    }
    double RodCurve(int x,int tip,int foot,int bend,bool drop){
        double f=Clamp((x-foot)/(double)(tip-foot),0,1);
        return (drop?1:-1)*bend*f*f*f;
    }
    void RodGuide(int x,double y,double size,int direction,int rim,int thread,bool tripod){
        Line(x-3,y,x-size*.27,y+direction*size*.61,0xc0d1d2,1.25f,230);
        if(tripod)Line(x+5,y,x+size*.26,y+direction*size*.65,0xacbdc4,1.3f,245);
        Oval(x,y+size*direction,size*.8,size*.89,0x06121e,237,false,2.5f);
        Oval(x,y+size*direction,size*.8,size*.89,rim,249,false,1.35f);
        if(size>=5)Oval(x-.6,y+size*direction,size*.44,size*.67,0x6bb2b4,200,false,1);
        Line(x-5,y,x-3,y,thread,2.3f);
        if(tripod)Line(x+3,y,x+6,y,thread,2.2f);
    }
    void DrawLongRod(int slot,int level,int coat,int accent){
        int foot=slot==1?-105:slot==3?-36:slot==2?-74:slot==5?-85:-78;
        int tip=(slot==1?149:slot==5?136:slot==3?123:148)-((level*7+slot*11)%16);
        bool drop=slot==2||slot==0&&level%5==4;
        int bend=slot==1?2+level%6:slot==2?7+level%10:slot==5?4+level%8:6+(level*5)%13;
        int mount=slot==3?-124:foot-16-level%8;
        int butt=slot==3?-145:-148;
        int r=(slot==5?8:slot==2?7:slot==1?4:6)+(level%4==0?1:0);
        int material=(level/3+level+slot)%3;
        bool split=slot!=3&&slot!=1&&(level%4==2||level%5==1);
        int fore=slot==1?-109:slot==3?-44:foot-2+level%9;
        int steel=level%7==5?0xcbb883:level%7==6?0x9fcbe8:0xbfd2d9;
        int shade=PortraitBlend(coat,0x0a1421,.69);
        int shine=PortraitBlend(coat,0xe2fbfe,.36);
        // Reflection under the product, reinforced faceted blank and colour wraps.
        Oval(0,22,279,7,0x051322,84,true);
        int parts=9;
        double diam=slot==5?6.2:slot==1?4.8:slot==2?5.0:slot==3?3.8:4.7;
        for(int p=0;p<parts;p++){
            int t1=foot+p*(tip-foot)/parts,t2=foot+(p+1)*(tip-foot)/parts;
            double y1=RodCurve(t1,tip,foot,bend,drop),y2=RodCurve(t2,tip,foot,bend,drop);
            double a=diam*(1-p/(double)parts)+.6,b=diam*(1-(p+1)/(double)parts)+.6;
            bool painted=p==parts-1&&(slot==2||level%3==2)||p==parts-2&&slot==2&&level%3==1;
            RodMesh(t1,t2,y1,y2,a,b,painted?PortraitBlend(accent,shade,.40):shade,painted?0xffefe3:shine);
            Line(t1,y1-a*.47,t2,y2-b*.47,painted?0xeff4e5:shine,.8f,165);
            if((p+level)%3==0||p==parts-1){
                Line(t1,y1-a*.78,t1,y1+a*.78,accent,1.75f,237);
                if(slot==1)Line(t1+3,y1-a*.68,t1+3,y1+a*.68,steel,.8f,190);
            }
        }
        // Real hardware: cork/EVA or speckled composite, split-grip optional.
        RodMesh(butt,foot+3,0,0,r*.7,r*.55,shade,coat);
        if(split){
            RodGrip(butt+1,butt+11+level%7,r,material,level,accent);
            RodGrip(mount-12-level%5,mount-2,r,material,level,accent);
        }else if(slot!=3)RodGrip(butt+1,mount-2,r,material,level,accent);
        int seatTo=mount+(slot==1?10:17);
        RodMesh(mount-2,seatTo+1,0,0,r*.90,r*.94,0x2d3f50,steel);
        for(int i=mount;i<seatTo;i+=3)Line(i,-r*.68,i,r*.68,0x172b38,.85f,210);
        RodGrip(seatTo+1,Math.Max(seatTo+9,fore),r-1,material,level,accent);
        RodMesh(butt-2,butt+1,0,0,r*.91,r,0x1a2836,steel);
        if(slot!=1){
            int decal=foot+13+level%11;
            Line(decal,-diam*.67,decal+16,-diam*.67,accent,1.15f,220);
            for(int i=0;i<level%4+1;i++)Line(decal+3+i*3,-diam*.3,decal+4+i*3,diam*.36,steel,.75f,225);
        }
        int guideCount=(slot==5?4:slot==3?8:slot==2?6:5)+(level%3)-1;
        int side=(slot==2||slot==0&&level%3==2)?-1:1;
        for(int i=0;i<guideCount;i++){
            double f=(i+.94)/(guideCount+.55);
            int guide=foot+(int)(Math.Pow(f,.78+(level%3)*.10)*(tip-foot));
            double aperture=(slot==0?12:slot==5?14:slot==3?6.9:9.2)+(level%4)*.69;
            RodGuide(guide,RodCurve(guide,tip,foot,bend,drop),Math.Max(2.4,aperture*(1-f*.77)),side,steel,accent,slot==5||slot==2||i==0&&level%4!=3);
        }
        RodGuide(tip,RodCurve(tip,tip,foot,bend,drop),2.65,side,steel,accent,false);
        if(slot==2&&level%4==3)Line(butt+15,2,butt+18,10,accent,2);
    }
    void DrawPocketRod(int level,int coat,int accent){
        int kind=level%5;
        int hub=kind==1?-81:kind==3?-107:-73;
        int foot=hub+17+(level*3)%17,tip=126-(level*5)%22;
        int bend=3+level%11,body=kind==1?41:kind==4?34:27+level%11;
        bool down=kind==2;
        Oval(-14,28,246,8,0x051521,87,true);
        if(kind==0||kind==2||kind==3){
            int rear=kind==3?-143:-135;
            RodGrip(rear,foot,kind==0?9:kind==2?7:11,(level/5+kind)%3,level,accent);
        }
        int cy=kind==2?17:kind==3?12:1;
        Oval(hub,cy,body+8,body+8,0x0a1c2a,240,true);
        Oval(hub,cy,body+5,body+5,coat,255,true);
        Oval(hub,cy,body+2,body+2,accent,255,false,1.4f);
        Oval(hub,cy,body-7,body-7,0x192f3e,255,true);
        for(int p=0;p<3+level%4;p++){
            double a=(p+.12*level)*2*Math.PI/(3+level%4),r=body*.32;
            Oval(hub+Math.Cos(a)*r,cy+Math.Sin(a)*r,kind==1?5:3.5,4,0x9abdc5,206,true);
        }
        Oval(hub,cy,body*.38,body*.38,0xa6c8cc,255,true);
        Oval(hub,cy,body*.25,body*.25,coat,255,true);
        double lever=.8+(level%7)*.33;
        Line(hub,cy,hub+Math.Cos(lever)*body*.38,cy+Math.Sin(lever)*body*.38,0xd3e0de,2.2f);
        Oval(hub+Math.Cos(lever)*body*.38,cy+Math.Sin(lever)*body*.38,5,6,0x142839,255,true);
        if(kind==4){Line(hub-12,-12,hub-30,-6,accent,2);Oval(hub-31,-7,7,5,accent,255,false,1);}
        for(int p=0;p<6;p++){
            int x1=foot+p*(tip-foot)/6,x2=foot+(p+1)*(tip-foot)/6;
            double ya=RodCurve(x1,tip,foot,bend,down),yb=RodCurve(x2,tip,foot,bend,down);
            bool enamel=p>=4;
            int hi=enamel?(p==4?accent:0xffe6a3):PortraitBlend(coat,0xe6f8f6,.53);
            RodMesh(x1,x2,ya,yb,3.8-p*.49,3.3-p*.45,enamel?coat:0x1b2b3c,hi);
            if(p==4||p==5)Line(x1,ya-2,x1,ya+2,0xff7c51,2.4f);
            if(p>0&&p%(kind%2+2)==0)RodGuide(x1,ya,3.4+(level%3)*.4,1,0xc3e0e6,accent,false);
        }
        RodGuide(tip,RodCurve(tip,tip,foot,bend,down),2.9,1,0xd8edf0,accent,false);
    }
}
