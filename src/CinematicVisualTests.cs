using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

partial class Game {
    void CinematicVisualTests(StringBuilder report) {
        Check(crushedIce!=null&&crushedIce.Width>=670&&crushedIce.GetPixel(0,0).A<8,"transparent ice rim");
        VerifyMeshProjection();
        var uniqueSkins=new System.Collections.Generic.HashSet<int>();
        var uniqueBodies=new System.Collections.Generic.HashSet<Tuple<float,float,float,float,float>>();
        Check(SpeciesProfiles3D.S0.Length==32&&SpeciesProfiles3D.S1.Length==32&&
            SpeciesProfiles3D.S2.Length==32&&SpeciesProfiles3D.S3.Length==32&&SpeciesProfiles3D.S4.Length==32,
            "all five species groups cover the catalog");
        for(int i=0;i<CountFish;i++){
            SpeciesShape3 body=SpeciesProfiles3D.Get(i);
            Check(uniqueBodies.Add(Tuple.Create(body.Height,body.Girth,body.Head,body.Shoulder,body.Peduncle)),
                "individually shaped geometry for catalog species "+i);
            FishSkins3D.Skin skin=FishSkins3D.Get(i);
            Check(skin!=null&&skin.Texels.Length==skin.PixelWidth*skin.PixelHeight,"species skin asset "+i);
            if(i>=3&&i<=6)Check(skin.PixelWidth==560&&skin.PixelHeight==216,"high resolution hero skin "+i);
            int hash=17;
            for(int j=199;j<skin.Texels.Length;j+=211)hash=unchecked(hash*31+skin.Texels[j]);
            Check(uniqueSkins.Add(hash),"unique mapped skin for species "+i);
        }
        report.AppendLine("160 unique body profiles and UV materials loaded on actual fish meshes");
        for(int i=0;i<frozenWaters.Length;i++){
            Check(frozenWaters[i]!=null&&frozenWaters[i].Width>=1500&&frozenWaters[i].Height>=850,"snowy panorama for "+places[i]);
            if(i>0)Check(frozenWaters[i].GetPixel(430,390).ToArgb()!=frozenWaters[i-1].GetPixel(430,390).ToArgb(),"independent winter environment");
        }
        season=1;SelectWater(0);StartTrip();SetGear(1);
        hour=6.17;weather=0;ax=642;ay=453;mx=642;my=453;
        WristPose ready=ScenicWrist(false,false);
        SaveLandscapeProof("cinema-summer-ready");
        Check(foregroundTriangles>1200,"summer displayed mesh triangles, not a cutout");
        Press();
        Step(.65);
        Check(state==Play.Charge,"cinema charge uses native input");
        WristPose drawn=ScenicWrist(false,false);
        Check(Math.Abs(drawn.Angle-ready.Angle)>9&&Math.Abs(drawn.X-ready.X)>18,"casting has a distinct drawn-back grip");
        SaveLandscapeProof("cinema-summer-charge");
        Release();Step(.17);
        Check(state==Play.Air,"cinema cast in flight");
        WristPose cast=ScenicWrist(false,false);
        Check(cast.Angle+10<ready.Angle,"casting follows through in front");
        SaveLandscapeProof("cinema-summer-cast");
        Step(.45);
        Check(state==Play.Wait,"cast stays in standard simulation");
        viewReelContact=viewReelAngle=viewReelSpeed=viewReelTravel=0;
        Press();StepScenicReel(.021);
        Check(viewReelAngle==0,"crank waits for the reaching hand");
        for(int i=0;i<20;i++)StepScenicReel(.019);
        Check(viewReelContact>.98&&viewReelTravel>45&&viewReelAngle>180&&viewReelAngle<318,"left hand acquires and follows the reversed crank");
        VerifySingleCrank();
        double slow=viewReelSpeed;
        keys.Add(Keys.ShiftKey);
        for(int i=0;i<20;i++)StepScenicReel(.019);
        keys.Remove(Keys.ShiftKey);
        Check(viewReelSpeed>slow*1.36,"Shift visibly speeds up the same handle");
        SaveLandscapeProof("cinema-summer-reel");
        Release();for(int i=0;i<40;i++)StepScenicReel(.019);
        Check(viewReelSpeed<.1&&viewReelContact<.03,"hand returns below frame after the reel stops");
        species=12;grams=1120;state=Play.Bite;Twitch();Step(.21);
        Check(state==Play.Fight,"cinematic motion preserves native hook transition");
        // Verify visible movement without modifying state or a random stream at paint time.
        WristPose fightGrip=ScenicWrist(false,true);
        Check(Math.Abs(fightGrip.Y-ready.Y)>15,"hook has a separate pull-back pose");
        SaveLandscapeProof("cinema-summer-fight");
        GoHome();season=3;SelectWater(0);StartTrip();SetGear(7);upgrades[4]=1;
        hour=6.17;weather=0;
        px=ax=642;py=ay=453;feetX=ax;feetY=ay;holes.Add(new Hole(ax,ay));
        Press();Release();
        Check(CloseIce&&state==Play.Wait,"cinema ice context reached from its hole");
        Step(.23);
        SaveLandscapeProof("cinema-winter-praktik");
        Check(foregroundTriangles>1000,"winter displayed mesh triangles, not a cutout");
        handY=390;handX=220;WristPose left=ScenicWrist(true,false);
        handX=1060;WristPose right=ScenicWrist(true,false);
        Check(right.X-left.X>83&&Math.Abs(right.Y-left.Y)<1,"independent side-to-side winter wrist");
        handX=640;handY=390;
        WristPose restGrip=ScenicWrist(true,false);
        Twitch();Step(.14);
        WristPose jigGrip=ScenicWrist(true,false);
        Check(jigGrip.Y<restGrip.Y-9&&jigGrip.Angle<restGrip.Angle-4,"jig stroke lifts glove and rod together");
        SaveLandscapeProof("cinema-winter-jig");
        report.AppendLine("Cinematic presentation: 9 frozen panoramas, perspective and Z occlusion, 3D crank orbit/line roller, two-handed mesh motion, cast, hook and independent winter axes OK");
    }
    void VerifyMeshProjection(){
        using(var view=new View3D()){
            var triangle=new[]{0,1,2};
            var red=new Mesh3(new[]{View3D.At(512,250,.8f),View3D.At(750,250,.8f),View3D.At(620,520,.8f)},null,triangle,0xf52c26);
            var blue=new Mesh3(new[]{View3D.At(512,250,1.8f),View3D.At(750,250,1.8f),View3D.At(620,520,1.8f)},null,triangle,0x1534e7);
            view.Begin();view.Draw(red,Basis3.World);view.Draw(blue,Basis3.World);
            int px=620,py=345;
            Check(view.DepthAt(px,py)>1&&((view.PixelAt(px,py)>>16)&255)>(view.PixelAt(px,py)&255),"real Z test hides background independent of order");
            view.Begin();view.Draw(blue,Basis3.World);view.Draw(red,Basis3.World);
            Check(view.DepthAt(px,py)>1,"Z buffer order independence");
            using(var target=new DibSurface(1920,1080))
            using(var bitmap=target.AsBitmap()){
                using(var gfx=Graphics.FromImage(bitmap)){gfx.Clear(Color.FromArgb(21,51,81));gfx.Flush();}
                view.FinishNative(target.pixels,1920,1080,1.5f,0,0);
                Color centre=bitmap.GetPixel(930,518),margin=bitmap.GetPixel(24,18);
                Check(centre.R>centre.B*2&&centre.A==255,"native Full HD compositor shows lit mesh");
                Check(margin.ToArgb()==Color.FromArgb(21,51,81).ToArgb(),"mesh compositor leaves surrounding water alone");
            }
            view.Begin();Check(view.DepthAt(px,py)==0&&view.PixelAt(px,py)==0,"3D frame clears old geometry instead of leaving reel ghosts");
        }
    }
    void VerifySingleCrank(){
        using(var view=new View3D()){
            V3 grip=View3D.At(947,600,.68f);
            Basis3 rig=Basis3.Along(grip,new V3(-.14f,-.41f,.93f),-grip.Unit);
            view.Begin();Basis3 a=FishingTackle3D.Draw(view,rig,false,2,0,0,0);
            view.Begin();Basis3 b=FishingTackle3D.Draw(view,rig,false,2,270,90,0);
            view.Begin();Basis3 c=FishingTackle3D.Draw(view,rig,false,2,180,180,0);
            view.Begin();Basis3 d=FishingTackle3D.Draw(view,rig,false,2,360,360,0);
            Check((a.Origin-b.Origin).Length>.032f&&(a.Origin-c.Origin).Length>.06f,"knob travels on a 3D crank orbit");
            Check((a.Origin-d.Origin).Length<.002f,"knob returns to the same point after a full turn");
            Check(Math.Abs(V3.Dot(a.Origin-c.Origin,rig.Z))<.016f,"knob orbits a stable physical axis");
            V3 line=FishingTackle3D.LineExit(rig,false,2,0,0);
            V3 cast=FishingTackle3D.LineExit(rig,false,2,0,1);
            Check((line-cast).Length>.012f,"bail has a separate 3D cast pose");
        }
    }
}
