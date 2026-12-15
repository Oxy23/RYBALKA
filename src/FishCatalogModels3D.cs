using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

// Compact game-ready form of the approved GLB catalog. Each record contains
// only its indexed geometry, baked texture coordinates and embedded JPEGs.
internal static class FishCatalogModels3D {
    internal const int FirstTexture=160, SpeciesCount=160, PartsPerSpecies=16;
    internal sealed class Model {
        internal readonly V3 Mouth;
        internal readonly Mesh3[] Parts;
        internal readonly FishSkins3D.Skin[] Textures;
        internal Model(V3 mouth,Mesh3[] parts,FishSkins3D.Skin[] textures){Mouth=mouth;Parts=parts;Textures=textures;}
    }
    static int loaded=-1;
    static Model current;
    static V3 Vector(BinaryReader r){return new V3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());}
    internal static FishSkins3D.Skin Texture(int key){
        int n=key-FirstTexture,id=n/PartsPerSpecies,index=n%PartsPerSpecies;
        Model model=id==loaded?current:Get(id);
        return model==null||index<0||index>=model.Textures.Length?null:model.Textures[index];
    }
    static FishSkins3D.Skin ReadTexture(byte[] jpeg){
        using(var stream=new MemoryStream(jpeg,false))
        using(var source=new Bitmap(stream)){
            int w=source.Width,h=source.Height;
            if(w<2||h<2||w>1024||h>1024)throw new InvalidDataException("Fish texture dimensions");
            using(var bitmap=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
                using(Graphics g=Graphics.FromImage(bitmap))g.DrawImageUnscaled(source,0,0);
                int[] rgba=new int[w*h];
                BitmapData bits=bitmap.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                try{for(int y=0;y<h;y++)Marshal.Copy(IntPtr.Add(bits.Scan0,y*bits.Stride),rgba,y*w,w);}
                finally{bitmap.UnlockBits(bits);}
                return new FishSkins3D.Skin(rgba,w,h,true);
            }
        }
    }
    internal static Model Get(int id){
        if(id==loaded)return current;
        if(id<0||id>=SpeciesCount)return null;
        current=null;loaded=id;
        string asset="fish-model-"+(id/16).ToString("00",System.Globalization.CultureInfo.InvariantCulture)+".dat";
        using(Stream sp=Assembly.GetExecutingAssembly().GetManifestResourceStream(asset)){
            if(sp==null)return null;
            using(var r=new BinaryReader(sp,Encoding.ASCII)){
                if(r.ReadUInt32()!=0x31505346u)throw new InvalidDataException("Fish model page signature");
                int within=id%16;
                sp.Position=4+4*within;
                int start=r.ReadInt32();
                long end=within==15?sp.Length:r.ReadInt32();
                if(start<68||end<=start||end>sp.Length)throw new InvalidDataException("Fish model index");
                sp.Position=start;
                int n=r.ReadByte();
                if(n<1||n>PartsPerSpecies)throw new InvalidDataException("Fish model part count");
                V3 mouth=Vector(r);
                var parts=new Mesh3[n];
                var tex=new FishSkins3D.Skin[n];
                for(int p=0;p<n;p++){
                    int vertices=r.ReadUInt16(),indices=r.ReadUInt16(),jpegBytes=r.ReadInt32();
                    if(vertices<3||vertices>8000||indices<3||indices%3!=0||jpegBytes<30||
                        sp.Position+vertices*32L+indices*2L+jpegBytes>end)
                        throw new InvalidDataException("Fish model part bounds");
                    var pos=new V3[vertices];var norm=new V3[vertices];var uv=new PointF[vertices];
                    for(int i=0;i<vertices;i++){
                        pos[i]=Vector(r);norm[i]=Vector(r);uv[i]=new PointF(r.ReadSingle(),r.ReadSingle());
                    }
                    var tri=new int[indices];
                    for(int i=0;i<indices;i++){
                        tri[i]=r.ReadUInt16();
                        if(tri[i]>=vertices)throw new InvalidDataException("Fish model triangle index");
                    }
                    tex[p]=ReadTexture(r.ReadBytes(jpegBytes));
                    parts[p]=new Mesh3(pos,norm,tri,0xffffff,.16f,4,null,uv,FirstTexture+id*PartsPerSpecies+p);
                }
                if(sp.Position!=end)throw new InvalidDataException("Fish model trailing bytes");
                current=new Model(mouth,parts,tex);
            }
        }
        return current;
    }
}
