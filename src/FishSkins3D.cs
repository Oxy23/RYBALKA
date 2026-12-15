using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;

// Side-reference colour maps wrapped onto the body's stable geometry UVs.
// The material is never drawn as a card: the renderer samples the fish's
// lighted surface. Eyes, rays, fins, mouth and gills are separate 3D geometry.
internal static class FishSkins3D {
    internal const int Width=192,Height=88;
    internal sealed class Skin {
        internal readonly int[] Texels;
        internal readonly int PixelWidth,PixelHeight;
        internal readonly bool DirectAlbedo;
        internal Skin(int[] pixels,int w,int h,bool direct=false){Texels=pixels;PixelWidth=w;PixelHeight=h;DirectAlbedo=direct;}
    }
    static readonly int[][] pages=new int[10][];
    static readonly Dictionary<int,Skin> loaded=new Dictionary<int,Skin>();
    static readonly Queue<int> recent=new Queue<int>();
    static readonly bool[] unavailable=new bool[10];
    static int[] Decode(string name,int w,int h){
        using(var str=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)){
            if(str==null)return null;
            using(var bitmap=new Bitmap(str)){
                if(bitmap.Width!=w||bitmap.Height!=h)return null;
                using(var packed=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
                    using(Graphics draw=Graphics.FromImage(packed))draw.DrawImageUnscaled(bitmap,0,0);
                    var pixels=new int[w*h];
                    BitmapData data=packed.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                    try{
                        for(int y=0;y<h;y++)Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),pixels,y*w,w);
                    }finally{packed.UnlockBits(data);}
                    return pixels;
                }
            }
        }
    }
    // Half-oval marks traced on the 192 x 88 sides. cx = mark centre,
    // rx/ry = horizontal radius and depth from the appropriate edge.
    // source = centre of a clean, scale-matched swatch in the same row.
    // For narrow patterns a negative source mirrors a half-width swatch.
    static bool HasPaintedFin(int id,bool ventral,out int cx,out int rx,out int ry,out int source){
        if(!ventral) switch(id){
            case 0:      cx=137; rx=26; ry=36; source=-73; return true;
            case 1:      cx=145; rx=34; ry=23; source=-66; return true;
            case 2:      cx=137; rx=28; ry=58; source=81; return true;
            case 10:     cx=142; rx=25; ry=40; source=-61; return true;
            case 11:     cx=138; rx=22; ry=31; source=92; return true;
            case 15:     cx=143; rx=25; ry=42; source=-67; return true;
            case 16:     cx=146; rx=23; ry=31; source=-84; return true;
            case 17:     cx=147; rx=22; ry=29; source=-67; return true;
            case 18:     cx=147; rx=24; ry=31; source=94; return true;
            case 20:     cx=147; rx=26; ry=35; source=84; return true;
            case 21:     cx=145; rx=25; ry=37; source=87; return true;
            case 22:     cx=127; rx=31; ry=78; source=-64; return true;
            case 23:     cx=133; rx=33; ry=37; source=-67; return true;
            case 24:     cx=111; rx=26; ry=78; source=164; return true;
            case 26:     cx=134; rx=26; ry=48; source=-75; return true;
            case 30:     cx=139; rx=42; ry=81; source=-55; return true;
            case 32:     cx=139; rx=32; ry=23; source=-64; return true;
            case 34:     cx=129; rx=28; ry=34; source=-64; return true;
            case 35:     cx=127; rx=25; ry=42; source=-66; return true;
            case 36:     cx=145; rx=24; ry=40; source=-84; return true;
            case 37:     cx=136; rx=25; ry=30; source=-65; return true;
            case 40:     cx=142; rx=39; ry=77; source=-64; return true;
            case 47:     cx=107; rx=32; ry=49; source=-139; return true;
            case 62:     cx=119; rx=32; ry=65; source=-55; return true;
            case 63:     cx=118; rx=33; ry=66; source=-52; return true;
            case 64:     cx=132; rx=28; ry=61; source=-65; return true;
            case 65:     cx=134; rx=23; ry=39; source=80; return true;
            case 66:     cx=130; rx=20; ry=27; source=76; return true;
            case 67:     cx=128; rx=24; ry=40; source=78; return true;
            case 68:     cx=134; rx=26; ry=49; source=-68; return true;
            case 69:     cx=115; rx=29; ry=60; source=-56; return true;
            case 70:     cx=131; rx=23; ry=30; source=79; return true;
            case 71:     cx=114; rx=29; ry=61; source=-53; return true;
            case 72:     cx=121; rx=33; ry=69; source=-55; return true;
            case 73:     cx=123; rx=32; ry=70; source=-59; return true;
            case 79:     cx=141; rx=44; ry=87; source=-52; return true;
            case 88:     cx=139; rx=26; ry=38; source=80; return true;
            case 89:     cx=144; rx=26; ry=44; source=76; return true;
            case 90:     cx=124; rx=23; ry=30; source=72; return true;
            case 91:     cx=139; rx=24; ry=47; source=78; return true;
            case 92:     cx=140; rx=22; ry=39; source=-69; return true;
            case 93:     cx=143; rx=28; ry=62; source=-58; return true;
            case 97:     cx=94; rx=20; ry=69; source=136; return true;
            case 101:    cx=166; rx=25; ry=32; source=116; return true;
            case 103:    cx=117; rx=28; ry=40; source=-145; return true;
            case 106:    cx=124; rx=25; ry=55; source=-69; return true;
            case 107:    cx=127; rx=27; ry=55; source=-66; return true;
            case 108:    cx=121; rx=25; ry=41; source=-62; return true;
            case 109:    cx=119; rx=26; ry=74; source=-65; return true;
            case 110:    cx=128; rx=26; ry=25; source=-72; return true;
            case 111:    cx=95; rx=32; ry=40; source=-133; return true;
            case 112:    cx=104; rx=11; ry=45; source=127; return true;
            case 114: case 115: cx=89; rx=24; ry=44; source=139; return true;
            case 116:    cx=76; rx=25; ry=48; source=135; return true;
            case 129:    cx=108; rx=26; ry=52; source=160; return true;
            case 130:    cx=112; rx=24; ry=35; source=-136; return true;
            case 131:    cx=124; rx=27; ry=42; source=-69; return true;
            case 138:    cx=91; rx=22; ry=28; source=-113; return true;
            case 144:    cx=104; rx=23; ry=57; source=-127; return true;
            case 148:    cx=91; rx=25; ry=55; source=-117; return true;
            case 149:    cx=88; rx=25; ry=55; source=-119; return true;
            case 150:    cx=87; rx=25; ry=55; source=-112; return true;
            case 155:    cx=133; rx=27; ry=66; source=-76; return true;
            case 156:    cx=94; rx=39; ry=56; source=-152; return true;
        }
        else switch(id){
            case 0:      cx=170; rx=21; ry=58; source=124; return true;
            case 1:      cx=175; rx=20; ry=42; source=-121; return true;
            case 2:      cx=158; rx=23; ry=40; source=109; return true;
            case 10:     cx=171; rx=22; ry=55; source=111; return true;
            case 11:     cx=169; rx=21; ry=56; source=114; return true;
            case 15:     cx=173; rx=21; ry=58; source=127; return true;
            case 16:     cx=167; rx=22; ry=43; source=112; return true;
            case 17:     cx=165; rx=22; ry=43; source=109; return true;
            case 18:     cx=166; rx=22; ry=43; source=119; return true;
            case 20:     cx=168; rx=20; ry=54; source=109; return true;
            case 21:     cx=172; rx=21; ry=54; source=117; return true;
            case 22:     cx=153; rx=21; ry=48; source=-103; return true;
            case 23:     cx=151; rx=21; ry=39; source=-92; return true;
            case 26:     cx=165; rx=22; ry=42; source=103; return true;
            case 30:     cx=165; rx=22; ry=45; source=104; return true;
            case 32:     cx=176; rx=22; ry=46; source=123; return true;
            case 35:     cx=153; rx=20; ry=37; source=-96; return true;
            case 36:     cx=174; rx=20; ry=53; source=-116; return true;
            case 40:     cx=169; rx=21; ry=52; source=109; return true;
            case 62:     cx=171; rx=21; ry=40; source=-119; return true;
            case 63:     cx=170; rx=20; ry=37; source=124; return true;
            case 64:     cx=171; rx=21; ry=41; source=118; return true;
            case 65:     cx=168; rx=21; ry=42; source=115; return true;
            case 66:     cx=169; rx=21; ry=46; source=121; return true;
            case 67:     cx=169; rx=20; ry=40; source=116; return true;
            case 68:     cx=170; rx=21; ry=42; source=111; return true;
            case 69:     cx=171; rx=22; ry=40; source=-123; return true;
            case 70:     cx=169; rx=21; ry=45; source=125; return true;
            case 71:     cx=171; rx=22; ry=40; source=-124; return true;
            case 72:     cx=168; rx=21; ry=41; source=122; return true;
            case 73:     cx=168; rx=21; ry=41; source=-125; return true;
            case 88:     cx=165; rx=21; ry=49; source=107; return true;
            case 89:     cx=168; rx=21; ry=50; source=113; return true;
            case 90:     cx=151; rx=22; ry=41; source=105; return true;
            case 91:     cx=171; rx=21; ry=59; source=119; return true;
            case 92:     cx=175; rx=21; ry=48; source=130; return true;
            case 93:     cx=176; rx=21; ry=55; source=122; return true;
            case 97:     cx=95; rx=25; ry=54; source=-122; return true;
            case 101:    cx=176; rx=22; ry=41; source=-102; return true;
            case 105:    cx=74; rx=33; ry=59; source=149; return true;
            case 106:    cx=164; rx=21; ry=40; source=117; return true;
            case 107:    cx=167; rx=21; ry=40; source=123; return true;
            case 108:    cx=172; rx=22; ry=47; source=-91; return true;
            case 109:    cx=158; rx=22; ry=53; source=100; return true;
            case 110:    cx=170; rx=24; ry=49; source=119; return true;
            case 112:    cx=79; rx=25; ry=44; source=-109; return true;
            case 114:    cx=79; rx=26; ry=43; source=131; return true;
            case 115:    cx=79; rx=26; ry=43; source=-107; return true;
            case 116:    cx=76; rx=23; ry=49; source=130; return true;
            case 122:    cx=73; rx=31; ry=60; source=137; return true;
            case 123:    cx=66; rx=30; ry=39; source=137; return true;
            case 124:    cx=73; rx=32; ry=60; source=139; return true;
            case 127:    cx=66; rx=33; ry=34; source=134; return true;
            case 128:    cx=77; rx=27; ry=84; source=140; return true;
            case 131:    cx=165; rx=21; ry=43; source=122; return true;
            case 133:    cx=88; rx=39; ry=73; source=-127; return true;
            case 134:    cx=84; rx=31; ry=67; source=147; return true;
            case 135:    cx=81; rx=28; ry=78; source=138; return true;
            case 137:    cx=81; rx=36; ry=47; source=-133; return true;
            case 139:    cx=79; rx=32; ry=81; source=143; return true;
            case 140:    cx=86; rx=28; ry=64; source=145; return true;
            case 141:    cx=94; rx=45; ry=75; source=-143; return true;
            case 148:    cx=80; rx=27; ry=64; source=138; return true;
            case 149:    cx=79; rx=30; ry=61; source=-116; return true;
            case 150:    cx=79; rx=30; ry=61; source=-122; return true;
            case 155:    cx=156; rx=21; ry=37; source=106; return true;
            case 156:    cx=91; rx=36; ry=86; source=-155; return true;
        }
        cx=rx=ry=source=0;
        return false;
    }
    static void ClearPaintedFin(int[] tile,int id){
        // A few sea fish have their side stripe dragged up into the painted
        // sail. Restore its measured course, with sub-texel displacement in
        // rows for each group of four columns starting at x=60. Only these
        // six maps use this pass; all other marking repairs are local.
        sbyte[] delta=null;
        switch(id){
            case 97:  delta=new sbyte[]{0,0,0,0,1,4,5,7,8,7,7,8,6,5,4,1,-2,-7,-11,-5,-1,2,3,5,6,5,3,1,2,2,1,0,0};break;
            case 112: delta=new sbyte[]{0,0,0,-6,-5,4,6,9,10,4,-6,-15,-12,-4,4,7,11,12,12,10,5,2,-3,-12,-5,6,7,7,5,1,0,0,0};break;
            case 113: delta=new sbyte[]{0,0,0,0,0,2,5,9,9,3,-12,-12,-6,0,4,4,5,5,4,3,1,0,-3,-7,-8,-4,-5,-4,-2,0,1,0,0};break;
            case 114: delta=new sbyte[]{0,0,0,-6,-6,3,6,8,6,-1,-10,-11,-8,-4,1,4,5,6,8,9,6,4,-2,-8,-4,0,0,-1,0,1,1,1,0};break;
            case 115: delta=new sbyte[]{0,0,0,-6,-5,4,8,9,7,-4,-12,-11,-7,-3,1,3,4,4,3,1,0,-1,-2,-4,-6,-3,1,3,3,3,3,1,0};break;
            case 116: delta=new sbyte[]{0,-3,4,12,12,7,0,-12,-12,-8,-3,1,5,8,9,8,5,3,1,0,-1,-4,-5,-8,-3,0,1,1,1,0,0,0,0};break;
        }
        if(delta!=null){
            for(int x=60;x<60+4*(delta.Length-1);x++){
                int k=(x-60)/4;
                float shift=delta[k]+(delta[k+1]-delta[k])*(x%4)*.25f;
                if(shift==0)continue;
                // Always sample ahead of the write head. With |shift| <= 15
                // the mapped slope stays positive on both sides of the line.
                for(int n=0;n<Height-1;n++){
                    int y=shift>0?n:Height-2-n;
                    float src=y+shift*Math.Min(1,(Height-1-y)/43f)*(shift>0?1:Math.Min(1,y/20f));
                    int ix=(int)src,ratio=(int)((src-ix)*256);
                    int i=tile[ix*Width+x],j=tile[(ix+1)*Width+x];
                    int rb=(int)((((uint)(i&0xff00ff)*(uint)(256-ratio)+
                        (uint)(j&0xff00ff)*(uint)ratio)>>8)&0xff00ff);
                    int g=(((i&0xff00)*(256-ratio)+(j&0xff00)*ratio)>>8)&0xff00;
                    tile[y*Width+x]=unchecked((int)0xff000000)|rb|g;
                }
            }
        }
        // Fit real adjacent scales to the printed fins the mesh replaces.
        // Feather only the seam, preserving the original scale pitch, lateral
        // line and colour gradient. Once on load, no per-frame processing.
        for(int edge=0;edge<2;edge++){
            int cx,rx,ry,source;
            if(!HasPaintedFin(id,edge!=0,out cx,out rx,out ry,out source))continue;
            int first=Math.Max(0,cx-rx+1),last=Math.Min(Width-1,cx+rx-1);
            for(int y=0;y<ry;y++){
                int row=(edge==0?y:Height-1-y)*Width;
                float v=y/(float)ry;
                for(int x=first;x<=last;x++){
                    float u=(x-cx)/(float)rx;
                    float a=1-u*u-v*v;
                    if(a<=0)continue;
                    int sx=source<0?-source+Math.Abs(x-cx):source+x-cx;
                    int j=tile[row+sx];
                    if(a>=.46f){tile[row+x]=j;continue;}
                    a/=.46f;
                    int ratio=(int)(256*a*a*(3-2*a));
                    int i=tile[row+x];
                    int rb=(int)((((uint)(i&0xff00ff)*(uint)(256-ratio)+
                        (uint)(j&0xff00ff)*(uint)ratio)>>8)&0xff00ff);
                    int g=(((i&0xff00)*(256-ratio)+(j&0xff00)*ratio)>>8)&0xff00;
                    tile[row+x]=unchecked((int)0xff000000)|rb|g;
                }
            }
        }
    }
    internal static Skin Get(int id){
        if(id>=FishCatalogModels3D.FirstTexture)return FishCatalogModels3D.Texture(id);
        if(id<0)return null;
        Skin skin;
        if(loaded.TryGetValue(id,out skin))return skin;
        if(id>=3&&id<=6){
            int[] hero=Decode("fish-hero-"+id+".jpg",560,216);
            if(hero!=null)skin=new Skin(hero,560,216);
        }
        if(skin==null){
            int page=id/16;
            if(unavailable[page])return null;
            if(pages[page]==null){
                // Decode a complete page; GDI+ on Mono can otherwise return
                // bytes from the page origin for a rectangular LockBits.
                pages[page]=Decode("fish-skin-"+page+".jpg",Width*4,Height*4);
                if(pages[page]==null){unavailable[page]=true;return null;}
            }
            int[] tile=new int[Width*Height];
            int ix=(id%4)*Width,iy=(id%16/4)*Height;
            for(int y=0;y<Height;y++)Array.Copy(pages[page],(iy+y)*Width*4+ix,tile,y*Width,Width);
            ClearPaintedFin(tile,id);
            skin=new Skin(tile,Width,Height);
        }
        while(loaded.Count>=18)loaded.Remove(recent.Dequeue());
        loaded.Add(id,skin);recent.Enqueue(id);
        return skin;
    }
}
