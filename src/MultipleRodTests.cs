using System;
using System.IO;
using System.Text;

partial class Game {
    void MultipleRodTests(StringBuilder log){
        savePath=Path.GetFullPath("tests/multiple-rods-profile.txt");
        season=1;SelectWater(0);StartTrip();SetGear(1);
        int family=RodSlot;
        owned[family]|=1<<3;
        equipped[family]=3;
        int originalTotal=total;
        CastRodStationTest(540,493);
        int firstBait=bait;

        Check(SelectRodStation(1)&&LoanerRodSelected&&RodTier==0&&method==1,"F6 is a separate starter feeder");
        Check(RodStationSaveGear()[family]==3&&rodStations[0].Wet,"premium outfit parked and still used in saves");
        Check(!RodStationCanLand(540,493),"can't stack two casts at one point");
        CycleFood();
        int secondBait=bait;
        CastRodStationTest(745,461);
        Check(SelectRodStation(2)&&LoanerRodSelected&&RodTier==0,"F7 is an independent starter feeder");
        CastRodStationTest(960,506);
        Check(rodStations[0].Bait==firstBait&&rodStations[1].Bait==secondBait,"each rod retains independent bait");
        Check(rodStations[0].CastX==540&&rodStations[1].CastX==745&&castX==960,"three independent cast points");
        Check(rodStations[0].FeedX==540&&rodStations[1].FeedX==745&&feedX==960,"feeder food stays near each spot");
        Shot("three-rods-cast");

        // Drive the normal parked WaitFish and TakeStep paths without
        // making the test sensitive to the randomized time to first bite.
        rodStations[0].SettleUntil=0;rodStations[0].Interest=100000;
        rodStations[1].SettleUntil=99999;
        double liveAge=wetAge,otherAge=rodStations[1].WetAge,activePx=px;
        StepRodStations(.035);
        Check(rodStations[0].Stage==Play.Bite&&rodStations[1].Stage==Play.Wait,"bite belongs to just one outfit");
        Check(wetAge==liveAge&&px==activePx&&rodStations[1].WetAge>otherAge,"parked progress does not overwrite the foreground");
        double fullWindow=rodStations[0].BiteTime;
        StepRodStations(Math.Min(.125,fullWindow*.25));
        Check(SelectRodStation(0)&&state==Play.Bite&&elapsed>0&&elapsed<biteTime&&RodTier==3,
            "switch back with only the real remaining strike window");
        state=Play.Fight;
        Check(!SelectRodStation(1),"can't switch while fighting");
        // Finish that fish through the live result handler. The other two
        // casts must not be reset by either landing or releasing it.
        Land();Claim(true);
        Check(total==originalTotal+1&&state==Play.Ready&&rodStations[1].Wet&&rodStations[2].Wet,
            "claim one fish, keep the other two rods cast");
        Check(SelectRodStation(1)&&state==Play.Wait&&px==745&&bait==secondBait,
            "return to the original second rod");
        state=Play.Charge;
        Check(!SelectRodStation(2),"can't switch while charging");
        ClearRodStations();
        Check(!LoanerRodSelected&&state==Play.Ready&&equipped[family]==3&&
              rodStations[0]==null&&rodStations[1]==null&&rodStations[2]==null,"travel clears all rods and restores owned equipment");
        log.AppendLine("3 independent parked rods / loaner gear / separate points and bites / remaining strike window / claims / cleanup OK");
    }
    void CastRodStationTest(double x,double y){
        held=false;ax=px=x;ay=py=y;BeginWait();
        Check(state==Play.Wait,"cast must stay in the water");
    }
}
