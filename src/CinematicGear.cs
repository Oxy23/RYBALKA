using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Game {
    const int IceHoleViewX=610,IceHoleViewY=527;
    Bitmap bareGrip,glovedGrip,crushedIce,iceReelDisk,reelingHand,castingHand;
    const float SummerFerruleX=39.8f/480f,SummerFerruleY=34.6f/480f,SummerNativeAxis=-140.7f;
    const float WinterFerruleX=.936f,WinterFerruleY=.082f,WinterNativeAxis=-55;
    const float SummerGripWidth=388,WinterGripWidth=405;
    const float ReelingFingerX=.854f,ReelingFingerY=.195f;
    double viewReelAngle,viewReelSpeed,viewReelContact,viewReelTravel,viewSupport;
    double viewRingAge=4,viewLoad,viewBendSpring,viewBendVelocity,viewPull;
    Play lastScenicState=Play.Ready;
    void StepScenicReel(double dt){
        if(dt<=0)return;
        // Visual animation only; gameplay still owns loading, hook timing,
        // line tension and the actual amount of retrieved line.
        bool turns=held&&(state==Play.Wait||state==Play.Fight);
        double contactGoal=turns||viewReelSpeed>68?1:0;
        viewReelContact+=(contactGoal-viewReelContact)*(1-Math.Exp(-dt*(turns?17:11)));
        double target=turns?(ShiftHeld?605:394):0;
        if(!Winter)target*=EaseView((viewReelContact-.45)/.43);
        viewReelSpeed+=(target-viewReelSpeed)*(1-Math.Exp(-dt*(turns?15:19)));
        if(viewReelSpeed>.3){
            viewReelTravel+=viewReelSpeed*dt;
            // Deliberately reverse the previous advancing screen phase.
            viewReelAngle=(360-viewReelTravel%360)%360;
        }

        if(state==Play.Charge){
            double nextAge=elapsed+dt;
            double ready=EaseView(nextAge/.24),visiblePower=1-Math.Abs((nextAge*1.03)%2-1);
            viewLoad+=(ready*(.27+.73*EaseView(visiblePower))-viewLoad)*(1-Math.Exp(-dt*13));
        }else if(state==Play.Air){
            if(lastScenicState!=Play.Air)viewRingAge=0;
        }else viewLoad+=(0-viewLoad)*(1-Math.Exp(-dt*12));
        if(state!=Play.Charge&&viewRingAge<4)viewRingAge+=dt;
        if(state==Play.Charge&&lastScenicState!=Play.Charge)viewRingAge=4;
        double supportGoal=!Winter&&castingHand!=null&&(state==Play.Charge||state==Play.Air&&elapsed<.14)&&viewReelContact<.25?1:0;
        viewSupport+=(supportGoal-viewSupport)*(1-Math.Exp(-dt*(supportGoal>0?14:7.7)));
        double pullTarget=state==Play.Fight?Clamp(RunIntensity,0,1.2):0;
        viewPull+=(pullTarget-viewPull)*(1-Math.Exp(-dt*12));
        // A critically controlled damped spring, substepped because the
        // same motion must look stable at both high and low frame rates.
        double load=state==Play.Fight?Clamp(rodFlex,0,1.12):UsesFloat?0:TakeForce;
        if(CloseIce)load+=.11+Math.Max(0,handLift)*.13;
        int n=Math.Max(1,(int)Math.Ceiling(dt*144));double h=Math.Min(.023,dt/n);
        for(int i=0;i<n;i++){
            viewBendVelocity+=((load-viewBendSpring)*155-viewBendVelocity*20)*h;
            viewBendSpring+=viewBendVelocity*h;
        }
        lastScenicState=state;
    }
    struct WristPose {
        public float X,Y,Angle;
        public WristPose(float x,float y,float angle){X=x;Y=y;Angle=angle;}
    }
    void LoadCinematicGear(){
        bareGrip=LoadFastCutout("grip-summer.png",720);
        glovedGrip=LoadFastCutout("grip-winter.png",744);
        crushedIce=SceneResource("hole-ice.png");
        reelingHand=LoadFastCutout("grip-reeling-open.png",496);
        castingHand=LoadFastCutout("grip-cast-support.png",512);
        PrepareReelLayers();
    }
    static Bitmap LoadFastCutout(string name,int maxWidth){
        using(Bitmap original=SceneResource(name)){
            if(original==null)return null;
            int w=Math.Min(original.Width,maxWidth);
            int h=Math.Max(1,(int)Math.Round(w*original.Height/(double)original.Width));
            var packed=new Bitmap(w,h,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(packed)){
                g.CompositingMode=CompositingMode.SourceCopy;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.DrawImage(original,new Rectangle(0,0,w,h),0,0,original.Width,original.Height,GraphicsUnit.Pixel);
            }
            return packed;
        }
    }
    void PrepareReelLayers(){
        // Runtime cutouts stay larger than their projected Full HD bounds;
        // very large original source textures do not enter the hot paint path.
        if(bareGrip!=null){
            // Always enforce the crank-free silhouette even if a replacement
            // texture accidentally paints a partial handle back into the base.
            float q=bareGrip.Width/480f;
            var body=new Bitmap(bareGrip.Width,bareGrip.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using(var gBody=Graphics.FromImage(body)){
                gBody.CompositingMode=CompositingMode.SourceCopy;
                gBody.DrawImageUnscaled(bareGrip,0,0);
            }
            // Paint software clips differ between GDI+ backends when
            // Exclude is applied to an unbounded region. Set alpha
            // explicitly instead so no crank survives in the base texture.
            var p=new[]{new PointF(80,230),new PointF(99,232),new PointF(104,246),
                new PointF(96,257),new PointF(89,266),new PointF(94,276),
                new PointF(104,341),new PointF(10,342),new PointF(10,271),
                new PointF(53,270),new PointF(63,254),new PointF(69,239)};
            for(int y=(int)(226*q);y<Math.Min(body.Height,Math.Ceiling(344*q));y++)
                for(int x=(int)(8*q);x<Math.Min(body.Width,Math.Ceiling(106*q));x++){
                    int inside=0;
                    if(InsideReelMask(p,(x+.25f)/q,(y+.25f)/q))inside++;
                    if(InsideReelMask(p,(x+.75f)/q,(y+.25f)/q))inside++;
                    if(InsideReelMask(p,(x+.25f)/q,(y+.75f)/q))inside++;
                    if(InsideReelMask(p,(x+.75f)/q,(y+.75f)/q))inside++;
                    if(inside==0)continue;
                    if(inside==4){body.SetPixel(x,y,Color.FromArgb(0,0,0,0));continue;}
                    var c=body.GetPixel(x,y);
                    if(c.A>0)body.SetPixel(x,y,Color.FromArgb(c.A*(4-inside)/4,c.R,c.G,c.B));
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
    static bool InsideReelMask(PointF[] corners,float x,float y){
        bool inside=false;
        for(int i=0,j=corners.Length-1;i<corners.Length;j=i++){
            var a=corners[i];var b=corners[j];
            if((a.Y>y)!=(b.Y>y)&&x<(b.X-a.X)*(y-a.Y)/(b.Y-a.Y)+a.X)inside=!inside;
        }
        return inside;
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
        if(!onIce){
            double t=state==Play.Air?Clamp(elapsed/(lowCast?.38:.60),0,1):
                state==Play.Charge?0:Clamp(viewRingAge/(lowCast?.38:.60),0,1);
            double load=viewLoad*(1-EaseView(t/.35));
            double forward=EaseView(t/.23)*(1-EaseView((t-.28)/.76));
            double recoil=CastTipRebound();
            x+=load*46-forward*56;
            y+=-load*35-forward*35+recoil*4;
            angle+=load*(lowCast?17:34)-forward*(lowCast?12:21)+recoil*5;
        }
        if(twitched<.46){
            double strike=Math.Pow(Math.Sin(Math.PI*Clamp(twitched/.46,0,1)),.92);
            y-=strike*(onIce?32:38);
            angle+=strike*(onIce?-15:18);
        }
        if(fighting){
            double hook=EaseView(elapsed/.19);
            x+=Clamp(sideVelocity*.035,-27,27)*hook;
            y-=hook*(18+22*Clamp(rodFlex,0,1)-12*viewPull);
            angle+=hook*(onIce?-11:13)-viewPull*(onIce?-4:7);
        }
        if(viewReelSpeed>4){
            double phase=viewReelAngle*Math.PI/180;
            double amount=Clamp(viewReelSpeed/320,0,1);
            x+=Math.Sin(phase)*2.1*amount;
            y+=Math.Cos(phase)*2.4*amount;
            angle+=Math.Sin(phase)*1.15*amount;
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
        RectangleF dst=new RectangleF(-tipX*w,-tipY*h,w,h);
        if(!onIce)DrawCastingHand(pose,dst);
        var snap=g.Save();
        g.TranslateTransform(pose.X,pose.Y);g.RotateTransform(pose.Angle-nativeAngle);
        var mode=g.InterpolationMode;
        g.InterpolationMode=InterpolationMode.Bilinear;
        g.DrawImage(img,dst);
        if(onIce&&iceReelDisk!=null){
            var wheel=g.Save();
            g.TranslateTransform(dst.X+dst.Width*.837f,dst.Y+dst.Height*.182f);
            g.RotateTransform((float)viewReelAngle);
            float dw=dst.Width*iceReelDisk.Width/img.Width,dh=dst.Height*iceReelDisk.Height/img.Height;
            g.DrawImage(iceReelDisk,new RectangleF(-dw*.5f,-dh*.5f,dw,dh));
            g.Restore(wheel);
        }
        CrankPose crank=new CrankPose();
        if(!onIce){
            crank=ProjectCrank(dst,viewReelAngle);
            DrawSummerRotor(dst);
            DrawSummerCrank(crank);
        }
        g.InterpolationMode=mode;g.Restore(snap);
        if(!onIce)DrawReelingHand(pose,crank);
    }
    void DrawCastingHand(WristPose pose,RectangleF dst){
        if(castingHand==null||viewSupport<.04||viewReelContact>.25)return;
        var butt=InRodSpace(pose,new PointF(dst.X+dst.Width*.423f,dst.Y+dst.Height*.52f));
        double come=EaseView(viewSupport);
        float x=butt.X-(float)((1-come)*164),y=butt.Y+(float)((1-come)*181);
        float w=242,h=w*castingHand.Height/castingHand.Width;
        var saved=g.Save();g.TranslateTransform(x,y);g.RotateTransform((pose.Angle+130)*.22f);
        g.InterpolationMode=InterpolationMode.Bilinear;
        g.DrawImage(castingHand,new RectangleF(-w*.76f,-h*.237f,w,h));g.Restore(saved);
    }
    void DrawReelingHand(WristPose pose,CrankPose crank){
        if(reelingHand==null||viewReelContact<.045)return;
        PointF knob=InRodSpace(pose,crank.Knob);
        double reach=EaseView(viewReelContact);
        double idle=1-reach;
        // Approach from below frame, take the moving knob, and only then
        // follow its orbit. Wrist remains facing the player, not spinning.
        float x=knob.X-(float)(idle*193);
        float y=knob.Y+(float)(idle*178);
        float lean=(float)((pose.Angle+130)*.22+Math.Sin(viewReelAngle*Math.PI/180)*7+idle*11);
        const float u=ReelingFingerX,v=ReelingFingerY;
        const float w=229;
        float h=w*reelingHand.Height/reelingHand.Width;
        var snap=g.Save();
        g.TranslateTransform(x,y);g.RotateTransform(lean);
        g.InterpolationMode=InterpolationMode.Bilinear;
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
        double recoil=onIce?0:CastTipRebound();
        double lateral=Clamp((targetX-pose.X-vx*len)*.26,-98,98)*bend+recoil*18;
        double drop=(onIce?99:146)*bend+Clamp(targetY-pose.Y,-40,95)*.16*bend+recoil*29;
        for(int i=1;i<=steps;i++){
            double t=i/(double)steps;
            double free=Math.Max(0,(t-.09)/.91);
            double q=free*free*free*(onIce?.80+free*.20:.60+free*.40);
            p[i]=new PointF((float)(pose.X+vx*len*t+lateral*q),(float)(pose.Y+vy*len*t+drop*q+(onIce?9:5)*free*free));
        }
        // A tapered strip is equivalent to the old dozens of individual
        // short round strokes, without reopening GDI pens for every segment.
        DrawBlankStrip(p,0,steps,taper,1.55,0x121918);
        int baseColor=onIce?0x38434a:method==4?0x5e4d3c:method==9?0x303f48:0x344339;
        DrawBlankStrip(p,0,steps,taper,0,baseColor);
        if(onIce)DrawBlankStrip(p,31,steps,taper,0,0xdf683e);
        else if(method==1||method==10)DrawBlankStrip(p,35,steps,taper,0,0xa89751);
        var shine=new PointF[p.Length];
        for(int i=0;i<shine.Length;i++)shine[i]=new PointF(p[i].X-.75f,p[i].Y-1.08f);
        using(var metal=new Pen(C(onIce?0xd4cdc1:0xbab9a5,187),1.0f))g.DrawLines(metal,shine);
        using(var links=new GraphicsPath())
        using(var rings=new GraphicsPath())
        using(var ringShine=new GraphicsPath()){
            for(int j=0;j<eyes.Length;j++){
                int i=(int)Math.Round((.29+.71*j/(eyes.Length-1))*steps);
                PointF pt=p[i],prev=p[Math.Max(0,i-2)];
                double dx=pt.X-prev.X,dy=pt.Y-prev.Y,norm=Math.Max(1,Math.Sqrt(dx*dx+dy*dy));
                double nx=Math.Abs(dy)/norm*Math.Sign(dx),ny=Math.Abs(dx)/norm;
                double sz=i==steps?2.5:(onIce?4.6:6.5)*(1-i/(double)steps*.63)+.5;
                if(i==steps){nx*=.6;ny*=.6;}
                float cx=(float)(pt.X+nx*(sz+1)),cy=(float)(pt.Y+ny*(sz+1));
                links.StartFigure();links.AddLine(pt,new PointF(cx,cy));
                rings.AddEllipse(cx-(float)(sz*.775),cy-(float)(sz*.93),(float)(sz*1.55),(float)(sz*1.86));
                ringShine.AddEllipse(cx-.25f-(float)(sz*.665),cy-.25f-(float)(sz*.815),(float)(sz*1.33),(float)(sz*1.63));
                eyes[j]=new PointF(cx,cy);
            }
            using(var stem=new Pen(C(0x19211e),1.45f))g.DrawPath(stem,links);
            using(var rims=new Pen(C(0x0f1716,254),1.25f))g.DrawPath(rims,rings);
            using(var sliver=new Pen(C(0xcfdbd3,163),.72f))g.DrawPath(sliver,ringShine);
        }
        using(var innerLine=new Pen(C(onIce?0xc1dbdd:0xb6c4a0,153),1))g.DrawLines(innerLine,eyes);
        return eyes;
    }
    void DrawBlankStrip(PointF[] p,int first,int last,double taper,double add,int color){
        int n=last-first+1;
        var edge=new PointF[n*2];
        for(int i=first;i<=last;i++){
            PointF a=p[Math.Max(0,i-1)],b=p[Math.Min(p.Length-1,i+1)];
            double dx=b.X-a.X,dy=b.Y-a.Y,d=Math.Max(1,Math.Sqrt(dx*dx+dy*dy));
            double t=i/(double)(p.Length-1),r=(taper*(1-t)*(1-t*.23)+1.4+add)*.5;
            float ax=(float)(-dy*r/d),ay=(float)(dx*r/d);
            edge[i-first]=new PointF(p[i].X+ax,p[i].Y+ay);
            edge[n*2-1-(i-first)]=new PointF(p[i].X-ax,p[i].Y-ay);
        }
        using(var tone=new SolidBrush(C(color)))g.FillPolygon(tone,edge);
    }
    double CastTipRebound(){
        if(viewRingAge>.79||state==Play.Charge||Winter)return 0;
        double t=Math.Max(0,viewRingAge-.075);
        return Math.Sin(t*24)*Math.Exp(-t*7.7)*EaseView(t/.08)*(lowCast?.56:1);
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
