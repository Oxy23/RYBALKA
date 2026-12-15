using System;
using System.Text;

partial class Game {
    int CountBottomTracks(){
        int n=0;
        foreach(var f in bottomScene.Fish)if(f.Active)n++;
        return n;
    }

    void BottomEchoTests(StringBuilder log){
        const double dt=1.0/60;
        rand=new Random(3710);season=3;SelectWater(4);StartTrip();SetGear(7);
        sonarOn=true;upgrades[4]=1;
        mx=640;my=510;handX=mx;handY=my;
        int blank=0,single=0,pairs=0;
        int displayIndex=-1;
        double displayX=0,displayY=0;
        for(int i=0;i<60;i++){
            px=760+i%10*5;py=388+i/10*7;
            holes.Clear();holes.Add(new Hole(px,py));
            BeginWait();
            int n=CountBottomTracks();
            if(n==0)blank++;else if(n==1)single++;else pairs++;
            if(n==2&&bottomScene.Fish[0].Merged&&!bottomScene.Fish[1].Merged&&displayIndex<0){
                displayIndex=i;displayX=px;displayY=py;
            }
        }
        Check(blank>2&&single>8&&pairs>6&&displayIndex>=0,"bottom arrivals vary with the hole");
        px=displayX;py=displayY;ax=feetX=px;ay=feetY=py;
        holes.Clear();var hole=new Hole(px,py);holes.Add(hole);
        BeginWait();double quietUntil=settleUntil;
        Check(CountBottomTracks()==2&&bottomScene==hole.Bottom,"two resident contacts at probe entry");
        for(int i=0;i<92;i++)Step(dt);
        int k=(logCount-1)%145;
        Check(bottomRangeLog[0][k]>0&&bottomRangeLog[1][k]>0&&fishLog[k]<0,"show resident echoes before any lift");
        Check(interest==0&&settleUntil==quietUntil&&echoStage==0&&visits==0,"residents not a bite or approach");
        for(int i=0;i<340;i++)Step(dt);
        Shot("echo-bottom-pair");

        var scene=bottomScene;
        var a=scene.Fish[0];var b=scene.Fish[1];
        // Strong fish merges with the bottom; second return is separated.
        a.Age=b.Age=8;
        a.Side=0;a.Z=baseDepth-.035;a.Power=1.05;
        b.Side=.3;b.Z=baseDepth-.41;b.Power=.75;
        SampleBottomEcho(0);
        Check(bottomRangeLog[0][0]>baseDepth-.06&&bottomRangeLog[1][0]<baseDepth-.30,"hump and separate line resolve distinctly");
        StartBalanceEcho(4);
        double z=a.Z,x=a.Side;
        SelectBottomApproach();
        Check(echoStage==4&&!a.Active&&b.Active&&Math.Abs(fishDepth-z)<.00001&&Math.Abs(fishAcross-x)<.00001,
            "visible resident becomes approach without jumping or printing twice");
        ResetRod();BeginWait();
        Check(bottomScene==scene&&!a.Active&&b.Active,"recast in same hole does not reroll contacts");

        // One non-interested fish drifts out even while the rod stands still.
        a.Gap=900;b.Duration=13;b.Age=6.9;MoveBottomTrack(b);
        double gainStart=EchoGain(b.Side,b.Z)*b.Power, gainLast=1;
        for(int i=0;i<310;i++)Step(dt);
        if(b.Active)gainLast=EchoGain(b.Side,b.Z)*b.Power;
        Shot("echo-bottom-fade");
        Check(b.Active&&gainStart>.4&&gainLast<.12&&echoStage==0,"resident fades near beam edge, without biting");
        for(int i=0;i<70;i++)Step(dt);
        Check(!b.Active&&echoStage==0&&visits==0,"resident swims past the cone");
        log.AppendLine("bottom sonar / 60 holes: "+blank+" blank, "+single+" single, "+pairs+" paired / early echoes, mound, continuous promotion, fade and recast OK");
    }
}
