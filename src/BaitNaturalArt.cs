using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Game {
    // Use individual centre lines rather than recolouring a single sinusoid.
    // Positions live in the same 160 x 111 space as the other bait portraits.
    void BPWorm(BaitForm f){
        switch(f.Id){
            case 0: BPSkin(f,0xb36758,5.5,0,-59,9,-38,20,-15,4,0,-21,23,-25,43,-5,60,0);break;
            case 12:BPSkin(f,0xa54435,4.7,1,-57,-12,-43,12,-15,25,5,12,16,-19,38,-24,54,-7,44,12);break;
            case 13:BPSkin(f,0xc5827b,5.7,0,-62,-6,-37,-20,-6,9,22,25,56,14,59,-4,40,-9);break;
            case 14:BPSkin(f,0xa95343,7.3,0,-62,21,-40,24,-15,4,-21,-19,-6,-29,22,-24,36,7,60,17);break;
            case 15:BPSkin(f,0x903b28,5.8,0,-53,18,-36,25,-25,5,-36,-15,-19,-29,8,-23,34,11,56,10);break;
            case 16:BPSkin(f,0xb7543e,6.5,1,-53,-28,-56,-4,-23,21,12,25,46,16,53,-9,30,-21,7,-10,2,3);break;
            case 194:BPSkin(f,0xb05b4e,3.8,0,-60,18,-34,-10,-9,13,13,18,24,7,28,-19,43,-24,61,-12);break;
            case 195:BPSkin(f,0xb0332a,5.3,0,-60,0,-52,-18,-29,-24,4,-4,27,-14,54,-9,44,16,21,27);break;
            case 196:BPSkin(f,0xa96d4d,5.8,0,-43,29,-54,5,-27,-12,6,-21,45,-27,54,-6,41,20,9,18,-3,8);break;
            case 197:BPSkin(f,0xc87777,7.1,0,-55,-16,-33,1,-37,17,-24,25,-5,14,4,-17,30,-27,54,-7,56,9);break;
            case 223:BPSkin(f,0xc34125,5.8,1,-64,21,-45,15,-40,-10,-23,-26,5,-17,13,11,33,25,57,15,62,-4,52,-16);break;
            case 224:BPSkin(f,0xdbb596,5.4,0,-58,17,-45,-16,-19,-9,6,16,35,23,54,10,46,-19,28,-24);break;
            case 225:BPSkin(f,0xba3733,5.5,0,-55,-16,-37,-25,-14,-13,-5,14,19,23,43,12,43,-14,21,-23,7,-12);break;
            case 226:BPSkin(f,0x84a05a,5.9,0,-48,-20,-62,6,-36,24,-4,20,20,-1,22,-23,43,-30,56,-10,62,18);break;
            case 227:BPSkin(f,0xb46a56,7.6,0,-60,-5,-26,14,0,1,-8,-19,-29,-18,-44,0,-17,25,18,24,44,6,49,-18,61,-25);break;
            case 228:
                BPSkin(f,0xb86442,4.8,0,-59,12,-36,-13,-27,-29,3,-23,28,5,57,2);
                BPSkin(f,0x9c3924,5.0,0,-39,30,-48,10,-23,2,0,18,26,-8,40,-23,54,-13);
                BPSkin(f,0xce704e,4.6,0,-52,-7,-37,13,-14,12,0,-11,23,3,44,27,64,14);
                break;
            default:BPSkin(f,0xb46b49,4+f.V(1)*2,0,-58,-8,-40,23,-5,9,30,-20,59,12);break;
        }
    }
    void BPBloodworm(BaitForm f){
        switch(f.Id){
            case 9:BPSkin(f,0xca2923,3.4,2,-44,-28,-52,-3,-34,19,-9,26,16,22,38,-2,53,-12);break;
            case 19:BPSkin(f,0xbe1d29,4.8,2,-50,20,-17,28,19,17,40,-3,35,-22,13,-27,-10,-11);break;
            case 20:
                BPSkin(f,0x991628,3,2,-49,-20,-16,-23,5,5,33,12,55,-7);
                BPSkin(f,0xb51b25,3,2,-52,7,-24,18,-4,2,25,-19,47,-20,56,8);
                BPSkin(f,0xd73121,3.5,2,-45,14,-37,-13,-19,-23,-4,-7,4,17,30,27,52,19);
                break;
            case 200:BPSkin(f,0xcb291e,2.4,2,-38,27,-49,10,-20,-8,-8,-26,24,-17,32,14,45,21);break;
            case 232:BPSkin(f,0xd33724,2.9,2,-55,-11,-20,2,-11,17,5,30,32,21,46,-5,32,-21,21,-16);break;
            default:BPSkin(f,0xba2225,3.6,2,-49,30,-28,20,-30,-7,-15,-26,8,-20,23,10,44,12,58,-4);break;
        }
    }
    void BPMaggot(BaitForm f,string name){
        if(name=="кастер"){
            BPBezierBody(f,0x994523,-45,45,0,26,14,21,1);
            for(int j=-4;j<=4;j++){
                double x=j*8,y=16*Math.Sqrt(1-x*x/2025);
                BPStem(new double[]{x,-y,x+4,-y*.4,x+4,y*.5,x,y},0x552317,1.3);
                BPLine(x+1,-y*.48,x+2,-y*.68,0xe09358,1.7);
            }
            BPOval(-40,0,9,11,0x481e19);
            return;
        }
        switch(f.Id){
            case 2:BPSkin(f,0xe1c38f,10,3,-46,-6,-33,10,-9,16,16,7,43,-15);break;
            case 17:BPSkin(f,0xdf633c,10.5,3,-44,-21,-37,-4,-20,14,10,19,38,-5);break;
            case 18:BPSkin(f,0xecdcb9,11.3,3,-41,17,-23,1,-6,-16,15,-17,38,7);break;
            case 229:BPSkin(f,0xe59975,9.3,3,-34,-22,-36,0,-17,17,12,12,31,-13);break;
            case 230:BPSkin(f,0xdab98c,13.7,3,-53,0,-30,-12,-6,-12,12,-1,31,16,51,13);break;
            default:
                BPSkin(f,0xc28439,6.2,4,-60,-5,-35,19,-12,22,15,10,31,-15,55,-24);
                for(int j=0;j<3;j++){BPLine(31+j*6,-12-j*3,40+j*6,-4-j*2,0x7d4827,1.8);}
                break;
        }
    }

    bool BPMarineNatural(BaitForm f,string name){
        if(name.Contains("пескожил")){
            BPSkin(f,0x966f4b,5.3,1,-57,16,-25,27,3,14,15,-18,36,-24,54,-7,42,18);
            for(int j=0;j<7;j++){
                double x=-38+5*j,y=26-10*Math.Pow(j/6d,2);
                BPLine(x,y+3,x+1,y+8+(j%3),0xbb6446,1.3);
                BPLine(x,y-3,x-3,y-9+(j%3),0xbb6446,1.3);
            }
            return true;
        }
        if(name.Contains("мидии")){
            BPShape(f,0x323d56,-49,14,-37,-16,-7,-32,23,-30,45,-22,54,1,44,19,29,25,5,24,-28,20);
            BPStem(new double[]{-45,12,-16,2,16,-33,45,-11},0x9cadbe,1.6);
            BPStem(new double[]{-40,12,7,7,31,-16,45,-2},0x718a92,1.1);
            BPShape(f,0xd58432,-42,13,-16,-1,-11,-13,9,-21,31,-15,38,7,22,18,4,20,-21,12);
            BPBezierBody(f,0xf2bd69,-22,34,2,14,15,12,-8);
            BPStem(new double[]{-6,-6,-2,7,9,11,30,6},0x863e2c,1.4);
            return true;
        }
        if(name.Contains("щупальце")){
            BPSkin(f,0xd6a29a,10,5,-58,17,-32,19,-9,-8,4,-21,29,-17,44,5,62,-4);
            return true;
        }
        if(name.Contains("сайр")){
            BPShape(f,0x66768a,-63,-3,-42,-23,14,-20,55,-4,45,7,7,0,-28,1);
            BPShape(f,0xe6c7ad,-63,-3,-31,-11,11,-11,55,-4,57,9,15,21,-40,15);
            for(int j=-4;j<4;j++){
                int x=j*10;
                BPLine(x,-8,x-7,1,0xc38978,1.8);
                BPLine(x-7,1,x+4,13,0xc38978,1.8);
            }
            BPStem(new double[]{-48,6,-18,-4,26,12,54,3},0xffebd8,1.4);
            return true;
        }
        if(name=="северная креветка"||name=="хвост креветки"){
            bool whole=name.StartsWith("север");
            int coat=whole?0xf08d65:0xc97461;
            for(int j=0;j<7;j++){
                double a=(j-4)*.43,x=11+Math.Sin(a)*26,y=11-Math.Cos(a)*28,r=16-j*1.12;
                BPOval(x,y,r*1.48,r*1.41,0x9d473a);
                BPOval(x,y-1,r*1.41,r*1.27,coat);
                BPOval(x-.15*r,y-.26*r,r*.83,r*.51,0xefbc94,202);
                if(j<5)BPStem(new double[]{x,y+3,x+2,y+8,x-9,y+19,x-13,y+20},0xd68566,1.5);
            }
            BPShape(f,0xe38964,36,-3,52,10,48,18,37,8,42,22,31,24,28,5,17,16,16,7,28,-5);
            if(whole){
                BPShape(f,coat,-44,7,-22,-9,-6,-13,1,5,-9,16,-34,17);
                BPEye(f,-32,9,5);
                BPStem(new double[]{-32,14,-67,12,-38,-34,-74,-22},0xe4ac87,1.3);
                BPStem(new double[]{-32,11,-55,19,-63,3,-74,26},0xe4ac87,1.3);
            }
            return true;
        }
        return false;
    }

    // Sample by arc length: segments stay joined along tight bends. A dark
    // underside, paired skin folds and a wet ridge read even at card scale.
    void BPSkin(BaitForm f,int color,double radius,int kind,params double[] coords){
        var knots=new PointF[coords.Length/2];
        for(int i=0;i<knots.Length;i++)knots[i]=BPPoint(coords[i*2],coords[i*2+1]);
        PointF[] curve;
        using(var path=new GraphicsPath()){
            path.AddCurve(knots,.53f);path.Flatten(null,.18f);
            curve=path.PathPoints;
        }
        var distance=new double[curve.Length];
        for(int i=1;i<curve.Length;i++)
            distance[i]=distance[i-1]+Distance(curve[i-1].X,curve[i-1].Y,curve[i].X,curve[i].Y);
        double total=distance[distance.Length-1];
        int n=(int)Math.Ceiling(total/(kind==3?7.4:kind==4?6.6:kind==2?4.1:3.4));
        int ptr=1;
        int dark=BPMix(color,0x210f18,kind==3?.39:.30),light=BPMix(color,0xffdabf,.53);
        PointF prior=curve[0];
        using(var pen=new Pen(Color.White,1)){
            pen.StartCap=pen.EndCap=LineCap.Round;
            for(int i=1;i<=n;i++){
                double t=i/(double)n,d=t*total;
                while(ptr<curve.Length-1&&distance[ptr]<d)ptr++;
                PointF p=curve[ptr-1],q=curve[ptr];
                double k=(d-distance[ptr-1])/Math.Max(.00001,distance[ptr]-distance[ptr-1]);
                PointF next=BPPoint(p.X+(q.X-p.X)*k,p.Y+(q.Y-p.Y)*k);
                double l=Math.Max(.001,Distance(prior.X,prior.Y,next.X,next.Y));
                double nx=-(next.Y-prior.Y)/l,ny=(next.X-prior.X)/l;
                bool band=kind<2&&t>.67&&t<.77;
                double taper=kind==5?1.13-t:kind==3?.28+.69*Math.Pow(Math.Sin(t*Math.PI*.88),.68):
                    kind==2?.59+.4*Math.Sin(t*Math.PI):.23+.72*Math.Pow(Math.Sin(t*Math.PI*.92),.39);
                double r=radius*taper*(band?1.16:1);
                int coat=band?BPMix(color,0xfabe86,.47):color;
                pen.Color=BPColor(f.Mono?f.Body:dark);pen.Width=(float)(2*r+.65);
                g.DrawLine(pen,prior,next);
                if(!f.Mono){
                    pen.Color=BPColor(coat);pen.Width=(float)(1.76*r);
                    g.DrawLine(pen,BPPoint(prior.X-r*.055,prior.Y-r*.17),BPPoint(next.X-r*.055,next.Y-r*.17));
                    int ring=kind==1?0xf9a94c:BPMix(color,0x5c261c,.46);
                    if(kind==5&&i%2==0){
                        BPOval(prior.X,prior.Y+r*.5,r*.86,r*.72,0xffd9c8);
                        BPOval(prior.X,prior.Y+r*.5,r*.46,r*.3,0x985e6d);
                    }
                    if(kind!=5&&!band){
                        pen.Width=kind==1||kind==3?1.05f:.68f;
                        pen.Color=BPColor(ring,kind==1?225:189);
                        g.DrawLine(pen,BPPoint(prior.X+nx*r*.85,prior.Y+ny*r*.85),BPPoint(prior.X-nx*r*.85,prior.Y-ny*r*.85));
                    }
                    pen.Width=(float)(.27*r);
                    pen.Color=BPColor(light,225);
                    g.DrawLine(pen,BPPoint(prior.X-r*.12,prior.Y-r*.48),BPPoint(next.X-r*.12,next.Y-r*.48));
                    if(i%4!=0)BPOval(prior.X-r*.12,prior.Y-r*.53,.54*r+.13,.22*r,0xffe6d3,186);
                }
                prior=next;
            }
        }
        if(kind>=2&&kind!=5){
            BPOval(prior.X,prior.Y,radius*1.35,radius*1.24,kind==3?0x844531:0x47161a);
            if(!f.Mono)BPOval(prior.X,prior.Y-radius*.21,radius*.46,radius*.28,0xffd8b8,191);
        }
    }
}
