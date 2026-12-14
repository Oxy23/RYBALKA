using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Game {
    void BaitPortrait(int id,int x,int y,int w,int h){
        if(id<0||id>=foods.Length)return;
        var state=g.Save();
        try{
            g.SetClip(new Rectangle(x,y,w,h),CombineMode.Intersect);
            g.TranslateTransform(x+w*.5f,y+h*.54f);
            float scale=Math.Min(w/105f,h/65f);
            g.ScaleTransform(scale,scale);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            int basis=BaitBase(id),paint=portraitInlays[(id*7+Math.Max(0,basis))%portraitInlays.Length];
            if(BaitIsArtificial(id)){
                g.RotateTransform(-21+id%7);
                double l=20+Math.Min(26,Math.Sqrt(Math.Max(0,BaitWeight(id)))*4.0);
                string type=BaitClass(id);
                if(type=="Вертушки"){
                    Line(-l-1,0,l-7,1,0xb7b9b4,1.7f);
                    Oval(-l-3,0,6,6,0xc0c6c1,255,false,1.3f);
                    for(int i=0;i<2+id%4;i++)Oval(-14+i*6,1,6,6,i%2==0?paint:0xc2b480,255,true);
                    Oval(-6,-9,l+1,19+id%6,paint,255,true);
                    Oval(-7,-8,l-6,13+id%6,0xe1e0c3,210,false,1.1f);
                    Line(-l*.55,-1,l*.24,-16,0xe4e5cf,1.2f,230);
                    DrawTreble(l-7,3,paint);
                }else if(type=="Колебалки"){
                    PointF[] p={new PointF((float)-l,-3),new PointF((float)(-l*.45),-10-id%5),
                        new PointF((float)(l*.42),-9),new PointF((float)l,4),new PointF((float)(l*.43),12),
                        new PointF((float)(-l*.35),10)};
                    ProductPolygon(paint,p);using(var pen=new Pen(C(0xe4dfbf),1.25f))g.DrawPolygon(pen,p);
                    Line(-l+.7,-2,l-1,4,0xe5e2d4,1.7f,200);
                    Oval(-l+2,0,4,4,0x353934,255,true);
                    for(int i=0;i<3+id%3;i++)Line(-15+i*7,-6,-12+i*7,-2,0x5d594d,.7f,155);
                    DrawTreble(l,5,paint);
                }else if(type=="Воблеры"){
                    Oval(-5,1,l*1.65,19+id%7,PortraitBlend(paint,0x303832,.36),255,true);
                    Oval(-7,-4,l*1.64,13+id%7,paint,255,true);
                    ProductPolygon(0xa6bcbb,new PointF((float)-l+7,2),new PointF((float)-l-7,12),new PointF((float)-l+15,7));
                    Oval(-l+9,-4,5,5,0xf5ecd1,255,true);Oval(-l+8,-4,2.4,2.4,0x25312d,255,true);
                    for(int i=0;i<3;i++)Line(-4+i*8,-7,1+i*8,5,0x4d5751,1.7f,171);
                    DrawTreble(2,7,paint);DrawTreble(l-8,4,paint);
                }else{
                    Oval(-11,1,l*1.42,14+id%7,paint,255,true);
                    using(var pen=new Pen(C(paint),5+id%4)){
                        pen.EndCap=LineCap.Round;g.DrawBezier(pen,6,1,16,-2,26,10,37,5+id%7);
                    }
                    Oval(39,8+id%7,11+id%5,13,paint,255,true);
                    for(int j=0;j<5;j++)Line(-24+j*6,-4,-27+j*6,6,0x9ca78b,.9f,170);
                    Oval(-l+5,-1,7,7,0xbeb9a6,255,true);
                    using(var pen=new Pen(C(0xd0d1bf),1.24f))g.DrawBezier(pen,-30,-7,-13,-13,1,-17,0,-8);
                }
            }else if(basis==0||basis==2||basis==9){
                int c=basis==0?0xa67051:basis==2?0xdacf99:0x9b3735;
                bool larva=basis==2;
                for(int k=0;k<(larva?3:2);k++){
                    var color=PortraitBlend(c,paint,.07+(id%5)*.043);
                    using(var pen=new Pen(C(color),larva?8:4.7f+id%4)){
                        pen.StartCap=pen.EndCap=LineCap.Round;
                        g.DrawBezier(pen,-36+5*k,8+8*k,-11+id%8,-21+8*k,10+id%6,25-3*k,33,1+6*k);
                    }
                    for(int j=0;j<4;j++)Oval(-28+12*j,6+7*k+Math.Sin(j*1.1)*9,3.8,2.4,0xc1aa87,164,true);
                }
            }else if(basis==4){
                for(int i=-1;i<=1;i+=2){
                    Oval(i*12,-6,25,24,id%2==0?0x9c7550:0xc1ac81,255,true);
                    Line(i*1,-3,i*22,-14,0x493e34,1.4f);
                    Line(i*1,1,i*25,1,0x493e34,1.25f);
                    Line(i*4,5,i*19,15,0x493e34,1.25f);
                }
                Oval(0,0,10,31,0x4c4334,255,true);Oval(0,-14,8,7,0x342e22,255,true);
                Line(-2,-15,-9,-24,0x614d43,1);Line(2,-15,11,-23,0x614d43,1);
            }else if(basis==5||basis==10){
                Oval(-7,1,56,23,basis==10?0xd98972:0x9ba59a,255,true);
                ProductPolygon(basis==10?0xb57259:0x697b76,new PointF(18,1),new PointF(40,-13),new PointF(38,13));
                Oval(-26,-3,6,6,0xefe9d2,255,true);Oval(-27,-3,2.1,2.1,0x232925,255,true);
                for(int i=0;i<4;i++)Line(-17+i*8,-2,-12+i*8,6,0xc9c9ae,.9f,185);
            }else{
                int color=basis==1?0xdabc59:basis==3?0xc0a575:0x9e7756;
                for(int j=0;j<6;j++){
                    int q=j%3,p=j/3;
                    Oval(-29+q*23+(p*7),-5+p*14,18+id%5,12+id%4,PortraitBlend(color,paint,(p+q+id%3)*.10),255,true);
                    Oval(-31+q*23+p*7,-7+p*14,7,3,0xe4d6a5,142,true);
                }
            }
        }finally{g.Restore(state);}
    }
    void DrawTreble(double x,double y,int paint){
        Line(x,y,x+8,y+7,0xd3d0ba,1.15f);
        using(var p=new Pen(C(PortraitBlend(paint,0xcecec0,.79)),1.24f)){
            g.DrawBezier(p,(float)(x+8),(float)(y+6),(float)(x+11),(float)(y+16),(float)(x+18),(float)(y+9),(float)(x+15),(float)(y+5));
            g.DrawBezier(p,(float)(x+8),(float)(y+6),(float)(x+6),(float)(y+17),(float)(x+1),(float)(y+11),(float)(x+2),(float)(y+6));
        }
    }
}
