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
                  "playable sectors have different native-resolution camera crops: "+places[i]);
        }
        Check(icePanorama!=null&&icePanorama.Width>=1500,"HD winter background");
        xp=(int)AnglerXPFor(12);
        season=1;SelectWater(7);waterSector=4;StartTrip();
        SaveLandscapeProof("baikal-hd");
        OpenSectorMap(place,false);SaveLandscapeProof("baikal-atlas-hd");CloseSectorMap();
        season=3;SelectWater(0);waterSector=1;StartTrip();SetGear(7);
        SaveLandscapeProof("winter-hd");
        log.AppendLine("10 native HD panorama sources (min "+minimumX+" x "+minimumY
            +"), full travel views and atlas rendered at 1920 x 1080; winter art OK");
    }
    void SaveLandscapeProof(string name){
        using(Bitmap bitmap=new Bitmap(1920,1080)){
            using(Graphics frame=Graphics.FromImage(bitmap))Render(frame,1920,1080,1.5f,0,0);
            bitmap.Save("tests/"+name+".png",System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
