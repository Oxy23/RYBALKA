using System;
using System.Text;
using System.IO;
using System.Linq;
partial class Game{
    double[] Replay(int m,int pixels,double seconds,double dt,int tier,int repetitions){
        ResetRod();season=3;SelectWater(4);SetGear(m);equipped[Balance?9:10]=tier;
        px=760;py=408;mx=640;my=510;handX=mx;handY=my;
        BeginWait();threshold=999;
        for(int i=0;i<19/dt;i++)Step(dt);
        double initial=lureDepth,horizontal=0,lift=0,peak=0,dim=1,logLift=0;
        for(double t=0;t<seconds*2*repetitions+3;t+=dt){
            double sweep=t<seconds*2*repetitions?1-Math.Abs((t/seconds)%2-1):0;
            my=510-(int)Math.Round(sweep*pixels);
            Step(dt);
            lift=Math.Max(lift,initial-lureDepth);
            peak=Math.Max(peak,strokePeak);
            horizontal=Math.Max(horizontal,Math.Abs(across));
            dim=Math.Min(dim,EchoGain(across,lureDepth));
            logLift=Math.Max(logLift,initial-lureLog[(logCount-1)%145]);
        }
        Check(Math.Abs(lureDepth-initial)<.055,"settling");
        return new[]{lift,horizontal,peak,dim,logLift,interest};
    }
    void BalanceTests(StringBuilder log){
        var legacy=File.ReadAllText(savePath).Trim().Split(new[]{' '}).Take(332).ToArray();
        legacy[7]="1";legacy[8]="2";legacy[9]="3";legacy[10]="1";
        File.WriteAllText(savePath,string.Join(" ",legacy));LoadProfile();
        Check(equipped[6]==3&&equipped[7]==6&&equipped[11]==9&&equipped[8]==3&&upgrades[4]==1,"legacy profile");
        log.AppendLine("old profile import OK");
        Array.Clear(equipped,0,GearKinds);
        for(int k=0;k<GearKinds;k++)owned[k]=1;
        int[] slots={0,6,7,8,9,10,11};
        menu=true;PanelMode(3);coins=20000; xp=Math.Max(xp,(int)AnglerXPFor(2));
        foreach(int slot in slots){
            ShopSelect(slot);
            int balance=coins;
            item=3;Buy();
            Check(Owns(slot,3)&&equipped[slot]==0&&coins==balance-Cost(slot,3),"buy into backpack "+slot);
            int remaining=coins;
            int stock=slot==LineSlot?LineStock(3):0;
            item=3;Buy();
            Check(equipped[slot]==0&&coins==remaining-(slot==LineSlot?Cost(slot,3):0),"repeat purchase "+slot);
            if(slot==LineSlot)Check(LineStock(3)==stock+LinePackMeters(3),"repeat spool packs");
            for(int j=1;j<10;j++)Check(Cost(slot,j)>Cost(slot,j-1),"price curve");
        }
        LoadProfile();Check(slots.All(i=>Owns(i,3)&&equipped[i]==0),"persist ownership separate from gear");
        ShopSelect(0);item=9;Shot("rod-shop");
        ShopSelect(9);item=7;Shot("lure-shop");
        coins=0;Buy();Check(!Owns(9,7)&&coins==0,"overspend");
        Array.Clear(equipped,0,GearKinds);
        method=2;double load=GearPressure(7200);
        equipped[0]=equipped[6]=equipped[8]=9;
        Check(GearPressure(7200)<load/2,"rig load");
        Array.Clear(equipped,0,GearKinds);
        var priceList=new StringBuilder("Рыба;Редкость;Минимум (монет);Средний размер (монет);Трофей от (г);Трофей от (монет);Синий трофей от (г);Синий трофей от (монет);Максимум (монет);Опыт за средний экземпляр (XP);Опыт за трофей на пороге (XP)\n");
        for(int i=0;i<CountFish;i++){
            int min=ValueOf(i,(int)(low[i]*1000)),max=ValueOf(i,(int)(high[i]*1000)),mid=ValueOf(i,(int)((low[i]+high[i])*500));
            Check(min<mid&&mid<max,"fish payout "+i);
            priceList.AppendLine(fish[i]+";"+Rarity(i)+";"+min+";"+mid+";"+trophyAt[i]+";"+ValueOf(i,trophyAt[i])+";"+blueAt[i]+";"+ValueOf(i,blueAt[i])+";"+max+";"+CatchExperience(i,(int)((low[i]+high[i])*500),false)+";"+CatchExperience(i,trophyAt[i],false));
        }
        File.WriteAllText("tests/prices.csv",priceList.ToString(),Encoding.UTF8);
        var products=new StringBuilder("Раздел;Модель;Характеристика;Цена;Уровень для покупки\n");
        for(int k=0;k<=12;k++)for(int j=0;j<ShopLimit(k);j++)products.AppendLine(category[k]+";"+ItemName(k,j)+";"+Stat(k,j)+";"+Cost(k,j)+";"+RequiredGearLevel(k,j));
        File.WriteAllText("tests/gear.csv",products.ToString(),Encoding.UTF8);
        menu=false;overlay=0;season=1;SelectWater(0);hour=6;weather=0;
        for(int id=0;id<2;id++){
            int i=id==0?6:3,food=i==6?6:0;
            double pit=Chance(i,816,423,food,7.85),other=Chance(i,568,449,food,1.15);
            Check(pit>other*2&&pit>Chance(i,816,423,food,1.5),"habitat");
            log.AppendLine(fish[i]+" habitat weight / deep "+pit.ToString("F2")+" shallow "+other.ToString("F2"));
        }
        for(int k=0;k<10;k++){
            SelectWater(k);
            foreach(Basin pit in basins[k])Check(Math.Abs(LakeDepth(pit.x,pit.y)-pit.max)<.01,"bathymetry "+k);
        }
        Check(ValueOf(0,350)<ValueOf(12,350),"rare fish");
        season=1;SelectWater(0);hour=6;weather=0;method=0;
        double income=0;
        for(int j=0;j<1000;j++){
            int i=Choose(668,532,0,1.5,false);
            int weight=CatchWeight(i,rand.NextDouble());
            income+=ValueOf(i,weight);
        }
        log.AppendLine("average gross / 1000 landed (lake worm): "+(income/1000).ToString("F1"));
        foreach(int m in new[]{7,11}){
            double[] slow=Replay(m,170,.95,1.0/60,0,1),fast=Replay(m,170,.115,1.0/60,0,1),shorter=Replay(m,60,.115,1.0/60,0,1);
            foreach(var r in new[]{slow,fast,shorter})log.AppendLine(gear[m]+" lift / lateral / peak / echo / scope / interest "+string.Join(" ",r.Select(v=>v.ToString("F3"))));
            Check(fast[2]>slow[2]*2&&fast[1]>slow[1]&&fast[4]>shorter[4]*1.3,"speed and amplitude");
            Check(fast[3]<slow[3],"lateral sweep leaves the sonar cone");
            double[] thirty=Replay(m,170,.22,1.0/30,0,1),highFps=Replay(m,170,.22,1.0/120,0,1);
            Check(Math.Abs(thirty[0]-highFps[0])<.05&&Math.Abs(thirty[1]-highFps[1])<.15,"frame independence");
        }
        double[] wide=Replay(7,150,.13,.01,8,1),thin=Replay(11,150,.13,.01,3,1);
        Check(wide[1]>thin[1]*2,"lure geometry");
        log.AppendLine("tackle / economy / bathymetry / winter physics OK");
    }
}
