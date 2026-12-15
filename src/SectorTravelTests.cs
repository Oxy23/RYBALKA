using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

partial class Game {
    void SectorTravelTests(StringBuilder log){
        savePath=Path.GetFullPath("tests/sector-fixture.txt");
        string[] extras={"",".waters",".sectors",".sectors.tmp",".kits",".reels",".angler",".baits",".tmp"};
        try{
            foreach(string extra in extras)File.Delete(savePath+extra);
            season=1;SelectWater(0);xp=0;
            OpenSectorMap(9,true);
            Check(overlay!=7&&place==0,"locked water cannot open as a sector shortcut");
            PanelMode(4);OpenSectorMap(1,true);
            Check(overlay==7&&sectorPreviewWater==1&&place==0,"world map previews and does not teleport");
            Shot("sectors-fullscreen-mill");
            Key(Keys.D4);Key(Keys.Enter);
            Check(overlay==0&&place==1&&waterSector==3&&rememberedSectors[1]==3&&menu,"map chooses fourth sector before starting");
            int remembered=waterSector;TryStartTrip();
            Check(waterSector==remembered&&!menu&&HasSectorTrip,"start begins at chosen sector");
            double holeDepth=LakeDepth(746,439);OpenSectorMap(place,false);ChooseSectorFromMap(1);
            Check(!menu&&state==Play.Ready&&waterSector==1&&Math.Abs(holeDepth-LakeDepth(746,439))>.25,"changing location changes actual water depth");
            Check(File.Exists(savePath+".sectors"),"sector preferences saved");
            rememberedSectors[1]=0;ReadSectorPreferences();
            Check(rememberedSectors[1]==1,"sector preferences reload");
            SetGear(10);Check(BagAvailable(10)&&FoodOptions.IndexOf(BaitSymbol(2))>=0,"inland bottom fishing with inland bait");
            px=ax=750;py=ay=434;BeginWait();
            OpenSectorMap(place,false);Check(overlay==0&&state==Play.Wait,"cannot silently leave a wet rod");
            ResetRod();GoHome();

            season=3;SelectWater(0);waterSector=0;StartTrip();SetGear(8);
            var first=new Hole(627,451);holes.Add(first);SetTrap(first);
            TravelSector(2);
            Check(holes.Count==0&&TrapCount==1&&Trap(1)==first,"same water sectors keep independent holes and shared trap cap");
            var second=new Hole(770,424);holes.Add(second);SetTrap(second);
            Check(TrapCount==2&&second.number==2&&Trap(1)==first,"trap numbering remains unique across sectors");
            double ago=first.trapAge;TickAllTraps(.4);
            Check(first.trapAge>ago&&waterSector==2&&Near(second.x,second.y)==second,"traps in another sector keep soaking, scope restored");
            TravelSector(0);
            Check(holes.Count==1&&Near(first.x,first.y)==first&&Trap(2)==second,"returning restores prior sector holes");
            log.AppendLine("50 selectable sectors / locked gates / kinetic travel / depth / saved sector / inland bottom / remote traps OK");
        }finally{
            foreach(string extra in extras)File.Delete(savePath+extra);
        }
    }
}
