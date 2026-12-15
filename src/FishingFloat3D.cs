using System;

// Both active and parked floats use the physical cast position. Rendering must
// not advance a rod, consume random numbers, or borrow the selected rod's bite.
partial class Game {
    V3 DrawFloatingTackle3D(View3D view,V3 water,RodStationFrame parked=null){
        bool active=parked==null,live=(active?method:parked.Method)==5;
        bool take=(active?state:parked.Stage)==Play.Bite;
        bool lateral=take&&(active?sideways:parked.Sideways);
        double seen=active?wetAge:parked.WetAge,age=active?elapsed:parked.Elapsed;
        double interestHere=active?interest:parked.Interest,target=active?threshold:parked.Threshold;
        double force=take?TakeForceAt(age):0,dir=active?takeDirection:parked.TakeDirection;
        double flow=CurrentSpeed+wind*.9,phase=clock*3.1+water.X*4.3+water.Z*2.7;
        double wave=Math.Sin(phase)+.42*Math.Sin(phase*1.72+.3);
        double settle=seen<1?Math.Exp(-5*seen)*Math.Cos(14*seen):0;
        double touch=0;
        if(!take&&target>0&&interestHere>target*.74){
            double nibble=Math.Max(0,Math.Sin(phase*3.06));
            touch=nibble*nibble*nibble*Clamp((interestHere/target-.74)*6,0,1);
        }
        // Model units are millimetres. A take translates the rigid float
        // through a plane; the body and antenna never scale with the bite.
        double submerge=3+wave*(3+.23*Math.Abs(wind))+25*settle+24*touch;
        if(take)submerge+=lateral?50*force:130*EaseView(age/.53)+8*force;
        double lean=Clamp(flow*.012,-.19,.19)+.043*Math.Sin(phase*.74)+.07*settle;
        if(lateral)lean+=dir*.56*force;
        double wake=lateral?dir*force:Clamp(flow*.021,-.45,.45);
        return FishingWorldModels3D.WaterFloat(view,water,live,clock,(float)lean,(float)submerge,
            (float)wake,(float)Math.Max(force,Math.Max(touch*.62,Math.Abs(settle))));
    }
}

internal static partial class FishingWorldModels3D {
    // Smooth lathed balsa body, calibrated enamel antenna, metal eye and keel.
    // All coordinates are in millimetres, relative to the resting waterline.
    // The thin pencil and round live-bait indicators are different solids.
    sealed class FloatBody {
        readonly Mesh3 solid;
        readonly PlaneCut slice;
        readonly V3 eye;
        readonly float shoulder;
        readonly int tipColour;
        static readonly float[] stillPlane={0};
        readonly V3[] stroke=new V3[18];
        static readonly V3 tangent=new V3(1,0,0);
        static readonly V3 down=new V3(0,1,.21f).Unit;
        static readonly V3 near=V3.Cross(tangent,-down).Unit;
        static readonly Mesh3 shot=Turn(new[]{-5,-3,1,4,5},new[]{0,3,4,3,0},
            new[]{0xc6c7bc,0x959b99,0x777e81,0x515557,0x282e2e},8,.48f);
        internal FloatBody(bool live){
            const int red=0xff4a14,amber=0xffba24,black=0x191f24,ivory=0xfffee7,
                lime=0xd6fa26,copper=0xc99758,dark=0x131d21;
            tipColour=live?lime:red;
            shoulder=live?22:14;
            eye=new V3(0,-14,live?-22:-15);
            if(live){
                solid=Turn(
                    new[]{-112,-110,-107,-91,-90,-82,-81,-68,-67,-55,-54,-43,-40,-38,-34,-28,-18,-15,-14,-9,-8,0,9,10,23,34,41,46,49,53,54,102,105,107},
                    new[]{0,6,7,7,7,7,7,7,6,5,5,5,6,8,11,15,20,21,21,22,22,22,21,21,18,13,9,5,3,3,2,2,2,0},
                    new[]{ivory,lime,lime,lime,black,black,ivory,ivory,black,black,red,red,red,amber,red,red,red,red,ivory,ivory,black,dark,dark,copper,0xb9854b,0x7d5533,dark,dark,copper,copper,dark,black,copper,black},
                    12,.48f);
            }else{
                solid=Turn(
                    new[]{-116,-114,-111,-91,-90,-84,-83,-72,-71,-65,-64,-54,-52,-42,-37,-34,-32,-29,-28,-18,-12,-11,-7,-6,4,6,21,33,45,48,53,55,111,114,116},
                    new[]{0,5,6,6,6,6,6,6,6,6,5,5,4,4,5,5,6,7,8,12,13,13,14,14,14,14,11,8,5,3,3,2,2,2,0},
                    new[]{ivory,amber,red,red,black,black,ivory,ivory,black,black,lime,lime,dark,dark,copper,copper,black,black,red,red,red,ivory,ivory,black,0x365353,copper,0x896445,0x845d39,0x51381f,black,copper,dark,black,copper,black},
                    12,.42f);
            }
            slice=new PlaneCut(solid);
        }
        static Mesh3 Turn(int[] along,int[] radius,int[] tint,int count,float gloss){
            int rings=along.Length;
            V3[] p=new V3[count*rings],n=new V3[count*rings];
            int[] colour=new int[p.Length],tri=new int[(rings-1)*count*6];
            int q=0;
            for(int i=0;i<rings;i++){
                int left=Math.Max(0,i-1),right=Math.Min(i+1,rings-1);
                float slope=(radius[left]-radius[right])/(float)(along[right]-along[left]);
                for(int j=0;j<count;j++){
                    int k=i*count+j,next=i*count+(j+1)%count;
                    float a=Tau*j/count,x=Cos(a),z=Sin(a);
                    p[k]=new V3(radius[i]*x,along[i],radius[i]*z);
                    n[k]=new V3(x,slope,z).Unit;
                    colour[k]=tint[i];
                    if(i==0)continue;
                    tri[q++]=k-count;tri[q++]=next-count;tri[q++]=k;
                    tri[q++]=next-count;tri[q++]=next;tri[q++]=k;
                }
            }
            return new Mesh3(p,n,tri,0xa9a59d,gloss,0,colour);
        }
        // Keep the signal bands legible on a long cast without making the
        // indicator a fixed-size screen icon. The physical part of the scale
        // still gives a nearby presentation twice the size of a distant one.
        static float Units(V3 point){return .00055f+point.Z*.00018f;}
        static Basis3 Frame(V3 origin,V3 axis,float scale){
            V3 z=V3.Cross(tangent,axis).Unit;
            V3 side=V3.Cross(axis,z).Unit;
            return new Basis3(origin,side*scale,axis*scale,z*scale);
        }
        V3 Eye(View3D view,Basis3 frame){
            V3 anchor=frame.Point(eye);
            stroke[0]=anchor+frame.Z*3-frame.Y*3;
            stroke[1]=anchor-frame.Y*2;
            stroke[2]=anchor-frame.Z*3;
            stroke[3]=anchor+frame.Y*2;
            stroke[4]=anchor+frame.Z*3+frame.Y*3;
            view.Strand(stroke,5,0xe6cc83,.78f);
            return stroke[2];
        }
        internal V3 Suspended(View3D view,V3 point,double clock,float cast,double side,V3 target){
            float jet=cast<0?0:Sin(cast*Math.PI);
            V3 axis=new V3(Sin(clock*2.1)*.134f+(float)Math.Sign(side)*jet*.69f,1,.16f+jet*.26f).Unit;
            float unit=Units(point);
            Basis3 frame=Frame(point,axis,unit);
            // The keel and shot cross the lake before the shoulder during
            // splashdown. Use the same water plane, not a sudden mesh swap.
            float clearance=cast<.65f?1000:Math.Max(0,V3.Dot(target-point,down)/unit);
            if(clearance<120){
                V3 plane=new V3(V3.Dot(frame.X,down),V3.Dot(frame.Y,down),V3.Dot(frame.Z,down))/unit;
                slice.DrawCatch(view,frame,plane,clearance,stillPlane);
            }else view.Draw(solid,frame);
            V3 leader=frame.Point(new V3(0,solid.Points[solid.Points.Length-1].Y,0));
            V3 path=new V3(axis.X*.65f+.08f*Sin(clock*3.2),1,.10f).Unit*Units(point);
            float exposed=clearance>=200?75:V3.Dot(target-leader,down)/V3.Dot(path,down);
            if(exposed<=0)return Eye(view,frame);
            V3 lead=leader+path*36;
            stroke[0]=leader;stroke[1]=leader+path*Math.Min(64,exposed);
            view.Strand(stroke,2,0xe3e6c6,.82f);
            if(exposed>=36)view.Draw(shot,new Basis3(lead,frame.X,frame.Y,frame.Z));
            if(exposed<74)return Eye(view,frame);
            V3 end=stroke[1];
            stroke[0]=end;stroke[1]=end+path*7;
            stroke[2]=end+path*10+frame.X*3;
            stroke[3]=end+path*7+frame.X*6;
            stroke[4]=end+path*3+frame.X*5;
            view.Strand(stroke,5,0x3f4541,1);
            return Eye(view,frame);
        }
        void Arc(View3D view,V3 centre,float radius,float start,float end,int colour,float alpha){
            for(int n=0;n<stroke.Length;n++){
                float a=start+(end-start)*n/(stroke.Length-1);
                stroke[n]=centre+(tangent*Cos(a)+near*Sin(a))*radius;
            }
            view.Strand(stroke,stroke.Length,colour,alpha);
        }
        void Contact(View3D view,V3 water,double clock,float scale,float sink,float wake,float action,V3 axis){
            float above=Math.Max(0,Math.Min(1,1-sink/115));
            float perimeter=scale*(sink<=12?shoulder:Math.Max(5,shoulder*(1-(sink-12)/32)));
            if(above>0){
                // Broken, darkened reflection below the meniscus. It disappears
                // band by band as the real antenna goes under the water.
                V3 mirrored=axis-2*down*V3.Dot(axis,down);
                for(int k=0;k<6;k++){
                    float a=(.067f+.145f*k)*above,b=a+.10f*above;
                    float slide=Sin(clock*4.2+k*1.8)*.008f;
                    stroke[0]=water-mirrored*(a*scale*73)+tangent*slide;
                    stroke[1]=water-mirrored*(b*scale*73)+tangent*(slide*.7f);
                    view.Strand(stroke,2,k>3?tipColour:0x263031,.31f-.019f*k);
                }
                Arc(view,water,perimeter*1.08f,.14f,3.01f,0x162c35,.83f);
                Arc(view,water,perimeter*1.24f,.46f,2.50f,0xe5f2eb,.72f);
            }
            for(int k=0;k<2;k++){
                float t=(float)((clock*.73+water.Z*.043+k*.50)%1);
                float ripple=scale*(shoulder+21+t*(53+action*59));
                V3 centre=water-tangent*(scale*t*wake*98)+near*(scale*t*5);
                float strength=(.43f+action*.32f)*(1-t);
                Arc(view,centre,ripple,.32f+Sin(clock)*.29f,2.84f,0xd1e4e6,strength);
                Arc(view,centre,ripple,3.71f,5.87f,0xc0ddde,strength*.76f);
            }
        }
        internal V3 Wet(View3D view,V3 water,double clock,float lean,float sink,float wake,float action){
            float unit=Units(water);
            V3 axis=(down+tangent*lean+near*(.059f*Sin(clock*2.2+water.X))).Unit;
            Basis3 frame=Frame(water+axis*(sink*unit),axis,unit);
            Contact(view,water,clock,unit,sink,wake,action,axis);
            V3 plane=new V3(V3.Dot(frame.X,down),V3.Dot(frame.Y,down),V3.Dot(frame.Z,down))/unit;
            float limit=-sink*plane.Y;
            if(sink<119)slice.DrawCatch(view,frame,plane,limit,stillPlane);
            if(V3.Dot(plane,eye)+4<limit)return Eye(view,frame);
            return water;
        }
    }
    static FloatBody riverFloat,liveFloat;
    static FloatBody Indicator(bool live){
        if(live)return liveFloat??(liveFloat=new FloatBody(true));
        return riverFloat??(riverFloat=new FloatBody(false));
    }
    internal static V3 WaterFloat(View3D view,V3 surface,bool live,double clock,float lean,float sink,float wake,float force){
        return Indicator(live).Wet(view,surface,clock,lean,sink,wake,force);
    }
    internal static V3 AirborneFloat(View3D view,V3 centre,bool live,double clock,float cast,double side,V3 target){
        return Indicator(live).Suspended(view,centre,clock,cast,side,target);
    }
}
