using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

partial class Game {
    // All clicks go through WinForms in physical client pixels, including the
    // black letterbox. No direct BagPick/BagTake calls in the player route.
    void AssemblyTests(StringBuilder log){
        savePath=Path.GetFullPath("tests/assembly-ui-fixture.txt");
        string[] extras={"",".baits",".baits.tmp",".tmp",".kits",".reels",".angler",".waters",".sectors"};
        try{
            FormBorderStyle=FormBorderStyle.None;
            foreach(Size size in new[]{new Size(1366,768),new Size(1920,1080),new Size(1000,790)}){
                foreach(string extra in extras)File.Delete(savePath+extra);
                Array.Clear(savedKits,0,savedKits.Length);Array.Clear(quickKits,0,quickKits.Length);
                Array.Clear(equipped,0,equipped.Length);preferredMethod=-1;
                ReadBaitStock();
                owned[1]=7;owned[4]=63;owned[9]=3;upgrades[4]=0;
                InitializeLineSupply(false);AddLinePacks(1,1);
                int vib=Enumerable.Range(0,foods.Length).First(i=>BaitClass(i)=="Вибы");
                coins=1650;xp=(int)AnglerXPFor(5);
                season=1;SelectWater(0);StartTrip();SetGear(0);
                Check(BuyCatalogBait(vib),"winter lure fixture");
                ClientSize=size;
                using(var picture=new Bitmap(size.Width,size.Height))
                using(var dst=Graphics.FromImage(picture)){
                    var args=new PaintEventArgs(dst,ClientRectangle);
                    Action paint=()=>{OnPaint(args);dst.Flush();};
                    Func<int,int,MouseEventArgs> input=(x,y)=>new MouseEventArgs(MouseButtons.Left,1,
                        (int)Math.Round(ox+(x+.4f)*ratio),(int)Math.Round(oy+(y+.4f)*ratio),0);
                    Action<int,int> click=(x,y)=>{var e=input(x,y);OnMouseDown(e);OnMouseUp(e);paint();};
                    Action<Keys> key=k=>{OnKeyDown(new KeyEventArgs(k));OnKeyUp(new KeyEventArgs(k));paint();};
                    Action<string> screenshot=s=>picture.Save("tests/assembly-"+s+"-"+size.Width+".png",ImageFormat.Png);
                    paint();key(Keys.I);click(113,527);
                    Check(overlay==5&&!bagOverview&&bagMethod==0&&bagSlot==1,"I > assembly");
                    Check(size.Width!=1000||oy>0,"letterbox present");
                    screenshot("starter");
                    click(94,498);
                    Check(bagMethod==6&&!BagAvailable(bagMethod)&&AssemblyWaterHint(6)!="","wrong season explains lock");
                    key(Keys.Enter);Check(overlay==5&&method==0,"winter kit cannot be taken in summer");
                    click(94,220);key(Keys.Tab);Check(bagSlot==ReelSlot,"Tab advances one component");
                    click(456,535);
                    Check(bagSlot==BagFood,"choose bait row");
                    int before=bait;
                    screenshot("bait");
                    var wheel=input(903,356);
                    OnMouseWheel(new MouseEventArgs(MouseButtons.None,0,wheel.X,wheel.Y,-120));paint();
                    Check(bagPage==1&&bagDraft[BagFood]==before,"browsing never changes rig");
                    key(Keys.PageUp);Check(bagPage==0,"keyboard previous page");
                    click(836,195);
                    Check(assemblyFilter=="Черви","filter by worm family");
                    string[] groups;var worms=AssemblyItems(out groups);
                    Check(worms.Length>=6&&worms.All(e=>e.slot==BagFood&&OwnsBait(e.id)&&BaitClass(e.id)=="Черви"),"owned and compatible worms only");
                    click(944,268);
                    int chosen=worms[1].id;
                    Check(bagDraft[BagFood]==chosen&&bait==before,"one tap edits draft only");
                    screenshot("worms");
                    click(1110,562);
                    Check(overlay==3&&shopBaitOpen&&shopNatural&&shopBaitFilter==5&&
                        ShopBaitProducts().All(i=>BagFoods(0).Contains(BaitSymbol(i))),"bait row opens a compatible selection");
                    key(Keys.I);Check(overlay==5&&!bagOverview&&bagDraft[BagFood]==chosen,"return to existing draft");
                    click(460,375);Check(bagSlot==LineSlot,"line row");
                    int stock=LineStock(1);
                    click(1110,310);
                    Check(bagDraft[LineSlot]==1&&LineStock(1)==stock,"preview a line without winding");
                    click(1177,129);Check(AssemblyMissing()==LineSlot,"remove a required part");
                    screenshot("gap");
                    click(94,498);click(94,220);
                    Check(bagDraft[BagFood]==chosen&&AssemblyMissing()==LineSlot,"previewing another season keeps the draft");
                    click(1110,655);
                    Check(overlay==5&&bagDraft[BagFood]==chosen&&bagDraft[LineSlot]==0&&LineStock(1)==stock,"repair only gaps and reuse winding");
                    click(1110,310);click(318,666);
                    Check(quickKits[0]!=null&&quickKits[0][LineSlot]==1&&LineStock(1)==stock,"pin is free");
                    click(1110,655);
                    Check(overlay==0&&bait==chosen&&equipped[LineSlot]==1&&LineStock(1)==stock-LineMetersForRod(1),"take debits once");
                    key(Keys.D1);Check(LineStock(1)==stock-LineMetersForRod(1)&&bait==chosen,"quick slot reuses line");
                    LoadProfile();StartTrip();
                    Check(bait==chosen&&FittedLineId(1,0)==1&&quickKits[0][BagFood]==chosen,"kit and quick slot persist");
                    key(Keys.I);click(113,527);
                    click(94,391);
                    Check(bagMethod==5&&bagDraft[LineSlot]==1&&AssemblyMissing()<0,"another technique on the same rod inherits its actual winding");
                    click(94,220);
                    looseLine[0]=0;looseLine[1]=1;
                    click(950,300);
                    Check(bagDraft[1]==1&&AssemblyMissing()==LineSlot,"another rod needs its own metres");
                    click(455,375);screenshot("short");
                    click(1110,655);Check(overlay==3&&tab==LineSlot,"short stock offers line shop");
                    key(Keys.I);key(Keys.Enter);
                    Check(overlay==5&&equipped[1]==0&&LineStock(1)==1,"Enter cannot take an incomplete rod");
                    click(430,218);click(780,302);
                    Check(AssemblyMissing()<0&&bagDraft[LineSlot]==1,"original winding remains usable with no loose metres");
                    key(Keys.Escape);Check(overlay==5&&bagOverview,"Esc goes back to items");
                    click(113,527);var back=new MouseEventArgs(MouseButtons.Right,1,wheel.X,wheel.Y,0);
                    OnMouseDown(back);OnMouseUp(back);paint();
                    Check(overlay==5&&bagOverview,"right click returns to backpack");
                    key(Keys.I);
                    season=3;SelectWater(0);StartTrip();key(Keys.I);click(113,527);click(94,253);
                    Check(bagMethod==7&&AssemblyRows().Length==7&&AssemblyMissing()<0,"one winter lure row, sonar optional");
                    click(454,545);screenshot("optional");
                    Check(bagSlot==12&&AssemblyMissing()<0,"no sonar required");
                    click(460,430);click(773,293);
                    Check(bagDraft[BagFood]==vib,"select purchased vibration lure");
                    click(1170,295);
                    Check(bagDraft[BagFood]==8&&bagDraft[9]==1,"classic lure restores its model and mass");
                    click(775,291);screenshot("winter");
                    key(Keys.Enter);Check(overlay==0&&VibIce&&bait==vib,"winter rig is live after Enter");
                    state=Play.Wait;key(Keys.I);click(113,527);click(460,430);click(1170,295);click(1110,655);
                    Check(BagLocked&&overlay==5&&bagDraft[BagFood]==vib&&bait==vib,"busy rig is view-only");
                    key(Keys.I);GoHome();
                    if(size.Width==1920){
                        // Stress the dense case: all lure families, full names
                        // and long stock labels must still fit in two rows.
                        foreach(int id in Enumerable.Range(0,foods.Length).Where(BaitIsArtificial))catalogBaitOwned.Add(id);
                        season=1;SelectWater(0);StartTrip();SetGear(2);key(Keys.I);click(113,527);click(449,536);
                        var lures=AssemblyItems(out groups);
                        Check(groups.Length>5&&lures.All(e=>BagValid(2,e.slot,e.id)),"large artificial gallery filters by actual rig");
                        screenshot("spinning");
                        int longest=lures.OrderByDescending(e=>foods[e.id].Length).First().id;
                        BagOpenEntry(BagFood,longest);paint();screenshot("long-names");
                        click(1160,130);Check(bagDraft[BagFood]==longest,"inspect and apply a late-page item");
                        key(Keys.I);GoHome();
                        season=3;SelectWater(9);StartTrip();key(Keys.I);click(113,527);
                        Check(bagMethod==9&&BagAvailable(9)&&!BagAvailable(7),"sea methods remain playable in winter");
                        BagMethod(7);AssemblySelect(BagFood);paint();
                        Check(AssemblyRows().Length==7&&AssemblyItems(out groups).All(e=>e.slot==9||BaitIsArtificial(e.id)),
                            "planning an inland ice kit at sea does not offer shrimp");
                        key(Keys.I);GoHome();
                    }
                }
            }
            log.AppendLine("Assembly / WinForms I, Tab, filter, click, PageUp, wheel, remove, fill, B/I, pin, winding, Enter, Esc, RMB / 1366, 1920 and 1000 letterbox OK");
        }finally{
            foreach(string extra in extras)File.Delete(savePath+extra);
        }
    }
}
