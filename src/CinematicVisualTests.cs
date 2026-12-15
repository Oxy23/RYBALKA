using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

partial class Game {
    void CinematicVisualTests(StringBuilder report) {
        Check(bareGrip!=null&&glovedGrip!=null&&crushedIce!=null&&reelingHand!=null,"both bare hands, ice grip and rim compiled");
        Check(bareGrip.Width>=768&&glovedGrip.Width>=768&&crushedIce.Width>=670,"foreground asset native resolution");
        Check(bareGrip.GetPixel(0,0).A<8&&glovedGrip.GetPixel(0,0).A<8&&crushedIce.GetPixel(0,0).A<8,"alpha-safe foreground corners");
        for(int i=0;i<frozenWaters.Length;i++){
            Check(frozenWaters[i]!=null&&frozenWaters[i].Width>=1500&&frozenWaters[i].Height>=850,"snowy panorama for "+places[i]);
            if(i>0)Check(frozenWaters[i].GetPixel(430,390).ToArgb()!=frozenWaters[i-1].GetPixel(430,390).ToArgb(),"independent winter environment");
        }
        season=1;SelectWater(0);StartTrip();SetGear(1);
        hour=6.17;weather=0;ax=642;ay=453;mx=642;my=453;
        WristPose ready=ScenicWrist(false,false);
        SaveLandscapeProof("cinema-summer-ready");
        Press();
        Step(.65);
        Check(state==Play.Charge,"cinema charge uses native input");
        WristPose drawn=ScenicWrist(false,false);
        Check(Math.Abs(drawn.Angle-ready.Angle)>9&&Math.Abs(drawn.X-ready.X)>18,"casting has a distinct drawn-back grip");
        SaveLandscapeProof("cinema-summer-charge");
        Release();Step(.17);
        Check(state==Play.Air,"cinema cast in flight");
        WristPose cast=ScenicWrist(false,false);
        Check(cast.Angle+10<ready.Angle,"casting follows through in front");
        SaveLandscapeProof("cinema-summer-cast");
        Step(.45);
        Check(state==Play.Wait,"cast stays in standard simulation");
        viewReelContact=viewReelAngle=viewReelSpeed=0;
        Press();StepScenicReel(.021);
        Check(viewReelAngle==0,"crank waits for the reaching hand");
        for(int i=0;i<20;i++)StepScenicReel(.019);
        Check(viewReelContact>.98&&viewReelAngle>50&&viewReelAngle<180,"left hand acquires and follows crank");
        SaveLandscapeProof("cinema-summer-reel");
        Release();for(int i=0;i<40;i++)StepScenicReel(.019);
        Check(viewReelSpeed<.1&&viewReelContact<.03,"hand returns below frame after the reel stops");
        species=12;grams=1120;state=Play.Bite;Twitch();Step(.21);
        Check(state==Play.Fight,"cinematic motion preserves native hook transition");
        // Verify visible movement without modifying state or a random stream at paint time.
        WristPose fightGrip=ScenicWrist(false,true);
        Check(Math.Abs(fightGrip.Y-ready.Y)>15,"hook has a separate pull-back pose");
        SaveLandscapeProof("cinema-summer-fight");
        GoHome();season=3;SelectWater(0);StartTrip();SetGear(7);upgrades[4]=1;
        hour=6.17;weather=0;
        px=ax=642;py=ay=453;feetX=ax;feetY=ay;holes.Add(new Hole(ax,ay));
        Press();Release();
        Check(CloseIce&&state==Play.Wait,"cinema ice context reached from its hole");
        Step(.23);
        SaveLandscapeProof("cinema-winter-praktik");
        handY=390;handX=220;WristPose left=ScenicWrist(true,false);
        handX=1060;WristPose right=ScenicWrist(true,false);
        Check(right.X-left.X>83&&Math.Abs(right.Y-left.Y)<1,"independent side-to-side winter wrist");
        handX=640;handY=390;
        WristPose restGrip=ScenicWrist(true,false);
        Twitch();Step(.14);
        WristPose jigGrip=ScenicWrist(true,false);
        Check(jigGrip.Y<restGrip.Y-9&&jigGrip.Angle<restGrip.Angle-4,"jig stroke lifts glove and rod together");
        SaveLandscapeProof("cinema-winter-jig");
        report.AppendLine("Cinematic presentation: 9 unique frozen panoramas, cutout alpha, cast, aligned two-handed retrieve, hook, independent two-axis winter wrist, native input transitions OK");
    }
}
