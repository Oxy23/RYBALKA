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
        internal readonly int[] Texels=new int[Width*Height];
    }
    static readonly int[][] pages=new int[10][];
    static readonly Dictionary<int,Skin> loaded=new Dictionary<int,Skin>();
    static readonly Queue<int> recent=new Queue<int>();
    static readonly bool[] unavailable=new bool[10];
    internal static Skin Get(int id){
        if(id<0||id>=160)return null;
        Skin s;
        if(loaded.TryGetValue(id,out s))return s;
        int page=id/16;
        if(unavailable[page])return null;
        if(pages[page]==null){
            // Decode full pages and index cells explicitly. Some GDI+
            // implementations return Scan0 at the full image origin when
            // LockBits is called on a JPEG subrectangle.
            using(var str=Assembly.GetExecutingAssembly().GetManifestResourceStream("fish-skin-"+page+".jpg")){
                if(str==null){unavailable[page]=true;return null;}
                using(var bitmap=new Bitmap(str)){
                    if(bitmap.Width!=Width*4||bitmap.Height!=Height*4){unavailable[page]=true;return null;}
                    using(var packed=new Bitmap(bitmap.Width,bitmap.Height,PixelFormat.Format32bppArgb)){
                        using(Graphics g=Graphics.FromImage(packed))g.DrawImageUnscaled(bitmap,0,0);
                        int[] pagePixels=new int[packed.Width*packed.Height];
                        BitmapData bits=packed.LockBits(new Rectangle(0,0,packed.Width,packed.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                        try{
                            for(int y=0;y<packed.Height;y++)
                                Marshal.Copy(IntPtr.Add(bits.Scan0,y*bits.Stride),pagePixels,y*packed.Width,packed.Width);
                        }finally{packed.UnlockBits(bits);}
                        pages[page]=pagePixels;
                    }
                }
            }
        }
        s=new Skin();
        int ix=(id%4)*Width,iy=(id%16/4)*Height;
        for(int y=0;y<Height;y++)Array.Copy(pages[page],(iy+y)*Width*4+ix,s.Texels,y*Width,Width);
        while(loaded.Count>=18)loaded.Remove(recent.Dequeue());
        loaded.Add(id,s);recent.Enqueue(id);
        return s;
    }
}
