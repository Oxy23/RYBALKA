internal struct SpeciesShape3 {
    internal readonly float Height,Girth,Head,Shoulder,Peduncle,Snout,Gape,Dorsal,Tail,Fork,Eye;
    internal SpeciesShape3(float height,float girth,float head,float shoulder,float peduncle,
        float snout,float gape,float dorsal,float tail,float fork,float eye){
        Height=height;Girth=girth;Head=head;Shoulder=shoulder;Peduncle=peduncle;Snout=snout;
        Gape=gape;Dorsal=dorsal;Tail=tail;Fork=fork;Eye=eye;
    }
}
internal static partial class SpeciesProfiles3D {
    internal static SpeciesShape3 Get(int id){
        if(id>=0&&id<160){
            switch(id/32){
                case 0:return S0[id];
                case 1:return S1[id-32];
                case 2:return S2[id-64];
                case 3:return S3[id-96];
                case 4:return S4[id-128];
            }
        }
        return new SpeciesShape3(1,1,1,0,1,1,1,1,1,1,1);
    }
}
