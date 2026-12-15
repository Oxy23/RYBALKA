using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Game {
    const float CrankX=92/480f,CrankY=240/480f;
    // The orbit is projected into the reel's tilted side plane. The pivot
    // remains fixed to the body and the pinch target is exactly the knob axis.
    struct CrankPose {
        public PointF Hub,Knob,Elbow;
        public float Angle,Depth;
    }
    static CrankPose ProjectCrank(RectangleF dst,double degrees){
        double a=degrees*Math.PI/180,cs=Math.Cos(a),sn=Math.Sin(a);
        float dx=(float)((-46*cs-41*sn)*dst.Width/480);
        float dy=(float)((59*cs-29*sn)*dst.Height/480);
        float x=dst.X+CrankX*dst.Width,y=dst.Y+CrankY*dst.Height;
        float z=(float)(.63*Math.Cos(a+.50)+.20*Math.Sin(a));
        return new CrankPose{
            Hub=new PointF(x,y),
            Knob=new PointF(x+dx,y+dy),
            Elbow=new PointF(x+dx*.62f-dy*.10f,y+dy*.62f+dx*.10f),
            Angle=(float)(Math.Atan2(dy,dx)*(180/Math.PI)),
            Depth=z
        };
    }
    static PointF InRodSpace(WristPose pose,PointF local){
        double tilt=(pose.Angle-SummerNativeAxis)*Math.PI/180;
        return new PointF((float)(pose.X+local.X*Math.Cos(tilt)-local.Y*Math.Sin(tilt)),
                          (float)(pose.Y+local.X*Math.Sin(tilt)+local.Y*Math.Cos(tilt)));
    }
    void DrawSummerCrank(CrankPose crank){
        // Exactly one rigid arm is generated. There is no photographic
        // lever in the base and no second lever in either left-hand sprite.
        float x=crank.Hub.X,y=crank.Hub.Y,kx=crank.Knob.X,ky=crank.Knob.Y;
        var curve=new[]{crank.Hub,crank.Elbow,crank.Knob};
        using(var outline=new Pen(C(0x17171a),9.2f))
        using(var metal=new Pen(C(crank.Depth>.03?0x81786b:0x625e56),6.2f))
        using(var rim=new Pen(C(0xe4cfb0,202),1.4f)){
            outline.StartCap=outline.EndCap=metal.StartCap=metal.EndCap=LineCap.Round;
            g.DrawCurve(outline,curve,.29f);
            g.DrawCurve(metal,curve,.29f);
            g.DrawCurve(rim,new[]{new PointF(x-1.6f,y-1.7f),new PointF(crank.Elbow.X-1.6f,crank.Elbow.Y-1.65f),new PointF(kx-1.5f,ky-1.55f)},.29f);
        }
        Oval(x,y,25,24,0x151819,255,true);
        Oval(x-1,y-.6,22,21,0x947d62,225,false,1.4f);
        Oval(x,y,15,14,0x3e3a34,255,true);
        Oval(x-1.8,y-2.0,12,10,0x7b6d59,195,false,.95f);
        var snap=g.Save();
        g.TranslateTransform(kx,ky);
        g.RotateTransform(crank.Angle*.31f+12);
        float width=26.5f+crank.Depth*2.7f,height=16.5f+crank.Depth*1.6f;
        var bbox=new RectangleF(-width/2,-height/2,width,height);
        using(var knob=new LinearGradientBrush(bbox,C(0x6a6661),C(0x232423),90f))g.FillEllipse(knob,bbox);
        Oval(0,0,width,height,0x0d1214,236,false,1.4f);
        Oval(width*.29,0,height*.76,height*.79,0x776a58,236,true);
        Oval(width*.32,-.7,height*.57,height*.6,0xb7986b,165,false,.9f);
        g.Restore(snap);
    }
    void DrawSummerRotor(RectangleF dst){
        // A spinning reel's rotor turns around the spool; the spool itself
        // advances/returns along the axis instead of spinning with the crank.
        if(viewReelSpeed<4)return;
        float cx=dst.X+dst.Width*57/480,cy=dst.Y+dst.Height*190/480;
        double rotor=viewReelAngle*5.1*Math.PI/180;
        var snap=g.Save();g.TranslateTransform(cx,cy);g.RotateTransform(-46f);
        float oscillation=(float)(Math.Sin(viewReelTravel*Math.PI/180*.39)*1.8);
        using(var p=new Pen(C(0xb9a98c,(int)Math.Min(106,46+viewReelSpeed*.12)),1.9f)){
            g.DrawArc(p,-20-oscillation,-14,40,28,(float)(rotor*180/Math.PI),57);
        }
        using(var p=new Pen(C(0xd0ba93,128),2.1f)){
            float x=(float)Math.Cos(rotor)*20-oscillation,y=(float)Math.Sin(rotor)*14;
            g.DrawLine(p,x,y,x+2,y-2);
        }
        g.Restore(snap);
    }
}
