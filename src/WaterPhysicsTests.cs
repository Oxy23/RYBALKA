using System;
using System.Linq;
using System.Text;
using System.Windows.Forms;

partial class Game {
    int PhysicalBait(string family,bool heaviest=false){
        var ids=Enumerable.Range(BaitLegacyCount,foods.Length-BaitLegacyCount)
            .Where(i=>BaitClass(i)==family).OrderBy(i=>BaitWeight(i));
        return heaviest?ids.Last():ids.First();
    }
    void MotionFixture(int style,int baitId,int water=0){
        season=1;SelectWater(style==9?9:water);StartTrip();SetGear(style);
        hour=5.75;weather=0;wind=0;handX=mx=640;handY=my=415;
        px=ax=795;py=ay=421;
        held=false;spotTime=900;twitched=2;
        keys.Clear();
        BeginWait();bait=baitId;threshold=999999;
        ResetOpenWaterMotion();ResetRetrieveReadout();
    }
    void RetrieveSeedFixture(int seed,bool worked,out double seconds){
        Random saved=rand;
        int count=0;
        try{
            MotionFixture(2,7);
            rand=new Random(seed);
            clock=0;hour=6.9;
            StartBiteWatch();
            for(int step=0;step<6000;step++){
                if(state==Play.Ready){
                    px=ax=795;py=ay=421;BeginWait();
                }
                if(worked){
                    if(step%72<45)Press();else Release();
                    if(step%72==43)Twitch();
                }
                Step(.03);
                if(state==Play.Bite){seconds=(step+1)*.03;return;}
                count++;
            }
            seconds=(count+1)*.03;
        }finally{rand=saved;Release();}
    }
    void WaterPhysicsTests(StringBuilder log){
        int spinner=PhysicalBait("Вертушки"),plug=PhysicalBait("Воблеры"),
            popper=PhysicalBait("Попперы"),spoon=PhysicalBait("Колебалки"),
            heavy=PhysicalBait("Колебалки",true);
        MotionFixture(2,spoon);
        RetrieveReplay(.66,false,false);
        double light=lureDepth;
        MotionFixture(2,heavy);
        RetrieveReplay(.66,false,false);
        Check(lureDepth>light+.22,"weight affects real descent before bed");
        MotionFixture(2,plug);
        RetrieveReplay(1.50,true,false);
        double running=lureDepth;
        RetrieveReplay(.70,false,false);
        Check(running>.65&&lureDepth<running-.09,"floating lipped lure dives while wound and rises on pause");
        MotionFixture(2,popper);
        RetrieveReplay(1,false,false);
        double parked=OpenLureAppeal();
        Twitch();RetrieveReplay(.20,true,false);
        Check(lureDepth<.14&&OpenLureAppeal()>parked+.55,"popper stays on top and wakes on stroke");
        MotionFixture(2,spinner);
        RetrieveReplay(.8,false,false);
        double off=OpenLureAppeal();
        RetrieveReplay(.85,true,false);
        Check(lureVibration>.5&&OpenLureAppeal()>off+.26,"reeling turns the blade instead of bait type being only a label");
        MotionFixture(3,6,0);
        RetrieveReplay(2.4,false,false);
        double slackX=px;
        MotionFixture(3,6,2);
        RetrieveReplay(2.4,false,false);
        Check(px>slackX+11,"a strong river sweeps the same lure more than still water");
        MotionFixture(3,6);
        RetrieveReplay(1.4,false,false);
        double orig=lureDepth;
        Twitch();RetrieveReplay(.16,false,false);
        Check(orig-lureDepth>.20&&lureVelocity<0,"jig gains real lift over time");
        RetrieveReplay(1.02,false,false);
        Check(lureVelocity>0&&lureDepth>orig-.55,"jig sinks after the lift as line relaxes");
        MotionFixture(9,11);
        RetrieveReplay(2.3,false,false);
        double dropped=lureDepth,verticalX=px;
        RetrieveReplay(.95,true,true);
        Check(lureDepth<dropped-.38&&Math.Abs(px-verticalX)<4,"pilker lifts vertically under the pier instead of moving shoreward");
        MotionFixture(2,spinner);
        RetrieveReplay(1.4,true,false);
        StartOpenFollow(5);
        followerZ=lureDepth+.55;followerGap=.95;
        RetrieveReplay(.16,true,false);
        Check(state==Play.Wait&&followingFish==5,"an attracted fish cannot bite before reaching the lure");
        RetrieveReplay(1.40,true,false);
        Check(state==Play.Bite&&species==5&&followingFish<0&&retrieveDistanceAtHook>=2,"normal presentation can close approach and trigger a bite");
        Twitch();
        Check(state==Play.Fight&&Math.Abs(startDistance-retrieveDistanceAtHook)<.001,"fight starts with the actual amount of line still out");
        MotionFixture(2,spinner);
        StartOpenFollow(6);followerGap=2.9;followerZ=lureDepth+.75;
        RetrieveReplay(3.2,true,true);
        Check(state==Play.Wait&&followingFish<0,"overfast retrieve can outrun a bottom predator");
        var motion=new double[3];
        int n=0;
        foreach(int hz in new[]{30,60,120}){
            MotionFixture(2,heavy,1);
            Press();
            for(int j=0;j<hz;j++)Step(1.0/hz);
            Release();
            for(int j=0;j<hz;j++)Step(1.0/hz);
            motion[n++]=lureDepth;
        }
        Check(motion.Max()-motion.Min()<.13,"retrieve physics stays comparable across frame rates");

        int workingBites=0,idleBites=0;double spent=0;
        for(int i=0;i<24;i++){
            double played,still;
            RetrieveSeedFixture(1379+i*97,true,out played);
            RetrieveSeedFixture(1379+i*97,false,out still);
            if(played<=180){workingBites++;spent+=played;}
            if(still<=180)idleBites++;
        }
        Check(workingBites>=13&&workingBites>=idleBites+7,"active open-water retrieve beats leaving a spoon sitting idle");

        TrialFight(2000,22);species=5;TuneFightSpecies();
        double pikeSpeed=fishCruise, pikeDive=fishDive;
        species=6;TuneFightSpecies();
        Check(pikeSpeed>fishCruise&&pikeDive<fishDive,"pike runs wider while zander leans deeper");
        // Direct timing check covers bites that arrive after other hooks
        // earlier in the session; no hidden random check decides a hookup.
        Check(HookQuality(.94,1)<.70&&HookQuality(.22,1)>.98,"early hook is more secure than a late one");
        TrialFight(3600,15);held=true;Step(.28);
        double runningSpool=spoolSpeed;
        Check(runningSpool>.08&&lineForce<=DragLimit(Reel),"mechanical brake pays line without exceeding its set force");
        TrialFight(800,17);
        hookGrip=HookQuality(.95,1);lineForce=0;stamina=0;
        for(int i=0;i<37&&state==Play.Fight;i++)FightStep(.03);
        Check(state==Play.Ready&&note.Contains("слабины"),"late hook comes free sooner if line is left slack");
        log.AppendLine("Water physics: weight, lip, surface wake, blade, drift, jig, pilker, contact, frame-rate, real hook distance and drag OK.");
        log.AppendLine("Open-water 24 seeds / 180 seconds: worked "+workingBites+" bites (mean "+N(spent/Math.Max(1,workingBites))+
            " s among bites), idle "+idleBites+"; max 30/60/120 Hz depth delta "+N(motion.Max()-motion.Min())+" m.");
    }
}
