using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

partial class Game {
    readonly Bitmap[] panoramaAtlases=new Bitmap[5];
    readonly Bitmap[] hdPanoramas=new Bitmap[10];
    Bitmap icePanorama,crushedIce;
    readonly Bitmap[] frozenWaters=new Bitmap[9];
    // Sector art remains compressed in the executable. Decode only what is seen,
    // with an eight-image LRU so browsing the atlas never retains all 95 bitmaps.
    const int SectorArtCacheLimit=8;
    const int SectorArtIceOffset=50;
    readonly Bitmap[] sectorArtCache=new Bitmap[SectorArtCacheLimit];
    readonly int[] sectorArtKey=new int[SectorArtCacheLimit];
    readonly long[] sectorArtStamp=new long[SectorArtCacheLimit];
    readonly bool[] missingSectorArt=new bool[95];
    long sectorArtVisit;

    static string SectorArtAssetName(int water,int sector,bool ice){
        return (ice?"sector-ice-":"sector-open-")+
            water.ToString("00",System.Globalization.CultureInfo.InvariantCulture)+"-"+
            sector.ToString("00",System.Globalization.CultureInfo.InvariantCulture)+".jpg";
    }
    static Bitmap BundledSectorArt(int water,int sector,bool ice){
        string asset="sector-art-"+water.ToString("00",System.Globalization.CultureInfo.InvariantCulture)+".dat";
        using(var stream=Resource(asset)){
            if(stream==null||!stream.CanSeek||stream.Length<84)return null;
            using(var reader=new BinaryReader(stream)){
                // 4-byte SECT magic followed by ten little-endian pairs.
                if(reader.ReadUInt32()!=0x54434553)return null;
                stream.Position=4+(sector+(ice?5:0))*8;
                int offset=reader.ReadInt32(),length=reader.ReadInt32();
                if(offset<84||length<=0||length>16*1024*1024||offset+(long)length>stream.Length)return null;
                stream.Position=offset;
                byte[] jpeg=reader.ReadBytes(length);
                if(jpeg.Length!=length)return null;
                using(var slice=new MemoryStream(jpeg,false))
                using(var bitmap=new Bitmap(slice))return new Bitmap(bitmap);
            }
        }
    }
    Bitmap SectorArt(int water,int sector,bool ice){
        if(water<0||water>=10||ice&&water==9)return null;
        sector=ValidSector(sector);
        int key=water*WaterSectorCount+sector+(ice?SectorArtIceOffset:0);
        if(missingSectorArt[key])return null;
        int replace=0;
        for(int i=0;i<sectorArtCache.Length;i++){
            if(sectorArtCache[i]!=null&&sectorArtKey[i]==key){
                sectorArtStamp[i]=++sectorArtVisit;
                return sectorArtCache[i];
            }
            if(sectorArtStamp[i]<sectorArtStamp[replace])replace=i;
        }
        Bitmap loaded=BundledSectorArt(water,sector,ice)??SceneResource(SectorArtAssetName(water,sector,ice));
        if(loaded==null){missingSectorArt[key]=true;return null;}
        if(sectorArtCache[replace]!=null)sectorArtCache[replace].Dispose();
        sectorArtCache[replace]=loaded;
        sectorArtKey[replace]=key;
        sectorArtStamp[replace]=++sectorArtVisit;
        return loaded;
    }
    // Preserve proportions and the camera authored for this specific bank. Unlike
    // legacy panorama fallbacks, a sector ID never changes the horizontal crop.
    static Rectangle SectorArtCrop(Bitmap art,Rectangle dest){
        double ratio=dest.Width/(double)Math.Max(1,dest.Height);
        int w=art.Width,h=art.Height;
        if(w/(double)h>ratio)w=Math.Max(1,(int)Math.Round(h*ratio));
        else h=Math.Max(1,(int)Math.Round(w/ratio));
        return new Rectangle((art.Width-w)/2,(art.Height-h)/2,w,h);
    }
    static readonly double[] viewingPositions={.08,.29,.51,.73,.96};
    static readonly ColorMatrix springGrade=new ColorMatrix(new[]{
        new[]{.94f,0f,0f,0f,0f},new[]{0f,1.02f,0f,0f,0f},new[]{0f,0f,1.055f,0f,0f},
        new[]{0f,0f,0f,1f,0f},new[]{.018f,.012f,0f,0f,1f}});
    static readonly ColorMatrix autumnGrade=new ColorMatrix(new[]{
        new[]{1.14f,.02f,0f,0f,0f},new[]{.09f,.95f,.045f,0f,0f},new[]{0f,.00f,.79f,0f,0f},
        new[]{0f,0f,0f,1f,0f},new[]{.023f,.006f,.012f,0f,1f}});
    static readonly ColorMatrix winterGrade=new ColorMatrix(new[]{
        new[]{.62f,.119f,.13f,0f,0f},new[]{.29f,.80f,.37f,0f,0f},new[]{.052f,.10f,.61f,0f,0f},
        new[]{0f,0f,0f,1f,0f},new[]{.10f,.13f,.154f,0f,1f}});

    static Bitmap SceneResource(string name){
        using(var s=Resource(name)){
            if(s==null)return null;
            using(var bitmap=new Bitmap(s))return new Bitmap(bitmap);
        }
    }
    void LoadPanoramaArt(){
        for(int i=0;i<hdPanoramas.Length;i++)hdPanoramas[i]=SceneResource("water-hd-"+i+".jpg");
        for(int i=0;i<panoramaAtlases.Length;i++)panoramaAtlases[i]=SceneResource("water-panorama-"+i+".jpg");
        icePanorama=SceneResource("water-winter.jpg");
        var revisedLake=SceneResource("water-cinema-0.jpg");
        if(revisedLake!=null){
            if(hdPanoramas[0]!=null)hdPanoramas[0].Dispose();
            hdPanoramas[0]=revisedLake;
        }
        for(int i=0;i<frozenWaters.Length;i++)frozenWaters[i]=SceneResource("water-frozen-"+i+".jpg");
        crushedIce=SceneResource("hole-ice.png");
    }
    Bitmap OldWaterArt(int id){
        if(scenes[id]==null)scenes[id]=SceneResource(id==0?"lake.png":"scene"+id+".png");
        return scenes[id];
    }
    static Rectangle PanoramaCrop(Rectangle cell,Rectangle dest,int sector){
        double ratio=dest.Width/(double)Math.Max(1,dest.Height);
        int height=cell.Height;
        int width=(int)Math.Round(height*ratio);
        if(width>cell.Width){width=cell.Width;height=Math.Max(1,(int)Math.Round(width/ratio));}
        width=Math.Max(1,width);
        int x=cell.X+(int)Math.Round((cell.Width-width)*viewingPositions[ValidSector(sector)]);
        int y=cell.Y+(int)Math.Round((cell.Height-height)*.46);
        return new Rectangle(x,y,width,height);
    }
    static Rectangle HdViewCrop(Rectangle cell,Rectangle dest,int sector){
        double ratio=dest.Width/(double)Math.Max(1,dest.Height);
        int height=Math.Max(1,(int)Math.Round(cell.Height*.875));
        int width=Math.Max(1,(int)Math.Round(height*ratio));
        if(width>cell.Width){width=cell.Width;height=Math.Max(1,(int)Math.Round(width/ratio));}
        int x=cell.X+(int)Math.Round((cell.Width-width)*viewingPositions[ValidSector(sector)]);
        int y=cell.Y+(int)Math.Round((cell.Height-height)*.43);
        return new Rectangle(x,y,width,height);
    }
    Bitmap WaterLandscape(int water,out Rectangle piece,out bool hd){
        Bitmap full=hdPanoramas[water];
        hd=full!=null;
        if(hd){piece=new Rectangle(3,3,full.Width-6,full.Height-6);return full;}
        Bitmap wall=panoramaAtlases[water/2];
        if(wall==null){piece=Rectangle.Empty;return null;}
        int half=wall.Height/2;
        piece=new Rectangle(3,(water%2)*half+4,wall.Width-6,half-8);
        return wall;
    }
    void DrawSectorPanorama(int water,int sector,Rectangle dest){
        DrawBiomePanorama(water,sector,season,dest);
    }
    void GradePanorama(Bitmap bitmap,Rectangle crop,Rectangle dest,ColorMatrix grade){
        var interpolation=g.InterpolationMode;
        try{
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            if(grade==null){g.DrawImage(bitmap,dest,crop,GraphicsUnit.Pixel);return;}
            using(var attrs=new ImageAttributes()){
                attrs.SetColorMatrix(grade);
                attrs.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(bitmap,dest,crop.X,crop.Y,crop.Width,crop.Height,GraphicsUnit.Pixel,attrs);
            }
        }finally{g.InterpolationMode=interpolation;}
    }
    void DrawBiomePanorama(int water,int sector,int timeOfYear,Rectangle dest){
        if(dest.Width<=0||dest.Height<=0)return;
        bool frozen=timeOfYear==3&&water!=9;
        Bitmap exact=SectorArt(water,sector,frozen);
        if(exact!=null){
            ColorMatrix exactGrade=frozen?null:timeOfYear==0?springGrade:timeOfYear==2?autumnGrade:timeOfYear==3?winterGrade:null;
            GradePanorama(exact,SectorArtCrop(exact,dest),dest,exactGrade);
            return;
        }
        if(timeOfYear==3&&water>=0&&water<frozenWaters.Length&&frozenWaters[water]!=null){
            DrawSnowyWater(frozenWaters[water],sector,dest,false);
            return;
        }
        Rectangle piece;bool hd;
        Bitmap wall=WaterLandscape(water,out piece,out hd);
        if(wall==null){
            Bitmap fallback=OldWaterArt(water);
            int sw=fallback.Width/2,sh=fallback.Height/2;
            var cell=new Rectangle((timeOfYear%2)*sw+3,(timeOfYear/2)*sh+3,sw-6,sh-6);
            if(sector==0)g.DrawImage(fallback,dest,cell,GraphicsUnit.Pixel);
            else GradePanorama(fallback,PanoramaCrop(new Rectangle(cell.X+3,cell.Y+3,cell.Width-6,cell.Height-6),dest,sector),dest,null);
            return;
        }
        Rectangle crop=hd?HdViewCrop(piece,dest,sector):PanoramaCrop(piece,dest,sector);
        var grade=timeOfYear==0?springGrade:timeOfYear==2?autumnGrade:timeOfYear==3?winterGrade:null;
        GradePanorama(wall,crop,dest,grade);
        if(timeOfYear==3&&water!=9)IceSurface(dest,sector,false);
    }
    void IceSurface(Rectangle dest,int sector,bool near){
        if(icePanorama==null){
            using(var wash=new LinearGradientBrush(dest,Color.FromArgb(0,193,213,225),Color.FromArgb(215,211,230,241),90f))
                g.FillRectangle(wash,dest);
            return;
        }
        // Keep the landscape's own skyline; substitute clean wind-packed ice
        // only in the foreground. HLS-like frame strip fades leave no hard seam.
        int begin=(int)(dest.Height*(near?.31:.37)),transition=Math.Max(12,(int)(dest.Height*.19));
        int end=begin+transition;
        Rectangle src=PanoramaCrop(new Rectangle(2,2,icePanorama.Width-4,icePanorama.Height-4),dest,sector);
        using(var attrs=new ImageAttributes()){
            attrs.SetWrapMode(WrapMode.TileFlipXY);
            const int strips=16;
            for(int i=0;i<strips;i++){
                int edge=begin+i*transition/strips,after=begin+(i+1)*transition/strips;
                if(after<=edge)continue;
                double t=(i+.55)/strips;
                var alpha=new ColorMatrix();
                alpha.Matrix33=(float)(t*t*(3-2*t));
                attrs.SetColorMatrix(alpha);
                float from=src.Y+src.Height*edge/(float)dest.Height,to=src.Y+src.Height*after/(float)dest.Height;
                g.DrawImage(icePanorama,new Rectangle(dest.X,dest.Y+edge,dest.Width,after-edge),
                    src.X,from,src.Width,to-from,GraphicsUnit.Pixel,attrs);
            }
            int sy=src.Y+src.Height*end/dest.Height;
            if(end<dest.Height)g.DrawImage(icePanorama,new Rectangle(dest.X,dest.Y+end,dest.Width,dest.Height-end),
                new Rectangle(src.X,sy,src.Width,Math.Max(1,src.Bottom-sy)),GraphicsUnit.Pixel);
        }
    }
    void DrawSnowyWater(Bitmap winter,int sector,Rectangle dest,bool near){
        Rectangle margin=new Rectangle(3,3,winter.Width-6,winter.Height-6);
        Rectangle crop=HdViewCrop(margin,dest,sector);
        if(near){
            // Preserve the real horizon when moving from the map down to the
            // hole; a small push-in is enough for the photographic foreground.
            int dx=(int)Math.Round(crop.Width*.021),dy=(int)Math.Round(crop.Height*.021);
            crop.Inflate(-dx,-dy);
        }
        GradePanorama(winter,crop,dest,null);
    }
    void DrawWinterClose(int water,int sector,Rectangle b){
        Bitmap winter=water>=0&&water<frozenWaters.Length?frozenWaters[water]:null;
        Bitmap exact=SectorArt(water,sector,true);
        if(exact!=null)GradePanorama(exact,SectorArtCrop(exact,b),b,null);
        else if(winter!=null)DrawSnowyWater(winter,sector,b,true);
        else{
            Rectangle cell;bool hd;
            var wall=WaterLandscape(water,out cell,out hd);
            if(icePanorama==null||wall==null)g.DrawImage(iceArt,b);
            else{
                GradePanorama(wall,hd?HdViewCrop(cell,b,sector):PanoramaCrop(cell,b,sector),b,winterGrade);
                IceSurface(b,sector,true);
            }
        }
        var snap=g.Save();
        g.TranslateTransform(b.X,b.Y);
        g.ScaleTransform(b.Width/1280f,b.Height/720f);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        int x=IceHoleViewX,y=IceHoleViewY;
        if(crushedIce!=null){
            // The ring is a distinct, transparent foreground asset. Height
            // and feather keep the same oblique perspective as the ice plate.
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            float w=367,h=w*crushedIce.Height/crushedIce.Width;
            g.DrawImage(crushedIce,new RectangleF(x-w*.50f,y-h*.47f,w,h));
        }else{
            Oval(x+4,y+2,170,64,0x7094a8,180,true);
            Oval(x,y-2,158,58,0xb4dae6,244,true);
            using(var waterBrush=new LinearGradientBrush(new Rectangle(x-76,y-31,152,55),C(0x132937),C(0x2d687e),90f))
                g.FillEllipse(waterBrush,x-68,y-26,137,44);
            using(var nearRim=new Pen(C(0xe4f7f5,227),3.7f))
                g.DrawArc(nearRim,x-77,y-31,154,56,4,162);
        }
        g.Restore(snap);
    }
    void DisposeScenicAssets(){
        for(int i=0;i<sectorArtCache.Length;i++){
            if(sectorArtCache[i]!=null)sectorArtCache[i].Dispose();
            sectorArtCache[i]=null;
            sectorArtStamp[i]=0;
        }
        foreach(var p in hdPanoramas)if(p!=null)p.Dispose();
        foreach(var p in panoramaAtlases)if(p!=null)p.Dispose();
        foreach(var p in frozenWaters)if(p!=null)p.Dispose();
        foreach(var p in scenes)if(p!=null)p.Dispose();
        foreach(var p in fishes)if(p!=null)p.Dispose();
        if(iceArt!=null)iceArt.Dispose();
        if(icePanorama!=null)icePanorama.Dispose();
        if(crushedIce!=null)crushedIce.Dispose();
        DisposeTackleView();
    }
}
