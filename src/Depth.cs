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
        Habitat h=HabitatAt(x,y,b);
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
        const int W=1063,H=207;
        int[] pixelsMap=new int[W*H],last=new int[W];
        for(int y=0;y<H;y++){
            int prev=0;
            for(int x=0;x<W;x++){
                double z=LakeDepth(109+x,366+y);
                int ix=0;while(ix<bands.Length&&z>=bands[ix])ix++;
                int contour=(int)z;
                bool edge=x>0&&prev!=contour||y>0&&last[x]!=contour;
                int col=edge?0x9bf2ef:colors[ix];
                pixelsMap[y*W+x]=C(col,edge?198:210).ToArgb();
                prev=last[x]=contour;
            }
        }
        depthMap=new Bitmap(W,H,PixelFormat.Format32bppArgb);
        BitmapData data=depthMap.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
        Marshal.Copy(pixelsMap,0,data.Scan0,pixelsMap.Length);
        depthMap.UnlockBits(data);
        chartPlace=place;chartSector=ValidTerrainSector(waterSector);
    }
    void DrawMapLayer(){
        if(chartPlace!=place||chartSector!=ValidTerrainSector(waterSector))MakeMap();
        g.DrawImage(depthMap,109,366,depthMap.Width,depthMap.Height);
    }
    void ShowMap(){
        Tile(316,164,662,91,Ink,241);
        Txt("РЕЛЬЕФ ДНА    •    шаг линий 1 м",335,186,16,Light);
        Txt("G    Скрыть",908,186,15,Ice,true);
        string[] labels={"до 1,5","1,5–3","3–5","5–7","7–9","9–12","12+ м"};
        for(int i=0;i<7;i++){
            Box(334+90*i,206,90,8,colors[i]);
            Txt(labels[i],379+90*i,231,15,Light,true);
        }
        int sector=ValidTerrainSector(waterSector);
        foreach(Basin b in SectorDepthMarks(place,sector)){
            int x=(int)b.x,y=(int)b.y;
            double actual=sector==0?b.max:LakeDepth(b.x,b.y);
            Oval(x,y,9,9,Light,255,true);
            Tile(x-38,y+9,76,23,Ink,204);Txt(N(actual)+" м",x,y+20,14,Light,true);
        }
    }
}
