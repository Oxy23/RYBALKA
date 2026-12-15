using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Game {
    // All coordinates are local to the icon. The shop and the backpack
    // use exactly the same geometry; no card borders or labels in the art.
    struct BaitForm {
        public readonly int Id;
        public readonly double Mass;
        public readonly int Body, Mark, Metal;
        public readonly bool Mono;
        public BaitForm(int id,double mass,int body,int mark,int metal,bool mono){
            Id=id;Mass=mass;Body=body;Mark=mark;Metal=metal;Mono=mono;
        }
        public double V(int n){return BaitRoll(Id,n);}
        public int N(int n,int max){return (int)(V(n)*max);}
    }
    static readonly int[] baitPaint={
        0xd86a32,0xc3ac5b,0x748e96,0x6da84a,0x7854a1,0xb43d54,0x43879e,
        0xa47442,0x4f8976,0xcba770,0xb98d8a,0x547291,0xd39844,0x677a3d
    };
    static double BaitRoll(int id,int channel){
        unchecked{
            uint h=(uint)(id+1)*0x9e3779b9u+(uint)(channel+31)*0x85ebca6bu;
            h^=h>>16;h*=0x7feb352du;h^=h>>15;h*=0x846ca68bu;h^=h>>16;
            return (h&0xffffff)/16777216.0;
        }
    }
    static int BPMix(int a,int b,double n){
        return ((int)(((a>>16)&255)*(1-n)+((b>>16)&255)*n)<<16)
            |((int)(((a>>8)&255)*(1-n)+((b>>8)&255)*n)<<8)
            |(int)((a&255)*(1-n)+(b&255)*n);
    }
    static Color BPColor(int c,int a=255){
        return Color.FromArgb(a,(c>>16)&255,(c>>8)&255,c&255);
    }
    static PointF BPPoint(double x,double y){return new PointF((float)x,(float)y);}
    void BaitPortrait(int id,int x,int y,int w,int h){BaitPortrait(id,x,y,w,h,false);}
    void BaitPortrait(int id,int x,int y,int w,int h,bool silhouette){
        if(w<8||h<8)return;
        var s=g.Save();
        try{
            g.SetClip(new Rectangle(x,y,w,h),CombineMode.Intersect);
            g.TranslateTransform(x+w*.5f,y+h*.51f);
            float scale=Math.Min(w/160f,h/111f);
            g.ScaleTransform(scale,scale);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            int k=Math.Max(0,id);
            int hue=baitPaint[(int)(BaitRoll(k,93)*baitPaint.Length)];
            int mark=baitPaint[(int)(BaitRoll(k,97)*baitPaint.Length)];
            int metal=k%4==0?0xc99a67:k%4==1?0xc4b67f:k%4==2?0xc6d8df:0x9db0ac;
            var f=new BaitForm(k,BaitWeight(id),silhouette?0xc8c8c8:hue,silhouette?0xc8c8c8:mark,silhouette?0xc8c8c8:metal,silhouette);
            string group=BaitClass(id),name=id>=0&&id<foods.Length?foods[id].ToLowerInvariant():"";
            if(!silhouette)BPOval(0,39,119,8,0x12232d,50);
            switch(group){
                case "Вертушки": g.RotateTransform(-12f); BPSpinner(f);break;
                case "Колебалки": g.RotateTransform(-17f); BPSpoon(f,false);break;
                case "Блёсны": case "Зимние блёсны": g.RotateTransform(-43f);BPSpoon(f,true);break;
                case "Воблеры": g.RotateTransform(-10f);BPPlug(f,0);break;
                case "Вибы": case "Раттлины": g.RotateTransform(-13f);BPPlug(f,1);break;
                case "Попперы": g.RotateTransform(-6f);BPPlug(f,2);break;
                case "Крэнки": case "Кренки": g.RotateTransform(-8f);BPPlug(f,0);break;
                case "Силикон": case "Силиконовые приманки": g.RotateTransform(-10f);BPSoft(f,name);break;
                case "Балансиры": g.RotateTransform(-5f);BPBalancer(f);break;
                case "Пилькеры": g.RotateTransform(-30f);BPPilker(f);break;
                case "Мормышки": g.RotateTransform(-17f);BPJig(f);break;
                case "Мушки": g.ScaleTransform(.88f,.88f);g.RotateTransform(-8f);BPFly(f);break;
                case "Спиннербейты": case "Чаттербейты": BPWireLure(f);break;
                case "Живцы": g.RotateTransform(-8f);BPFishBait(f);break;
                case "Черви": BPWorm(f);break;
                case "Личинки": BPLarva(f,name);break;
                case "Насекомые": g.RotateTransform(-13f);BPInsect(f,name);break;
                case "Растительные": BPPlant(f,name);break;
                case "Морские наживки": BPMarine(f,name);break;
                default:
                    if(BaitIsArtificial(id))BPSpoon(f,false);else BPPlant(f,name);
                    break;
            }
        }finally{g.Restore(s);}
    }
    void BPLine(double x1,double y1,double x2,double y2,int c,double w=1.6){
        using(var p=new Pen(BPColor(c),(float)w)){
            p.StartCap=LineCap.Round;p.EndCap=LineCap.Round;
            g.DrawLine(p,BPPoint(x1,y1),BPPoint(x2,y2));
        }
    }
    void BPOval(double x,double y,double w,double h,int c,int a=255){
        if(w<=0||h<=0)return;
        using(var b=new SolidBrush(BPColor(c,a)))g.FillEllipse(b,(float)(x-w/2),(float)(y-h/2),(float)w,(float)h);
    }
    void BPStem(double[] xy,int c,double stroke){
        if(xy.Length!=8)return;
        using(var pen=new Pen(BPColor(c),(float)stroke)){
            pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;
            g.DrawBezier(pen,BPPoint(xy[0],xy[1]),BPPoint(xy[2],xy[3]),BPPoint(xy[4],xy[5]),BPPoint(xy[6],xy[7]));
        }
    }
    void BPGem(GraphicsPath path,int tint,BaitForm f,int lay=0){
        RectangleF bounds=path.GetBounds();
        if(bounds.Width<.1f||bounds.Height<.1f)return;
        if(f.Mono){using(var b=new SolidBrush(BPColor(f.Body)))g.FillPath(b,path);return;}
        int dark=BPMix(tint,0x111823,.46);
        using(var fill=new LinearGradientBrush(bounds,BPColor(BPMix(tint,0xffe6c6,.49)),BPColor(dark),lay==1?55f:90f)){
            fill.Blend=new Blend{Positions=new[]{0f,.16f,.33f,.58f,1f},Factors=new[]{.42f,0f,.62f,.32f,1f}};
            g.FillPath(fill,path);
        }
        using(var pen=new Pen(BPColor(BPMix(dark,0x101723,.41)),1.0f))g.DrawPath(pen,path);
    }
    void BPShape(BaitForm f,int tint,params double[] xy){
        if(xy.Length<6)return;
        var points=new PointF[xy.Length/2];
        for(int i=0;i<points.Length;i++)points[i]=BPPoint(xy[i*2],xy[i*2+1]);
        using(var p=new GraphicsPath()){p.AddPolygon(points);BPGem(p,tint,f);}
    }
    void BPBezierBody(BaitForm f,int tint,double left,double right,double y,double height,double nose,double swell,double bend){
        using(var p=new GraphicsPath()){
            p.AddBezier(BPPoint(left,y),BPPoint(left+nose,y-height),BPPoint(right-swell,y-height+bend),BPPoint(right,y+bend));
            p.AddBezier(BPPoint(right,y+bend),BPPoint(right-swell*.63,y+height+bend),BPPoint(left+nose,y+height*.63),BPPoint(left,y));
            p.CloseFigure();BPGem(p,tint,f,1);
        }
    }
    void BPRing(BaitForm f,double x,double y,double r){
        using(var p=new Pen(BPColor(f.Metal),1.5f))g.DrawEllipse(p,(float)(x-r),(float)(y-r),(float)(2*r),(float)(2*r));
        if(!f.Mono)using(var p=new Pen(BPColor(0xe9f0e9,220),.8f))g.DrawArc(p,(float)(x-r),(float)(y-r),(float)(2*r),(float)(2*r),191,142);
    }
    void BPHook(BaitForm f,double x,double y,double h,bool treble=false){
        BPStem(new double[]{x,y,x+.1*h,y+.52*h,x-.35*h,y+1.23*h,x-.48*h,y+.51*h},f.Metal,1.9);
        BPLine(x-.48*h,y+.51*h,x-.41*h,y+.64*h,f.Metal,1.5);
        if(treble){
            BPStem(new double[]{x,y,x-.1*h,y+.54*h,x+.5*h,y+1.18*h,x+.54*h,y+.47*h},f.Metal,1.8);
            BPStem(new double[]{x,y,x+.37*h,y+.69*h,x+.17*h,y+.93*h,x+.07*h,y+.46*h},f.Metal,1.25);
        }
    }
    void BPEye(BaitForm f,double x,double y,double size){
        if(f.Mono)return;
        BPOval(x,y,size,size,f.Mark);BPOval(x,y,size*.62,size*.62,0x111a21);
        BPOval(x-.13*size,y-.17*size,size*.23,size*.23,0xffeabd);
    }

    void BPBlade(BaitForm f,int scheme,double x,double y,double length,double width,int rimColor,bool second){
        double bend=(f.V(8)-.46)*9;
        if(scheme==0||scheme==7){
            BPBezierBody(f,rimColor,x,x+length,y,width*.75,length*.36,length*.67,bend);
        }else if(scheme==1||scheme==6){
            BPBezierBody(f,rimColor,x,x+length,y,width*1.41,length*.42,length*.87,bend*.58);
        }else if(scheme==2||scheme==8){
            BPShape(f,rimColor,x,y,x+length*.22,y-width*.58,x+length*.72,y-width*.51,x+length,y+bend,
                x+length*.69,y+width*.48,x+length*.34,y+width*.53);
        }else if(scheme==3){
            BPBezierBody(f,rimColor,x,x+length,y,width*1.22,length*.48,length*.37,bend+6);
        }else if(scheme==5){
            BPShape(f,rimColor,x,y,x+length*.53,y-width*.36,x+length*.83,y-width*.81,x+length,y+3,
                x+length*.82,y+width*.79,x+length*.46,y+width*.49);
        }else BPBezierBody(f,rimColor,x,x+length,y,width,length*.28,length*.63,bend-5);
        if(f.Mono)return;
        BPRing(f,x+4,y-.6,1.8);
        BPStem(new double[]{x+7,y-1,x+length*.31,y-width*.43,x+length*.72,y-width*.48,x+length-3,y+bend*.8},0xfaf0d0,1.5);
        switch(scheme%5){
            case 0:
                BPStem(new double[]{x+8,y,x+length*.35,y+width*.45,x+length*.71,y+width*.68,x+length-4,y+bend},f.Mark,2.4);
                break;
            case 1:
                for(int j=0;j<3+f.N(37,4);j++){
                    double a=x+8+j*(length-13)/6;
                    BPOval(a,y+Math.Sin(j*1.35)*width*.28,4.7,3.8,BPMix(f.Body,rimColor,.25));
                    BPOval(a-.7,y-.6+Math.Sin(j*1.35)*width*.28,1.7,1.4,0xffedd4);
                }break;
            case 2:
                for(int j=0;j<3;j++)
                    BPLine(x+9+j*(length-11)/4,y-width*.31,x+5+j*(length-11)/4,y+width*.39,f.Body,2.3);
                break;
            case 3:
                BPOval(x+length*.72,y+bend*.39,8,7.1,f.Mark);
                BPOval(x+length*.72,y+bend*.39,4.3,4.2,0x302725);
                BPLine(x+8,y+1,x+length*.59,y+bend*.4,f.Body,2.2);break;
            default:
                for(int j=0;j<7;j++){
                    double a=x+7+j*(length-10)/8;
                    BPLine(a,y-.8,a+2,y+2.6,BPMix(rimColor,0x3b3426,.47),1.1);
                }break;
        }
        if(!second&&(scheme==3||scheme==9))
            BPLine(x+length*.46,y+width*.36,x+length*.76,y+width*.37,0xf1db9f,1);
    }
    void BPSpinner(BaitForm f){
        int scheme=f.Id%10;
        double l=48+f.V(1)*14,blade=(scheme==0?35:scheme==1?21:28)+f.V(2)*19;
        double bulge=8+f.V(3)*10,by=-10-f.V(4)*10,bx=-l*.77+f.V(5)*17;
        BPLine(-l,1,l,1,f.Metal,1.6);
        BPRing(f,-l-3,1,3.8);
        BPLine(bx,1,bx+4,by,f.Metal,1.2);
        int silver=scheme==1||scheme==6?BPMix(f.Metal,0xd1e8e4,.68):
                   scheme==3||scheme==9?BPMix(f.Body,0xe9a44f,.49):f.Metal;
        BPBlade(f,scheme,bx,by,blade,bulge,silver,false);
        if(scheme==4||scheme==8||scheme==9){
            double x=bx+blade*.60,y=by*.76+(scheme==9?-6:2);
            BPLine(x,0,x+3,y,f.Metal,1.3);
            BPBlade(f,(scheme+2)%10,x,y,blade*(.50+f.V(12)*.45),bulge*.72,BPMix(f.Mark,0xf3ce96,.39),true);
        }
        int count=1+f.N(13,5);
        double start=-l*.34+f.V(14)*l*.26;
        for(int j=0;j<count;j++){
            double x=start+j*(.27*l/count),r=2.7+j*.34+f.V(15+j)*2.1;
            BPOval(x,1,2*r,1.72*r,j%2==0?f.Body:f.Mark);
            if(!f.Mono)BPOval(x-1,-1.3,r*.6,r*.41,0xffead5,192);
        }
        double weight=l*(.11+f.V(24)*.29), bodyWidth=7+f.V(25)*6;
        if(scheme%4==0){
            BPShape(f,f.Body,weight-3,1,weight+7,-bodyWidth*.56,l-8,-bodyWidth*.53,l-3,1,l-10,bodyWidth*.48,weight+5,bodyWidth*.51);
        }else if(scheme%4==1){
            BPBezierBody(f,f.Body,weight,l-3,1,bodyWidth,11,7,0);
        }else{
            int rings=2+f.N(28,4);
            for(int j=0;j<rings;j++){
                double x=weight+j*(l-weight-4)/rings;
                BPOval(x,1,9+f.V(30+j)*6,bodyWidth*(1.15-.04*j),j%2==1?f.Body:f.Metal);
            }
        }
        if(!f.Mono)for(int j=0;j<3+f.N(26,4);j++){
            double x=weight+5+j*(l-weight-8)/6;
            BPLine(x,-bodyWidth*.38,x+1,bodyWidth*.41,j%2==0?f.Mark:0xcbac78,1.2);
        }
        BPRing(f,l+4,3,3.7);
        BPHook(f,l+6,6,14+f.V(27)*8,scheme!=6);
        if(scheme==1||scheme==3||scheme==5||scheme==8){
            int threads=4+f.N(35,7);
            for(int j=0;j<threads;j++){
                double plume=5+f.V(40+j)*13, fan=(j-threads*.5)*2.0;
                BPStem(new double[]{l-3,2,l+3,2+fan*.32,l+plume*.72,9+fan*.62,l+plume,12+fan},j%3==0?f.Body:f.Mark,1.35);
            }
        }
    }
    void BPSpoon(BaitForm f,bool winter){
        double l=(winter?35:43)+f.V(1)*16,z=(winter?9:13)+f.V(2)*13,b=(f.V(3)-.47)*15;
        if(winter&&f.N(4,3)==0){
            BPShape(f,f.Metal,-l,b,-l*.66,-z*.35,-l*.27,-z*.42,l*.57,-z*.80,l,b+1,
                l*.69,z*.46,-l*.33,z*.72,-l*.72,z*.43);
        }else BPBezierBody(f,f.Metal,-l,l,0,z,9+l*f.V(4)*.64,l*(.4+f.V(5)*.49),b);
        if(!f.Mono){
            BPStem(new double[]{-l+8,-2,-l*.23,-z*.44,l*.31,-z*.50,l-5,b-.5},0xf3edcb,1.5);
            BPStem(new double[]{-l+9,1,-l*.18,z*.64,l*.36,z*.72,l-7,b+2},f.Body,1.8);
            for(int j=0;j<4+f.N(12,8);j++){
                double x=-l*.68+j*l*.117,y=(f.V(20+j)-.47)*z*.7;
                if(f.N(7,3)==1)BPLine(x-3,y-2,x+1,y+4,f.Mark,1.7);
                else BPOval(x,y,2.7+f.V(40+j)*3.2,2.2+f.V(50+j)*2.9,f.Mark,201);
            }
        }
        BPRing(f,-l-2,0,3.4);BPRing(f,l+2,b+1,3.9);
        BPHook(f,l+6,b+4,13+f.V(13)*12,!winter||f.N(14,3)!=0);
    }
    void BPPlug(BaitForm f,int style){
        double l=44+f.V(1)*15,width=(style==1?23:style==2?14:11)+f.V(2)*13,tail=(f.V(3)-.5)*12;
        double nose=style==2?-l+6:-l;
        using(var p=new GraphicsPath()){
            p.AddBezier(BPPoint(nose,2),BPPoint(-l*.89,-width*.88),BPPoint(-l*.20,-width*1.14),BPPoint(l*.42,-width*.56));
            p.AddBezier(BPPoint(l*.42,-width*.56),BPPoint(l*.69,-width*.47),BPPoint(l*.92,tail-2),BPPoint(l,tail));
            p.AddBezier(BPPoint(l,tail),BPPoint(l*.63,width*.69),BPPoint(-l*.75,width*.87),BPPoint(nose,2));
            p.CloseFigure();BPGem(p,f.Body,f);
        }
        if(style==0){
            double lip=9+f.V(4)*22,drop=6+f.V(5)*16;
            BPShape(f,f.Mono?f.Body:0x95afb8,-l+15,4,-l+2,5,-l-lip*.55,drop,-l-lip*.38,drop+4,-l+2,drop+4,-l+19,9);
            BPRing(f,-l-lip*.44,drop-1,2.6);
        }else if(style==1)BPRing(f,-l*.22+f.V(4)*l*.54,-width*.86,3.2);
        else{
            BPOval(nose+1,2,9,22,f.Mark);
            if(!f.Mono)BPOval(nose-1,2,5,16,0x5c3231);
            BPRing(f,nose-6,1,2.9);
        }
        if(!f.Mono){
            BPStem(new double[]{-l*.73,-width*.13,-l*.23,width*.51,l*.33,width*.22,l*.87,tail-1},f.Mark,2.3);
            int bars=3+f.N(8,6);
            for(int j=0;j<bars;j++){
                double x=-l*.40+j*l*1.05/bars;
                if(f.N(9,3)==0)BPOval(x,(f.V(25+j)-.48)*width*.59,5+f.V(20+j)*5,3.3,f.Mark,184);
                else BPLine(x,-width*.49,x+4,width*.11,f.Mark,2.1);
            }
            if(f.N(10,4)==2)BPLine(l*.40,-width*.47,l*.36,width*.30,0x283237,2);
        }
        BPEye(f,-l*.71,-width*.2,7+f.V(12)*3);
        double hx=-l*.13+f.V(16)*l*.33;
        BPRing(f,hx,width*.51+2,2.6);BPHook(f,hx,width*.52+5,14+f.V(13)*9,true);
        BPRing(f,l,tail+2,3.4);BPHook(f,l+2,tail+5,12+f.V(15)*10,true);
        if(style==2||f.N(17,5)==1)for(int j=0;j<5;j++)
            BPStem(new double[]{l,tail,l+5,tail-4+j,l+12,tail+j*2,l+13+f.V(30+j)*9,tail+8+j*2},f.Mark,1.45);
    }

    void BPSoft(BaitForm f,string name){
        double head=-52+f.V(1)*7,tail=17+f.V(2)*13,r=6+f.V(3)*10;
        int kind=name.Contains("рак")||name.Contains("клеш")?3:name.Contains("твистер")?1:
            name.Contains("слаг")||name.Contains("черв")?2:name.Contains("виброхвост")?0:f.N(4,4);
        BPOval(head,0,13+f.V(5)*9,12+f.V(6)*8,f.Metal);
        BPRing(f,head-3,-8,3.8);
        BPBezierBody(f,f.Body,head+3,tail,0,r,13,16,-f.V(7)*6);
        BPStem(new double[]{head+3,-2,head+15,-7,tail*.45,-18,tail*.73,-9},f.Metal,2.1);
        BPLine(tail*.73,-9,tail*.54,-11,f.Metal,2);
        if(!f.Mono)for(int j=0;j<5+f.N(8,5);j++){
            double x=head+12+j*(tail-head-17)/10;
            BPLine(x,-r*.63,x+2,r*.46,BPMix(f.Body,0x1d1b2b,.31),1.25);
        }
        if(kind==0){
            double x=40+f.V(9)*16,b=-10+f.V(10)*13;
            BPShape(f,f.Body,tail-8,-4,x-2,b-2,x+4,b-11,x+10,b-8,x+13,b+8,x+5,b+11,x+1,b+3,tail-7,1);
        }else if(kind==1){
            double x=42+f.V(9)*12,b=9+f.V(10)*12;
            using(var p=new GraphicsPath()){
                p.AddBezier(BPPoint(tail-7,-3),BPPoint(x-4,-23),BPPoint(x+26,5),BPPoint(x+13,b+3));
                p.AddBezier(BPPoint(x+13,b+3),BPPoint(x+2,b+21),BPPoint(x-15,b+14),BPPoint(x-23,b+6));
                p.AddBezier(BPPoint(x-23,b+6),BPPoint(x-6,b+12),BPPoint(x+3,b+6),BPPoint(x+3,b-4));
                p.AddBezier(BPPoint(x+3,b-4),BPPoint(x-1,b-13),BPPoint(tail-4,9),BPPoint(tail-7,-3));
                p.CloseFigure();BPGem(p,f.Mark,f);
            }
        }else if(kind==2){
            double a=13+f.V(9)*14;
            BPBezierBody(f,f.Mark,tail-12,56+f.V(10)*12,-2,r*.63,16,19,a*.4);
            if(f.N(11,2)==1)BPBezierBody(f,f.Body,tail-4,56+f.V(12)*10,1,r*.48,15,12,-a*.52);
        }else{
            for(int j=0;j<3+f.N(9,3);j++)for(int side=-1;side<=1;side+=2){
                double x=head+18+j*8,dy=side*(8+f.V(19+j)*9);
                BPStem(new double[]{x,side*3,x+3,dy,x+6,dy,x+13,dy*1.24},f.Body,2.6);
            }
            for(int side=-1;side<=1;side+=2){
                double x=50+f.V(10+side)*15,y=side*(11+f.V(12)*7);
                BPStem(new double[]{tail-6,side*2,tail+6,side*5,x-6,y,x,y},f.Body,5.1);
                BPShape(f,f.Mark,x-4,y,x+1,y-6,x+12,y-8,x+8,y-2,x+13,y+1,x+7,y+6,x+1,y+4);
            }
        }
    }
    void BPBalancer(BaitForm f){
        double l=43+f.V(1)*12,r=11+f.V(2)*13,fin=8+f.V(3)*11,angle=(f.V(4)-.43)*7;
        BPBezierBody(f,f.Body,-l,l,0,r,12,24,angle);
        BPShape(f,f.Mark,l*.66,angle,l+7,angle-fin*.71,l+19,angle-fin,l+14,angle-fin*.31,
            l+21,angle+fin*.64,l+11,angle+fin*.48,l*.76,angle+3);
        if(!f.Mono){
            BPStem(new double[]{-l+7,-r*.21,-l*.44,r*.41,l*.39,r*.42,l-1,angle},f.Mark,2.6);
            for(int j=0;j<3+f.N(6,7);j++)BPLine(-l*.50+j*8,-r*.46,-l*.42+j*8,r*.13,f.Mark,1.8);
        }
        BPEye(f,-l*.72,-r*.18,7.3);
        BPRing(f,-4+f.V(7)*18,-r*.71,3.6);
        BPStem(new double[]{-l+1,0,-l-14,4,-l-12,-11,-l-6,-10},f.Metal,1.7);
        BPStem(new double[]{l-5,angle,l+11,angle+7,l+14,angle-5,l+8,angle-6},f.Metal,1.6);
        double h=-13+f.V(8)*25;
        BPRing(f,h,r*.53+1,2.4);BPHook(f,h,r*.53+4,11+f.V(9)*12,true);
    }
    void BPPilker(BaitForm f){
        double l=52+f.V(1)*11,r=9+f.V(2)*11,p=-24+f.V(3)*39,off=(f.V(4)-.5)*15;
        if(f.N(5,3)==1)BPBezierBody(f,f.Metal,-l,l,0,r,26+f.V(6)*17,31,off);
        else BPShape(f,f.Metal,-l,0,-l+14,-r*.68,p,-r,l-14,off-r*.57,l,off,l-12,off+r*.55,p+13,r*.80,-l+10,r*.36);
        if(!f.Mono){
            BPShape(f,f.Body,-l+6,0,p,-r*.65,l-9,off-1,p+7,r*.12);
            BPLine(-l+12,1,l-10,off+2,0xf5ebca,1.3);
            int count=5+f.N(6,9);
            for(int j=0;j<count;j++){
                double x=-l*.63+j*l*1.35/count,dy=(f.V(11+j)-.5)*r*.4;
                BPLine(x,-3+dy,x+4,3+dy,f.Mark,1.45);
            }
            BPEye(f,-l+15,-2,5.5);
        }
        BPRing(f,-l-3,0,3.4);BPRing(f,l+4,off+2,4.0);
        if(f.N(7,3)==0)BPHook(f,l+6,off+6,16+f.V(8)*8,true);
        else{
            BPStem(new double[]{l+4,off+3,l+12,off+12,l+4,off+11,l-5,off+16},f.Mark,2.1);
            BPHook(f,l-5,off+16,12+f.V(8)*8,false);
        }
    }
    void BPJig(BaitForm f){
        double l=17+f.V(1)*12,r=11+f.V(2)*10;
        switch(f.N(3,5)){
            case 0:
                BPBezierBody(f,f.Body,-l,l,0,r,8+r,11+f.V(4)*9,2);break;
            case 1:
                BPOval(-11,0,26+f.V(4)*8,25,f.Body);
                BPOval(4,1,16,17+f.V(5)*8,f.Mark);BPOval(15,4,11,13,f.Body);break;
            case 2:
                BPShape(f,f.Body,-l,-2,-l*.57,-r,l*.21,-r*.62,l,0,l*.22,r*.73,-l*.76,r*.58);break;
            case 3:
                BPBezierBody(f,f.Metal,-l,l,0,r*.78,15,9,-3);
                BPShape(f,f.Mark,-l,2,-l-9,7,-l+4,11,1,7);break;
            default:
                BPOval(-3,0,37+f.V(4)*9,r*1.49,f.Body);
                BPBezierBody(f,f.Metal,-8,l,3,r*.53,12,10,3);break;
        }
        if(!f.Mono){
            BPOval(-l*.46,-r*.19,6,3,0xffffff,156);
            BPOval(-l*.24,-r*.02,4,4,f.Mark);
            BPLine(-l*.29,r*.21,l*.44,r*.21,f.Mark,1.1);
        }
        BPRing(f,-l*.35+f.V(6)*l*.65,-r*.67,3.1);
        BPStem(new double[]{l-4,0,l+21,-1,l+34,16,l+10,23+f.V(7)*5},f.Metal,3.1);
        BPStem(new double[]{l+10,23+f.V(7)*5,l+2,25,l+1,20,l+7,13+f.V(8)*5},f.Metal,2.7);
    }
    void BPFly(BaitForm f){
        double a=18+f.V(1)*18,b=12+f.V(2)*23,t=16+f.V(3)*13;
        BPLine(-38,5,39,5,f.Metal,2);
        BPRing(f,-42,5,3.5);
        BPBezierBody(f,f.Body,-31,32,5,9+f.V(4)*7,16,14,2);
        int n=9+f.N(6,8);
        for(int j=0;j<n;j++){
            double x=-27+j*34.0/n,d=(j%3-1)*.54,u=(j%2==0?1:-1);
            BPStem(new double[]{x,5,x+t*.12,5+u*a*.37,x+t*.63,5+u*a*.85,x+t+f.V(18+j)*8,5+u*(a+d*b)},
                (j%3==0)?f.Body:f.Mark,1+f.V(38+j)*1.5);
        }
        if(f.N(7,3)!=1){
            BPShape(f,f.Mark,-9,1,12,-b,32,-b*.71,23,-6,9,4);
            BPShape(f,f.Body,-10,5,18,b*.65,32,b*.57,21,9,7,5);
        }
        for(int j=0;j<4+f.N(9,4);j++)
            BPStem(new double[]{20,6,29,3+j*.9,42,5+j*.75,47+f.V(50+j)*17,8+j*1.6},f.Mark,1.2);
        BPHook(f,33,7,20+f.V(10)*9);
    }
    void BPWireLure(BaitForm f){
        double a=22+f.V(1)*15,tip=29+f.V(2)*18,l=-52+f.V(3)*9;
        BPLine(l,-2,tip,-a,f.Metal,2.1);
        BPLine(l,-2,4,10,f.Metal,2.3);
        BPRing(f,l-3,-2,3.5);
        BPRing(f,tip+2,-a,3.5);
        BPBezierBody(f,f.Metal,tip-6,tip+22,-a,9+f.V(4)*6,12,11,2);
        if(f.N(5,3)!=0)BPBezierBody(f,f.Metal,tip-30,tip-4,-a+5,7+f.V(6)*6,8,7,-1);
        BPBezierBody(f,f.Body,-6,26,10,10+f.V(7)*6,10,12,3);
        BPEye(f,2,7,6);
        int rows=8+f.N(8,10);
        for(int j=0;j<rows;j++){
            double delta=(j-rows*.5)*2.65,x=54+f.V(22+j)*13;
            BPStem(new double[]{15,11,34,11+delta*.14,x-9,15+delta*.59,x,15+delta},j%3==0?f.Body:f.Mark,1.9);
        }
        BPStem(new double[]{19,11,46,19,66,21,59,3},f.Metal,2.7);
        BPLine(59,3,57,9,f.Metal,2.0);
    }

    void BPFishBait(BaitForm f){
        double l=45+f.V(1)*11,r=11+f.V(2)*13,tail=r*(.6+f.V(3)*.52),y=(f.V(4)-.5)*15;
        BPShape(f,f.Mark,l*.69,y-2,l+13,y-tail,l+22,y-tail*.45,l+15,y+1,l+21,y+tail*.78,l+11,y+tail,l*.68,y+3);
        BPShape(f,BPMix(f.Body,f.Mark,.44),-l*.13,-r*.52,0,-r*1.14,l*.36,-r*.78,l*.48,-r*.39);
        BPBezierBody(f,BPMix(f.Body,0x93abab,.56),-l,l,0,r,13,l*.61,y);
        BPShape(f,f.Mark,-l*.25,r*.35,-l*.03,r*.80,l*.27,r*.73,l*.13,r*.30);
        if(!f.Mono){
            BPStem(new double[]{-l*.55,4,-l*.19,9,l*.28,9,l*.83,y+2},0xe2dfb6,1);
            for(int j=0;j<12;j++){
                double x=-l*.53+j*l*.101,dy=(f.V(19+j)-.25)*r*.69;
                BPOval(x,dy,2.1+f.V(36+j)*3.1,1.8,f.Mark,152);
            }
            BPStem(new double[]{-l*.53,-r*.28,-l*.37,-1,-l*.59,r*.22,-l*.56,r*.38},0x495d5d,1.35);
        }
        BPEye(f,-l*.76,-r*.13,7.2);
    }
    void BPWorm(BaitForm f){
        double span=43+f.V(1)*20,curl=9+f.V(2)*24,tail=(f.V(3)-.57)*33,tilt=(f.V(4)-.45)*24;
        int n=18+f.N(5,14);
        double prevX=0,prevY=0;
        for(int j=0;j<=n;j++){
            double t=j/(double)n;
            double x=(2*t-1)*span+Math.Sin(t*4.9+f.V(6)*2)*7;
            double y=Math.Sin(t*(4.8+f.V(7)*6.8)+f.V(8)*3.1)*curl*(.43+.58*t)+tilt*t+tail*(1-t);
            double thick=1.4+(4.2+f.V(9)*5.5)*Math.Pow(Math.Sin(Math.PI*t),.47);
            if(j>0)BPLine(prevX,prevY,x,y,BPMix(f.Body,0x72332b,.50),thick*1.9);
            BPOval(x,y,thick*2.15,thick*1.67,j%2==0?BPMix(f.Body,0xa75239,.49):BPMix(f.Mark,0x8e5446,.67));
            if(!f.Mono&&j>0&&j<n)BPOval(x-1,y-thick*.24,thick*.58,thick*.37,0xf5c4a4,146);
            prevX=x;prevY=y;
        }
    }
    void BPLarva(BaitForm f,string name){
        int n=9+f.N(1,8);
        double l=35+f.V(2)*16,h=10+f.V(3)*8,arch=11+f.V(4)*23;
        bool blood=name.Contains("мотыл"),caddis=name.Contains("ручейн")||name.Contains("мучной");
        if(blood)h*=.61;
        int coat=blood?0xa6373b:caddis?BPMix(f.Body,0x877449,.66):BPMix(f.Body,0xe7d0ac,.69);
        PointF head=BPPoint(0,0);
        for(int i=0;i<n;i++){
            double t=i/(double)(n-1),x=(t-.5)*2*l,y=Math.Sin((t+f.V(5)*.24)*Math.PI*1.43)*arch-arch*.49;
            double a=h*(.41+.56*Math.Sin(t*Math.PI*.85));
            BPOval(x,y,14+5*f.V(20+i),a*1.38,BPMix(coat,0x231e21,.25));
            BPOval(x,y-1,12+5*f.V(20+i),a*1.20,coat);
            if(!f.Mono)BPOval(x-1,y-a*.18,5.1,a*.32,BPMix(coat,0xffedc9,.58),200);
            if(caddis&&i>=n-5&&i%2==0){
                BPLine(x,y+a*.4,x-5,y+a*.77,f.Mark,1.8);BPLine(x-5,y+a*.77,x-2,y+a*.98,f.Mark,1.8);
            }
            head=BPPoint(x,y);
        }
        BPOval(head.X+4,head.Y+1,h*.64,h*.62,BPMix(coat,0x282024,.63));
        if(caddis||f.N(8,3)==1){
            BPLine(head.X+3,head.Y,head.X+12,head.Y-4,coat,1.5);
            BPLine(head.X+5,head.Y+3,head.X+13,head.Y+5,coat,1.5);
        }
    }
    void BPInsect(BaitForm f,string name){
        int kind=name.Contains("жук")?0:name.Contains("кузнеч")?1:name.Contains("стрекоз")?2:name.Contains("подён")?3:f.N(1,4);
        double l=34+f.V(2)*12,r=(kind==0?14:7)+f.V(3)*7,k=12+f.V(4)*9;
        if(kind>=2){
            for(int side=-1;side<=1;side+=2){
                BPShape(f,BPMix(f.Mark,0xbcdfd9,.61),-l*.22,side*3,-l*.14,side*(15+k*.55),l*.4,side*(22+k*.47),
                    l*.59,side*(16+k*.41),l*.19,side*10,-l*.06,side*5);
                BPShape(f,BPMix(f.Body,0xc0d9c5,.62),-l*.33,side*2,-l*.46,side*(9+k*.41),-l*.17,side*(18+k*.48),
                    l*.28,side*(22+k*.53),l*.47,side*(16+k*.42),l*.11,side*8);
            }
        }
        for(int j=0;j<3;j++)for(int side=-1;side<=1;side+=2){
            double x=-l*.62+j*l*.32,leg=(kind==1&&j==2?25:10)+f.V(10+j)*10;
            BPStem(new double[]{x,side*2,x+7,side*8,x-7+f.V(20+j)*14,side*leg,x+(kind==1?21:8),side*(leg+2)},f.Mark,2.1);
        }
        BPBezierBody(f,BPMix(f.Body,0x635240,.28),-l*.75,l,0,r,15,l*.52,1);
        BPOval(-l*.80,-1,18+f.V(6)*7,r*.83,f.Body);
        if(kind==0||kind==1){
            BPBezierBody(f,f.Mark,-l*.46,l*.9,0,r*.73,16,14,-1.7);
            if(!f.Mono)BPLine(-l*.16,-2,l*.88,-1,0x3c3825,1.25);
        }else if(!f.Mono){
            for(int j=0;j<6;j++)BPLine(-l*.10+j*l*.15,-r*.37,-l*.11+j*l*.15,r*.34,f.Mark,1.2);
        }
        int tails=kind>=2?2+f.N(9,2):0;
        for(int j=0;j<tails;j++)
            BPStem(new double[]{l-5,0,l+3,j*2.9,l+13,6-j*4,l+19+f.V(28+j)*8,8-j*7},f.Mark,1.3);
        BPStem(new double[]{-l*.83,-4,-l*.95,-8,-l-14,-12,-l-17-f.V(8)*7,-19},f.Mark,1.9);
        BPStem(new double[]{-l*.88,4,-l*.95,7,-l-13,11,-l-19-f.V(9)*7,15},f.Mark,1.8);
    }
    void BPPlant(BaitForm f,string name){
        bool corn=name.Contains("кукур"),pea=name.Contains("горох"),bread=name.Contains("хлеб")||name.Contains("тест")||name.Contains("ман");
        int count=(bread?2:4)+f.N(1,bread?4:6);
        for(int j=0;j<count;j++){
            double a=j*2.399963+f.V(2)*3,b=5+4.0*j,x=Math.Cos(a)*b*1.4,y=Math.Sin(a)*b*.73;
            double r=(bread?13:8)+f.V(10+j)*7;
            int color=bread?BPMix(f.Body,0xdac095,.75):pea?BPMix(f.Body,0x899850,.71):BPMix(f.Body,0xddb05e,.53);
            if(bread){
                BPShape(f,color,x-r,y-r*.4,x-r*.54,y-r,x+r*.23,y-r*.84,x+r,y-r*.32,
                    x+r*.67,y+r*.62,x+r*.13,y+r,x-r*.59,y+r*.53);
                if(!f.Mono)for(int m=0;m<4;m++)BPOval(x+(f.V(23+j+m)-.52)*r,y+(f.V(42+j+m)-.60)*r,3.8,2.7,f.Mark,123);
            }else if(corn){
                BPShape(f,color,x-r*.75,y-r*.4,x-r*.39,y-r*.89,x+r*.62,y-r*.76,x+r*.91,y-r*.17,
                    x+r*.66,y+r*.58,x-r*.41,y+r*.78);
                if(!f.Mono)BPOval(x-r*.11,y-r*.39,r*.88,r*.34,0xffe6a1);
            }else if(pea){
                BPOval(x,y,r*1.53,r*1.19,color);
                if(!f.Mono)BPOval(x-r*.26,y-r*.12,r*.51,r*.21,0xc0c281);
            }else {
                BPBezierBody(f,color,x-r,x+r,y,r*.79,r*.55,r*.57,f.V(61+j)*4);
                if(!f.Mono)BPLine(x-r*.42,y+1,x+r*.46,y-.3,0xddc994,1.2);
            }
        }
    }
    void BPMarine(BaitForm f,string name){
        if(name.Contains("кревет")||name.Contains("крыл")){
            double l=25+f.V(2)*12,h=10+f.V(3)*8,stretch=9+f.V(1)*17;
            int count=7+f.N(4,4);
            for(int j=0;j<count;j++){
                double t=j/(double)(count-1),a=-2.6+t*(3.25+f.V(5)*.55),x=Math.Cos(a)*l+2,y=Math.Sin(a)*stretch+8;
                double r=h*(.58+.58*(1-t));
                BPOval(x,y,1.69*r,1.24*r,BPMix(f.Body,0xd28a69,.48));
                if(!f.Mono)BPOval(x-2,y-2,r*.81,r*.57,0xffc7a6,155);
                if(j<count-2)BPStem(new double[]{x,y+1,x-5,y+5,x-7,y+11,x-13,y+12},f.Mark,1.6);
                if(j==0){
                    BPEye(f,x-4,y-2,4.4);
                    BPStem(new double[]{x-2,y-2,x-14,y-10,x-22,y-9,x-39,y+3},f.Mark,1.2);
                    BPStem(new double[]{x-5,y,x-17,y-5,x-22,y+4,x-35,y+9},f.Mark,1.2);
                }
                if(j==count-1)BPShape(f,f.Mark,x-4,y-2,x+13,y-8,x+13,y-3,x+21,y+3,x+16,y+7,x+7,y+5);
            }
        }else{
            int count=2+f.N(1,3);
            double l=30+f.V(2)*25;
            for(int j=0;j<count;j++){
                double y=-21+j*(31.0/count)+f.V(12+j)*6,b=7+f.V(20+j)*14;
                int color=name.Contains("кальмар")?BPMix(f.Body,0xf3dbba,.62):BPMix(f.Metal,0xb7bd9a,.31);
                BPShape(f,color,-l+j*6,y+5,-l*.61,y-5,l*.61-j*4,y-b*.37,l-j*2,y+2,l*.74,y+b,l*.12,y+b*.68,-l*.77,y+b*.58);
                if(!f.Mono){
                    for(int k=0;k<6;k++)BPOval(-l*.57+k*l*.19,y+2.7,b*.31,b*.24,f.Mark,138);
                    BPLine(-l*.7,y+b*.44,l*.66,y+b*.48,0xf0d6b3,1.1);
                }
            }
        }
    }
    // These are legacy shop slots (not entries in the new bait aisle).
    // Physical model identity is keyed by slot+model id, never by swatch.
    void IceTacklePortrait(int slot,int id,int x,int y,int w,int h){
        IceTacklePortrait(slot,id,x,y,w,h,false);
    }
    void IceTacklePortrait(int slot,int id,int x,int y,int w,int h,bool silhouette){
        if((slot!=9&&slot!=10)||id<0||id>=ShopLimit(slot)||w<8||h<8)return;
        GraphicsState saved=g.Save();
        try{
            g.SetClip(new Rectangle(x,y,w,h),CombineMode.Intersect);
            g.TranslateTransform(x+w*.5f,y+h*.49f);
            float k=Math.Min(w/155f,h/(slot==9?99f:130f));
            int identity=1200+160*slot+id;
            double mass=LureWeight(slot,id);
            k*=(float)(.86+.105*Math.Min(1.7,Math.Sqrt(mass/13)));
            g.ScaleTransform(k,k);
            g.RotateTransform(slot==9?-8+(float)BaitRoll(identity,5)*11:-52+(float)BaitRoll(identity,5)*13);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            int[] sides={0x8eaaa8,0x806668,0x469161,0xb38b49,0x536c9f,0xb27549,0x8e4764,0x40a3a2,0xa0ae70,0xc96a42};
            int[] backs={0xd19a48,0xb9706b,0x7d9c65,0xa1b6c1,0xc48073,0x9e7756,0xc58451,0xb49f5b,0x876fac,0x80a67d};
            int metal=id%5==0?0xcad3d6:id%5==1?0xcc9778:id%5==2?0xb7b490:id%5==3?0xbaccc8:0xaeb4cf;
            int body=sides[id%sides.Length],mark=backs[(id/3+id*3+slot)%backs.Length];
            if(id>=sides.Length)body=BPMix(body,backs[(id+slot)%backs.Length],.32);
            var f=new BaitForm(identity,mass,silhouette?0xc8c8c8:body,silhouette?0xc8c8c8:mark,silhouette?0xc8c8c8:metal,silhouette);
            if(!silhouette)BPOval(0,39,113,8,0x172630,57);
            if(slot==9)BPLegacyBalance(f,id);else BPLegacyIceSpoon(f,id);
        }finally{g.Restore(saved);}
    }
    void BPLegacyBalance(BaitForm f,int id){
        int kind=id%6;
        double l=40+f.V(1)*14+(kind==1?5:0),r=13+f.V(2)*13+(kind==2?6:0);
        double tail=(f.V(3)-.44)*13,q=10+f.V(4)*10;
        if(kind==5)
            BPShape(f,f.Body,-l,2,-l*.66,-r*.51,l*.21,-r*.74,l,tail,l*.31,r*.40,-l*.72,r*.44);
        else BPBezierBody(f,f.Body,-l,l,1,r,kind==0?8:17+f.V(6)*14,kind==1?39:l*.45,tail);
        switch(kind){
            case 0:
                BPShape(f,f.Mark,l*.69,tail,l+4,tail-q*.68,l+18,tail-q*.96,l+14,tail-2,l+19,tail+q*.53,l+2,tail+q*.39);
                break;
            case 1:
                BPShape(f,f.Mark,l*.68,tail-1,l+12,tail-q*.54,l+16,tail-1,l+11,tail+q*.56,l*.73,tail+3);
                break;
            case 2:
                BPShape(f,f.Mark,l*.63,tail,l+3,tail-q*.75,l+18,tail-q*.59,l+21,tail+q*.59,l+4,tail+q*.70);
                break;
            case 3:
                BPShape(f,f.Mark,l*.69,tail,l+8,tail-q*.71,l+19,tail-q*.89,l+12,tail+q*.05,l+18,tail+q*.64,l+5,tail+q*.36);
                break;
            case 4:
                BPBezierBody(f,f.Mark,l*.66,l+22,tail,q*.83,12,17,-2);
                for(int j=0;j<4;j++)BPLine(l+2,tail,l+14+j,tail-q*.44+j*q*.27,f.Metal,.9);
                break;
            default:
                BPShape(f,f.Mark,l*.72,tail,l+8,tail-q*.5,l+19,tail-q*.6,l+15,tail,l+19,tail+q*.46,l+7,tail+3);
                break;
        }
        if(!f.Mono){
            BPStem(new double[]{-l+7,4,-l*.32,r*.50,l*.36,r*.47,l-5,tail+2},f.Metal,2.1);
            BPStem(new double[]{-l+8,-2,-l*.46,-r*.42,l*.18,-r*.50,l*.70,tail-3},0xe4dab3,1.3);
            int pattern=(id+f.N(11,3))%5;
            for(int j=0;j<4+f.N(7,6);j++){
                double x=-l*.63+j*l*.16,z=(f.V(20+j)-.57)*r*.47;
                if(pattern<=1)BPLine(x,-r*.54,x+5+f.V(30+j)*4,z+3,f.Mark,2.6);
                else if(pattern<=3)BPOval(x,z,3+f.V(31+j)*4,2+f.V(41+j)*3,f.Mark,222);
                else{
                    BPLine(x,-r*.32,x+3,z+2,f.Mark,1.15);
                    BPLine(x+2,z+2,x+7,-r*.22,f.Metal,1.0);
                }
            }
            BPEye(f,-l*.75,-r*.13,7.3+f.V(8)*3);
        }
        double eye=-l*.19+f.V(9)*l*.52;
        BPRing(f,eye,-r*.66,3.8);
        BPStem(new double[]{-l+1,2,-l-14,4,-l-12,-11,-l-7,-11},f.Metal,1.8);
        BPStem(new double[]{l-3,tail,l+13,tail+7,l+13,tail-5,l+7,tail-6},f.Metal,1.65);
        double belly=-l*.24+f.V(10)*l*.52;
        BPRing(f,belly,r*.52+2,2.8);
        BPHook(f,belly,r*.53+5,13+f.V(12)*10,true);
        if(id%4==0||id%7==5){
            BPOval(belly,r*.56+12,6.8,5.3,f.Mark);
            for(int j=0;j<4;j++)
                BPStem(new double[]{belly,r*.55+12,belly-4+j*2.7,r*.55+16,belly-7+j*3.1,r*.55+26,belly-8+j*4.4,r*.55+27+f.V(50+j)*8},f.Mark,1.45);
        }
    }
    void BPLegacyIceSpoon(BaitForm f,int id){
        int kind=id%8;
        double l=(kind==0?34:43)+f.V(1)*16,r=(kind==1?6:kind==3?15:11)+f.V(2)*9,k=(f.V(3)-.48)*17;
        switch(kind){
            case 0: BPBezierBody(f,f.Metal,-l,l,0,r,l*.60,l*.38,k);break;
            case 1: BPShape(f,f.Metal,-l,0,-l*.32,-r*.74,l*.72,-r*.42,l,k,l*.71,r*.53,-l*.31,r*.62);break;
            case 2: BPBezierBody(f,f.Metal,-l,l,0,r,l*.45,l*.82,k);break;
            case 3: BPShape(f,f.Metal,-l,0,-l*.31,-r,l*.17,-r*.83,l,k,l*.20,r*.67,-l*.48,r*.46);break;
            case 4: BPBezierBody(f,f.Metal,-l,l,0,r*.91,l*.33,l*.75,-k);break;
            case 5: BPShape(f,f.Metal,-l,0,-l*.80,-r*.40,l*.51,-r*.59,l*.88,-r*.45,l,k,
                        l*.76,r*.29,-l*.19,r*.57,-l*.67,r*.59);break;
            case 6: BPBezierBody(f,f.Metal,-l,l,0,r*.74,l*.25,l*.54,k+4);break;
            default: BPShape(f,f.Metal,-l,0,-l*.55,-r*.49,l*.36,-r*.44,l*.82,-r*.56,l,k,l*.62,r*.36,-l*.57,r*.74);break;
        }
        if(!f.Mono){
            BPStem(new double[]{-l+8,-1,-l*.27,-r*.34,l*.38,-r*.55,l-4,k-1},0xfeefcc,1.7);
            BPStem(new double[]{-l+7,2,-l*.38,r*.39,l*.21,r*.56,l-8,k+2},f.Body,2.40);
            for(int j=0;j<4+f.N(8,8);j++){
                double x=-l*.67+j*l*.14,y=(f.V(20+j)-.42)*r*.54;
                if(id%3==0)BPOval(x,y,4.2,3.6,f.Mark,210);
                else if(id%3==1)BPLine(x-3,y-2,x+1,y+3,f.Mark,1.8);
                else {
                    BPOval(x,y,3.8,3.0,BPMix(f.Metal,0xdbeadc,.45));
                    BPOval(x-.4,y+.7,2.8,1.5,BPMix(f.Metal,0x3e4650,.35));
                }
            }
        }
        BPRing(f,-l-3,0,3.9);
        if(kind%3==1)BPLine(l-4,k,l+6,k+6,f.Metal,2.1);else BPRing(f,l+3,k+2,3.6);
        BPHook(f,l+6,k+5,16+f.V(11)*13,kind!=1&&kind!=6);
        if(id%4==2||id%5==4){
            double h=8+f.V(12)*13;
            BPOval(l+6,k+10,7,5,f.Mark);
            for(int j=0;j<5;j++)
                BPStem(new double[]{l+6,k+11,l+4+j*.7,k+14,l+j*1.3,k+12+h*.58,l-4+j*3.3,k+12+h+f.V(40+j)*5},f.Mark,1.2);
        }
    }

}
