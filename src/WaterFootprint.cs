using System;
using System.Drawing;

partial class Game {
    // The survey, mouse, player, rods and holes all live in the same 1280 × 720
    // space. Shorelines, unlike the survey, belong to the panoramic artwork.
    // These are (x,y) knots on a 662 × 373 tracing of each 1672 × 941 source,
    // before the sector camera crop. No lower line means ice/water to the frame.
    sealed class WaterFootprint {
        public const int Width=1280,Height=720;
        public readonly int[] Top=new int[Width],Bottom=new int[Width];
        public readonly int Horizon=Height;
        static readonly int[][] frozen={
            new[]{0,150, 128,149, 402,147, 414,151, 538,153, 662,155},
            new[]{0,175, 101,171, 273,163, 292,155, 373,154, 419,158, 662,159},
            new[]{0,160, 96,156, 165,152, 300,152, 490,158, 662,158},
            new[]{0,235, 25,231, 66,224, 89,217, 96,198, 129,193, 179,188, 192,159, 281,157, 662,158},
            new[]{0,175, 190,174, 507,173, 622,172, 662,173},
            new[]{0,209, 42,208, 75,201, 88,199, 89,188, 107,183, 118,174, 122,155, 138,152, 139,144, 506,144, 575,150, 662,155},
            new[]{0,153, 210,152, 416,153, 662,155},
            new[]{0,160, 116,157, 235,155, 320,152, 399,151, 662,151},
            new[]{0,164, 87,162, 162,160, 330,159, 540,160, 662,162}
        };
        static readonly int[][] farBank={
            new[]{0,181, 59,176, 171,170, 375,167, 473,167, 489,171, 662,177},
            new[]{0,181, 56,171, 102,167, 203,166, 270,160, 370,157, 464,153, 531,153, 613,159, 662,161},
            new[]{0,191, 111,186, 218,182, 234,174, 253,172, 269,173, 274,182, 357,181, 466,187, 662,192},
            new[]{0,178, 91,171, 114,166, 122,147, 261,143, 449,143, 520,142, 662,148},
            new[]{0,149, 197,147, 212,146, 523,146, 601,148, 662,149},
            new[]{0,141, 70,139, 90,137, 142,140, 324,140, 456,136, 510,135, 559,138, 662,141},
            new[]{0,160, 36,153, 139,152, 264,153, 414,154, 662,158},
            new[]{0,165, 60,154, 93,151, 154,147, 160,142, 408,141, 662,141},
            new[]{0,181, 110,180, 277,177, 456,176, 662,177},
            new[]{0,150, 126,147, 186,145, 202,143, 271,142, 411,142, 451,144, 481,146, 662,149}
        };
        static readonly int[][] nearBank={
            new[]{0,215, 43,221, 78,236, 90,252, 116,261, 139,270, 147,284, 180,278, 194,286, 200,309, 228,319, 245,322, 267,341, 314,358, 335,344, 363,348, 404,368, 662,373},
            null,
            new[]{0,234, 40,262, 62,273, 100,272, 125,286, 145,325, 182,347, 228,343, 259,346, 299,364, 356,373, 662,373},
            new[]{0,238, 45,265, 85,284, 128,300, 141,322, 193,333, 211,349, 231,323, 249,325, 261,350, 340,361, 422,344, 485,363, 547,352, 624,321, 662,277},
            new[]{0,212, 27,233, 70,262, 111,287, 144,323, 173,324, 218,351, 296,373, 457,373, 515,357, 563,341, 590,337, 627,327, 662,277},
            new[]{0,289, 22,285, 47,291, 71,321, 107,316, 149,336, 188,341, 232,356, 280,373, 523,373, 556,350, 612,331, 636,325, 662,309},
            new[]{0,193, 19,199, 43,223, 59,242, 95,264, 124,279, 147,300, 161,323, 202,319, 224,339, 255,359, 294,373, 517,373, 589,353, 634,330, 662,298},
            new[]{0,236, 26,268, 70,294, 91,305, 114,319, 159,334, 185,352, 231,355, 264,341, 291,358, 346,372, 531,373, 581,348, 629,320, 662,300},
            null,
            new[]{0,240, 13,272, 53,278, 76,290, 126,298, 162,333, 185,336, 218,361, 256,373, 662,373}
        };
        static double Trace(int[] points,double x){
            int i=2;
            while(i<points.Length-2&&points[i]<x)i+=2;
            double f=(x-points[i-2])/(points[i]-points[i-2]);
            return points[i-1]+f*(points[i+1]-points[i-1]);
        }
        WaterFootprint(int water,int sector,bool ice){
            var upper=ice?frozen[water]:farBank[water];
            var lower=ice?null:nearBank[water];
            var source=HdViewCrop(new Rectangle(3,3,1672-6,941-6),new Rectangle(0,0,Width,Height),sector);
            for(int x=0;x<Width;x++){
                double sx=(source.X+(x+.5)*source.Width/Width)*662/1672;
                double first=Trace(upper,sx)*941/373;
                double last=lower==null?941:Trace(lower,sx)*941/373;
                Top[x]=(int)Math.Ceiling((first-source.Y)*Height/source.Height-.5);
                Bottom[x]=Math.Min(Height-1,(int)Math.Floor((last-source.Y)*Height/source.Height-.5));
                Horizon=Math.Min(Horizon,Top[x]);
            }
        }
        static readonly WaterFootprint[] cache=new WaterFootprint[19*WaterSectorCount];
        public static WaterFootprint For(int water,int sector,bool ice){
            ice=ice&&water<frozen.Length;
            sector=ValidTerrainSector(sector);
            int key=(water+(ice?10:0))*WaterSectorCount+sector;
            if(cache[key]==null)cache[key]=new WaterFootprint(water,sector,ice);
            return cache[key];
        }
        public bool Contains(double x,double y){
            return x>=0&&x<Width&&y>=Top[(int)x]&&y<Bottom[(int)x]+1;
        }
        public void Snap(ref double x,ref double y){
            x=Clamp(x,0,Width-1);
            y=Clamp(y,Top[(int)x],Bottom[(int)x]);
        }
    }
    WaterFootprint LakeSurface{get{return WaterFootprint.For(place,waterSector,Winter);}}
    void SnapToWater(ref double x,ref double y){LakeSurface.Snap(ref x,ref y);}
    double LandingY{get{return LakeSurface.Bottom[640]-5;}}
    bool Surveying{get{return bathymetry&&!CloseIce&&(state==Play.Ready||state==Play.Walk||state==Play.Drill||state==Play.Charge);}}
}
