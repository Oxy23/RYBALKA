using System;
using System.Text;

partial class Game {
    const double VibTestDt=1.0/60;

    void VibMotionFixture(int lure,int rig){
        rand=new Random(41231);
        season=3;SelectWater(4);StartTrip();SetGear(rig);
        equipped[rig==7?9:10]=0;
        bait=lure;
        px=ax=feetX=760;py=ay=feetY=408;
        holes.Add(new Hole(px,py));
        mx=640;my=510;handX=mx;handY=my;
        BeginWait();threshold=999999;
    }

    double[] ReplayVib(int lure,double dt){
        VibMotionFixture(lure,7);
        double initialSink=0;
        while(descending&&initialSink<20){Step(dt);initialSink+=dt;}
        Check(!descending&&state==Play.Wait,"winter lure reaches suspended depth");
        for(int i=0;i<Math.Round(.8/dt);i++)Step(dt);

        double anchor=lureDepth,lateral=0,rise=0,fall=0,pulse=0;
        Twitch();
        for(int i=0;i<Math.Round(3.2/dt);i++){
            Step(dt);
            lateral=Math.Max(lateral,Math.Abs(across));
            rise=Math.Max(rise,anchor-lureDepth);
            fall=Math.Max(fall,vSpeed);
            pulse=Math.Max(pulse,vibPulse);
        }
        Check(Math.Abs(lureDepth-anchor)<.035&&Math.Abs(across)<.016&&vibPulse<.01,
            "winter lure returns to rest after one lift");
        return new[]{initialSink,lateral,rise,fall,pulse};
    }

    void VibMotionTests(StringBuilder log){
        int light=-1,heavy=-1,middle=-1,jig=-1,spoon=-1;
        for(int id=0;id<foods.Length;id++){
            string groupName=BaitClass(id);
            if(id!=8&&groupName=="Балансиры"&&BaitCatalogueOptions(7,false).IndexOf(BaitSymbol(id))>=0)jig=id;
            if(id!=7&&groupName=="Зимние блёсны"&&BaitCatalogueOptions(11,false).IndexOf(BaitSymbol(id))>=0)spoon=id;
            if(groupName!="Вибы"||BaitCatalogueOptions(7,false).IndexOf(BaitSymbol(id))<0)continue;
            double mass=BaitWeight(id);
            if(light<0||mass<BaitWeight(light))light=id;
            if(heavy<0||mass>BaitWeight(heavy))heavy=id;
            if(middle<0||Math.Abs(mass-14)<Math.Abs(BaitWeight(middle)-14))middle=id;
        }
        Check(light>=0&&heavy!=light&&jig>=0&&spoon>=0,"separate winter bait variants");
        VibMotionFixture(8,7);
        Check(!VibIce&&LureMass==LureWeight(9,equipped[9]),"legacy balance profile retains equipped jig mass");
        VibMotionFixture(jig,7);
        Check(!VibIce&&LureMass==BaitWeight(jig),"selected balance jig uses catalog mass");
        VibMotionFixture(spoon,11);
        Check(!VibIce&&LureMass==BaitWeight(spoon),"selected winter spoon uses catalog mass");
        VibMotionFixture(middle,7);
        Check(VibIce&&LureMass==BaitWeight(middle),"selected ice vib uses catalog mass and its own action");

        var balance=ReplayVib(8,VibTestDt);
        var vib=ReplayVib(middle,VibTestDt);
        Check(vib[1]<balance[1]*.45&&vib[2]>.12,"vib lifts without the balance jig's long side sweep");
        Check(vib[4]>.35&&balance[4]==0&&vib[3]>balance[3]*1.12,"vib pulsates on lift and drops more directly");
        var lightMotion=ReplayVib(light,VibTestDt);
        var heavyMotion=ReplayVib(heavy,VibTestDt);
        Check(heavyMotion[0]<lightMotion[0]-.20&&heavyMotion[3]>lightMotion[3],
            "heavier vib reaches target depth earlier and sinks faster on slack");
        var slow=ReplayVib(middle,1.0/30);
        var fast=ReplayVib(middle,1.0/120);
        Check(Math.Abs(slow[1]-fast[1])<.045&&Math.Abs(slow[2]-fast[2])<.06,
            "vib lift and sweep consistent across display rates");

        VibMotionFixture(middle,7);
        for(int i=0;i<460;i++)Step(VibTestDt);
        StartBalanceEcho(ZanderFishId);temper=.54;balanceRoll=999999;balanceBudget=100;
        echoStage=2;echoAge=.38;
        fishDepth=lureDepth+.18;fishAcross=across=0;
        balanceLag=lureDepth;
        for(int i=0;i<39;i++)Step(VibTestDt);
        Check(zanderHover&&state==Play.Wait,"zander can hold below a vib");
        bool sawDropWindow=false;
        for(int i=0;i<224;i++){
            // 11 cm rise, then gently lower it through the fish's sight line.
            double t=i*VibTestDt;
            double stroke=t<1.3?t/1.3:t<1.55?1:Math.Max(0,1-(t-1.55)*.46);
            my=510-(int)Math.Round(45*stroke);
            Step(VibTestDt);
            if(zanderHit==2)sawDropWindow=true;
        }
        Check(sawDropWindow&&zanderStepWindow>0&&state==Play.Wait&&visits==1,
            "controlled vib descent can engage the same zander without a guaranteed bite");
        log.AppendLine("ice vib / independent mass, vertical vibration, short sweep, stable drop and zander follow OK");
    }
}
