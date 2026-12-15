using System;
using System.Drawing;
using System.Text;

partial class Game {
    void LandscapeTests(StringBuilder log){
        int minimumX=int.MaxValue,minimumY=int.MaxValue;
        for(int i=0;i<10;i++){
            Check(hdPanoramas[i]!=null&&hdPanoramas[i].Width>=1500&&hdPanoramas[i].Height>=850,
                  "water has its own HD source: "+places[i]);
            minimumX=Math.Min(minimumX,hdPanoramas[i].Width);
            minimumY=Math.Min(minimumY,hdPanoramas[i].Height);
            Rectangle cell=new Rectangle(3,3,hdPanoramas[i].Width-6,hdPanoramas[i].Height-6);
            Rectangle target=new Rectangle(0,0,1920,1080);
            Rectangle a=HdViewCrop(cell,target,0),b=HdViewCrop(cell,target,4);
            Check(a.X+150<b.X&&cell.Contains(a)&&cell.Contains(b),
                  "legacy fallback crops remain valid: "+places[i]);
        }
        Check(icePanorama!=null&&icePanorama.Width>=1500,"HD winter background");
        xp=(int)AnglerXPFor(12);
        season=1;SelectWater(7);waterSector=4;StartTrip();
        SaveLandscapeProof("baikal-hd");
        OpenSectorMap(place,false);SaveLandscapeProof("baikal-atlas-hd");CloseSectorMap();
        season=3;SelectWater(0);waterSector=1;StartTrip();SetGear(7);
        SaveLandscapeProof("winter-hd");
        SectorBackgroundTests(log);
        log.AppendLine("10 native HD panorama sources (min "+minimumX+" x "+minimumY
            +"), full travel views and atlas rendered at 1920 x 1080; winter art OK");
    }
    void SectorBackgroundTests(StringBuilder log){
        var signatures=new System.Collections.Generic.HashSet<ulong>();
        var target=new Rectangle(0,0,1920,1080);
        for(int variant=0;variant<2;variant++){
            bool frozen=variant==1;
            for(int water=0;water<(frozen?9:10);water++){
                for(int sector=0;sector<WaterSectorCount;sector++){
                    string label=SectorArtAssetName(water,sector,frozen);
                    Bitmap art=SectorArt(water,sector,frozen);
                    Check(art!=null&&art.Width>=480&&art.Height>=210,
                        "sector has a distinct packed art source: "+label);
                    Rectangle crop=SectorArtCrop(art,target);
                    Check(new Rectangle(0,0,art.Width,art.Height).Contains(crop)&&
                        Math.Abs(crop.Width/(double)crop.Height-16.0/9)<.02,
                        "sector aspect fit preserves proportions: "+label);
                    ulong signature=14695981039346656037UL;
                    unchecked{
                        for(int y=1;y<=7;y++)for(int x=1;x<=9;x++){
                            signature^=(uint)art.GetPixel(art.Width*x/10,art.Height*y/8).ToArgb();
                            signature*=1099511628211UL;
                        }
                    }
                    Check(signatures.Add(signature),"no shifted reuse of a shared sector image: "+label);
                    Check(Object.ReferenceEquals(art,SectorArt(water,sector,frozen)),
                        "active sector reuses its decoded bitmap: "+label);
                }
            }
        }
        Check(signatures.Count==95,"50 open-water and 45 ice sector scenes");
        season=1;SelectWater(1);waterSector=0;StartTrip();
        SaveLandscapeProof("sector-river-mill");
        TravelSector(3);
        Check(waterSector==3,"travel swaps to the addressed river sector");
        SaveLandscapeProof("sector-river-cliff");
        using(var mill=new Bitmap("tests/sector-river-mill.png"))
        using(var cliff=new Bitmap("tests/sector-river-cliff.png")){
            int visiblyDifferent=0;
            for(int y=155;y<790;y+=95)for(int x=140;x<1800;x+=195){
                Color a=mill.GetPixel(x,y),b=cliff.GetPixel(x,y);
                if(Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B)>36)visiblyDifferent++;
            }
            Check(visiblyDifferent>=12,"river travel replaces visible land and water, not just the label");
        }
        OpenSectorMap(place,false);SectorPreview(1);SaveLandscapeProof("sector-river-preview");CloseSectorMap();
        season=3;SelectWater(0);waterSector=1;StartTrip();SetGear(7);
        hour=11;weather=0;
        px=ax=642;py=ay=453;feetX=ax;feetY=ay;holes.Add(new Hole(ax,ay));
        Press();Release();
        Check(CloseIce&&state==Play.Wait,"winter sector screenshot uses the real ice-hole path");
        SaveLandscapeProof("sector-ice-close");
        log.AppendLine("95 sector backgrounds (50 open-water, 45 frozen), separate sector previews and close-ice rendering OK");
    }
    void SaveLandscapeProof(string name){
        using(Bitmap bitmap=new Bitmap(1920,1080)){
            using(Graphics frame=Graphics.FromImage(bitmap))Render(frame,1920,1080,1.5f,0,0);
            bitmap.Save("tests/"+name+".png",System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
