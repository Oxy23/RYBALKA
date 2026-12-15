using System;

partial class Game {
    // All sectors keep the existing 1280 × 720 casting coordinates. Each row
    // starts with sector 1: a cove, a cut, a deep basin and the rocky edge.
    sealed class SectorBed {
        public readonly double Bank, Shoulder, Offshore, Bend, Axis, CutWidth, Incision, Rock;
        public readonly Basin[] Marks;
        public SectorBed(double bank,double shoulder,double offshore,double bend,double axis,double cutWidth,double incision,double rock,Basin[] marks){
            Bank=bank;Shoulder=shoulder;Offshore=offshore;Bend=bend;Axis=axis;CutWidth=cutWidth;Incision=incision;Rock=rock;Marks=marks;
        }
    }

    static Basin SectorMark(int x,int y,int width,int height,double z){return new Basin(x,y,width,height,z);}
    static SectorBed SectorCove(double bank,double offshore,double bend,params Basin[] marks){
        return new SectorBed(bank,.42,offshore,bend,0,.2,0,0,marks);
    }
    static SectorBed SectorCut(double axis,double width,double offshore,double incision,double bend,params Basin[] marks){
        return new SectorBed(.44,.55,offshore,bend,axis,width,incision,0,marks);
    }
    static SectorBed SectorPit(double bank,double offshore,double bend,params Basin[] marks){
        return new SectorBed(bank,.51,offshore,bend,0,.2,0,0,marks);
    }
    static SectorBed SectorReef(double bank,double offshore,double bend,params Basin[] marks){
        return new SectorBed(bank,.29,offshore,bend,0,.2,0,.72,marks);
    }

    // The first two marks are scour hollows or pockets. The third is a shoal.
    // Hollow/shoulder radii live in screen coordinates, not scaled depths.
    static readonly SectorBed[][] sectorBeds={
        new[]{ // Pine lake
            SectorCove(.5, 3.55, .18, SectorMark(393,426,151,52,4.7), SectorMark(933,402,151,52,3.9), SectorMark(654,488,218,58,.68)),
            SectorCut(.65, .18, 4, 2.65, -.27, SectorMark(832,425,159,46,7.8), SectorMark(295,487,141,52,5.95), SectorMark(547,456,122,40,1.37)),
            SectorPit(.29, 5.95, -.23, SectorMark(939,409,194,61,11.8), SectorMark(478,439,155,57,8.45), SectorMark(702,521,146,39,2.05)),
            SectorReef(.38, 4.9, .2, SectorMark(327,426,147,50,7.35), SectorMark(953,477,116,48,6.15), SectorMark(636,426,183,45,1.52))
        },
        new[]{ // Mill river
            SectorCove(.56, 3.42, -.22, SectorMark(828,432,202,48,4.85), SectorMark(303,479,129,56,2.95), SectorMark(593,454,131,54,.63)),
            SectorCut(.6, .16, 3.78, 3.32, .3, SectorMark(938,443,149,49,9.25), SectorMark(417,465,170,50,6.85), SectorMark(658,498,116,44,1.16)),
            SectorPit(.36, 5.82, .31, SectorMark(503,438,216,57,12.25), SectorMark(979,400,148,32,8.3), SectorMark(222,472,100,54,1.75)),
            SectorReef(.43, 4.26, -.36, SectorMark(796,460,135,55,6.95), SectorMark(282,428,137,47,5.6), SectorMark(1056,418,101,47,1.08))
        },
        new[]{ // Mountain river
            SectorCove(.58, 2.82, -.26, SectorMark(1001,442,137,51,4.25), SectorMark(538,416,147,44,3.15), SectorMark(760,530,178,38,.51)),
            SectorCut(.46, .14, 3.58, 2.86, -.38, SectorMark(305,438,136,51,7.16), SectorMark(862,503,181,43,5.8), SectorMark(617,421,111,40,1.04)),
            SectorPit(.34, 4.47, -.27, SectorMark(393,410,162,52,8.8), SectorMark(847,484,159,51,6.41), SectorMark(1032,525,118,43,1.37)),
            SectorReef(.34, 3.75, .34, SectorMark(972,458,119,48,6.05), SectorMark(552,429,142,36,5.1), SectorMark(352,506,185,51,.74))
        },
        new[]{ // Birch pond
            SectorCove(.63, 2.08, .24, SectorMark(311,405,146,44,2.93), SectorMark(944,447,156,58,2.61), SectorMark(718,509,191,46,.49)),
            SectorCut(.58, .13, 2.45, 1.3, -.25, SectorMark(691,427,165,44,4.85), SectorMark(1012,493,137,44,3.85), SectorMark(326,488,174,42,.69)),
            SectorPit(.36, 3.25, .25, SectorMark(853,414,174,55,6.45), SectorMark(384,470,160,63,4.95), SectorMark(628,502,119,47,.87)),
            SectorReef(.48, 2.92, -.23, SectorMark(443,436,161,53,4.65), SectorMark(963,422,130,41,3.83), SectorMark(739,484,152,52,.71))
        },
        new[]{ // Reservoir
            SectorCove(.5, 4.18, -.21, SectorMark(890,406,198,62,5.95), SectorMark(284,466,130,49,4.45), SectorMark(638,467,177,56,.82)),
            SectorCut(.61, .21, 5.28, 3.65, .3, SectorMark(592,454,209,59,10.4), SectorMark(981,422,146,55,8.75), SectorMark(315,509,148,43,1.52)),
            SectorPit(.27, 7.35, -.28, SectorMark(381,400,176,53,15.2), SectorMark(865,452,202,61,13.2), SectorMark(646,535,133,33,2.24)),
            SectorReef(.36, 6.02, .37, SectorMark(955,407,135,51,10.52), SectorMark(450,483,146,51,7.9), SectorMark(717,440,189,39,1.8))
        },
        new[]{ // Reed delta
            SectorCove(.65, 2.98, .2, SectorMark(408,433,206,53,4.05), SectorMark(980,419,122,43,3.68), SectorMark(672,469,165,69,.57)),
            SectorCut(.45, .17, 4.03, 2.63, -.34, SectorMark(809,477,203,44,8.35), SectorMark(297,438,145,48,6.55), SectorMark(571,409,143,41,1.13)),
            SectorPit(.38, 5.37, .31, SectorMark(988,431,151,69,11), SectorMark(438,492,163,43,7.55), SectorMark(673,478,153,51,1.55)),
            SectorReef(.52, 4.25, -.25, SectorMark(874,420,148,52,6.8), SectorMark(307,486,131,54,5.74), SectorMark(584,460,153,50,1.02))
        },
        new[]{ // City quay
            SectorCove(.4, 4.05, -.27, SectorMark(213,431,101,57,5.8), SectorMark(1040,427,116,60,4.98), SectorMark(752,506,197,41,.96)),
            SectorCut(.61, .23, 5.3, 2.78, .21, SectorMark(921,418,168,56,9.85), SectorMark(411,459,193,51,8.58), SectorMark(678,531,125,33,1.26)),
            SectorPit(.21, 6.31, -.34, SectorMark(512,407,151,56,12.5), SectorMark(945,480,172,54,10.8), SectorMark(726,526,109,38,2.16)),
            SectorReef(.32, 5.52, .4, SectorMark(333,399,141,50,8.8), SectorMark(910,447,124,44,7.1), SectorMark(590,475,195,46,1.35))
        },
        new[]{ // Steep lake
            SectorCove(.4, 4.65, .29, SectorMark(891,445,177,53,6.45), SectorMark(282,403,126,54,5.8), SectorMark(622,484,180,51,.96)),
            SectorCut(.68, .17, 6.11, 2.73, -.37, SectorMark(948,424,165,60,12.75), SectorMark(383,486,163,47,9.45), SectorMark(651,419,126,49,1.85)),
            SectorPit(.14, 8, .38, SectorMark(669,406,223,56,16.9), SectorMark(1021,472,140,51,13.28), SectorMark(335,530,162,37,2.05)),
            SectorReef(.3, 6.15, -.41, SectorMark(846,491,172,63,10.89), SectorMark(297,414,132,49,9.74), SectorMark(554,439,165,48,1.65))
        },
        new[]{ // Lena
            SectorCove(.55, 3.52, -.3, SectorMark(1004,429,142,53,5.15), SectorMark(357,453,163,47,4.36), SectorMark(676,494,176,48,.71)),
            SectorCut(.54, .21, 4.62, 3.49, .43, SectorMark(836,476,198,54,10.25), SectorMark(317,407,146,42,8.73), SectorMark(602,502,128,49,1.26)),
            SectorPit(.27, 6.62, -.42, SectorMark(435,410,183,51,13.5), SectorMark(933,463,163,55,11.55), SectorMark(682,514,137,53,1.94)),
            SectorReef(.37, 5.14, .36, SectorMark(920,423,172,55,8.73), SectorMark(470,489,133,53,7.45), SectorMark(218,473,108,52,1.15))
        },
        new[]{ // North sea
            SectorCove(.49, 5.45, .32, SectorMark(335,427,159,48,7.45), SectorMark(888,459,168,60,6.48), SectorMark(656,499,209,51,1.36)),
            SectorCut(.64, .2, 6.95, 3.55, -.39, SectorMark(969,408,174,47,13.8), SectorMark(311,493,161,54,10.65), SectorMark(612,455,139,44,2.2)),
            SectorPit(.26, 9.15, .42, SectorMark(477,414,191,63,17.6), SectorMark(907,434,194,57,15.9), SectorMark(719,540,121,41,3.7)),
            SectorReef(.39, 7.35, -.43, SectorMark(953,473,162,59,13.6), SectorMark(431,416,157,49,11.8), SectorMark(674,440,186,45,2.18))
        }
    };

    static int ValidTerrainSector(int sector){return sector>=1&&sector<=4?sector:0;}
    static double SectorEase(double x){x=Clamp(x,0,1);return x*x*(3-2*x);}

    // Water and sector are explicit so previews never switch the active trip.
    static double SectorDepthAt(int water,int sector,double x,double y){
        sector=ValidTerrainSector(sector);
        if(sector==0)return OffshoreRelief(water,sector,x,y,LegacyDepthAt(water,x,y));
        SectorBed bed=sectorBeds[water][sector-1];
        double u=(x-110)/1060,t=Clamp((574-y)/210,0,1);
        double wave=Math.Sin(u*6.28+water*.71+sector*.79);
        double bank=bed.Bank+bed.Bend*(u-.5)+.058*wave;
        if(sector==1)bank+=.12*4*u*(1-u);
        double shore=(water==9?.99:.53)+.32*t+.06*Math.Sin(u*17.2+water*.83);
        double open=.08*t+.92*SectorEase((t-bank)/bed.Shoulder);
        double d=shore+(bed.Offshore-shore)*open;
        if(bed.Incision>0){
            // A connected channel meanders from map edge to map edge.
            double thalweg=bed.Axis+.093*Math.Sin(u*7.7+water*.63)+bed.Bend*(u-.5);
            d+=bed.Incision*SectorEase(1-Math.Abs(t-thalweg)/bed.CutWidth);
        }
        if(bed.Rock>0){
            // Two different ridge scales break up the slope; their crests
            // don't change the visible waterline or block casting.
            double ridge=Math.Cos(u*21.6-t*16.5+water*.81)+.37*Math.Sin(u*44.6+t*8.4);
            d+=bed.Rock*ridge*SectorEase((t-.12)*2.8);
        }
        foreach(Basin b in bed.Marks)d+=(b.max-d)*b.Influence(x,y);
        return OffshoreRelief(water,sector,x,y,Math.Max(.46,d));
    }

    // Retain every original surveyed coordinate. Outside it, continue the
    // shelves into a meandering inshore gutter, outer reef and side pockets.
    // These are world depths, not a rescaling of the old map bitmap.
    static double OffshoreRelief(int water,int sector,double x,double y,double z){
        if(y>=366&&y<=574&&x>=109&&x<=1171)return z;
        double phase=water*1.71+sector*2.35;
        double span=sector==0?scaleDepth[water]*5:sectorBeds[water][sector-1].Offshore;
        double edge=SectorEase(Math.Max(109-x,x-1171)/109);
        if(edge>0){
            double pocket=.14*Math.Cos(y*.042+phase+x*.009)+.07*Math.Sin(y*.073+x*.016+phase);
            z+=Math.Min(span,z*1.6)*pocket*edge;
        }
        if(y>574){
            double t=(y-574)/145;
            double channel=.59+.19*Math.Sin(x*.009+phase)+.075*Math.Cos(x*.022-phase);
            double offset=(t-channel)/(.19+.06*Math.Sin(phase+x*.014));
            double width=.33+.24*Math.Cos(x*.012+phase);
            double near=.55+span*(.063+.041*Math.Sin(phase+x*.018+t*5)+width*Math.Exp(-offset*offset));
            z+=(near-z)*SectorEase(t*2.45);
        }else if(y<366){
            // Begin the blend just before the old offshore sample reaches
            // t=1. Otherwise an exact integer plateau paints a ruler-straight
            // false isoline across the whole view on e.g. Baikal's 8 m bed.
            double t=(366-y)/106;
            double crest=.59+.2*Math.Sin(x*.014+phase)+.08*Math.Cos(x*.031+phase);
            double shelf=.5+.2*Math.Cos(x*.009-phase+t*2)+.16*Math.Sin(x*.024+phase+t*4);
            z+=(.51+span*shelf-z)*SectorEase(t*(1.14+.56*crest));
        }
        return Math.Max(.46,z);
    }

    static Basin[] SectorDepthMarks(int water,int sector){
        sector=ValidTerrainSector(sector);
        return sector==0?basins[water]:sectorBeds[water][sector-1].Marks;
    }

    // A depth preview uses the same contour equation, including the surveyed
    // center of narrow pockets. This range is cached per water/sector pair.
    static readonly double[,,] sectorDepthRanges=new double[10,5,2];
    static double[] SectorDepthRange(int water,int sector){
        sector=ValidTerrainSector(sector);
        if(sectorDepthRanges[water,sector,1]<=0){
            double lo=double.MaxValue,hi=0;
            var open=WaterFootprint.For(water,sector,false);
            var winter=WaterFootprint.For(water,sector,true);
            for(int x=0;x<WaterFootprint.Width;x+=8){
                int first=Math.Min(open.Top[x],winter.Top[x]);
                int last=Math.Max(open.Bottom[x],winter.Bottom[x]);
                for(int y=first;y<=last;y+=4){
                    double z=SectorDepthAt(water,sector,x,y);
                    lo=Math.Min(lo,z);hi=Math.Max(hi,z);
                }
            }
            foreach(Basin b in SectorDepthMarks(water,sector)){
                double z=SectorDepthAt(water,sector,b.x,b.y);
                lo=Math.Min(lo,z);hi=Math.Max(hi,z);
            }
            sectorDepthRanges[water,sector,0]=lo;sectorDepthRanges[water,sector,1]=hi;
        }
        return new[]{sectorDepthRanges[water,sector,0],sectorDepthRanges[water,sector,1]};
    }
}
