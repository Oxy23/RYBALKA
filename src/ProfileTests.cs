using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

partial class Game {
    void ProfileFixtureCatch(int fishId,int weight,double kgf){
        species=fishId;grams=weight;catchPeakForce=kgf;
        fishXP=400;price=ValueOf(fishId,weight);
        state=Play.Result;Claim(true);
    }
    void AnglerProfileTests(StringBuilder log){
        savePath=Path.GetFullPath("tests/angler-fixture.txt");
        string[] extras={"",".reels",".kits",".waters",".angler",".angler.tmp",".tmp"};
        try{
            foreach(string extra in extras)File.Delete(savePath+extra);
            const int zander=6,tuna=156;
            // Old profile scores remain valid, but no invented strength or
            // complete trophy history for fish recorded before this update.
            total=3;counts[3]=3;best[3]=900;xp=340;
            Save();LoadProfile();
            Check(AnglerPastCatches==3&&AnglerRecord(best,null)==3&&AnglerRecord(profilePeak,profilePeakWeight)==-1,"old angler records need no new data");
            ProfileFixtureCatch(zander,trophyAt[zander],8.25);
            ProfileFixtureCatch(tuna,blueAt[tuna],6.1);
            ProfileFixtureCatch(zander,trophyAt[zander]-1,4.0);
            Claim(true);
            Check(total==6&&profileTracked.Sum()==3&&profileGold.Sum()==1&&profileBlue.Sum()==1,"one trophy counted per landed catch, including release");
            Check(AnglerRecord(best,null)==tuna&&AnglerRecord(profilePeak,profilePeakWeight)==zander&&profilePeak[zander]==8250,"weight and measured strength are independent records");
            LoadProfile();
            Check(profileGold.Sum()==1&&profileBlue.Sum()==1&&profilePeak[zander]==8250&&AnglerPastCatches==3&&AnglerLevel>1,"profile stats and level survive reload");
            Key(Keys.K);
            Check(overlay==6,"player profile opens with its own hotkey");
            Shot("angler-profile");
            Key(Keys.Escape);Check(overlay==0,"profile closes without altering play");
            File.WriteAllText(savePath+".angler","Damaged sidecar");
            LoadProfile();
            Check(counts[zander]==2&&total==6&&AnglerRecord(best,null)==tuna,"damaged statistics sidecar doesn't erase catches");
            log.AppendLine("angler profile / legacy records / independent load and weight records / trophy tracking / reload OK");
        }finally{
            foreach(string extra in extras)File.Delete(savePath+extra);
        }
    }
}
