using System;

// A presentation-only continuation of the fight. The simulation owns the
// catch and its value; rendering the lift never claims or rerolls anything.
partial class Game {
    struct LandingPose3D {
        internal Basis3 rig;
        internal V3 surface;
        internal float length,effort;
        internal double phase;
    }

    LandingPose3D LandingPose(double progress){
        double t=Clamp(progress,0,1);
        bool ice=Winter;
        double openX=fishX,openY=fishY;
        if(!ice)SnapToWater(ref openX,ref openY);
        float x=ice?IceHoleViewX:(float)openX;
        float y=ice?IceHoleViewY:(float)openY;
        float z=ice?1.59f:SceneDistance(y);
        V3 surface=View3D.At(x,y,z);
        double size=Math.Sqrt(Math.Max(.01,grams*.001));
        float length=(float)Clamp(.22+.14*size,.24,ice?.58:Math.Min(1.04,.47*z));

        // First lift at the point of contact. The camera approaches only once
        // the tail clears the water. Position and projection share one timeline
        // for every render resolution and every fish size.
        double pivot=EaseView((t-.015)/.45);
        double lift=EaseView(t/.67);
        double close=EaseView((t-.37)/.46);
        double dry=EaseView((t-.32)/.27);
        double kick=EaseView((t-.22)/.14)*(1-EaseView((t-.63)/.32));
        double swing=dry*(.27-.18*t)*Math.Sin(14.1*(t-.292));
        double heading=viewFishYaw+(Math.Cos(viewFishYaw)<0?Math.PI-viewFishYaw:-viewFishYaw)*pivot;
        heading+=.23*Math.Sin(8*t+.44)+.09*dry*Math.Sin(21*t);
        double pitch=.079+(Math.PI*.5-.079)*pivot+swing;
        float co=(float)Math.Cos(heading),si=(float)Math.Sin(heading);
        float c=(float)Math.Cos(pitch),s=(float)Math.Sin(pitch);
        V3 along=new V3(co*c,s,si*c);
        V3 below=new V3(-co*s,c,-si*s);
        V3 side=new V3(-si,0,co);
        // Keep the hook high and let the shoulders and flank roll around the line.
        // The twist rises with the first tail kick and damps before the result.
        double handed=Math.Cos(viewFishYaw)<0?-1:1;
        float twist=(float)(handed*(.41*kick+.21*dry+.26*kick*Math.Sin(16*(t-.32))));
        float a=(float)Math.Cos(twist),b=(float)Math.Sin(twist);

        double targetPixels=Clamp(222+60*size,234,356);
        float cameraZ=(float)(z+(759*length/targetPixels-z)*close);
        double currentPixels=759*length/cameraZ;
        float cx=(float)(x+(640-x)*lift+dry*(along.X*currentPixels*.40+13*Math.Sin((t-.49)*9)));
        float cy=(float)(y-6+(286-y+6)*lift-18*dry*Math.Sin((t-.43)*8.7));
        if(!ice){
            // A large catch can turn nose-first into the camera on the last
            // frame of the fight. Bound the projected jaw, not the midpoint,
            // without moving the real water contact or changing catch size.
            float jawZ=cameraZ-along.Z*length*.5f;
            float maxCentreY=356+324*jawZ/cameraZ+along.Y*(float)currentPixels*.5f;
            cy=Math.Min(cy,maxCentreY);
        }
        V3 centre=View3D.At(cx,cy,cameraZ);
        return new LandingPose3D{
            rig=new Basis3(centre,along,below*a+side*b,side*a-below*b),
            surface=surface,length=length,
            phase=species*.491+22*t-6*t*t,
            effort=(float)Clamp(.71-.38*t+kick*(.29+.12*Math.Sin(24*t)),.25,1)
        };
    }

    // Test/preview marker in camera coordinates, not a second animated object.
    V3 LandingFishPosition(double progress){return LandingPose(progress).rig.Origin;}

    readonly V3[] landingLine=new V3[2],landingRing=new V3[41];
    static readonly Mesh3 landingDrop=new Mesh3(
        new[]{new V3(0,-1.34f,0),new V3(-.82f,.12f,0),new V3(0,.12f,-.79f),
              new V3(.82f,.12f,0),new V3(0,.12f,.79f),new V3(0,.88f,0)},
        null,new[]{0,1,2,0,2,3,0,3,4,0,4,1,5,2,1,5,3,2,5,4,3,5,1,4},0xc5eafa,.48f);

    void LandingWater3D(View3D v,LandingPose3D p,double progress){
        for(int i=0;i<4;i++){
            double age=(progress-.015-i*.104)/.51;
            if(age<0||age>=1)continue;
            float radius=(float)(.032+(Winter?.154:.265)*Math.Sqrt(age));
            for(int j=0;j<landingRing.Length;j++){
                double angle=j*Math.PI*2/(landingRing.Length-1);
                float r=radius*(float)(1+.037*Math.Sin(angle*6+i+age*7));
                landingRing[j]=p.surface+new V3(r*(float)Math.Cos(angle),.0014f*(float)Math.Sin(4*angle+age*8),r*(float)Math.Sin(angle));
            }
            v.Strand(landingRing,landingRing.Length,0xc0e5ef,(float)((1-age)*.85));
        }
        // Ballistic droplets are emitted in two stages: the burst at the
        // waterline, then the smaller beads shedding from the hanging tail.
        for(int i=0;i<32;i++){
            bool bead=i>=22;
            double born=bead?.49+(i-22)*.039:.044+i*.018;
            float age=(float)((progress-born)*1.45);
            if(age<0||age>.43f)continue;
            float dx=(float)Math.Cos(i*2.39996),dz=(float)Math.Sin(i*2.39996);
            V3 source;
            float speed,height;
            if(bead){
                var when=LandingPose(born);
                source=when.rig.Point(new V3(.397f*when.length,.022f*dx,.017f*dz));
                speed=.049f;height=.15f;
            }else{
                source=p.surface+new V3(dx*.031f,0,dz*.025f);
                speed=.155f+.049f*(i%6);height=.65f+.157f*(i%7);
            }
            V3 point=source+new V3(dx*speed*age,age*(4.905f*age-height),dz*speed*age);
            if(point.Y>=p.surface.Y)continue;
            float r=(.0023f+.00067f*(i%4))*(bead?.79f:1f);
            float stretch=1+.56f*Math.Abs(9.81f*age-height);
            v.Draw(landingDrop,new Basis3(point,new V3(r,0,0),new V3(0,r*stretch,0),new V3(0,0,r)));
        }
    }

    void RenderLandingFish3D(double progress){
        progress=Clamp(progress,0,1);
        var p=LandingPose(progress);
        var v=BeginTackleView();
        LandingWater3D(v,p,progress);
        V3 mouth=FishingWorldModels3D.DrawFish(v,p.rig,group[species],species,p.length,p.phase,p.effort,p.surface.Y);
        landingLine[0]=mouth;
        landingLine[1]=View3D.At((float)(640+14*Math.Sin(5*progress)),-12,mouth.Z+.087f);
        v.Strand(landingLine,2,0xe6ecd5,.95f);
        FinishTackleView(v);
    }
}
