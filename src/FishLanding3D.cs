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

        // Lead the fish near the surface before transferring its weight.
        // Screen targets are for the mouth, so turning a long fish does not
        // lift its tail through the surface ahead of its head.
        double pivot=EaseView((t-.05)/(ice?.55:.58));
        double lift=EaseView((t-(ice?.08:.43))/(ice?.76:.49));
        double close=EaseView((t-.18)/.56);
        double settling=EaseView((t-.43)/.33);
        double kick=EaseView((t-.14)/.23)*(1-EaseView((t-.60)/.32));
        bool flatBody=species==105||species>=122&&species<=127||species==145||species==158;
        double handed=species==124?-1:flatBody?1:Math.Cos(viewFishYaw)<0?-1:1;
        double naturalYaw=handed<0?Math.PI-.29:.29;
        // Enter the confined hole from depth, not sideways across its icy rim.
        double openingDirection=ice?.93*(1-EaseView((t-.07)/.43)):0;
        double introYaw=viewFishYaw;
        while(introYaw-naturalYaw>Math.PI)introYaw-=2*Math.PI;
        while(introYaw-naturalYaw<-Math.PI)introYaw+=2*Math.PI;
        double heading=introYaw+(naturalYaw-introYaw)*EaseView(t/.36);
        heading+=handed*(openingDirection+.30*kick*Math.Sin(t*10)+.10*settling*Math.Sin(t*12));
        double pitch=ice?.20+.87*pivot+.10*kick*Math.Sin(11*t):
            -.015+.12*pivot+.065*kick*Math.Sin(11*t);
        float co=(float)Math.Cos(heading),si=(float)Math.Sin(heading);
        float c=(float)Math.Cos(pitch),s=(float)Math.Sin(pitch);
        V3 along=new V3(co*c,s,si*c);
        V3 below=new V3(-co*s,c,-si*s);
        V3 side=new V3(-si,0,co);
        float twist=(float)(handed*((ice?.29:.16)*kick+.10*settling+
            .18*kick*Math.Sin(14*(t-.21))));
        // Flounders settle onto their wide side, with the eye side facing
        // upward, instead of balancing on edge through the mesh of the net.
        if(!ice&&flatBody)twist-=(float)(handed*(species==124?1.17:.94)*settling);
        float a=(float)Math.Cos(twist),b=(float)Math.Sin(twist);

        double targetPixels=Clamp(285+61*size,313,408);
        float cameraZ=(float)(z+(759*length/targetPixels-z)*close);
        double contact=EaseView((t-.18)/.48);
        float jawZ=cameraZ-along.Z*length*.50f;
        double jawX=x+(640-x)*lift+handed*(-68*contact+9*kick*Math.Sin(10*t));
        if(!ice)jawX-=handed*56*contact;
        jawX=Clamp(jawX,138,1142);
        // Keep the fish and the supporting tool in the middle rather than
        // suspending the fish high against the horizon at the end.
        float jawY=(float)(y+(Math.Min(y-(ice?195:103),ice?184:300)-y)*lift);
        if(!ice)jawY+=(float)((1-lift)*(4+3.4*Math.Sin(t*13)));
        if(ice)jawY+=(float)((1-pivot)*.9+kick*4*Math.Sin(t*19)-31*EaseView((t-.58)/.27));
        V3 mouthTarget=View3D.At((float)jawX,Math.Min(653,Math.Max(112,jawY)),jawZ);
        V3 centre=mouthTarget+along*(length*.50f);
        return new LandingPose3D{
            rig=new Basis3(centre,along,below*a+side*b,side*a-below*b),
            surface=surface,length=length,
            phase=species*.491+22*t-7*t*t,
            effort=(float)Clamp(.45-.25*t+kick*(.41+.12*Math.Sin(22*t)),.18,1)
        };
    }

    // Test/preview marker in camera coordinates, not a second animated object.
    V3 LandingFishPosition(double progress){return LandingPose(progress).rig.Origin;}

    readonly V3[] landingLine=new V3[9],landingRing=new V3[41];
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
            double born=bead?.56+(i-22)*.034:.095+i*.020;
            float age=(float)((progress-born)*LandingDuration);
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
        double gearProgress=0;
        if(!Winter)LandingGear3D.DrawNet(v,p.rig.Origin,p.rig.X,p.length,(float)progress);
        else if(gaffRequested){
            gearProgress=Clamp((progress-gaffSelectedProgress)/Math.Max(.42,1-gaffSelectedProgress),0,1);
            WinterGaff3D.Draw(v,mouth,(float)gearProgress);
        }
        V3 lineFrom=View3D.At((float)(640+(Winter?14:145)*Math.Sin(.8+5*progress)),-12,mouth.Z+.087f);
        float slack=(float)EaseView(((Winter?gearProgress:progress)-.65)/.25)*.056f;
        for(int i=0;i<landingLine.Length;i++){
            float u=i/(float)(landingLine.Length-1);
            landingLine[i]=V3.Lerp(mouth,lineFrom,u)+new V3(0,4*u*(1-u)*slack,0);
        }
        v.Strand(landingLine,landingLine.Length,0xe6ecd5,.95f);
        FinishTackleView(v);
    }
}
