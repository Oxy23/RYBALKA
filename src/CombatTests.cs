using System;
using System.Linq;
using System.Text;
using System.Windows.Forms;
partial class Game {
    void TrialFight(int weight,int dialStep){
        state=Play.Ready;held=false;mx=640;my=360;handX=mx;handY=my;
        px=732;py=437;species=5;grams=weight;
        dial[Reel]=dialStep;runRandom=new Random(14);StartFight();
        fishDir=1;turnIn=10;
    }
    void CombatTests(StringBuilder log){
        ResetRod();season=2;SelectWater(0);StartTrip();SetGear(2);
        Array.Clear(equipped,0,GearKinds);
        for(int i=0;i<10;i++){
            dial[i]=29;
            Check(Math.Abs(DragLimit(i)-maxBrake[i])<.001&&(i==0||DragLimit(i)>DragLimit(i-1)),"brake curve");
            dial[i]=0;
        }
        PanelMode(3);ShopSelect(7);item=6;Shot("reels");PanelMode(0);
        TrialFight(3000,16);
        OnMouseWheel(new MouseEventArgs(MouseButtons.None,0,500,450,-120));Check(DragSetting(0)==15,"wheel");
        Key(Keys.D);Check(DragSetting(0)==16,"D");
        Key(Keys.A);Check(DragSetting(0)==15,"A");
        AdjustDrag(-40);Check(DragSetting(0)==1,"lower stop");
        AdjustDrag(40);Check(DragSetting(0)==30&&double.IsInfinity(DragLimit(0)),"lock");
        WriteDials();dial[0]=0;ReadDials();Check(DragSetting(0)==30,"saved dial");
        TrialFight(5000,10);double initial=distance;
        Step(.3);
        Check(spoolSpeed>0&&distance>initial&&lineForce<=DragLimit(0),"line release");
        TrialFight(5000,30);turnIn=.01;Step(.45);
        Check(state==Play.Ready&&note.Contains("Леска"),"line break");
        TrialFight(2300,29);mx=953;my=516;Step(.1);Step(.07);
        double follow=lineForce;
        TrialFight(2300,29);mx=327;my=204;Step(.1);Step(.07);
        Check(lineForce>follow+.3,"mouse load");
        log.AppendLine("follow / oppose (kgf) "+follow.ToString("F2")+" / "+lineForce.ToString("F2"));
        TrialFight(350,17);Step(.26);double flexLight=rodFlex;
        TrialFight(3000,17);Step(.26);Check(rodFlex>flexLight+.15,"weight bend");
        double heavyFlex=rodFlex;
        AdjustDrag(-14);Step(.26);Check(rodFlex<heavyFlex-.1,"brake bend");
        TrialFight(1200,1);
        for(int k=0;k<2000&&state==Play.Fight;k++)Step(.03);
        Check(state==Play.Ready&&note.Contains("шпули"),"empty spool");
        TrialFight(450,17);stamina=0;
        for(int k=0;k<120&&state==Play.Fight;k++)Step(.03);
        Check(state==Play.Ready&&note.Contains("слабины"),"slack loss");
        double referenceDistance=0,referenceForce=0;
        foreach(int fps in new[]{30,120}){
            TrialFight(4400,18);turnIn=.15;
            for(int i=0;i<fps*3;i++){
                mx=(int)(640+173*Math.Sin(i*3.0/fps));my=(int)(360-68*Math.Cos(i*4.0/fps));
                Step(1.0/fps);
            }
            Check(state==Play.Fight,"frame rate trial");
            if(fps==30){referenceDistance=distance;referenceForce=lineForce;}
            else Check(Math.Abs(distance-referenceDistance)<.35&&Math.Abs(lineForce-referenceForce)<.1,"30 vs 120 FPS");
        }
        TrialFight(3500,16);turnIn=.02;
        bool left=false,right=false,paid=false;
        for(int k=0;k<2000&&state==Play.Fight;k++){
            if(surge>0){Release();mx=640+(int)fishDir*228;my=471;}
            else{Press();mx=640;my=318;}
            Step(.02);left|=sideVelocity< -80;right|=sideVelocity>80;
            if(!paid&&spoolSpeed>1.3&&sideVelocity>0){Shot("fight");paid=true;}
        }
        Check(state==Play.Result&&left&&right&&paid,"turns & landing");
        log.AppendLine("reel curve / wheel / drag slip / rod flex / break / spool / slack / controlled landing / 30 vs 120 FPS OK");
        season=3;SelectWater(0);StartTrip();SetGear(8);
        for(int i=0;i<6;i++){
            ax=feetX=341+145*i;ay=feetY=i%2==0?388:529;
            Press();
            for(int j=0;j<800&&state==Play.Drill;j++){
                if(heat>.78)Release();if(heat<.15)Press();Step(.03);
            }
            Release();Press();Release();
            Check(TrapCount==Math.Min(5,i+1),"trap count "+i);
        }
        Check(holes[5].flag<0&&holes.Take(5).Select(h=>h.number).Distinct().Count()==5,"trap cap");
        VisitTrap(holes[4]);while(state==Play.Walk)Step(.05);
        VisitTrap(holes[4]);Check(TrapCount==4&&holes[4].flag<0,"remove trap");
        feetX=ax=holes[5].x;feetY=ay=holes[5].y;Press();Release();
        Check(Trap(5)==holes[5],"number reuse");
        foreach(Hole h in holes)if(h.flag>0){
            h.trapAge=TrapMinSoak+25;h.trapSettle=TrapMinSoak;
            h.trapPressure=0;h.trapThreshold=h.number==1?.001:5+h.number;
        }
        trapCalm=0;
        SetGear(7);ax=feetX=holes[4].x;ay=feetY=holes[4].y;Press();Release();
        for(int i=0;i<180;i++)Step(.04);
        Check(Trap(1).flag==0&&Trap(2).flag==1&&Trap(2).trapAge>TrapMinSoak+25,"traps in background");
        ResetRod();notice=0;Shot("five-traps");
        Hole first=Trap(1);int target=first.target;mx=(int)first.x+14;my=(int)first.y-64;ClickGame();
        Check(state==Play.Walk&&px==first.x&&py==first.y,"flag click");
        while(state==Play.Walk)Step(.04);
        Shot("trap-ready");mx=1064;my=117;ClickGame();Release();
        Check(state==Play.Fight&&species==target&&method==8&&TrapCount==4,"collect by number");
        Step(.25);Shot("trap-fight");ResetRod();
        foreach(Hole h in holes)if(h.flag>0){h.trapThreshold=h.trapPressure+.001;h.trapSettle=0;}
        for(int i=0;i<2800&&holes.Any(h=>h.flag>0);i++)Step(.04);
        Check(holes.Count(h=>h.flag==0)==4,"all flags up");PassTime();Check(TrapCount==0,"clear traps");
        log.AppendLine("5 independent tip-ups / sixth refused / number reuse / background / flag click / collect / time skip OK");
    }
}
