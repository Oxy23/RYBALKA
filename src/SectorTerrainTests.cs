using System;
using System.Drawing;
using System.Text;

partial class Game {
    void SectorTerrainTests(StringBuilder log){
        int savedWater=place,savedSector=waterSector;
        try{
            const int columns=27,rows=14;
            double smallestDifference=double.MaxValue;
            for(int water=0;water<10;water++){
                var grid=new double[5][];
                double pitMax=SectorDepthRange(water,3)[1];
                for(int sector=0;sector<5;sector++){
                    place=water;waterSector=sector;
                    var stats=SectorDepthRange(water,sector);
                    var marks=SectorDepthMarks(water,sector);
                    double[] data=grid[sector]=new double[columns*rows];
                    if(sector!=3)Check(pitMax>stats[1]+.65,"deep section has the deepest hollow");
                    Check(HabitatAt(marks[0].x,marks[0].y,LakeDepth(marks[0].x,marks[0].y))==Habitat.Pit,"deep marker agrees with habitat");
                    int shallow=0,slopes=0;
                    for(int j=0;j<rows;j++)for(int i=0;i<columns;i++){
                        double x=110+1060.0*i/(columns-1),y=366+208.0*j/(rows-1);
                        double z=LakeDepth(x,y);
                        data[j*columns+i]=z;
                        Check(z>=.46&&z<19&&z>=stats[0]-.08&&z<=stats[1]+.08,"positive finite sampled depth");
                        Check(z==SectorDepthAt(water,sector,x,y),"preview matches fishing");
                        if(sector==0)Check(z==LegacyDepthAt(water,x,y),"preserve the original landing");
                        Habitat h=HabitatAt(x,y,z);
                        if(h==Habitat.Shallow)shallow++;
                        if(h==Habitat.Slope)slopes++;
                        Check(Math.Abs(z-LakeDepth(x+1,y))<.33&&Math.Abs(z-LakeDepth(x,y+1))<.8,
                            "adjacent depths join without abrupt seams");
                    }
                    if(sector==1)Check(shallow>data.Length/2,"protected cove is predominantly shallow");
                    if(sector==2||sector==4)Check(slopes>data.Length/15,"channel or exposed rocks provide fishable slopes");
                }
                for(int a=0;a<5;a++)for(int b=a+1;b<5;b++){
                    double delta=0;
                    for(int i=0;i<grid[a].Length;i++)delta+=Math.Abs(grid[a][i]-grid[b][i]);
                    delta/=grid[a].Length;
                    smallestDifference=Math.Min(smallestDifference,delta);
                    Check(delta>.35,"every pair of sectors changes depth across the map");
                }
            }

            // Sample the draw path: switching sectors on one water rebuilds
            // the contours, while rendering a second frame reuses the raster.
            Graphics savedGraphics=g;
            using(var viewport=new Bitmap(1280,720))
            using(Graphics graphics=Graphics.FromImage(viewport)){
                try{
                    g=graphics;place=0;waterSector=0;
                    DrawMapLayer();Bitmap landing=depthMap;
                    waterSector=3;DrawMapLayer();Bitmap pit=depthMap;
                    Check(chartPlace==0&&chartSector==3&&!ReferenceEquals(landing,pit),"contour cache changes with sector");
                    DrawMapLayer();
                    Check(ReferenceEquals(pit,depthMap),"unchanged sector reuses contour cache");
                }finally{g=savedGraphics;}
            }
            log.AppendLine("sector terrain / 50 sectors / distinct depth grids (min mean difference "+smallestDifference.ToString("F2")+" m) / contour cache OK");
        }finally{place=savedWater;waterSector=savedSector;}
    }
}
