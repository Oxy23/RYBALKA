using System;
using System.Text;
using System.Windows.Forms;

partial class Game {
    void BalanceEchoFixture(int seed,bool sonar,bool high=false) {
        rand=new Random(seed);season=3;SelectWater(4);StartTrip();SetGear(7);
        upgrades[4]=1;sonarOn=sonar;
        px=ax=feetX=760;py=ay=feetY=408;holes.Add(new Hole(px,py));
        mx=640;my=510;handX=mx;handY=my;
        BeginWait();if(high)depth=Math.Max(.4,depth-.76);threshold=999999;Step(1.0/60);
        for(int i=0;i<600;i++)Step(1.0/60);
        Check(echoStage==0&&!descending&&state==Play.Wait,"no fish before settling gate");
        StartBalanceEcho(4);
    }

    // Exercise the real mouse/rod/sonar loop; only the initial arrival is forced.
    double[] BalanceEchoRun(int seed,int style,bool sonar,int fps,bool shot,bool high=false) {
        double dt=1.0/fps;
        BalanceEchoFixture(seed,sonar,high);
        double home=fishDepth, old=fishDepth, fastest=0,rise=0,follow=0,liftStart=-1,followDepth=0,spent=0;
        bool departed=false,ascended=false,cameClose=false,shotApproach=false,shotDrop=false;
        for(int i=0;i<fps*24&&state==Play.Wait;i++){
            double time=i*dt;
            // A single short flick attracts attention, then treat the mark as feedback.
            if(i==0)Twitch();
            if(echoStage==2&&liftStart<0){liftStart=time;followDepth=fishDepth;}
            if(style==1&&liftStart>=0)
                OnMouseMove(new MouseEventArgs(MouseButtons.None,0,640,510-(int)(50*Clamp(time-liftStart,0,4.0)),0));
            if(style==2&&i%(Math.Max(1,fps/3))==0&&time>2.6)
                OnMouseMove(new MouseEventArgs(MouseButtons.None,0,640,(i/(Math.Max(1,fps/3)))%2==0?130:641,0));
            Step(dt);
            if(fishDepth>0){
                if(state==Play.Wait)fastest=Math.Max(fastest,(old-fishDepth)/dt);
                old=fishDepth;
                rise=Math.Max(rise,home-fishDepth);
                if(liftStart>=0&&echoStage==2)follow=Math.Max(follow,followDepth-fishDepth);
            }
            ascended|=echoStage==1;
            cameClose|=echoStage==2;
            if(shot&&echoStage==2&&liftStart>=0&&time-liftStart>1.8&&!shotApproach){Shot("echo-balance-follow");shotApproach=true;}
            if(echoStage==3&&!departed){
                departed=true;spent=rise;
            }
            if(shot&&echoStage==3&&echoAge>1.65&&!shotDrop){Shot("echo-balance-drop");shotDrop=true;}
            if(departed&&echoStage==0)break;
        }
        Check(fastest<=.41,"fish must swim, never jump to lure");
        return new[]{state==Play.Bite?1:0,departed?1:0,ascended?1:0,cameClose?1:0,rise,follow,spent};
    }

    void BalanceEchoTests(StringBuilder report) {
        int gentle=0,jerk=0,noRise=0,half=0,follow=0,passive=0;
        int captured=0;
        for(int seed=120;seed<168;seed++){
            double[] f=BalanceEchoRun(seed,1,true,60,false),j=BalanceEchoRun(seed,2,true,60,false),p=BalanceEchoRun(seed,0,true,60,false);
            gentle+=(int)f[0];jerk+=(int)j[0];passive+=(int)p[0];
            if(p[1]>0&&p[2]==0&&p[4]<.08){
                noRise++;
                if(noRise==1){
                    BalanceEchoFixture(seed,true);Twitch();
                    for(int i=0;i<210&&echoStage!=3;i++)Step(1.0/60);
                    Shot("echo-balance-bottom");
                }
            }
            double[] h=BalanceEchoRun(seed,0,true,60,false,true);
            if(h[1]>0&&h[3]==0&&h[6]>.10)half++;
            if(f[3]>0&&f[5]>.28){
                follow++;
                if(captured==0&&f[1]>0){BalanceEchoRun(seed,1,true,60,true);captured++;}
            }
        }
        var a=BalanceEchoRun(124,1,true,60,false);
        var b=BalanceEchoRun(124,1,false,60,false);
        var c=BalanceEchoRun(124,1,true,120,false);
        for(int k=0;k<a.Length;k++)Check(Math.Abs(a[k]-b[k])<.0000001,"echo screen cannot change fish AI");
        for(int k=0;k<4;k++)Check(a[k]==c[k],"same balance reaction outcome across frame rates");
        Check(Math.Abs(a[4]-c[4])<.12,"follow distance consistent across frame rates");
        report.AppendLine("balance sonar / 48 forced arrivals: gentle "+gentle+" bites, pauses "+passive+", jerks "+jerk
            +", no ascent "+noRise+", early retreats "+half+", follows >28cm "+follow);
        Check(noRise>3&&half>1&&gentle>jerk&&gentle>0&&follow>3,"balance rise, partial rise, follow and refusal");
    }
}
