using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Linq;
partial class Game{
    void Shot(string name){
        using(Bitmap b=new Bitmap(1280,720)){
            using(Graphics graphics=Graphics.FromImage(b))Render(graphics);
            b.Save("tests/"+name+".png",System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    void Check(bool condition,string context){
        if(!condition)throw new Exception(context+" / "+place+" "+season+" "+method+" "+state+" "+note);
    }
    public void Tests(){
        var report=new StringBuilder();
        try{
            Shot("menu");PanelMode(4);Shot("locations");PanelMode(1);Shot("journal");PanelMode(2);Shot("help");PanelMode(3);Shot("shop");PanelMode(0);
            using(Bitmap sheet=new Bitmap(1100,1200)){
                using(Graphics graphics=Graphics.FromImage(sheet)){
                    g=graphics;
                    g.Clear(C(Panel));
                    for(int i=0;i<160;i++){
                        int x=i%10*110,y=i/10*75;
                        FishArt(i,x+55,y+34,99);
                        Txt(fish[i],x+55,y+65,10,Ice,true,0);
                    }
                }
                sheet.Save("tests/catalog.png",System.Drawing.Imaging.ImageFormat.Png);
            }
            Check(fish.Distinct().Count()==CountFish,"species");
            LowPolyFishCatalogTests(report);
            using(var tipUp=new Game(true))tipUp.TipUpHotkeyTests(report);
            using(var waterGuide=new Game(true))waterGuide.WaterSpeciesGuideTests(report);
            bool[] possible=new bool[CountFish];
            int setups=0;
            for(int p=0;p<10;p++)for(int s=0;s<4;s++){
                season=s;SelectWater(p);StartTrip();
                Check(Options.IndexOf((char)('0'+method))>=0,"default");
                if(s==1&&p==0){Shot("summer");bathymetry=true;ax=816;ay=423;Shot("map-depth");bathymetry=false;}
                if(s==3&&p==9)Shot("sea");
                foreach(char ch in Options){
                    SetGear(ch-'0');
                    bool reachableOnMethod=false;
                    foreach(char food in FoodOptions){
                        bait=FoodId(food);
                        bool valid=false;
                        foreach(int i in local[p])if(Chance(i,720,460,bait,2)>0){possible[i]=true;valid=true;}
                        if(valid){reachableOnMethod=true;setups++;}
                    }
                    Check(reachableOnMethod,"some realistic bait remains available for method on this water");
                }
                report.AppendLine(places[p]+" / "+seasons[s]+" / "+local[p].Length+" species / "+Options);
            }
            Check(possible.All(b=>b),"unreachable "+string.Join(",",fish.Where((n,i)=>!possible[i])));
            report.AppendLine(setups+" combinations / all 160 reachable");
            for(int m=0;m<12;m++){
                season=m>=6&&m<=8||m==11?3:2;SelectWater(m==9||m==10?9:0);StartTrip();SetGear(m);
                // This smoke test requires landing at least one fish with
                // each technique, not landing a 30 kg sea fish on a starter
                // outfit. Break, drag and spool exhaustion have their own tests.
                int[] smokeMarineSlots={5,6,7,8};
                int[] smokeGear=null,smokeOwned=null;
                if(Sea){
                    smokeGear=smokeMarineSlots.Select(slot=>equipped[slot]).ToArray();
                    smokeOwned=smokeMarineSlots.Select(slot=>owned[slot]).ToArray();
                    foreach(int slot in smokeMarineSlots){owned[slot]|=1<<8;equipped[slot]=8;}
                }
                if(Winter){
                    upgrades[4]=1;
                    Press();Release();
                    Check(state==Play.Walk,"walking");
                    for(int t=0;t<200&&state==Play.Walk;t++)Step(.03);
                    Press();
                    for(int j=0;j<800&&state==Play.Drill;j++){
                        if(heat>.78)Release();if(heat<.15)Press();Step(.03);
                        if(m==6&&j==45)Shot("drill");
                    }
                    Check(holes.Count==1,"missing hole");Release();Press();Release();
                    if(m==8){
                        for(int j=0;j<20000&&holes[0].flag>0;j++)Step(.03);
                        Check(holes[0].flag==0,"flag");
                        Shot("flag");Press();Release();
                    }
                }else{Press();Step(Goal/1.03);Release();Step(.61);}
                if(m==0)Shot("waiting");
                for(int j=0;j<30000&&(state==Play.Wait||m!=8&&state==Play.Ready);j++){
                    if(state==Play.Ready){
                        Press();if(state==Play.Charge)Step(Goal/1.03);Release();if(state==Play.Air)Step(.61);
                    }
                    if(IceJig&&j==470)Shot("sonar"+m);
                    if(ActiveLure){
                        if(method==2){if(j%48<24)Press();else Release();}
                        else if(j%(method==6?83:method==7?127:IceJig?107:59)==0){if(method==4){Press();Step(.25);Release();}else Twitch();}
                    }
                    Step(.03);
                }
                Release();
                if(m!=8){
                    Check(state==Play.Bite,"no bite");if(IceJig)report.AppendLine("approaches "+visits+" retreats "+refusals);
                    if(m==2){Step(.18);Shot("bite");}if(m==0){Step(.6);Shot("float-bite");}
                    Twitch();
                }
                Check(state==Play.Fight,"hook");
                for(int j=0;j<2400&&state==Play.Fight;j++){
                    if(surge>0||tension>.84)Release();else Press();
                    Step(.03);
                    if(m==2&&j==48)Shot("fight");
                }
                Check(state==Play.Result,"landing "+Weight(grams)+" remaining "+distance+" stamina "+stamina);
                if(m==9){Step(LandingDuration+.01);Shot("result");}
                report.AppendLine(gear[m]+" -> "+fish[species]+" "+Weight(grams));
                Claim(m%2==0);Release();
                if(smokeGear!=null){
                    for(int i=0;i<smokeMarineSlots.Length;i++){
                        equipped[smokeMarineSlots[i]]=smokeGear[i];owned[smokeMarineSlots[i]]=smokeOwned[i];
                    }
                    Save();
                }
            }
            int balance=coins;coins=0;LoadProfile();Check(coins==balance&&total==12,"save");
            GoHome();coins=80;upgrades[4]=0;PanelMode(3);ShopSelect(12);Shot("checkPurchase");
            mx=1000;my=496;ClickGame();
            Check(coins==10&&upgrades[4]==1,"purchase");
            coins=0;upgrades[4]=0;LoadProfile();
            Check(coins==10&&upgrades[4]==1,"device save");
            report.AppendLine("device purchase & save OK");
            season=3;SelectWater(4);StartTrip();SetGear(7);ax=760;ay=385;px=ax;py=ay;
            holes.Add(new Hole(ax,ay));feetX=ax;feetY=ay;
            int approaches=0,turned=0,zander=0;
            for(int run=0;run<30;run++){
                ResetRod();SetGear(run%2==0?7:11);Press();Release();
                for(int j=0;j<10500&&state==Play.Wait;j++){
                    if(j%(method==7?127:113)==0)Twitch();
                    Step(.03);
                    if(run==0&&j==170)Shot("zander");
                }
                if(state==Play.Bite&&species==6)zander++;
                approaches+=visits;turned+=refusals;
            }
            Check(zander>0&&turned>0&&turned<approaches,"sonar behavior");
            report.AppendLine("winter trials / 30: approaches "+approaches+" retreats "+turned+" zander bites "+zander);
            ResetRod();season=1;SelectWater(0);StartTrip();SetGear(2);
            Shot("test-input");
            var leftInput=new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Left,1,710,465,0);
            var rightInput=new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Right,1,510,330,0);
            OnMouseDown(leftInput);Step(.54);OnMouseUp(leftInput);Step(.64);
            Check(state==Play.Wait,"cast mouse");
            OnMouseDown(leftInput);Step(.3);Check(lineLeft<1&&held,"reel mouse");
            OnMouseMove(rightInput);Step(.1);Check(handX<550&&handY<360,"rod move");
            OnMouseDown(rightInput);Check(twitched==0&&held&&state==Play.Wait,"twitch while reeling");
            OnMouseUp(rightInput);Check(held,"right up");
            species=6;Take(2);elapsed=.15;OnMouseDown(rightInput);
            Check(state==Play.Fight&&held,"right hook");OnMouseUp(leftInput);Check(!held,"left up");
            ResetRod();season=3;SelectWater(4);StartTrip();SetGear(7);px=feetX=ax=760;py=feetY=ay=385;
            holes.Add(new Hole(ax,ay));Press();Release();
            double before=depth;OnMouseDown(leftInput);Step(.21);OnMouseUp(leftInput);
            Check(depth<before,"ice left");
            before=depth;OnMouseWheel(new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.None,0,710,465,120));
            Check(depth<before,"ice wheel");OnMouseDown(rightInput);
            Check(kickAge==0,"ice right");
            report.AppendLine("mouse aiming / reeling / twitch / strike / depth OK");
            BalanceTests(report);
            using(var ice=new Game(true))ice.BalanceEchoTests(report);
            using(var sonarConcept=new Game(true))sonarConcept.SounderDisplayTests(report);
            using(var zanderTest=new Game(true))zanderTest.ZanderOnIceTests(report);
            using(var vibMotion=new Game(true))vibMotion.VibMotionTests(report);
            using(var echo=new Game(true))echo.BottomEchoTests(report);
            using(var reel=new Game(true))reel.ReelContinueTests(report);
            using(var net=new Game(true))net.NetLandingTests(report);
            using(var gaff=new Game(true))gaff.GaffLandingTests(report);
            CombatTests(report);
            using(var fight=new Game(true))fight.FightDifficultyTests(report);
            using(var economy=new Game(true))economy.EconomyTests(report);
            using(var pacing=new Game(true))pacing.BitePacingTests(report);
            using(var retrieveHud=new Game(true))retrieveHud.RetrieveHudTests(report);
            using(var waterPhysics=new Game(true))waterPhysics.WaterPhysicsTests(report);
            using(var lure=new Game(true))lure.LureSetTests(report);
            using(var portraits=new Game(true))portraits.BaitPortraitTests(report);
            using(var newShop=new Game(true))newShop.BaitShopRegressionTests(report);
            using(var naturalShop=new Game(true))naturalShop.NaturalBaitShopTests(report);
            using(var diet=new Game(true))diet.BaitPreferenceTests(report);
            using(var rhythm=new Game(true))rhythm.FishRhythmTests(report);
            using(var ecologyTest=new Game(true))ecologyTest.VerifySpeciesEcology(report);
            using(var terrain=new Game(true))terrain.SectorTerrainTests(report);
            using(var footprint=new Game(true))footprint.WaterFootprintTests(report);
            using(var travel=new Game(true))travel.SectorTravelTests(report);
            using(var landscapes=new Game(true))landscapes.LandscapeTests(report);
            using(var rods=new Game(true))rods.MultipleRodTests(report);
            using(var cinematic=new Game(true))cinematic.CinematicVisualTests(report);
            using(var hud=new Game(true))hud.CinematicHudTests(report);
            using(var progression=new Game(true))progression.ProgressionTests(report);
            DisplayTests(report);
            string[] windowsBench=null;
            // Keep hardware timing out of correctness gates, but produce
            // real native GDI measurements in the Windows verification job.
            if(Environment.OSVersion.Platform==PlatformID.Win32NT){
                using(var perf=new Game(true))perf.Benchmark();
                if(File.Exists("tests/bench.txt"))windowsBench=File.ReadAllLines("tests/bench.txt");
            }
            TrophyTests(report);
            using(var commerce=new Game(true))commerce.CommerceTests(report);
            using(var assembly=new Game(true))assembly.AssemblyTests(report);
            using(var angler=new Game(true))angler.AnglerProfileTests(report);
            if(windowsBench!=null){
                report.AppendLine("Native Windows rendering benchmark (VM, uncapped):");
                foreach(string line in windowsBench.Skip(Math.Max(0,windowsBench.Length-6)))report.AppendLine(line);
            }
            report.AppendLine("PASS");
        }catch(Exception e){report.AppendLine(e.ToString());Environment.ExitCode=1;}
        File.WriteAllText("tests/report.txt",report.ToString());
    }
}
