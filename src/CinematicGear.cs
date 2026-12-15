using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Game {
    const int IceHoleViewX=610,IceHoleViewY=527;
    Bitmap bareGrip,glovedGrip,crushedIce,bareCrank,iceReelDisk,reelingHand;
    static readonly Rectangle CrankBounds=new Rectangle(16,229,91,96);
    static readonly PointF[] CrankSilhouette={
        new PointF(80,235),new PointF(100,242),new PointF(97,250),new PointF(88,260),
        new PointF(83,273),new PointF(85,288),new PointF(76,306),new PointF(57,317),new PointF(33,319),
        new PointF(22,306),new PointF(23,285),new PointF(46,275),new PointF(65,275),new PointF(69,255),new PointF(75,245)
    };
    const float SummerFerruleX=39.8f/480f,SummerFerruleY=34.6f/480f,SummerNativeAxis=-140.7f;
    const float WinterFerruleX=.936f,WinterFerruleY=.082f,WinterNativeAxis=-55;
    const float SummerGripWidth=388,WinterGripWidth=405;
    const float CrankX=88/480f,CrankY=243/480f,KnobX=43/480f,KnobY=301/480f;
    double viewReelAngle,viewReelSpeed,viewReelContact;
    void StepScenicReel(double dt){
        if(dt<=0)return;
        // Visual inertia only: none of these quantities feed into fishing physics.
        bool turns=held&&(state==Play.Wait||state==Play.Fight);
        double contactGoal=turns||viewReelSpeed>72?1:0;
        viewReelContact+=(contactGoal-viewReelContact)*(1-Math.Exp(-dt*(turns?17:10)));
        double target=turns?(ShiftHeld?490:304):0;
        if(!Winter)target*=EaseView((viewReelContact-.45)/.43);
        viewReelSpeed+=(target-viewReelSpeed)*(1-Math.Exp(-dt*17));
        if(viewReelSpeed>.3)viewReelAngle=(viewReelAngle+viewReelSpeed*dt)%360;
    }
    struct WristPose {
        public float X,Y,Angle;
        public WristPose(float x,float y,float angle){X=x;Y=y;Angle=angle;}
    }
    void LoadCinematicGear(){
        bareGrip=SceneResource("grip-summer.png");
        glovedGrip=SceneResource("grip-winter.png");
        crushedIce=SceneResource("hole-ice.png");
        reelingHand=SceneResource("grip-reeling.png");
        PrepareReelLayers();
    }
    void PrepareReelLayers(){
        if(bareGrip!=null){
            float q=bareGrip.Width/480f;
            Rectangle part=Rectangle.Ceiling(new RectangleF(CrankBounds.X*q-1,CrankBounds.Y*q-1,CrankBounds.Width*q+3,CrankBounds.Height*q+3));
            var body=new Bitmap(bareGrip.Width,bareGrip.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            bareCrank=new Bitmap(part.Width,part.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using(var gBody=Graphics.FromImage(body))
            using(var gCrank=Graphics.FromImage(bareCrank))
            using(var outline=new GraphicsPath()){
                var p=(PointF[])CrankSilhouette.Clone();
                for(int i=0;i<p.Length;i++)p[i]=new PointF(p[i].X*q,p[i].Y*q);
                outline.AddPolygon(p);
                gBody.SetClip(outline,CombineMode.Exclude);gBody.DrawImageUnscaled(bareGrip,0,0);
                using(var shift=new Matrix()){
                    shift.Translate(-part.X,-part.Y);outline.Transform(shift);
                    gCrank.SetClip(outline);gCrank.DrawImageUnscaled(bareGrip,-part.X,-part.Y);
                }
            }
            bareGrip.Dispose();bareGrip=body;
        }
        if(glovedGrip!=null){
            int d=(int)Math.Ceiling(glovedGrip.Width*.122f);
            int x=(int)Math.Round(glovedGrip.Width*.837f-d*.5f),y=(int)Math.Round(glovedGrip.Height*.182f-d*.5f);
            iceReelDisk=new Bitmap(d,d,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using(var wheel=Graphics.FromImage(iceReelDisk))
            using(var ellipse=new GraphicsPath()){
                ellipse.AddEllipse(0,0,d,d);wheel.SetClip(ellipse);wheel.DrawImageUnscaled(glovedGrip,-x,-y);
            }
        }
    }
    static double EaseView(double t){
        t=Clamp(t,0,1);return t*t*(3-2*t);
    }
    WristPose ScenicWrist(bool onIce,bool fighting){
        double x=onIce?374:982,y=onIce?506:514;
        double horizontal=Clamp((handX-640)/640,-1,1);
        double vertical=Clamp((390-handY)/390,-1,1);
        x+=horizontal*(onIce?71:55);
        y-=vertical*(onIce?41:34);
        double angle=(onIce?-43:-130)+horizontal*(onIce?6:18)-vertical*13*(onIce?1:-1);
        double breathe=Math.Sin(clock*2.35);
        y+=breathe*(onIce?1.4:2.1);
        angle+=Math.Sin(clock*1.45)*(onIce?.7:1.2);
        if(!onIce&&(state==Play.Charge||state==Play.Air)){
            double load=EaseView(power);
            double forward=0,settle=0;
            if(state==Play.Air){
                double t=Clamp(elapsed/(lowCast?.38:.6),0,1);
                load*=1-EaseView(t/.30);
                forward=EaseView(t/.29)*(1-EaseView((t-.34)/.66));
                settle=Math.Sin(t*Math.PI*5)*t*(1-t)*.9;
            }
            x+=load*64-forward*47;
            y+=load*20-forward*31+settle*8;
            angle+=load*(lowCast?18:33)-forward*(lowCast?13:21)+settle*17;
        }
        if(twitched<.46){
            double strike=Math.Pow(Math.Sin(Math.PI*Clamp(twitched/.46,0,1)),.92);
            y-=strike*(onIce?32:38);
            angle+=strike*(onIce?-15:18);
        }
        if(fighting){
            double hook=EaseView(elapsed/.18);
            x+=Clamp(sideVelocity*.026,-19,19)*hook;
            y-=hook*(19+17*Clamp(rodFlex,0,1));
            angle+=hook*(onIce?-11:13);
        }
        if(held&&(state==Play.Wait||fighting)){
            // Rod, sleeve and hand rock as a unit while winding. The line and rod
            // curvature still read live physics; no gameplay values are modified.
            double phase=clock*(ShiftHeld?15.7:9.5);
            double amount=EaseView(state==Play.Wait?Math.Min(elapsed,.5)/.5:elapsed/.25);
            x+=Math.Sin(phase)*4.2*amount;
            y+=Math.Cos(phase)*3.1*amount;
            angle+=Math.Sin(phase)*1.6*amount;
        }
        return new WristPose((float)x,(float)y,(float)angle);
    }
    void DrawScenicGrip(WristPose pose,bool onIce){
        Bitmap img=onIce?glovedGrip:bareGrip;
        if(img==null){
            double a=pose.Angle*Math.PI/180;
            double vx=Math.Cos(a),vy=Math.Sin(a);
            Line(pose.X-vx*176,pose.Y-vy*176,pose.X,pose.Y,0x101715,33);
            Line(pose.X-vx*156,pose.Y-vy*156,pose.X-vx*4,pose.Y-vy*4,onIce?0x303a40:0x9a784e,24);
            return;
        }
        // Calibrated against the tip of the grip sprite, not against its crop.
        // Art is isolated from the blank so its angle can follow the same live tangent.
        float tipX=onIce?WinterFerruleX:SummerFerruleX,tipY=onIce?WinterFerruleY:SummerFerruleY;
        float nativeAngle=onIce?WinterNativeAxis:SummerNativeAxis;
        float w=onIce?WinterGripWidth:SummerGripWidth,h=w*img.Height/img.Width;
        var snap=g.Save();
        g.TranslateTransform(pose.X,pose.Y);g.RotateTransform(pose.Angle-nativeAngle);
        var mode=g.InterpolationMode;
        g.InterpolationMode=InterpolationMode.HighQualityBilinear;
        RectangleF dst=new RectangleF(-tipX*w,-tipY*h,w,h);
        g.DrawImage(img,dst);
        float cx=dst.X+dst.Width*(onIce?.837f:CrankX),cy=dst.Y+dst.Height*(onIce?.182f:CrankY);
        Bitmap moving=onIce?iceReelDisk:bareCrank;
        if(moving!=null){
            // The moving parts are small, pre-masked native sprites. Only
            // these light layers turn; the handle and glove stay rigidly linked.
            var wheel=g.Save();
            g.TranslateTransform(cx,cy);g.RotateTransform((float)viewReelAngle);
            float dw=dst.Width*moving.Width/img.Width,dh=dst.Height*moving.Height/img.Height;
            float xx=onIce?-dw*.5f:dst.Width*(CrankBounds.X-88)/480f;
            float yy=onIce?-dh*.5f:dst.Height*(CrankBounds.Y-243)/480f;
            if(!onIce){xx-=dst.Width/img.Width;yy-=dst.Height/img.Height;}
            g.DrawImage(moving,new RectangleF(xx,yy,dw,dh));
            g.Restore(wheel);
            if(!onIce&&Math.Abs(viewReelAngle)>1){
                Oval(cx,cy,dst.Width*.018,dst.Width*.015,0x443b31,255,true);
                Oval(cx-.7,cy-.5,dst.Width*.015,dst.Width*.013,0xbda288,165,false,1);
            }
        }
        g.InterpolationMode=mode;g.Restore(snap);
        if(!onIce)DrawReelingHand(pose,dst);
    }
    PointF ScenicCrankKnob(WristPose pose,RectangleF dst){
        double phase=viewReelAngle*Math.PI/180;
        double nrX=(KnobX-CrankX)*dst.Width,nrY=(KnobY-CrankY)*dst.Height;
        double dx=dst.X+dst.Width*CrankX+nrX*Math.Cos(phase)-nrY*Math.Sin(phase);
        double dy=dst.Y+dst.Height*CrankY+nrX*Math.Sin(phase)+nrY*Math.Cos(phase);
        double tilt=(pose.Angle-SummerNativeAxis)*Math.PI/180;
        return new PointF((float)(pose.X+dx*Math.Cos(tilt)-dy*Math.Sin(tilt)),(float)(pose.Y+dx*Math.Sin(tilt)+dy*Math.Cos(tilt)));
    }
    void DrawReelingHand(WristPose pose,RectangleF dst){
        if(reelingHand==null||viewReelContact<.045)return;
        PointF knob=ScenicCrankKnob(pose,dst);
        double reach=EaseView(viewReelContact);
        double idle=1-reach;
        // Approach from below frame, take the moving knob, and only then
        // follow its orbit. Wrist remains facing the player, not spinning.
        float x=knob.X-(float)(idle*193);
        float y=knob.Y+(float)(idle*178);
        float lean=(float)((pose.Angle+130)*.22+Math.Sin(viewReelAngle*Math.PI/180)*7+idle*11);
        const float u=.854f,v=.211f;
        const float w=229;
        float h=w*reelingHand.Height/reelingHand.Width;
        var snap=g.Save();
        g.TranslateTransform(x,y);g.RotateTransform(lean);
        g.InterpolationMode=InterpolationMode.HighQualityBilinear;
        g.DrawImage(reelingHand,new RectangleF(-u*w,-v*h,w,h));
        g.Restore(snap);
    }
    PointF[] DrawScenicBlank(WristPose pose,bool onIce,double flex,double targetX,double targetY,bool fighting){
        const int steps=40;
        PointF[] p=new PointF[steps+1];
        PointF[] eyes=new PointF[onIce?4:6];
        double a=pose.Angle*Math.PI/180,vx=Math.Cos(a),vy=Math.Sin(a);
        // Insert the carbon tube under the ferrule face. For the first few
        // centimeters its centerline is straight and collinear with the grip.
        p[0]=new PointF((float)(pose.X-vx*2.7),(float)(pose.Y-vy*2.7));
        double len=onIce?277:method==1||method==10?366:method==0?392:method==4?359:method==9?315:344;
        double taper=onIce?7.3:method==4?6.6:method==0?7.9:method==9?11.2:9;
        double bend=Clamp(flex,0,1);
        double lateral=Clamp((targetX-pose.X-vx*len)*.26,-98,98)*bend;
        double drop=(onIce?99:146)*bend+Clamp(targetY-pose.Y,-40,95)*.16*bend;
        for(int i=1;i<=steps;i++){
            double t=i/(double)steps;
            double free=Math.Max(0,(t-.09)/.91);
            double q=free*free*free*(onIce?.80+free*.20:.60+free*.40);
            p[i]=new PointF((float)(pose.X+vx*len*t+lateral*q),(float)(pose.Y+vy*len*t+drop*q+(onIce?9:5)*free*free));
        }
        for(int i=1;i<=steps;i++){
            double t=i/(double)steps;PointF a0=p[i-1],a1=p[i];
            float width=(float)(taper*(1-t)*(1-t*.23)+1.4);
            Line(a0.X,a0.Y,a1.X,a1.Y,0x121918,width+1.55f);
            int surface=onIce&&t>.78?0xdf683e:onIce?0x38434a:method==4?0x5e4d3c:method==9?0x303f48:0x344339;
            if(!onIce&&(method==1||method==10)&&t>.88)surface=0xa89751;
            Line(a0.X,a0.Y,a1.X,a1.Y,surface,width);
            Line(a0.X-.75,a0.Y-1.08,a1.X-.75,a1.Y-1.08,onIce&&t>.78?0xf9aa66:0xbab9a5,Math.Max(1f,width*.20f),188);
        }
        for(int j=0;j<eyes.Length;j++){
            int i=(int)Math.Round((.29+.71*j/(eyes.Length-1))*steps);
            PointF pt=p[i],prev=p[Math.Max(0,i-2)];
            double dx=pt.X-prev.X,dy=pt.Y-prev.Y,norm=Math.Max(1,Math.Sqrt(dx*dx+dy*dy));
            double nx=Math.Abs(dy)/norm*Math.Sign(dx),ny=Math.Abs(dx)/norm;
            double sz=i==steps?2.5:(onIce?4.6:6.5)*(1-i/(double)steps*.63)+.5;
            if(i==steps){nx*=.6;ny*=.6;}
            double cx=pt.X+nx*(sz+1),cy=pt.Y+ny*(sz+1);
            Line(pt.X,pt.Y,cx,cy,0x19211e,1.45f);
            Oval(cx,cy,sz*1.55,sz*1.86,0x0f1716,254,false,Math.Max(1.05f,(float)sz/3.5f));
            Oval(cx-.25,cy-.25,sz*1.33,sz*1.63,0xcfdbd3,163,false,.72f);
            eyes[j]=new PointF((float)cx,(float)cy);
            if(j>0)Line(eyes[j-1].X,eyes[j-1].Y,eyes[j].X,eyes[j].Y,onIce?0xc1dbdd:0xb6c4a0,1,153);
        }
        return eyes;
    }
    void DrawLineToWater(PointF tip,double x,double y,double slack,bool onIce){
        using(var under=new Pen(C(0x102734,96),onIce?1.85f:2.05f))
        using(var leader=new Pen(C(onIce?0xe4f0f3:0xe0e5b7,onIce?216:206),onIce?1.04f:1.15f)){
            foreach(var pen in new[]{under,leader})
                g.DrawBezier(pen,tip.X,tip.Y,tip.X+(float)(x-tip.X)*.29f,tip.Y+(float)(y-tip.Y)*.37f+(float)slack,
                    tip.X+(float)(x-tip.X)*.71f,tip.Y+(float)(y-tip.Y)*.78f+(float)slack,(float)x,(float)y);
        }
    }
}
