using System;
using System.Drawing;

partial class Game {
    const int BottomSlots=2;
    sealed class BottomTrack {
        public bool Active,Merged;
        public double Age,Duration,Gap,Height,Direction,Near,Power,Side,Z;
    }
    sealed class BottomScene {
        public readonly BottomTrack[] Fish={new BottomTrack(),new BottomTrack()};
        public readonly Random Random;
        public BottomScene(int seed){Random=new Random(seed);}
    }
    BottomScene bottomScene;
    readonly double[][] bottomRangeLog={new double[145],new double[145]};
    readonly double[][] bottomGainLog={new double[145],new double[145]};

    void BeginBottomEcho(){
        bottomScene=null;
        if(!Balance)return;
        var hole=Near(px,py);
        if(hole!=null&&hole.Bottom!=null){bottomScene=hole.Bottom;return;}
        int seed=unchecked((int)(px*91)^(int)(py*191)*2879^place*8893^(int)(clock*.26)*811);
        bottomScene=new BottomScene(seed);
        if(hole!=null)hole.Bottom=bottomScene;
        var rng=bottomScene.Random;
        // A newly lowered transducer may see nobody, one fish, or two already present.
        int residents=rng.NextDouble()<.83?(rng.NextDouble()<.43?2:1):0;
        for(int i=0;i<BottomSlots;i++){
            var f=bottomScene.Fish[i];
            if(i<residents)SetBottomTrack(f,i,true);
            else f.Gap=4+rng.NextDouble()*18;
        }
    }

    void SetBottomTrack(BottomTrack f,int slot,bool present){
        var rng=bottomScene.Random;
        f.Active=true;
        f.Merged=rng.NextDouble()<(slot==0?.56:.19);
        f.Duration=17+rng.NextDouble()*25;
        f.Age=present?5+rng.NextDouble()*6:0;
        f.Height=f.Merged?.036+rng.NextDouble()*.035:slot==0?.145+rng.NextDouble()*.108:.31+rng.NextDouble()*.15;
        if(slot==1&&!f.Merged&&bottomScene.Fish[0].Active&&bottomScene.Fish[0].Merged)f.Height-=.06;
        f.Direction=rng.Next(2)==0?-1:1;
        f.Near=.10+rng.NextDouble()*.37;
        f.Power=.63+rng.NextDouble()*.39;
        MoveBottomTrack(f);
    }

    static double EaseEcho(double t){t=Clamp(t,0,1);return t*t*(3-2*t);}
    void MoveBottomTrack(BottomTrack f){
        double age=f.Age;
        double beam=.13+baseDepth*.172;
        double near=f.Near+.078*Math.Sin(age*.37+f.Near*9);
        double perimeter=1.83;
        double side=age<4.2?perimeter+(near-perimeter)*EaseEcho(age/4.2)
            :age>f.Duration-5.8?near+(perimeter-near)*EaseEcho((age-(f.Duration-5.8))/5.8):near;
        f.Side=f.Direction*beam*side;
        f.Z=Clamp(baseDepth-f.Height+(f.Merged?.013:.044)*Math.Sin(age*.61+f.Near*4),.065,baseDepth-.02);
    }

    void StepBottomEcho(double dt){
        if(bottomScene==null)return;
        for(int i=0;i<BottomSlots;i++){
            var f=bottomScene.Fish[i];
            if(f.Active){
                f.Age+=dt;
                if(f.Age>=f.Duration){
                    f.Active=false;f.Gap=6+bottomScene.Random.NextDouble()*19;
                }else MoveBottomTrack(f);
            }else if((f.Gap-=dt)<=0)SetBottomTrack(f,i,false);
        }
    }

    // One resident can become the moving echo. Others keep drifting on their own.
    void SelectBottomApproach(){
        if(bottomScene==null)return;
        BottomTrack selected=null;
        double bestEcho=.13;
        for(int i=0;i<BottomSlots;i++){
            var f=bottomScene.Fish[i];
            if(!f.Active||f.Age<2.8||f.Duration-f.Age<3.6)continue;
            double echo=EchoGain(f.Side,f.Z)*f.Power;
            if(echo>bestEcho){bestEcho=echo;selected=f;}
        }
        if(selected==null)return;
        balanceHome=fishDepth=selected.Z;
        fishAcross=balanceSide=selected.Side;
        // Keep the side of departure even when the strongest return is right on-axis.
        if(Math.Abs(balanceSide)<.012)balanceSide=selected.Direction*.012;
        selected.Active=false;
        selected.Gap=9+bottomScene.Random.NextDouble()*14;
    }

    void SampleBottomEcho(int idx){
        for(int i=0;i<BottomSlots;i++){
            var f=bottomScene==null?null:bottomScene.Fish[i];
            bool active=f!=null&&f.Active;
            bottomRangeLog[i][idx]=active?Math.Sqrt(f.Z*f.Z+f.Side*f.Side):-1;
            bottomGainLog[i][idx]=active?EchoGain(f.Side,f.Z)*f.Power:0;
        }
    }

    // Range and echo strength, not a fish icon. Targets under the resolving
    // distance of the bottom return merge into a small bump on the bottom line.
    void DrawBottomEcho(int idx,int next,int j,int xx,int chart,int ht,double top,int liveX) {
        double bottomWindow=baseDepth-top;
        int edge=chart+ht;
        for(int i=0;i<BottomSlots;i++){
            double gain=bottomGainLog[i][idx]*(.48+sensitivity*.20);
            double distance=bottomRangeLog[i][idx];
            if(gain<.12||distance<=0||distance<top||distance>baseDepth+.046)continue;
            int center=chart+(int)(ht*(distance-top)/bottomWindow);
            int size=1+(int)(Math.Min(1.2,gain)*2.65);
            int colour=gain>.69?0xf9aa4d:gain>.39?0xe66b43:0x9d4946;
            if(center>=edge-5){
                int height=1+(int)(Math.Min(gain,1.1)*5.3);
                Box(xx,edge-height,2,height,colour);
                if(gain>.73)Box(xx,edge-height,2,1,0xffcb73);
                if(j==0)Box(liveX,edge-height,3+size*2,height,colour);
            }else{
                double newRange=bottomRangeLog[i][next];
                if(j>0&&bottomGainLog[i][next]*(.48+sensitivity*.20)>=.12&&newRange>=top&&newRange<baseDepth){
                    int y2=chart+(int)(ht*(newRange-top)/bottomWindow);
                    if(Math.Abs(y2-center)<=5)Line(xx,center,xx+1,y2,colour,size);
                }
                Box(xx,center-size/2,2,size,colour);
                if(j==0)Box(liveX,center-size/2,2+size*2,size,colour);
            }
        }
    }
}
