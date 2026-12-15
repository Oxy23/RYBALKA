using System;
using System.Drawing;

partial class Game {
    View3D tackleView;
    RodModel3D rodModel;
    internal int foregroundTriangles;
    View3D BeginTackleView(){
        if(tackleView==null)tackleView=new View3D();
        tackleView.Begin((float)(.77+.28*Daylight(hour)));
        return tackleView;
    }
    void FinishTackleView(View3D v){
        foregroundTriangles=v.DrawnTriangles;
        if(g==surface&&rawFrame!=null){
            g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
            v.FinishNative(rawFrame.pixels,rawFrame.info.width,-rawFrame.info.height,ratio,(int)ox,(int)oy);
        }else v.Finish(g);
    }
    void DisposeTackleView(){
        if(tackleView!=null){tackleView.Dispose();tackleView=null;}
    }
    static float SceneDistance(double y){
        return (float)(1.35+Math.Max(0,648-y)*.0102);
    }
    Basis3 HandAxis(V3 hand,V3 direction,bool ice){
        var b=Basis3.Along(hand,direction,-hand.Unit);
        if(ice)return new Basis3(hand,b.X,-b.Y,b.Z);
        // Roll a conventional reel toward the bottom-left as seen from the
        // player's off-axis camera, rather than facing into the right thumb.
        const float cosine=.980067f,sine=.198669f;
        return new Basis3(hand,b.X,b.Y*cosine-b.Z*sine,b.Z*cosine+b.Y*sine);
    }
    void FirstPerson(View3D shared=null){
        foregroundTriangles=0;
        if(state==Play.Result){
            if(LandingActive)RenderLandingFish3D(LandingProgress);
            return;
        }
        if(Winter&&!CloseIce){
            IceSurfaceCharacters3D();
            return;
        }
        bool fight=state==Play.Fight,onIce=CloseIce;
        if(fight)FishingWorldModels3D.WarmFish(group[species],species);
        double fx=fight?fishX:onIce?IceHoleViewX:state==Play.Ready||state==Play.Charge?ax:px;
        double fy=fight?fishY+(onIce?IceHoleViewY-481:0):onIce?IceHoleViewY:state==Play.Ready||state==Play.Charge?ay:py;
        WristPose pose=ScenicWrist(onIce,fight);
        if(onIce&&fight)pose.X-=(float)(Math.Max(0,pose.X-385)*EaseView((1.6-distance)/.7));
        double theta=pose.Angle*Math.PI/180;
        float length=onIce?264:method==1||method==10?361:method==0?380:method==4?357:method==9?309:339;
        float nearZ=onIce?.61f:.70f,farZ=onIce?1.26f:method==1?.2f+1.98f:2.08f;
        V3 ferrule=View3D.At(pose.X,pose.Y,nearZ);
        V3 straightTip=View3D.At(pose.X+(float)Math.Cos(theta)*length,pose.Y+(float)Math.Sin(theta)*length,farZ);
        V3 direction=(straightTip-ferrule).Unit;
        V3 hand=ferrule-direction*(onIce?.056f:.077f);
        Basis3 rig=HandAxis(hand,direction,onIce);
        var view=shared??BeginTackleView();
        if(rodModel==null)rodModel=new RodModel3D();
        float bend=(float)Clamp(viewBendSpring,0,1.12);
        float side=(float)Clamp(((fx-pose.X)-(straightTip.X/straightTip.Z*759+640-pose.X))*.26,-95,95);
        V3 tip=rodModel.DrawBlank(view,ferrule-direction*.007f,straightTip,onIce,method,bend,side,(float)CastTipRebound());
        PointF projectedTip=View3D.Project(tip);
        if(state==Play.Ready||state==Play.Charge){
            if(state==Play.Charge)DrawCastingGuide(projectedTip.X,projectedTip.Y);
            fx=projectedTip.X+8*Math.Sin(clock*2);fy=projectedTip.Y+85;
        }else if(state==Play.Air){
            double t=Clamp(elapsed/(lowCast?.38:.6),0,1);
            fx=projectedTip.X+(px-projectedTip.X)*t;fy=projectedTip.Y+(py-projectedTip.Y)*t-(lowCast?50:135)*Math.Sin(t*Math.PI);
        }
        if(onIce&&!fight)fx+=Clamp(sidePull*14+(MetalIce?across*4:0),-32,32);

        float castOpen=onIce?0:state==Play.Charge?(float)EaseView(elapsed/.18):
            state==Play.Air?(float)(1-EaseView((elapsed-.19)/.19)):0;
        Basis3 knob=FishingTackle3D.Draw(view,rig,onIce,method,viewReelAngle,viewReelTravel,castOpen);
        FishingHands3D.Draw(view,rig,onIce,onIce,false,1f);
        if(!onIce){
            if(viewSupport>.05&&viewReelContact<.25){
                float contact=(float)EaseView(viewSupport);
                V3 hold=rig.Point(new V3(-.14f,0,0))+new V3(-.15f*(1-contact),.14f*(1-contact),-.017f*(1-contact));
                FishingHands3D.Draw(view,new Basis3(hold,rig.X,rig.Y,rig.Z),true,false,false,contact);
            }
        }
        if(viewReelContact>.045){
            float contact=(float)EaseView(viewReelContact);
            V3 reach=knob.Origin+new V3((onIce?0f:-.16f)*(1-contact),(onIce?.245f:.145f)*(1-contact),-.03f*(1-contact));
            FishingHands3D.Draw(view,new Basis3(reach,knob.X,knob.Y,knob.Z),!onIce,onIce,true,contact);
        }
        bool dry=state==Play.Ready||state==Play.Charge;
        float castDistance=(float)Clamp(elapsed/(lowCast?.38:.60),0,1);
        float waterZ=dry?tip.Z+.045f:state==Play.Air?
            tip.Z+(SceneDistance(py)-tip.Z)*castDistance:onIce?1.59f:SceneDistance(fy);
        V3 baitPoint=View3D.At((float)fx,(float)fy,waterZ);
        if(fight){
            DrawSurfaceFight(fx,fy);
            if(distance<(onIce?.95:4.8)){
                float life=(float)Clamp(stamina,0,1);
                V3 fish=View3D.At((float)fx,(float)(fy-6-Math.Max(0,Math.Sin(clock*6))*13*life),waterZ);
                double yaw=viewFishYaw+Math.Sin(clock*5)*.31;
                Basis3 b=new Basis3(fish,new V3((float)Math.Cos(yaw),.08f,(float)Math.Sin(yaw)).Unit,
                    new V3(0,1,0),new V3(-(float)Math.Sin(yaw),0,(float)Math.Cos(yaw)));
                float fishLength=(float)Clamp(.22+Math.Sqrt(mass)*.14,.24,onIce?.58:1.04);
                baitPoint=FishingWorldModels3D.DrawFish(view,b,group[species],species,fishLength,clock*13,life,baitPoint.Y);
            }
        }else if(onIce){
            double wave=(clock*.73)%1;
            Oval(fx,fy+2,11+wave*26,3+wave*6,0xc3e6ee,(int)(64*(1-wave)),false,1);
        }else if(FishingNow&&UsesFloat){
            DrawFloatingTackle3D(view,(int)fx,(int)fy,waterZ);
        }else if(!FishingNow){
            RodModel3D.DrawTerminal(view,baitPoint,(float)(Math.Sin(clock*2.7)*.15),clock,ActiveLure);
        }else{
            Oval(fx,fy,39+Math.Sin(clock*4)*12+TakeForce*38,8,Light,154);
        }
        float slack=(float)(fight?Clamp(1-lineForce/.13,0,1)*41:(1-bend)*(FishingNow?Math.Min(26,Math.Abs(projectedTip.X-fx)*.086):0));
        V3 roller=FishingTackle3D.LineExit(rig,onIce,method,viewReelTravel,castOpen);
        rodModel.DrawLine(view,roller,tip,baitPoint,onIce,slack);
        FinishTackleView(view);
    }
    void DrawCatchPreview3D(){
        View3D view=BeginTackleView();
        double yaw=.22+.12*Math.Sin(clock*1.35);
        V3 centre=View3D.At(640,291,1.56f);
        V3 x=new V3((float)Math.Cos(yaw),-.025f,(float)Math.Sin(yaw)).Unit;
        V3 zv=new V3(-(float)Math.Sin(yaw),0,(float)Math.Cos(yaw));
        FishingWorldModels3D.DrawFish(view,new Basis3(centre,x,new V3(0,1,0),zv),group[species],species,.56f,clock*2,.09f);
        FinishTackleView(view);
    }
    void DrawCastingGuide(float tx,float ty){
        for(int i=1;i<17;i++){
            double t=i/17.0;
            Oval(tx+(ax-tx)*t,ty+(ay-ty)*t-(lowCast?46:123)*t*(1-t)*4,3.8,3.8,0xf2f5cf,(int)(78+82*t),true);
        }
    }
    void DrawFloatingTackle3D(View3D view,int x,int y,float z){
        bool take=state==Play.Bite;
        double travel=take?Clamp(elapsed/.55,0,1):0;
        double nibble=!take&&interest>threshold*.74?Math.Pow(Math.Max(0,Math.Sin(clock*10)),3)*8:0;
        float sink=(float)((2+2*Math.Sin(clock*3.1)+nibble+(take?(sideways?8+7*TakeForce:39*travel+4*TakeForce):0))*z*.00083);
        float lean=(float)(sideways&&take?takeDirection*.39*TakeForce:Math.Sin(clock*2)*.045);
        RodModel3D.DrawFloat(view,View3D.At(x,y,z),lean,sink);
        double r=take?30+75*(elapsed%1):36+Math.Sin(clock*4)*8;
        Oval(x,y,r,6+r*.12,Light,take?190:153);
        if(take&&sideways)for(int j=1;j<=4;j++)
            Oval(x-j*takeDirection*12*travel,y+j*2,22+j*10,8+j*4,Light,178-j*32);
    }
    void DrawSurfaceFight(double fx,double fy){
        double splash=Clamp(RunIntensity*stamina,0,1.3);
        double size=Clamp(52+Math.Sqrt(mass)*23,54,151);
        Oval(fx,fy,size,16+7*splash,Ink,117,true);
        for(int j=0;j<4;j++){
            double age=(clock*1.72+j*.25)%1,trail=(CloseIce?.13:.34)*sideVelocity*age;
            Oval(fx-trail,fy+age*7,15+size*age,6+age*(14+9*splash),Ice,(int)((1-age)*215));
        }
        if(splash<=.08)return;
        for(int j=0;j<11;j++){
            double age=(clock*2.9+j*.263)%1;
            double dx=Math.Sin(j*2.37)*size*.62*age,dy=4*age*(1-age)*(11+j%6*7)*splash;
            Oval(fx+dx-sideVelocity*.072*age,fy-dy,2+j%3,3+age*3,Light,(int)(235*(1-age)),true);
        }
    }
    void IceSurfaceCharacters3D(){
        if(state==Play.Drill){
            int x=(int)px,y=(int)py;
            Oval(x,y,52*drilled+9,17*drilled+6,Ink,204,true);
            var view=BeginTackleView();
            V3 bottom=View3D.At(x,y,SceneDistance(y));
            var down=new V3(.027f,.958f,-.285f).Unit;
            var z=new V3(0,.285f,.958f).Unit;
            var drill=new Basis3(bottom+down*(float)(.13*drilled),new V3(1,.02f,0).Unit,down,z);
            FishingWorldModels3D.DrawAuger(view,drill,.53f,drilled*59+clock*2.1,(float)drilled);
            for(int j=0;j<8;j++){
                double age=(clock*2.1+j*.21)%1;
                Oval(x+Math.Sin(j*2.2)*28*age,y-4*age*(1-age)*(18+j),2+j%3,3,Ice,(int)((1-age)*176),true);
            }
            FinishTackleView(view);
            return;
        }
        double destX=state==Play.Walk?px:ax,destY=state==Play.Walk?py:ay;
        double dist=Distance(feetX,feetY,destX,destY);
        for(double d=20;d<dist-12;d+=16)
            Oval(feetX+(destX-feetX)*d/dist,feetY+(destY-feetY)*d/dist,6,4,Ink,164,true);
        int xx=(int)feetX,yy=(int)feetY;
        if(state==Play.Walk||dist>27){
            Oval(xx,yy,40,15,0x223966,129,true);
            var view=BeginTackleView();
            V3 stance=View3D.At(xx,yy,SceneDistance(yy));
            V3 forward=new V3((float)(destX-feetX),0,(float)(feetY-destY-.01)).Unit;
            RodModel3D.DrawBoots(view,stance,forward,state==Play.Walk?(float)Math.Sin(clock*17):0);
            FinishTackleView(view);
            Tile(xx-36,yy-54,72,29,Ink);Txt("Вы",xx,yy-41,15,Light,true);
        }
    }
}
