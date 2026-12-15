using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

partial class Game {
    void NetLandingTests(StringBuilder log){
        season=1;SelectWater(0);StartTrip();SetGear(2);
        px=660;py=474;BeginWait();species=6;grams=3100;fishX=660;fishY=474;
        int previousTotal=total,previousCoins=coins;Land();
        var nearWater=LandingPose(.37);
        var raised=LandingPose(.88);
        Check(Math.Abs(nearWater.rig.X.Y)<.21f&&Math.Abs(raised.rig.X.Y)<.21f,
            "open water fish stays horizontal before and after the scoop");
        Check(View3D.Project(raised.rig.Origin).Y+80<View3D.Project(nearWater.rig.Origin).Y,
            "the net carries the fish upward after capture");
        Step(LandingDuration*.37);Shot("summer-fish-near-net");
        Step(LandingDuration*.51);Shot("summer-fish-supported-in-net");
        Check(LandingActive&&foregroundTriangles>400,"fish and net remain real geometry during lift");
        Check(total==previousTotal&&coins==previousCoins,"the lift has not claimed the fish");
        SkipLanding();
        Check(state==Play.Result&&!LandingActive&&total==previousTotal,"skip exposes the same unsold catch");
        log.AppendLine("summer scoop: surface approach, horizontal supported lift, no reward during animation OK");
    }
    void GaffLandingTests(StringBuilder log){
        season=3;SelectWater(0);StartTrip();SetGear(7);
        px=feetX=ax=675;py=feetY=ay=482;holes.Add(new Hole(px,py));BeginWait();
        species=5;grams=4200;Land();
        int oldTotal=total,oldCoins=coins;
        Check(GaffAvailable&&!gaffRequested,"gaff is optional and available for a large ice catch");
        Key(Keys.G);
        Check(gaffRequested&&LandingActive,"G requests visual gaff support");
        Step(LandingDuration*.81);Shot("winter-fish-supported-by-gaff");
        Check(total==oldTotal&&coins==oldCoins&&foregroundTriangles>400,
            "gaff never claims the fish and uses rasterized geometry");
        SkipLanding();grams=340;Land();Key(Keys.G);
        Check(!GaffAvailable&&!gaffRequested,"small catch is not targeted by the gaff");
        log.AppendLine("winter gaff: optional input, large catch only, no automatic sale OK");
    }
    void ReelContinueTests(StringBuilder log){
        savePath=Path.GetFullPath("tests/reel-continue-fixture.txt");
        string[] extras={"",".reels",".kits",".waters",".angler",".angler.tmp",".tmp"};
        try{
            foreach(string extra in extras)File.Delete(savePath+extra);
            const double dt=.02;
            var shift=new KeyEventArgs(Keys.ShiftKey);
            mx=640;my=510;handX=mx;handY=my;
            season=3;SelectWater(4);StartTrip();SetGear(7);
            ax=feetX=px=760;ay=feetY=py=408;
            Hole hole=new Hole(px,py);holes.Add(hole);
            Press();Release();
            Check(state==Play.Wait&&CloseIce,"entered the ice hole");
            OnKeyDown(shift);double start=depth;Step(.20);
            Check(Math.Abs(depth-start)<1e-8,"Shift alone does not reel");
            OnKeyUp(shift);
            Press();Step(.20);double normal=(start-depth)/.20;Release();
            start=depth;Press();OnKeyDown(shift);Step(.20);
            double swift=(start-depth)/.20;
            Check(swift>normal*1.63&&swift<normal*1.67,"Shift speeds the winter line by 65 percent");
            OnKeyUp(shift);start=depth;Step(.20);Release();
            Check(Math.Abs((start-depth)/.20-normal)<.005,"release Shift while winding");

            upgrades[4]=1;sonarOn=true;zoomMode=3;zoom=true;sensitivity=4;
            depth=baseDepth-.11; // a setting near the bottom, beyond the default drop
            for(int i=0;i<45;i++)Step(dt);
            double expectedDepth=depth;int expectedBait=bait;
            var originalScene=bottomScene;
            int history=logCount,startingCoins=coins,startingXP=xp,startingTotal=total;
            species=4;grams=820;Land();
            int payout=price,earned=fishXP;
            Check(LandingActive&&CloseIce,"winter catch starts a lift before the result");
            Check(View3D.Project(LandingFishPosition(.83)).Y+110<View3D.Project(LandingFishPosition(0)).Y,
                "fish visibly clears the ice, not a stationary 3D card");
            Key(Keys.Enter);Check(state==Play.Result&&coins==startingCoins,"no accidental sale during lift");
            Step(LandingDuration*.26);Shot("catch-fish-emerging");
            Check(LandingActive&&foregroundTriangles>120,"real fish mesh drawn while crossing the waterline");
            Step(LandingDuration*.53);Shot("catch-fish-on-line");
            Check(LandingActive&&foregroundTriangles>120,"real fish mesh drawn above the ice");
            Step(LandingDuration+.015);
            Check(!LandingActive&&state==Play.Result,"lift ends before result actions are enabled");
            Shot("catch-same-hole");
            mx=509;my=560;ClickGame();Release();
            Check(state==Play.Wait&&CloseIce&&Near(px,py)==hole&&px==hole.x&&py==hole.y,
                "click Sell resumes the same close-up, not the map");
            Check(method==7&&bait==expectedBait&&Math.Abs(depth-expectedDepth)<.001
                &&bottomScene==originalScene&&logCount==history&&zoomMode==3&&sensitivity==4&&sonarOn,
                "preserve setup, sonar settings, history and resident tracks");
            Check(lureDepth<.10&&descending&&wetAge==0&&settleUntil>=12&&echoStage==0&&!held,
                "fresh drop and settling period after sale");
            Check(coins==startingCoins+payout&&xp==startingXP+earned&&total==startingTotal+1,
                "one sold catch paid and credited");
            Key(Keys.Enter);Check(coins==startingCoins+payout&&total==startingTotal+1,"cannot sell twice");
            LoadProfile();Check(coins==startingCoins+payout&&total==startingTotal+1,"sale saved");
            for(int i=0;i<40;i++)Step(dt);
            Shot("catch-back-at-hole");

            species=4;grams=650;Land();
            Key(Keys.Space);Check(!LandingActive&&state==Play.Result,"skip reveals the catch without claiming it");
            Key(Keys.L);
            Check(state==Play.Wait&&CloseIce&&Near(px,py)==hole&&total==startingTotal+2&&coins==startingCoins+payout,
                "release also continues without adding sale money");
            Key(Keys.R);Check(state==Play.Ready&&!CloseIce&&Near(px,py)==hole,"R still leaves the close-up");

            season=1;SelectWater(0);StartTrip();SetGear(2);
            px=710;py=445;BeginWait();
            start=lineLeft;Press();Step(.15);normal=(start-lineLeft)/.15;
            for(int i=0;i<32;i++)Step(dt);
            double steadyNormal=lurePickup;
            Release();
            // The new spool has inertia. Compare both inputs from the same
            // fresh, motionless cast, not a loaded spool with a stopped one.
            px=710;py=445;BeginWait();
            start=lineLeft;OnKeyDown(shift);Press();Step(.15);swift=(start-lineLeft)/.15;
            for(int i=0;i<32;i++)Step(dt);
            double steadyFast=lurePickup;
            Release();OnKeyUp(shift);
            Check(swift>normal*1.63&&swift<normal*1.67&&
                steadyFast>steadyNormal*1.63&&steadyFast<steadyNormal*1.67,"Shift speeds summer retrieve");
            species=4;grams=530;Land();Claim(false);
            Check(state==Play.Ready&&!CloseIce,"open water keeps the normal cast cycle");

            TrialFight(450,27);Press();for(int i=0;i<13;i++)Step(dt);normal=reelSpeed;
            TrialFight(450,27);OnKeyDown(shift);Press();for(int i=0;i<13;i++)Step(dt);swift=reelSpeed;
            Check(normal>.10&&swift>normal*1.48&&state==Play.Fight,"Shift winds faster during fight");
            Release();Step(dt);Check(reelSpeed==0,"Shift cannot pull line without reeling");
            OnKeyUp(shift);
            log.AppendLine("Shift reel / summer +65%, ice +65%, fight "+normal.ToString("F2")+" -> "+swift.ToString("F2")
                +" m/s / lift, skip, sale and release resume same hole, depth, sonar and fresh bite timer; R exits OK");
        }finally{
            foreach(string extra in extras)File.Delete(savePath+extra);
        }
    }
}
