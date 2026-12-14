using System;
using System.Linq;
using System.Text;

partial class Game {
    void BaitPreferenceTests(StringBuilder log){
        int smallLive=Array.IndexOf(foods,"Малёк плотвы");
        int maggot=Array.IndexOf(foods,"Белый опарыш");
        int spinner=Array.IndexOf(foods,"Серебряная оса");
        int heavySpinner=Array.IndexOf(foods,"Речная центрифуга");
        int shallowPlug=Array.IndexOf(foods,"Воблер «Мелководье»");
        int deepPlug=Array.IndexOf(foods,"Воблер «Глубокая бровка»");
        Check(new[]{smallLive,maggot,spinner,heavySpinner,shallowPlug,deepPlug}.All(ValidBait),"named bait fixtures exist");
        int[] live=Enumerable.Range(0,foods.Length).Where(i=>BaitBase(i)==5).ToArray();
        Check(live.Length>=2&&live.Contains(smallLive),"live bait variants");
        for(int p=0;p<places.Length;p++)for(int s=0;s<seasons.Length;s++){
            season=s;SelectWater(p);
            hour=7;weather=0;
            foreach(int id in live){
                foreach(int peaceful in new[]{0,1,2,3,7,10,16,20,34,35,36,64,129,130,131,137})
                    Check(Chance(peaceful,760,450,id,2)==0,"peaceful fish cannot strike live fish "+fish[peaceful]);
                for(int j=0;j<20;j++){
                    int hit=Choose(760,450,id,2,j==0);
                    Check(hit<0||TakesLiveFish(hit)&&local[place].Contains(hit),"fallback cannot escape live fish whitelist");
                }
            }
        }

        season=1;SelectWater(0);hour=7;weather=0;
        Check(Chance(3,760,450,maggot,3)>0&&Chance(3,760,450,2,3)>0,"bream takes white and starter maggots");
        Check(Chance(5,760,450,5,2)>0&&Chance(6,760,450,smallLive,3)>0,"pike and zander take live fish");
        Check(Chance(4,760,450,smallLive,2)>Chance(4,760,450,5,2),"small baitfish favors perch");
        Check(Chance(6,760,450,5,3)>Chance(6,760,450,smallLive,3),"larger live bait favors larger zander");

        season=1;SelectWater(2);SetGear(2);hour=8;
        double lightTrout=Chance(8,340,454,spinner,.8),heavyTrout=Chance(8,340,454,heavySpinner,.8);
        Check(lightTrout>heavyTrout*1.1&&heavyTrout>0,"small spinner better for stream trout without eliminating heavy alternative");
        season=2;SelectWater(0);SetGear(2);hour=7;
        double lightPike=Chance(5,816,423,spinner,2),heavyPike=Chance(5,816,423,heavySpinner,2);
        Check(heavyPike>lightPike*1.25,"larger spinner stands out to pike");
        double near=Chance(5,816,423,deepPlug,.6)/Chance(5,816,423,shallowPlug,.6);
        double deep=Chance(5,816,423,deepPlug,3.8)/Chance(5,816,423,shallowPlug,3.8);
        Check(deep>near*1.25,"deep-diving plug advantage changes with presentation depth");
        season=2;SelectWater(9);SetGear(10);hour=9;
        Check(Chance(112,730,430,5,4)>0&&Chance(122,730,430,5,4)>0&&Chance(156,730,430,5,4)>0,
              "marine live bait retains cod, halibut and tuna");

        // A temporary test lake containing only peaceful species exercises the
        // real no-catch path, not an artificial reroll of a predetermined bite.
        season=1;SelectWater(0);int[] keep=local[0];local[0]=new[]{0,1,3,7,10};
        try{
            Check(Choose(720,455,5,2,false)==-1&&Choose(720,455,smallLive,2,true)==-1&&Rate(720,455,5,2)==0,
                  "no eligible fish means no weighted or likely catch");
            SetGear(5);bait=smallLive;menu=false;overlay=0;paused=false;px=ax=720;py=ay=455;
            BeginWait();
            for(int j=0;j<4600;j++)Step(.05);
            Check(state==Play.Wait&&interest==0,"no open-water false bite when eligible pool is empty");

            season=3;SelectWater(0);SetGear(8);ResetRod();holes.Clear();
            Hole small=new Hole(520,440),ordinary=new Hole(765,452);
            holes.Add(small);holes.Add(ordinary);
            bait=smallLive;feetX=ax=small.x;feetY=ay=small.y;Press();Release();
            bait=5;feetX=ax=ordinary.x;feetY=ay=ordinary.y;Press();Release();
            Check(small.trapBait==smallLive&&ordinary.trapBait==5,"two tip-ups retain their individual live bait");
            for(int j=0;j<4600;j++)Step(.05);
            Check(small.flag>0&&ordinary.flag>0&&small.target<0&&ordinary.target<0,"empty eligible pool cannot trigger tip-up flags");
        }finally{local[0]=keep;}
        log.AppendLine("Bait selection / natural diets / strict live-fish whitelist / named lures and depth / independent tip-up bait OK");
    }
}
