using System;
using System.Text;
using System.Windows.Forms;

partial class Game {
    void RetrieveFixture(int style){
        season=1;SelectWater(style==9?9:0);StartTrip();SetGear(style);
        hour=9;weather=0;wind=0;handX=mx=640;handY=my=415;
        px=ax=816;py=ay=423;BeginWait();threshold=999999;twitched=2;
    }
    void RetrieveReplay(double seconds,bool reel,bool fast){
        if(reel)Press();else Release();
        if(fast)keys.Add(Keys.ShiftKey);else keys.Remove(Keys.ShiftKey);
        for(int i=0;i<Math.Round(seconds*60);i++)Step(1.0/60);
    }
    void RetrieveHudTests(StringBuilder log){
        RetrieveFixture(2);
        Check(RetrieveReadoutVisible,"a wet spinning rod opens the retrieve readout");
        RetrieveReplay(.42,false,false);
        Check(retrieveStyle==RetrieveStyle.Sinking&&retrieveCount>=4,"natural sink trace");
        RetrieveReplay(1.12,true,false);
        Check(retrieveStyle==RetrieveStyle.Slow&&retrieveReeling&&!retrieveFast,"ordinary steady reeling");
        Shot("retrieve-slow");
        RetrieveReplay(.51,true,true);
        Check(retrieveStyle==RetrieveStyle.Fast&&retrieveFast,"Shift is actual faster line pickup");
        Shot("retrieve-fast");
        RetrieveReplay(.54,false,false);
        RetrieveReplay(.46,true,false);
        Check(retrieveStyle==RetrieveStyle.StopGo,"a real sufficient pause followed by winding");
        Shot("retrieve-stop-go");
        lureDepth=Math.Max(.48,LakeDepth(px,py)*.42);
        Twitch();Step(1.0/60);
        Check(retrieveStyle==RetrieveStyle.Twitch,"mid-water rod stroke is not called a bottom jig");
        Shot("retrieve-twitch");
        for(int j=0;j<retrieveCount;j++){
            var p=RetrieveAt(j);
            Check(p.Depth>=0&&p.Depth<=p.Bottom&&p.Bottom>0,"screen history is the physical lure depth");
        }
        Check(RetrieveZone(.06,3)=="У поверхности"&&RetrieveZone(2.4,5)=="В полводы"&&
            RetrieveZone(4.95,5)=="У самого дна","depth zone is separate from presentation style");
        RetrieveFixture(3);
        lureDepth=LakeDepth(px,py)-.03;
        Twitch();RetrieveReplay(.18,false,false);
        Check(retrieveStyle==RetrieveStyle.LiftDrop,"jig is detected by a real lift from the bed");
        RetrieveReplay(1.45,false,false); Twitch(); RetrieveReplay(1.08,false,false);
        Check(retrieveCount>=24,"trace preserves the preceding lift and descent");
        Shot("retrieve-jig");
        RetrieveReplay(3.1,false,false);
        Check(retrieveStyle!=RetrieveStyle.LiftDrop,"no stale jig label after inactivity");
        ResetRod();
        Check(!RetrieveReadoutVisible,"no panel with the tackle wound in");
        RetrieveFixture(0);
        Check(!RetrieveReadoutVisible&&retrieveCount==0,"float rigs do not show spinning telemetry");
        season=3;SelectWater(0);SetGear(7);state=Play.Wait;
        Check(!RetrieveReadoutVisible,"ice still uses its own echo display");
        RetrieveFixture(9);
        Check(RetrieveReadoutVisible,"marine artificial lure uses the same depth display");
        keys.Remove(Keys.ShiftKey);
        log.AppendLine("Retrieve HUD: live lure depth, sinking, slow / fast, stop & go, mid-water twitch, bottom lift, float and ice exclusion OK");
    }
}
