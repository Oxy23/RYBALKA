using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
partial class Game {
    // All coordinates are in the same 1280 × 720 reference space as casting.
    sealed class Basin{
        public readonly double x,y,width,height,max;
        public Basin(int X,int Y,int W,int H,double D){x=X;y=Y;width=W;height=H;max=D;}
        public double Influence(double x0,double y0){
            double a=(x0-x)/width,b=(y0-y)/height;
            double d=1-a*a-b*b;
            return d<=0?0:d*d*(3-2*d);
        }
    }
    static readonly Basin[][] basins={
        new[]{new Basin(816,423,170,57,8),new Basin(347,476,124,62,5.4),new Basin(568,449,118,57,1.3)},
        new[]{new Basin(456,455,174,56,8.7),new Basin(935,411,173,47,6.2),new Basin(791,506,178,38,1.2)},
        new[]{new Basin(280,421,119,50,5.6),new Basin(652,478,116,43,4.7),new Basin(896,433,158,50,.9)},
        new[]{new Basin(609,435,176,65,4.2),new Basin(958,508,111,53,2.9),new Basin(288,462,137,68,.65)},
        new[]{new Basin(760,408,208,64,8),new Basin(338,459,175,71,10.8),new Basin(981,481,153,67,1.8)},
        new[]{new Basin(943,432,138,59,8),new Basin(385,495,196,45,5.8),new Basin(583,424,117,73,1.1)},
        new[]{new Basin(532,463,175,60,8),new Basin(1024,422,125,49,7.3),new Basin(306,406,116,45,1.6)},
        new[]{new Basin(349,425,136,66,11.4),new Basin(834,470,220,72,9.7),new Basin(571,479,125,50,2.2)},
        new[]{new Basin(989,464,187,74,9),new Basin(492,427,165,68,8),new Basin(238,500,118,49,1.3)},
        new[]{new Basin(692,434,177,73,15.2),new Basin(278,472,149,58,12.4),new Basin(973,494,141,54,3.8)}
    };
    bool bathymetry;
    Bitmap depthMap;
    int chartPlace=-1,chartSector=-1;
    WaterFootprint chartSurface;
    double LakeDepth(double x,double y){return SectorDepthAt(place,waterSector,x,y);}
    static double LegacyDepthAt(int water,double x,double y){
        // Keep the landing's old landscape, including its surveyed points.
        double u=(x-110)/1060,t=Clamp((574-y)/210,0,1);
        double channel=flow[water]>0?.68+.18*Math.Sin(u*7.2+water):1.05;
        double a=(t-channel)*3;
        double d=scaleDepth[water]*(.83+3.26*t+1.6*Math.Exp(-a*a)+.39*Math.Cos(u*16+water)+.2*Math.Sin(t*13-u*10));
        if(water==9)d+=.6+1.4*t;
        foreach(Basin b in basins[water])d+=(b.max-d)*b.Influence(x,y);
        return Math.Max(.46,d);
    }
    enum Habitat {Shallow,Flat,Slope,Pit}
    Habitat HabitatAt(double x,double y,double z){
        int sector=ValidTerrainSector(waterSector);
        var b=SectorDepthMarks(place,sector);
        if(sector==0){
            if(b[0].Influence(x,y)>.68||b[1].Influence(x,y)>.68)return Habitat.Pit;
        }else if(z>=2.6){
            SectorBed bed=sectorBeds[place][sector-1];
            for(int i=0;i<2;i++)if(b[i].max>bed.Offshore+.48&&b[i].Influence(x,y)>.68)return Habitat.Pit;
        }
        if(z<1.85)return Habitat.Shallow;
        double rise=Math.Abs(LakeDepth(x-11,y)-LakeDepth(x+11,y))+Math.Abs(LakeDepth(x,y-6)-LakeDepth(x,y+6));
        return rise>(sector==0?.89:.65)?Habitat.Slope:Habitat.Flat;
    }
    string BottomName(Habitat h){return h==Habitat.Pit?"Яма":h==Habitat.Slope?"Бровка":h==Habitat.Shallow?"Отмель":"Плато";}
    double HabitatWeight(int i,double x,double y,double b,double level,ref double preferred){
        return HabitatWeight(i,HabitatAt(x,y,b),b,level,ref preferred);
    }
    double HabitatWeight(int i,Habitat h,double b,double level,ref double preferred){
        bool deep=i==3||i==6||i==9||i==12||i==96||"mwuv".IndexOf(group[i])>=0;
        bool bank="bakcr".IndexOf(group[i])>=0;
        if(h==Habitat.Pit){
            if(deep){
                preferred=Math.Max(preferred,b-.7);
                return (b-level<1.2?3.2:1.13)*(b>=5?1.2:.88);
            }
            return bank?.21:Predator(i)?.83:.64;
        }
        if(h==Habitat.Slope)return i==5||i==4||i==6||i==96?1.95:deep?1.4:.86;
        if(h==Habitat.Shallow)return bank?2.45:deep?.45:1;
        return 1;
    }
    static readonly double[] bands={1.5,3,5,7,9,12};
    static readonly int[] colors={0x70dcae,0x33bbba,0x208cb5,0x2362a6,0x2b468a,0x242f67,0x181e50};
    void MakeMap(){
        if(depthMap!=null)depthMap.Dispose();
        const int W=WaterFootprint.Width;
        var water=LakeSurface;
        int H=WaterFootprint.Height-water.Horizon;
        int[] pixelsMap=new int[W*H];
        double[] above=new double[W];
        // The contour raster remains native-sized; sample the smooth terrain
        // on a three-pixel lattice instead of evaluating all trigonometric
        // layers at about half a million pixels every time G first opens.
        const int pitch=3,columns=(W+pitch-1)/pitch+1;
        int rows=(H+pitch-1)/pitch+1;
        double[] depthSamples=new double[columns*rows];
        for(int j=0;j<rows;j++){
            int y=water.Horizon+Math.Min(j*pitch,H-1);
            for(int i=0;i<columns;i++)
                depthSamples[j*columns+i]=LakeDepth(Math.Min(W-1,i*pitch),y);
        }
        for(int y=water.Horizon;y<WaterFootprint.Height;y++){
            int localY=y-water.Horizon,sy=localY/pitch;
            int by=sy*columns,below=by+columns;
            double fy=(localY%pitch)/(double)pitch,leftDepth=0;
            for(int x=0;x<W;x++){
                if(y<water.Top[x]||y>water.Bottom[x]){leftDepth=above[x]=0;continue;}
                int sx=x/pitch;
                double u=(x%pitch)/(double)pitch,topLeft=depthSamples[by+sx],loLeft=depthSamples[below+sx];
                double top=topLeft+u*(depthSamples[by+sx+1]-topLeft);
                double lo=loLeft+u*(depthSamples[below+sx+1]-loLeft);
                double z=top+(lo-top)*fy;
                int ix=0;while(ix<bands.Length&&z>=bands[ix])ix++;
                // Antialias the metre isolines in map space. Never infer a
                // contour from a non-water neighbour at the edge of a bank.
                double dx=leftDepth>0?z-leftDepth:0,dy=above[x]>0?z-above[x]:0;
                double g2=dx*dx+dy*dy;
                double delta=Math.Abs(z-(int)(z+.5));
                double coverage=g2>2.5e-7&&delta*delta<1.277*g2?Clamp(1.13-delta/Math.Sqrt(g2),0,1):0;
                int col=colors[ix];
                if(coverage>0){
                    int r=(col>>16),green=(col>>8)&255,b=col&255;
                    col=((int)(r+(177-r)*coverage)<<16)|((int)(green+(245-green)*coverage)<<8)|(int)(b+(246-b)*coverage);
                }
                pixelsMap[(y-water.Horizon)*W+x]=col|((171+(int)(51*coverage))<<24);
                leftDepth=above[x]=z;
            }
        }
        depthMap=new Bitmap(W,H,PixelFormat.Format32bppArgb);
        BitmapData data=depthMap.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
        try{Marshal.Copy(pixelsMap,0,data.Scan0,pixelsMap.Length);}
        finally{depthMap.UnlockBits(data);}
        chartSurface=water;chartPlace=place;chartSector=ValidTerrainSector(waterSector);
    }
    void DrawMapLayer(){
        if(depthMap==null||chartSurface!=LakeSurface)MakeMap();
        g.DrawImage(depthMap,0,chartSurface.Horizon,depthMap.Width,depthMap.Height);
    }
    static readonly string[] depthBandNames={"до 1,5","1,5–3","3–5","5–7","7–9","9–12","12+ м"};
    void ShowMap(){
        // Leave the entire surface unobstructed, even in a low or narrow bay.
        const int x0=381,y0=68,width=518;
        Glass(x0,y0,width,67,13,HudGraphite,214,HudWhite,46);
        Txt("Рельеф дна   ·   шаг 1 м",x0+15,y0+16,15,Light);
        Txt("G   Скрыть",x0+width-49,y0+16,14,Ice,true);
        Hit(x0+width-99,y0,99,30,()=>bathymetry=false);
        for(int i=0;i<7;i++){
            Box(x0+14+70*i,y0+31,70,6,colors[i]);
            Txt(depthBandNames[i],x0+49+70*i,y0+50,13,Light,true);
        }
        foreach(Basin b in SectorDepthMarks(place,waterSector)){
            int x=(int)b.x,y=(int)b.y;
            if(!LakeSurface.Contains(x,y))continue;
            double actual=LakeDepth(x,y);
            Oval(x,y,10,10,Ink,138,true);
            Oval(x,y,7,7,Light,255,true);
            if((state==Play.Ready||state==Play.Charge)&&Math.Abs(ax-x)<141&&Math.Abs(ay-y-56)<31)continue;
            Glass(x-32,y+8,64,22,8,HudGraphite,203);
            Txt(N(actual)+" м",x,y+19,13,Light,true);
        }
    }
}
