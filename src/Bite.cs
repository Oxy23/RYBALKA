using System;
partial class Game {
    bool FishingNow {get{return state==Play.Wait||state==Play.Bite;}}
    bool UsesFloat {get{return method==0||method==5;}}
    double takeDirection,takeDepth,takeX,takeY,takeAcross;
    bool sideways;
    void Take(double window){
        grams=CatchWeight(species,rand.NextDouble());
        state=Play.Bite;elapsed=0;biteTime=StrikeWindow(window,Rank(species,grams));
        takeX=px;takeY=py;takeDepth=lureDepth;takeAcross=across;
        takeDirection=px<240?1:px>1040?-1:Math.Sin(clock*7+species)>0?1:-1;
        sideways=method==5||Math.Cos(clock*4.2+px)>.06;
    }
    double TakeForce{
        get{
            if(state!=Play.Bite)return 0;
            double tug=.73+.16*Math.Sin(elapsed*11)+.09*Math.Sin(elapsed*22);
            return (1-Math.Exp(-18*elapsed))*tug;
        }
    }
    void TakeStep(double dt){
        if(IceJig){
            fishDepth=lureDepth=Clamp(takeDepth+.17*TakeForce,.04,baseDepth-.02);
            across=fishAcross=takeAcross+takeDirection*.12*TakeForce;
            SampleEcho(dt);
        }else{
            double glide=sideways?Math.Min(1,elapsed/1.35):.05*TakeForce;
            px=Clamp(takeX+takeDirection*(UsesFloat?93*glide:23*TakeForce),105,1174);
            py=Clamp(takeY-(UsesFloat?12*glide:5*TakeForce),362,577);
        }
        if(elapsed<biteTime)return;
        // A missed take leaves the lure in the water.
        state=Play.Wait;elapsed=0;interest=0;threshold=2.2+rand.NextDouble()*3.2;
        if(IceJig){
            echoStage=3;echoAge=0;refusals++;vSpeed=hSpeed=0;
        }
    }
    void DrawBobber(int x,int y){
        bool take=state==Play.Bite;
        double travel=take?Clamp(elapsed/.55,0,1):0;
        double nibble=!take&&interest>threshold*.74?Math.Pow(Math.Max(0,Math.Sin(clock*10)),3)*8:0;
        int sink=(int)(2+2*Math.Sin(clock*3.1)+nibble+(take?(sideways?8+7*TakeForce:39*travel+4*TakeForce):0));
        int lean=(int)(sideways&&take?takeDirection*14*TakeForce:Math.Sin(clock*2)*2);
        // Only the part above the current waterline is visible.
        var old=g.Save();
        g.SetClip(new System.Drawing.Rectangle(x-42,y-64,84,66));
        Line(x,y+sink,x+lean,y+sink-38,Ink,6);
        Line(x,y+sink,x+lean,y+sink-37,0xff682f,3);
        Line(x+lean*.68,y+sink-26,x+lean*.82,y+sink-31,Light,4);
        int bx=x+lean/4;
        Oval(bx,y+sink-6,14,24,Ink,255,true);
        Oval(bx,y+sink-6,10,20,Light,255,true);
        Oval(bx,y+sink-10,10,12,0xff4021,255,true);
        g.Restore(old);
        double radius=take?30+75*(elapsed%1):36+Math.Sin(clock*4)*8;
        Oval(x,y,radius,6+radius*.12,Light,take?190:153);
        if(take&&sideways)for(int j=1;j<=4;j++){
            Oval(x-j*takeDirection*12*travel,y+j*2,22+j*10,8+j*4,Light,178-j*32);
        }
    }
}
