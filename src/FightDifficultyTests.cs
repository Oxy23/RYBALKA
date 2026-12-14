using System;
using System.Text;
partial class Game {
    void FightDifficultyTests(StringBuilder log){
        season=1;SelectWater(0);StartTrip();SetGear(0);
        const int family=1;
        Check(FittedLineMeters(family,0)==LineMetersForRod(family),"starter float rod has a wound line");
        double shortReserve=ReelEscapeReserve(8),longReserve=ReelEscapeReserve(45);
        Check(longReserve<shortReserve-10 && longReserve+45<=FittedLineMeters(family,0),"long casts leave less line for a run");
        double smoothLoad,sharpLoad,sharpJolt;
        TrialFight(2000,22);handY=367;raiseSpeed=40;sideSpeed=40;
        for(int i=0;i<36;i++)FightStep(.01);
        smoothLoad=lineForce;
        Check(rodJolt<.001,"smooth movement keeps impact low");
        TrialFight(2000,22);handY=367;raiseSpeed=1700;sideSpeed=900;
        for(int i=0;i<36;i++)FightStep(.01);
        sharpLoad=lineForce;sharpJolt=rodJolt;
        Check(sharpJolt>.35&&sharpLoad>smoothLoad+.25,"abrupt motion causes a measurable tension spike");
        raiseSpeed=sideSpeed=0;
        for(int i=0;i<18;i++)FightStep(.01);
        Check(rodJolt<sharpJolt&&rodJolt>0,"rod impact relaxes after a pause instead of vanishing instantly");
        log.AppendLine("wound line reserve / long cast penalty / rod shock / recovery: "+
            smoothLoad.ToString("F2")+" vs "+sharpLoad.ToString("F2")+" kgf OK");
    }
}
