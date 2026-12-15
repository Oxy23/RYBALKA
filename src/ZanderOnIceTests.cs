using System;
using System.Text;
using System.Windows.Forms;

partial class Game {
    const double ZanderTestStep=1.0/60;
    void ZanderCloseFixture(double mood){
        rand=new Random(93591);season=3;SelectWater(4);StartTrip();SetGear(7);
        upgrades[4]=1;sonarOn=true;
        px=ax=feetX=760;py=ay=feetY=408;holes.Add(new Hole(px,py));
        mx=640;my=510;handX=mx;handY=my;
        BeginWait();threshold=999999;for(int i=0;i<460;i++)Step(ZanderTestStep);
        StartBalanceEcho(ZanderFishId);
        temper=mood;balanceRoll=999999;balanceBudget=100;
        echoStage=2;echoAge=.38;
        fishDepth=lureDepth+.18;
        fishAcross=across=0;
        balanceLag=lureDepth;
        balanceVz=balanceVx=0;
    }

    void ZanderOnIceTests(StringBuilder log){
        ZanderCloseFixture(.54);
        for(int i=0;i<39;i++)Step(ZanderTestStep);
        Check(zanderHover&&zanderHoverAge>.50&&state==Play.Wait,"zander holds position just below the lure");
        double lureAtHover=lureDepth,fishAtHover=fishDepth,maxStep=0;
        Shot("zander-hovers");
        for(int i=0;i<146;i++){
            int y=510-(int)(42*i*ZanderTestStep);
            OnMouseMove(new MouseEventArgs(MouseButtons.None,0,640,y,0));
            Step(ZanderTestStep);
            maxStep=Math.Max(maxStep,zanderStepWindow);
        }
        Check(lureAtHover-lureDepth>.15&&maxStep>1&&fishDepth<fishAtHover-.055&&!zanderHover,
            "short controlled step invites further pursuit");
        Shot("zander-step-follows");

        ZanderCloseFixture(.25);
        zanderSawLure=true;zanderNearAge=.75;rest=.85;vSpeed=0;controlSpeed=0;
        balanceRoll=.10;balanceStrike=.098;
        ReactToBalance(.02,.01);
        Check(state==Play.Bite&&zanderHit==0,"a patient zander can take on a pause");
        int contact=(logCount-1)%lureLog.Length;
        Check(biteEcho[contact]&&fishLog[contact]==lureLog[contact],"first bite sonar sample records actual contact");
        TakeStep(.085);
        contact=(logCount-1)%lureLog.Length;
        Check(biteEcho[contact]&&fishLog[contact]==lureLog[contact],"lure and fish move together during the take");

        ZanderCloseFixture(.25);
        fishAcross=.235;fishDepth=lureDepth;
        Check(!TryIceTake(1.85)&&state==Play.Wait,"lateral separation cannot trigger a winter bite");
        fishAcross=across;echoStage=3;
        Check(!TryIceTake(1.85)&&state==Play.Wait,"departing fish cannot trigger a winter bite");


        // The same calm presentation previously fell just short of this roll.
        ZanderCloseFixture(.25);
        zanderSawLure=true;zanderNearAge=.75;rest=.85;vSpeed=0;controlSpeed=0;
        balanceRoll=.107;balanceStrike=.098;
        ReactToBalance(.02,.01);
        Check(state==Play.Bite&&zanderHit==0,"calm winter fish converts more close approaches");

        ZanderCloseFixture(.25);
        zanderSawLure=true;zanderNearAge=.75;rest=.85;vSpeed=0;controlSpeed=0;
        fishDepth=lureDepth+.42;balanceRoll=.10;balanceStrike=.098;
        ReactToBalance(.02,.01);
        Check(state==Play.Wait&&balanceStrike<.098,"boost does not create bites outside strike range");

        ZanderCloseFixture(.54);
        zanderSawLure=true;zanderNearAge=.75;zanderHover=false;
        zanderAnchor=lureDepth+.11;ZanderHigh=lureDepth-.078;
        vSpeed=.21;controlSpeed=.17;rest=0;
        balanceRoll=.10;balanceStrike=.098;
        ReactToBalance(.02,.22);
        Check(state==Play.Bite&&zanderHit==2,"slow return of lure can yield a distinct strike");
        double old=lureDepth;TakeStep(.20);elapsed=.20;TakeStep(.02);
        Check(lureDepth>old+.05,"downward take reads on the sonogram");

        ZanderCloseFixture(.54);
        zanderSawLure=true;zanderHover=true;zanderNearAge=1;
        zanderHoverZ=fishDepth;zanderHoverX=fishAcross;zanderAnchor=lureDepth;
        controlSpeed=3.0;vSpeed=-1.85;
        for(int i=0;i<22&&echoStage==2;i++)ReactToBalance(ZanderTestStep,1.9);
        Check(echoStage==3&&fright>.91&&!zanderMayReturn,"hard close jerks spook rather than earn bite progress");

        ZanderCloseFixture(.54);
        zanderSawLure=true;zanderHover=true;
        LeaveBalanceEcho();
        Check(echoStage==3&&zanderMayReturn,"calm refusal can leave a second chance");
        double sameRoll=balanceRoll;
        fishDepth=balanceHome-.11;balanceVz=0;echoAge=2.2;
        lureDepth=balanceHome-.59;vSpeed=0;controlSpeed=0;
        for(int i=0;i<25;i++)ReactToBalance(ZanderTestStep,.01);
        Check(echoStage==3&&!zanderReturned,"waiting alone does not force a second rise");
        vSpeed=-.19;controlSpeed=.18;
        for(int i=0;i<75&&echoStage==3;i++)ReactToBalance(ZanderTestStep,.19);
        Check(echoStage==1&&zanderReturned&&!zanderMayReturn&&balanceRoll==sameRoll&&visits==1,
            "a restrained second lift retriggers the same fish without reroll");
        zanderSawLure=true;LeaveBalanceEcho();
        Check(!zanderMayReturn,"second as maximum, no continual farming");
        log.AppendLine("zander on ice / hover, actual rod lift, pause hit, fall hit, spooked failure and one calm re-approach OK");
    }
}
