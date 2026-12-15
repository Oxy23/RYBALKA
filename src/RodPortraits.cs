using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Game {
    // Each SKU has its own mechanical drawing: section count, grip profile,
    // seat, taper, guide arrangement and bend. Fields are not color offsets.
    static readonly string[] rodBuilds={
      "222352 101261 340434 553176 262477 440695 126353 432558 674662 586873 014223 303513 648575 363864 419482 212736 535766 687958",
      "003072 104252 425163 657705 338866 160437 761957 514286 205155 863476 001126 102346 347257 440791 572396 629581 385637 917858",
      "444341 530452 145553 462714 661865 721276 854684 315895 525592 964888 020231 131442 242353 353643 483385 546746 677967 758978",
      "623091 281283 415322 702422 047547 158934 367514 506721 813657 935862 036172 247281 450362 561583 682476 763854 884775 996886",
      "013112 105231 212315 324407 437516 540623 658733 749824 864946 975855 036169 147207 250350 365431 471537 589648 697738 758899",
      "235351 126462 317563 471274 652485 784696 825307 946718 548839 659971 018072 207134 393255 483426 575746 680637 715858 867969"
    };
    static readonly int[] portraitInlays={0xf2bc74,0xcf866b,0x67d9b7,0xb1a1f4,0xaecbf2,0xf1a58f,0x91ce7e,0x88aefa,0xf49c7a};
    static readonly int[] blankFinish={0xdac99b,0xc1894f,0xcc6c51,0x85a69d,0x7488b1,0x819744,0xc6b8a1,0xb8a16c,0x655a80,0x8db3cb,0xdfd7b6,0x9ca5b0};
    static readonly int[] handleFinish={0xdab685,0x46525b,0xb5794f,0x597375,0x544e57,0xbeaba0,0x987242,0x72828c,0xd1bb93,0x8c6a51};
    static int PortraitBlend(int c,int d,double k){
        int r=(int)((c>>16)*(1-k)+(d>>16)*k);
        int gg=(int)(((c>>8)&255)*(1-k)+((d>>8)&255)*k);
        int b=(int)((c&255)*(1-k)+(d&255)*k);
        return (r<<16)|(gg<<8)|b;
    }
    void RodPortrait(int slot,int level,int x,int y,int w,int h){
        if(slot<0||slot>=6||level<0||level>=ShopLimit(slot)||w<12||h<8)return;
        string row=rodBuilds[slot];
        int i=level*7;
        int split=row[i]-'0',grip=row[i+1]-'0',seat=row[i+2]-'0',
            taper=row[i+3]-'0',guide=row[i+4]-'0',flex=row[i+5]-'0';
        int blank=blankFinish[(slot*3+level*5+seat)%blankFinish.Length];
        int accent=portraitInlays[(3*level+guide+slot)%portraitInlays.Length];
        int steel=level%4==0?0xc7a869:level%4==1?0xb7bdc0:level%4==2?0xb79770:0xc2d6d7;
        float tilt=slot==4?(h>w*.66f?-38:-14):(h>w*.72f?-51:h>w*.47f?-32:-11);
        GraphicsState saved=g.Save();
        try{
            g.SetClip(new Rectangle(x,y,w,h),CombineMode.Intersect);
            g.TranslateTransform(x+w*.51f,y+h*.51f);
            double theta=-tilt*Math.PI/180, span=slot==4?238:276,depth=slot==4?62:42;
            float scale=(float)Math.Min((w-3)/(span*Math.Cos(theta)+depth*Math.Sin(theta)),
                (h-3)/(span*Math.Sin(theta)+depth*Math.Cos(theta)));
            g.ScaleTransform(scale,scale);
            g.RotateTransform(tilt);
            // The extended ice grip is 43 units behind the reel centre.
            // Re-centre this profile along its blank so the butt clears the edge.
            if(slot==4&&split==3)g.TranslateTransform(16,0);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            if(slot==4)IceRod(level,split,grip,seat,taper,guide,flex,blank,accent,steel);
            else LongRod(slot,level,split,grip,seat,taper,guide,flex,blank,accent,steel,h>w*.66f);
        }finally{g.Restore(saved);}
    }
    void ProductPolygon(int tint,params PointF[] vertex){
        using(var fill=new SolidBrush(C(tint)))g.FillPolygon(fill,vertex);
    }
    void RoundSegment(double x1,double x2,double y1,double y2,double r1,double r2,int material,int rim){
        if(x2-x1<.05||Math.Max(r1,r2)<.05)return;
        var pts=new[]{new PointF((float)x1,(float)(y1-r1)),new PointF((float)x2,(float)(y2-r2)),
            new PointF((float)x2,(float)(y2+r2)),new PointF((float)x1,(float)(y1+r1))};
        using(var path=new GraphicsPath()){
            path.AddPolygon(pts);
            var bounds=path.GetBounds();
            using(var paint=new LinearGradientBrush(bounds,C(PortraitBlend(material,0xe9e5d7,.42)),C(PortraitBlend(material,0x171816,.65)),90f)){
                paint.Blend=new Blend{Positions=new[]{0f,.26f,.58f,1f},Factors=new[]{0f,.15f,.55f,1f}};
                g.FillPath(paint,path);
            }
            using(var pen=new Pen(C(rim,210),.72f))g.DrawPath(pen,path);
        }
        Line(x1,y1-r1*.45,x2,y2-r2*.45,PortraitBlend(material,0xfbefe0,.58),.67f,166);
    }
    void ProductGrip(int from,int to,int radius,int material,int pattern,int accent){
        if(to<from+5)return;
        int tone=handleFinish[material];
        switch(to-from<15?0:pattern%5){
            case 0:
                RoundSegment(from,to,0,0,radius,radius*.65,tone,0x211c18);break;
            case 1:
                RoundSegment(from,from+5,0,0,radius*.72,radius,tone,0x211c18);
                RoundSegment(from+5,to-7,0,0,radius,radius*.91,tone,0x211c18);
                RoundSegment(to-7,to,0,0,radius*.91,radius*.56,tone,0x211c18);break;
            case 2:
                int mid=(from+to)/2;
                RoundSegment(from,mid,0,0,radius*.87,radius*.59,tone,0x211c18);
                RoundSegment(mid,to,0,0,radius*.59,radius*.97,tone,0x211c18);break;
            case 3:
                RoundSegment(from,to,0,0,radius*.74,radius,tone,0x211c18);break;
            default:
                RoundSegment(from,to,0,0,radius,radius,tone,0x211c18);break;
        }
        for(int x=from+3;x<to-2;x+=3){
            int marks=unchecked(x*37+material*61+pattern*23);
            if(material%3==0||material==2||material==6){
                double k=(marks&7)/7.0;
                Line(x,-radius*.57+k*radius*1.1,x+1.6,-radius*.71+k*radius*1.1,0x564f45,.59f,134);
            }else if((marks&1)==0)Line(x,-radius*.48,x+2,radius*.36,0xa6aa9b,.51f,120);
        }
        Line(from+1,-radius*.72,from+1,radius*.72,accent,1.3f);
    }
    void ProductGuide(double x,double y,double r,int side,int steel,int wrap,bool brace){
        double cy=y+side*(r+2);
        Line(x-3,y,x-1,cy,steel,1.43f);
        if(brace)Line(x+5,y,x+2,cy,steel,1.55f);
        Oval(x,cy,r*1.08,r*1.54,0x1e211f,250,false,2);
        Oval(x,cy,r*1.08,r*1.54,steel,242,false,.93f);
        if(r>=4)Oval(x-.1,cy,r*.64,r*1.02,0xc7dadb,191,false,.55f);
        Line(x-5,y,x-2,y,wrap,2);
    }
    double Bend(int from,int end,double x,double bend){
        var t=Clamp((x-from)/(end-from),0,1);
        return bend*t*t*t;
    }
    void LongRod(int slot,int id,int split,int grip,int seat,int taper,int guide,int flex,int blank,int accent,int steel,bool exploded){
        int butt=-134,tip=118+(RodLengthCm(slot,id)%29),bl=slot==1?-105:slot==2?-54:slot==3?-88:slot==5?-52:-71;
        bl+=seat-4;
        double bow=(flex-3)*1.5+(slot==2?3:0);
        double diameter=(slot==5?7.2:slot==3?4.1:slot==1?6:5.1)+taper*.42;
        int wraps=shopIconWrapCount(split),sections=slot==1?3+split%4:slot==5?1+split%3:2+split%3;
        bool pole=slot==1&&(seat==0||seat==1||seat==2||id==0||id==10);
        bool offsetGuide=slot==0&&(guide==3||guide==6||guide==7);
        int side=slot==2||offsetGuide?-1:1;
        double cross=exploded&&sections>1?9:0;
        // Hard package light: product spans and two-piece entry retain their own proportions.
        for(int p=0;p<10;p++){
            int u=bl+p*(tip-bl)/10,v=bl+(p+1)*(tip-bl)/10;
            double y1=Bend(bl,tip,u,bow)-cross,y2=Bend(bl,tip,v,bow)-cross;
            double r0=.4+diameter*Math.Pow(1-p/10.0,1.18),r1=.4+diameter*Math.Pow(1-(p+1)/10.0,1.18);
            int material=p>=7&&(slot==2||id%3==1)?accent:PortraitBlend(blank,0x343b39,(p+seat)%3*.13);
            if(slot==1&&pole&&p<6)material=PortraitBlend(blank,0xd0ad63,.38);
            RoundSegment(u,v,y1,y2,r0,r1,material,0x28251e);
            if((p+2)%wraps==0||p==9){
                Line(u,y1-r0,u,y1+r0,steel,1.35f);
                Line(u+2,y1-r0,u+2,y1+r0,accent,1.0f);
            }
        }
        int radius=(slot==1?5:slot==5?9:7)+grip%5;
        int rear=slot==3?-132:butt, mount=slot==3?-120:bl-10-seat*2;
        GraphicsState state=g.Save();
        try{
            g.TranslateTransform(0,(float)-cross);
            RoundSegment(butt,bl+9,0,0,radius*.51,radius*.43,blank,0x262925);
            if(pole){
                ProductGrip(butt,mount+5,radius,grip,2,accent);
                Line(mount+9,-2,mount+23,-2,anchorFor(slot,accent),1.2f);
                Oval(tip,bow,2,2,accent,255,true);
            }else{
                bool rearSplit=split==1||split==3||split==6||split==8;
                if(rearSplit){
                    ProductGrip(rear,rear+13+grip%5,radius,grip,taper,accent);
                    ProductGrip(mount-12-grip,mount-2,radius,grip+0,split,accent);
                }else ProductGrip(rear,mount-2,radius,grip,split,accent);
                int foot=seat%3==0?15:seat%3==1?23:19;
                RoundSegment(mount,mount+foot,0,0,radius*.85,radius*.73,steel,0x333632);
                for(int rid=mount+3;rid<mount+foot-3;rid+=seat%2==0?2:4)
                    Line(rid,-radius*.65,rid,radius*.65,0x4a4b41,.79f);
                ProductGrip(mount+foot+2,Math.Max(mount+foot+8,bl+grip/2),Math.Max(3,radius-2),grip,flex,accent);
                // Face-mounted guides on heavy marine rods differ from single-foot
                // rings on fly blanks; casting guides run above their blank.
                int eyes=(slot==3?7:slot==1?5:slot==5?4:6)+(guide%4);
                for(int p=0;p<eyes;p++){
                    double t=(p+1.0)/(eyes+1.0);
                    double u=bl+Math.Pow(t,.66+(guide%4)*.085)*(tip-bl);
                    double width=(slot==3?5.3:slot==5?13.4:10.4)+(guide%4)*1.35;
                    ProductGuide(u,Bend(bl,tip,u,bow),Math.Max(2,width*(1-.83*t)),side,steel,accent,slot==5||slot==2||offsetGuide);
                }
                ProductGuide(tip,bow,2.2,side,steel,accent,false);
            }
            RoundSegment(butt-2,butt+3,0,0,radius*.84,radius*.85,steel,0x1b1b16);
            if(slot==5&&(seat%2==0)){
                Line(butt-3,-radius-3,butt-3,radius+3,steel,2.8f);
                Line(butt-6,-radius-2,butt+4,-radius-2,steel,1.4f);
            }
        }finally{g.Restore(state);}
        if(cross>0){
            // A spare/transport section, shown unassembled like retail product photos.
            int a=slot==2?-52-split*2:-97+split*5,b=tip-13+(split%5);
            double h=13+split%4;
            int color=slot==2?accent:PortraitBlend(blank,steel,.31);
            RoundSegment(a,b,h,h+bow*.49,slot==5?3.7:2.6,.33,color,0x2d2c26);
            Line(a+3,h-2,a+3,h+2,steel,1.6f);
            if(sections>=4)RoundSegment(a+21,b-37,h+6,h+9,1.68,.22,PortraitBlend(color,steel,.22),0x2d2c26);
        }
    }
    int shopIconWrapCount(int n){return n%3+2;}
    int anchorFor(int slot,int tint){return slot==1?PortraitBlend(tint,0xe7d9a1,.45):tint;}
    void IceRod(int id,int kind,int grip,int seat,int taper,int guide,int flex,int blank,int accent,int steel){
        int hub=-75-(grip%4)*8,tip=107-(id%4)*7,neck=hub+23+(seat%4)*5;
        int radius=12+(kind%4)*2;
        int baseShade=PortraitBlend(blank,0x383932,.48);
        int inlay=PortraitBlend(accent,blank,.22);
        double bow=(flex-3)*1.2;
        if(kind<3||kind>=6)ProductGrip(-116,hub+10,5+grip%5,grip,taper,accent);
        // Keep the ferrule seated in every body profile, including compact reels.
        RoundSegment(hub+radius*.34,neck+3,0,0,radius*.40,3.8,blank,0x35312a);
        switch(kind){
            case 0: case 4:
                Oval(hub,1,radius*2+10,radius*2+6,baseShade,255,true);
                Oval(hub,1,radius*2+6,radius*2+2,blank,255,true);
                Oval(hub,1,radius*2-2,radius*2-6,inlay,255,false,2);break;
            case 1: case 7:
                ProductPolygon(blank,new PointF(hub-21,0),new PointF(hub-14,-17),new PointF(hub+8,-21),
                    new PointF(hub+25,-4),new PointF(hub+16,16),new PointF(hub-10,23));
                Oval(hub,1,29,25,baseShade,255,true);break;
            case 2: case 8:
                RoundSegment(hub-21,hub+26,3,-2,radius*.84,radius*.48,blank,0x383932);
                Oval(hub+2,10,28,21,baseShade,255,true);break;
            case 3:
                Oval(hub-8,0,50,37,blank,255,true);
                Oval(hub+7,2,47,24,baseShade,255,true);
                ProductGrip(hub-43,hub-16,9,grip,kind,accent);break;
            case 5: case 9:
                ProductPolygon(blank,new PointF(hub-26,-11),new PointF(hub+5,-20),new PointF(hub+21,-12),
                    new PointF(hub+25,8),new PointF(hub+8,16),new PointF(hub-26,15));
                Oval(hub,-1,36,32,baseShade,255,true);
                Oval(hub+3,-2,31,28,inlay,255,false,2);break;
            default:
                Oval(hub,1,38,27,blank,255,true);
                Line(hub-20,-12,hub+8,15,steel,2.4f);break;
        }
        double center=kind==2||kind==8?10:1;
        Oval(hub,center,20+seat%4,19+seat%4,0x242827,255,true);
        Oval(hub,center,20+seat%4,19+seat%4,steel,255,false,1.25f);
        for(int n=0;n<3+guide%4;n++){
            double a=2*Math.PI*n/(3+guide%4)+.41*id;
            Oval(hub+Math.Cos(a)*6,center+Math.Sin(a)*6,3.8,3.1,accent,228,true);
        }
        Line(hub,center,hub+13,center+8,steel,2.2f);Oval(hub+13,center+8,7.3,5.6,0x3e403a,255,true);
        for(int p=0;p<6;p++){
            int u=neck+p*(tip-neck)/6,v=neck+(p+1)*(tip-neck)/6;
            int material=p>=4?(p==5?0xefda99:accent):blank;
            RoundSegment(u,v,Bend(neck,tip,u,bow),Bend(neck,tip,v,bow),4.6-.61*p,4-.63*p,material,0x383327);
            if(p%2==guide%2&&p>0)ProductGuide(u,Bend(neck,tip,u,bow),3.7-.41*p,1,steel,accent,kind%3==0);
        }
        ProductGuide(tip,bow,1.6,1,steel,accent,false);
        if(kind==5||kind==6||kind==9)RoundSegment(neck+15,tip-4,17,14,1.9,.38,inlay,0x272823);
    }

    // Packaging is a geometry choice as well as color: exposed arbor,
    // deep recessed bobbin, rimmed reel, blister, compact cartridge, tin,
    // and square box with inspection window.
    static readonly int[] spoolShapes={0,4,1,3,7,2,6,5,0,4,3,5,2,1,7,6,0,1,3,5,6,2,7,4,0,6,3,1,5,7};
    static readonly int[] spoolPalette={0x8aa65e,0xb8a58d,0xc2a278,0xc1cfcd,0xdeccac,0x827d54,0x785755,0x916547,0x416962,0x636983,
        0xb7b8ab,0x81a640,0xd78d6a,0x45473c,0x8f7991,0x58999a,0xd49d64,0x8da1bf,0xcfe8e0,0xe9d5a5,0x8a9e85,0x7d8cac,0x8e685c,0x506671,0x968937,0x8fc0b6,0xc8d968,0xc38f4f,0x51677b,0xa59243};
    void LinePortrait(int id,int x,int y,int w,int h){
        if(id<0||id>=ShopLimit(LineSlot)||w<12||h<12)return;
        GraphicsState saved=g.Save();
        try{
            g.SetClip(new Rectangle(x,y,w,h),CombineMode.Intersect);
            g.TranslateTransform(x+w*.51f,y+h*.53f);
            int type=spoolShapes[id];
            bool boxed=type==3||type==5||type==7;
            float scale=Math.Min(w/107f,h/(boxed?99f:88f));
            g.ScaleTransform(scale,scale);g.RotateTransform(-17+(id*11%31));
            g.SmoothingMode=SmoothingMode.AntiAlias;
            int line=spoolPalette[id],kind=LineKind(id),spokes=id%6+3;
            int casing=PortraitBlend(line,kind==1?0xddd8c2:kind==2?0x31383e:0xcbc5a5,.61);
            double half=type==1?29:type==4?36:type==7?24:31+(id%5),high=type==0?7:type==2?21:type==5?13:10;
            if(boxed){
                int shape=type==3?1:type==5?3:5;
                ProductPolygon(casing,new PointF(-38,-26),new PointF(-31,-39),new PointF(35,-39),
                    new PointF(43,-30),new PointF(42,33),new PointF(-39,34));
                ProductPolygon(PortraitBlend(casing,0x292a28,.28),new PointF(-37,-31),new PointF(39,-31),
                    new PointF(35,-8),new PointF(-34,-8));
                if(type==3){
                    Tile(-12,-44,27,14,casing,255,shape);
                    Oval(1,-38,12,4,0x444844,255,true);
                    Box(-35,-29,72,3,PortraitBlend(line,0xf2ede2,.35));
                }
                if(type==5){
                    RoundSegment(-37,40,22,22,7,7,0x414f55,0x262621);
                    Oval(-21,-22,13,4,0xefddb5,238,true);
                }
                if(type==7){
                    Line(-30,-31,-30,24,0xab9f7e,3.1f);
                    Line(34,-31,34,32,0xc9c6a0,1.7f);
                }
                Txt(type==3?"LINE":type==5?"BRAID":"SPOOL",0,26,10,0x272b27,true,1,52);
                half*=.82;high*=.65;
            }
            if(type==6){
                ProductPolygon(casing,new PointF(-43,-9),new PointF(-28,-28),new PointF(17,-31),new PointF(43,-7),
                    new PointF(34,24),new PointF(-26,25));
                Oval(0,0,75,47,0x7a7764,255,false,2);
            }
            SpoolCore(id,line,casing,half,high,spokes,type);
            if(boxed)Line(-29,-26,20,-28,0xf7eedd,1.5f,183);
        }finally{g.Restore(saved);}
    }
    void SpoolCore(int id,int fiber,int casing,double half,double high,int spokes,int type){
        int edge=PortraitBlend(casing,0x30332e,.51),sheen=PortraitBlend(casing,0xf2efdf,.57);
        double ellipse=type==4?.47:type==1?.74:type==2?.58:.62;
        double inner=type==6?.51:type==7?.72:.69;
        Oval(0,high,half*2.18,half*ellipse,edge,255,true);
        Oval(0,high-1,half*2.07,half*ellipse*.89,sheen,242,false,1.3f);
        Box((int)(-half*.86),(int)-high,(int)(half*1.72),(int)(high*2),PortraitBlend(fiber,0x33362d,.48));
        using(var pen=new Pen(C(fiber),.82f)){
            for(double y=-high;y<=high;y+=(id%3==0?1.18:1.55)){
                g.DrawBezier(pen,(float)(-half*.86),(float)y,(float)(-half*.39),(float)(y+7),
                    (float)(half*.27),(float)(y+8),(float)(half*.86),(float)(y-1));
            }
        }
        Oval(0,-high,half*2.11,half*ellipse,casing,255,true);
        Oval(0,-high,half*2.11,half*ellipse,sheen,255,false,1.6f);
        Oval(0,-high,half*1.79,half*ellipse*.78,edge,241,false,1.05f);
        Oval(0,-high,half*inner,half*ellipse*.43,0x282b29,255,true);
        Oval(0,-high,half*inner*.64,half*ellipse*.29,0x151b1b,255,true);
        if(type==1||type==2||type==6){
            for(int j=0;j<spokes;j++){
                double a=(j+.26)*Math.PI*2/spokes;
                Oval(Math.Cos(a)*half*.65,-high+Math.Sin(a)*half*ellipse*.34,type==6?7:4.7,2.75,edge,237,true);
            }
        }else for(int j=0;j<id%4+2;j++)Line(-half*.72+j*4,-high-2,-half*.66+j*4,-high-4,0x58534a,.97f);
        if(type==0||type==2||type==4){
            using(var pen=new Pen(C(PortraitBlend(fiber,0xf8ecd2,.28)),.94f))
                g.DrawBezier(pen,(float)(half*.63),(float)(high*.6),(float)(half+5),(float)(high*.32),43,26,47,19);
        }
    }
}
