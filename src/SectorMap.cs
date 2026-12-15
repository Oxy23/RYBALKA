using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

partial class Game {
    const int SectorAtlasX=37,SectorAtlasY=134,SectorAtlasW=814,SectorAtlasH=498;
    const int SectorUiInk=FieldInk,SectorUiPanel=FieldSlate,SectorUiLight=ReferenceText;
    const int SectorUiMuted=ReferenceMuted,SectorUiAccent=ReferenceAccent,SectorUiWater=0x98ded0;
    sealed class SectorAtlasSpec {
        public readonly PointF[] Coast,Spots;
        public readonly PointF[][] Islands;
        public readonly string Landmark;
        public readonly PointF LandmarkAt;
        public SectorAtlasSpec(string coast,string spots,string landmark,string landmarkAt,params string[] islands){
            Coast=AtlasPoints(coast);Spots=AtlasPoints(spots);Landmark=landmark;LandmarkAt=AtlasPoints(landmarkAt)[0];
            Islands=Array.ConvertAll<string,PointF[]>(islands,AtlasPoints);
        }
    }
    static PointF[] AtlasPoints(string input){
        string[] pairs=input.Split(' ');
        var points=new PointF[pairs.Length];
        for(int i=0;i<points.Length;i++){
            string[] xy=pairs[i].Split(',');
            points[i]=new PointF(int.Parse(xy[0])*SectorAtlasW/1000f,int.Parse(xy[1])*SectorAtlasH/600f);
        }
        return points;
    }
    static readonly SectorAtlasSpec[] sectorAtlases={
        new SectorAtlasSpec(
            "106,295 163,155 299,79 446,107 579,79 782,95 893,163 936,273 865,390 912,491 755,533 627,492 530,534 396,494 257,541 143,471 98,399",
            "510,493 221,388 442,270 648,234 828,346","Сосновый бор","119,489",
            "751,139 770,165 752,188 713,172 719,146","304,214 322,225 305,245 274,235"),
        new SectorAtlasSpec(
            "-70,99 104,108 230,148 360,246 417,357 479,400 616,407 724,357 847,211 1038,194 1080,313 956,333 869,389 793,495 637,552 486,545 346,503 283,390 231,317 123,245 -78,233",
            "328,382 161,213 503,454 663,481 839,369","Старая мельница","249,107",
            "551,452 586,432 626,437 614,464 580,479"),
        new SectorAtlasSpec(
            "-58,488 79,456 199,383 328,325 451,286 518,224 609,151 723,119 875,46 1010,-17 1080,151 971,192 873,255 765,241 681,302 620,384 457,428 370,461 319,508 200,529 111,608 -65,644",
            "291,453 128,529 503,350 686,237 865,171","Горный перевал","378,195",
            "624,266 645,232 679,225 681,239 663,264","805,171 848,141 874,139 866,157 828,194"),
        new SectorAtlasSpec(
            "179,286 258,205 376,139 499,162 590,141 738,171 854,229 893,332 828,420 708,473 590,447 459,491 301,466 200,394",
            "463,454 252,358 455,310 640,268 808,338","Берёзовый перелесок","143,157",
            "658,346 680,361 670,381 637,377 635,356"),
        new SectorAtlasSpec(
            "44,271 140,153 277,112 324,221 410,164 432,80 609,62 724,159 775,103 910,154 948,255 850,344 980,465 903,557 729,562 670,477 530,511 428,554 349,450 222,496 120,417",
            "458,481 202,375 446,302 675,261 856,395","Каменная дамба","922,538",
            "522,158 577,137 608,166 575,188 544,215 505,196",
            "745,299 782,296 799,333 764,357 734,339",
            "256,290 272,278 291,303 278,328 247,317"),
        new SectorAtlasSpec(
            "-63,416 96,361 218,270 316,205 393,236 423,141 575,82 676,139 807,113 1029,50 1090,220 969,291 897,362 1012,420 1035,515 943,557 800,477 704,408 558,468 415,398 317,352 183,444 93,534 -63,551",
            "322,329 163,388 506,327 750,307 882,382","Камышовые острова","460,540",
            "364,292 437,225 548,157 591,182 535,251 440,299",
            "606,350 630,295 728,206 791,228 729,299 694,355",
            "801,389 843,381 918,418 935,453 898,458",
            "519,387 555,362 603,366 578,391 537,411"),
        new SectorAtlasSpec(
            "-77,133 147,163 336,153 492,118 606,149 747,199 913,189 1068,148 1083,373 912,394 772,426 632,397 501,356 325,374 139,402 -67,364",
            "421,340 142,312 512,252 690,297 887,296","Старый городской мост","535,438",
            "754,287 786,270 825,274 837,309 790,319 751,310"),
        new SectorAtlasSpec(
            "258,-75 346,15 394,128 328,192 413,223 339,305 398,347 365,453 524,490 627,591 846,650 1080,644 1080,-73",
            "452,351 416,174 545,262 748,286 636,472","Мыс над обрывом","242,344",
            "579,426 609,413 639,431 626,453 603,446",
            "472,92 496,95 517,134 503,143 480,127"),
        new SectorAtlasSpec(
            "-61,241 98,213 249,179 433,127 536,96 710,99 817,124 1039,79 1083,305 929,360 788,411 649,381 522,447 338,488 233,445 105,479 -61,446",
            "358,415 181,393 521,284 684,205 895,306","Ленская гряда","666,480",
            "277,270 339,234 422,220 453,231 421,250 352,268",
            "592,322 660,301 699,320 668,340 607,353",
            "812,236 861,222 892,234 863,256 808,258"),
        new SectorAtlasSpec(
            "80,644 173,565 211,424 130,364 207,313 364,331 379,259 288,190 414,132 503,164 519,84 638,-73 1095,-77 1086,666",
            "418,392 307,356 545,270 741,234 805,442","Северный маяк","392,289",
            "617,156 648,87 705,50 733,79 708,137 661,179",
            "674,395 717,370 766,386 779,414 746,439 691,430",
            "865,315 907,292 953,321 966,374 936,393 899,370",
            "888,103 944,67 993,92 979,154 941,187 903,152",
            "576,352 597,329 623,342 617,367 591,379")
    };
    Bitmap sectorAtlasImage;
    int sectorAtlasWater=-1,sectorMapCursor=-1,sectorMapWater=-1;
    static readonly int[] AtlasDepthStops={0x649e8a,0x458c83,0x337c76,0x28676b,0x1c5460,0x143d51,0x112f44};
    void ResetSectorMapPreview(){
        sectorMapWater=sectorPreviewWater;
        sectorMapCursor=sectorPreviewWater==place?Math.Max(0,Math.Min(4,waterSector)):0;
    }
    void SectorPreview(int index){
        sectorMapCursor=Math.Max(0,Math.Min(4,index));Invalidate();
    }
    bool SectorMapKey(Keys key){
        if(overlay!=7)return false;
        if(sectorMapCursor<0||sectorMapWater!=sectorPreviewWater)ResetSectorMapPreview();
        if(key>=Keys.D1&&key<=Keys.D5){SectorPreview(key-Keys.D1);return true;}
        if(key==Keys.Left||key==Keys.Right){
            SectorPreview((sectorMapCursor+(key==Keys.Right?1:4))%5);return true;
        }
        if(key==Keys.Enter){ChooseSectorFromMap(sectorMapCursor);return true;}
        return false;
    }
    void SectorMap(){
        int water=Math.Max(0,Math.Min(sectorAtlases.Length-1,sectorPreviewWater));
        if(sectorMapCursor<0||sectorMapWater!=sectorPreviewWater)ResetSectorMapPreview();
        int candidate=sectorMapCursor;
        Box(0,0,1280,108,FieldInk,187);
        Box(36,107,1208,1,ReferenceLine,173);
        FieldIcon(FieldGlyph.Pin,45,33,ReferenceAccent,18);
        Txt("АТЛАС ВОДОЁМОВ",63,32,14,SectorUiAccent);
        Txt(places[water],36,68,31,SectorUiLight,false,1,703);
        Txt(seasons[season]+"    /    Выбор сектора",921,51,16,ReferenceMuted,true,0,297);
        FieldAction(1085,29,156,43,sectorMapReturn==4?"‹  К водоёмам":"‹  Назад",CloseSectorMap,false,15);
        if(sectorAtlasImage==null||sectorAtlasWater!=water){
            if(sectorAtlasImage!=null)sectorAtlasImage.Dispose();
            else Disposed+=(sender,args)=>{if(sectorAtlasImage!=null)sectorAtlasImage.Dispose();};
            sectorAtlasImage=BuildSectorAtlas(water);
            ArrangeSectorLabels(water);
            sectorAtlasWater=water;
        }
        var view=g.Save();
        using(var mask=FieldPath(SectorAtlasX,SectorAtlasY,SectorAtlasW,SectorAtlasH,13)){
            try{
                g.SetClip(mask,CombineMode.Intersect);
                g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                g.DrawImage(sectorAtlasImage,SectorAtlasX,SectorAtlasY,SectorAtlasW,SectorAtlasH);
            }finally{g.Restore(view);}
        }
        FieldPanel(SectorAtlasX,SectorAtlasY,SectorAtlasW,SectorAtlasH,FieldInk,0,13,0xacc5b8,123);
        SectorMapLegend();
        var mode=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;
        for(int i=0;i<5;i++)SectorAtlasPin(water,i,candidate);
        g.SmoothingMode=mode;
        SectorMapDetails(water,candidate);
        Txt("Стрелки / 1–5   Сектор     •     Enter   Подтвердить     •     Esc   Назад",40,696,13,SectorUiMuted,false,0,818);
    }
    readonly Rectangle[] sectorLabelBounds=new Rectangle[5];
    // Reserve room for all numbered pins and the map's landmark, then choose
    // the closest available label position rather than painting over neighbours.
    void ArrangeSectorLabels(int water){
        var spec=sectorAtlases[water];
        var used=new List<Rectangle>();
        var interior=new Rectangle(7,7,SectorAtlasW-14,SectorAtlasH-14);
        foreach(var p in spec.Spots)used.Add(new Rectangle((int)p.X-21,(int)p.Y-21,42,42));
        used.Add(new Rectangle((int)spec.LandmarkAt.X-84,(int)spec.LandmarkAt.Y-15,168,53));
        used.Add(new Rectangle(SectorAtlasW-170,SectorAtlasH-45,154,29));
        for(int i=0;i<spec.Spots.Length;i++){
            int x=(int)spec.Spots[i].X,y=(int)spec.Spots[i].Y;
            int w=Math.Min(177,Math.Max(77,(int)g.MeasureString(SectorName(water,i),Face(13,1)).Width+21));
            Rectangle best=Rectangle.Empty;
            foreach(int offset in new[]{-13,-36,10,-55,29,-78,52}){
                foreach(int anchor in new[]{x+26,x-26-w,x-w/2}){
                    var next=new Rectangle(anchor,y+offset,w,26);
                    if(!interior.Contains(next)||used.Exists(box=>next.IntersectsWith(box)))continue;
                    best=next;break;
                }
                if(!best.IsEmpty)break;
            }
            if(best.IsEmpty)best=new Rectangle(Math.Max(8,Math.Min(SectorAtlasW-w-8,x+27)),y-13,w,26);
            used.Add(Rectangle.Inflate(best,4,4));
            best.Offset(SectorAtlasX,SectorAtlasY);
            sectorLabelBounds[i]=best;
        }
    }
    void SectorAtlasPin(int water,int index,int selected){
        var p=sectorAtlases[water].Spots[index];
        int x=SectorAtlasX+(int)p.X,y=SectorAtlasY+(int)p.Y;
        string label=SectorName(water,index);
        Rectangle box=sectorLabelBounds[index];
        bool over=Over(x-18,y-18,36,36)||Over(box.X,box.Y,box.Width,box.Height);
        bool on=index==selected;
        int color=on?SectorUiAccent:over?ReferenceText:SectorUiWater;
        int portX=Math.Max(box.Left+6,Math.Min(box.Right-6,x));
        int portY=Math.Max(box.Top+6,Math.Min(box.Bottom-6,y));
        if(on){
            Oval(x,y,65,65,color,46,true);
            Oval(x,y,52,52,color,169,false,1.3f);
        }
        Line(x,y,portX,portY,color,1.3f,225);
        Oval(x,y,34,34,SectorUiInk,246,true);
        Oval(x,y,30,30,color,255,on,1.6f);
        Txt((index+1).ToString(),x,y-1,16,on?FieldInk:color,true);
        FieldPanel(box.X,box.Y,box.Width,box.Height,on?0x283327:SectorUiInk,244,6,color,on?224:97);
        Txt(label,box.X+box.Width/2,box.Y+12,13,on?ReferenceAccent:SectorUiLight,true,1,box.Width-10);
        Hit(x-18,y-18,36,36,()=>SectorPreview(index));
        Hit(box.X,box.Y,box.Width,box.Height,()=>SectorPreview(index));
    }
    void SectorMapLegend(){
        int y=652;
        Txt("РЕЛЬЕФ ДНА",38,y+7,12,SectorUiLight);
        Txt("мельче",154,y+7,13,SectorUiMuted,false,0);
        int[] bands={0x4c9589,0x397d76,0x24656a,0x19555e,0x16414f};
        for(int i=0;i<bands.Length;i++)Box(214+i*29,y,28,12,bands[i]);
        Txt("глубже",369,y+7,13,SectorUiMuted,false,0);
        Txt("Схема, ориентиры условные",848-236,y+7,12,SectorUiMuted,false,0);
    }
    void SectorMapDetails(int water,int index){
        const int x=878,w=367;
        FieldPanel(x,133,w,540,SectorUiPanel,228,13,0xc3cfcc,69);
        var bounds=new Rectangle(x+9,142,w-18,207);
        var saved=g.Save();
        using(var mask=FieldPath(bounds.X,bounds.Y,bounds.Width,bounds.Height,8)){
            try{
                g.SetClip(mask,CombineMode.Intersect);
                DrawSectorPanorama(water,index,bounds);
                Fade(bounds.X,bounds.Y+bounds.Height-75,bounds.Width,75,0,194,FieldInk);
            }finally{g.Restore(saved);}
        }
        Txt("СЕКТОР "+(index+1).ToString("00")+" / 05",x+22,327,14,ReferenceText,false,1,250);
        SectorWrap(SectorName(water,index),x+21,369,w-42,24,28,2,SectorUiLight,1);
        Txt("Глубина   "+SectorDepthLabel(water,index),x+22,438,16,SectorUiAccent,false,1,w-42);
        SectorWrap(SectorTip(water,index),x+22,466,w-44,15,20,3,SectorUiMuted,0);
        for(int i=0;i<5;i++){
            int ix=i;
            FieldAction(x+21+i*66,542,58,34,(i+1).ToString("00"),()=>SectorPreview(ix),i==index,14);
        }
        bool here=water==place&&index==waterSector;
        Txt(here?"Текущая стоянка":menu?"Здесь начнётся рыбалка":"Вы перейдёте на соседний участок",x+22,598,14,here?SectorUiAccent:SectorUiMuted,false,0,w-44);
        FieldAction(x+20,620,w-40,41,menu?"Выбрать сектор":"Ловить здесь",()=>ChooseSectorFromMap(index),true,17);
    }
    void SectorWrap(string s,int x,int y,int max,int size,int gap,int lines,int color,int weight){
        string[] tokens=s.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        string line="";int used=0;
        for(int i=0;i<tokens.Length;i++){
            string next=line.Length==0?tokens[i]:line+" "+tokens[i];
            if(line.Length!=0&&g.MeasureString(next,Face(size,weight)).Width>max){
                Txt(used==lines-1&&i<tokens.Length?line+"…":line,x,y+size/2+used*gap,size,color,false,weight,max);
                used++;if(used>=lines)return;
                line=tokens[i];
            }else line=next;
        }
        if(line.Length>0)Txt(line,x,y+size/2+used*gap,size,color,false,weight,max);
    }

    Bitmap BuildSectorAtlas(int water){
        const int W=SectorAtlasW,H=SectorAtlasH,GX=101,GY=63;
        var atlas=new Bitmap(W*2,H*2,PixelFormat.Format32bppPArgb);
        SectorAtlasSpec spec=sectorAtlases[water];
        using(var map=Graphics.FromImage(atlas))
        using(var shore=new GraphicsPath(FillMode.Alternate)){
            map.ScaleTransform(2,2);
            shore.AddClosedCurve(spec.Coast,water==6?.18f:.46f);
            foreach(PointF[] shape in spec.Islands)shore.AddClosedCurve(shape,.41f);
            using(var paper=new LinearGradientBrush(new Rectangle(0,0,W,H),C(0x485c49),C(0x253d37),40))
                map.FillRectangle(paper,0,0,W,H);
            map.SmoothingMode=SmoothingMode.AntiAlias;
            SectorDrawRelief(map,shore,water);
            double[,] samples=new double[GX,GY];
            PointF[][] coastLines=AtlasOutlines(spec,water);
            var view=map.Save();
            map.SetClip(shore,CombineMode.Intersect);
            using(var b=new Bitmap(GX,GY,PixelFormat.Format32bppPArgb)){
                for(int iy=0;iy<GY;iy++)for(int ix=0;ix<GX;ix++){
                    float x=ix*(W-1f)/(GX-1),y=iy*(H-1f)/(GY-1);
                    double d=SectorDepthPolygon(x,y,coastLines,spec,water);
                    samples[ix,iy]=d;
                    b.SetPixel(ix,iy,C(AtlasDepthColor(d)));
                }
                map.InterpolationMode=InterpolationMode.HighQualityBilinear;
                map.DrawImage(b,new Rectangle(0,0,W,H),0,0,GX,GY,GraphicsUnit.Pixel);
            }
            AtlasDrawContours(map,samples);
            AtlasWaterMarks(map,shore,water);
            map.Restore(view);
            using(var beach=new Pen(C(0xabc4a0,143),1.85f)){
                beach.LineJoin=LineJoin.Round;map.DrawPath(beach,shore);
            }
            using(var rim=new Pen(C(0x1f7268,194),.9f)){
                rim.LineJoin=LineJoin.Round;map.DrawPath(rim,shore);
            }
            AtlasLandmark(map,spec,water);
            AtlasNavigation(map,water);
        }
        return atlas;
    }
    static PointF[][] AtlasOutlines(SectorAtlasSpec spec,int water){
        var res=new PointF[spec.Islands.Length+1][];
        using(var outline=new GraphicsPath()){
            outline.AddClosedCurve(spec.Coast,water==6?.18f:.46f);outline.Flatten(null,3.8f);res[0]=outline.PathPoints;
            for(int i=0;i<spec.Islands.Length;i++){
                outline.Reset();outline.AddClosedCurve(spec.Islands[i],.41f);outline.Flatten(null,3.0f);
                res[i+1]=outline.PathPoints;
            }
        }
        return res;
    }
    static double SectorDepthPolygon(float x,float y,PointF[][] coast,SectorAtlasSpec spec,int water){
        double dist=1e7;
        foreach(var ring in coast){
            PointF a=ring[ring.Length-1];
            for(int k=0;k<ring.Length;k++){
                PointF b=ring[k];double dx=b.X-a.X,dy=b.Y-a.Y;
                double t=((x-a.X)*dx+(y-a.Y)*dy)/Math.Max(.001,dx*dx+dy*dy);
                t=Math.Max(0,Math.Min(1,t));
                double ex=x-a.X-t*dx,ey=y-a.Y-t*dy;
                dist=Math.Min(dist,ex*ex+ey*ey);
                a=b;
            }
        }
        dist=Math.Sqrt(dist);
        PointF hole=spec.Spots[3],channel=spec.Spots[2],cove=spec.Spots[1],edge=spec.Spots[4];
        double d=dist/(water==3?123:water==1||water==2||water==5||water==6||water==8?88:151);
        double pocket=AtlasField(x,y,hole.X,hole.Y,82,59);
        double cut=AtlasField(x,y,channel.X,channel.Y,148,34);
        double flat=AtlasField(x,y,cove.X,cove.Y,94,58);
        double shoulder=AtlasField(x,y,edge.X,edge.Y,63,59);
        double modifier=.73+.63*pocket+(water==4||water==2?.40:.26)*cut-.37*flat+.21*shoulder;
        double striation=.028*Math.Sin(.093*x+.052*y+water*.9)+.021*Math.Sin(.055*x-.075*y);
        return Math.Max(0,Math.Min(1,d*modifier+striation*d));
    }
    static double AtlasField(float x,float y,float a,float b,double sx,double sy){
        double u=(x-a)/sx,v=(y-b)/sy;return Math.Exp(-u*u-v*v);
    }
    static int AtlasDepthColor(double d){
        double lerp=d*(AtlasDepthStops.Length-1);int i=Math.Min(AtlasDepthStops.Length-2,(int)lerp);
        int a=AtlasDepthStops[i],b=AtlasDepthStops[i+1];double k=lerp-i;
        int r=(int)((a>>16)*(1-k)+(b>>16)*k);
        int gr=(int)(((a>>8)&255)*(1-k)+((b>>8)&255)*k);
        int v=(int)((a&255)*(1-k)+(b&255)*k);
        return (r<<16)|(gr<<8)|v;
    }
    static void AtlasDrawContours(Graphics map,double[,] samples){
        int gx=samples.GetLength(0),gy=samples.GetLength(1);
        float dx=(SectorAtlasW-1f)/(gx-1),dy=(SectorAtlasH-1f)/(gy-1);
        var crossings=new PointF[4];
        for(int band=1;band<=8;band++){
            double level=.096*band;
            using(var pen=new Pen(C(0xb8ded0,band%2==0?93:64),band%2==0?.93f:.68f)){
                pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;
                for(int y=0;y<gy-1;y++)for(int x=0;x<gx-1;x++){
                    double a=samples[x,y],b=samples[x+1,y],c=samples[x+1,y+1],d=samples[x,y+1];
                    float px=x*dx,py=y*dy;int n=0;
                    if((a<level)!=(b<level))crossings[n++]=new PointF(px+dx*(float)((level-a)/(b-a)),py);
                    if((b<level)!=(c<level))crossings[n++]=new PointF(px+dx,py+dy*(float)((level-b)/(c-b)));
                    if((d<level)!=(c<level))crossings[n++]=new PointF(px+dx*(float)((level-d)/(c-d)),py+dy);
                    if((a<level)!=(d<level))crossings[n++]=new PointF(px,py+dy*(float)((level-a)/(d-a)));
                    if(n>=2)map.DrawLine(pen,crossings[0],crossings[1]);
                    if(n==4)map.DrawLine(pen,crossings[2],crossings[3]);
                }
            }
        }
    }
    static void SectorDrawRelief(Graphics map,GraphicsPath waterShape,int water){
        int W=SectorAtlasW,H=SectorAtlasH;
        var rnd=new Random(1779+water*497);
        if(water==6)AtlasUrbanBlocks(map,waterShape);
        using(var contour=new Pen(C(water==3?0xc1b48c:0xb1b29b,58),.67f)){
            for(int i=0;i<(water==7||water==8?34:27);i++){
                float[] noise={18+rnd.Next(39),18+rnd.Next(53)};
                float shift=(i-4)*24;
                var wave=new PointF[24];
                for(int j=0;j<wave.Length;j++){
                    float x=j*W/23f;
                    float a=(float)Math.Sin(x*.009+i*.24+water*.87);
                    float b=(float)Math.Cos(x*.016+i*.32);
                    wave[j]=new PointF(x,shift+a*noise[0]+b*noise[1]+(water==2?.48f:water==7?-.16f:.06f)*(x-W*.45f));
                }
                map.DrawCurve(contour,wave,.41f);
            }
        }
        int count=water==6?150:water==0||water==3?980:water==7||water==8?390:700;
        using(var dot=new SolidBrush(C(0xb2ba98,87)))
        using(var shadow=new SolidBrush(C(0x1f372f,175)))
        using(var crown=new SolidBrush(C(water==3?0x879a68:water==5?0x8e9671:0x5c8265,157)))
        using(var stroke=new Pen(C(0x293f36,209),.9f)){
            for(int i=0;i<count;i++){
                float x=(float)rnd.NextDouble()*W,y=(float)rnd.NextDouble()*H;
                if(waterShape.IsVisible(x,y))continue;
                double f=AtlasField(x,y,W*.31f,H*.29f,192,132)+AtlasField(x,y,W*.81f,H*.75f,190,115);
                if(rnd.NextDouble()>.32+f*.54)continue;
                float r=2+(float)rnd.NextDouble()*2.9f;
                if(water==2||water==7||water==8||water==9){
                    map.FillPolygon(shadow,new[]{new PointF(x-r,y+2),new PointF(x+r*.16f,y-r),new PointF(x+r*1.4f,y+.6f)});
                    map.DrawLine(stroke,x-.2f,y-r,x+1.4f*r,y+.6f);
                    if(i%4==0)map.FillEllipse(dot,x-1,y-.7f,1.4f,1.9f);
                }else if(water==3){
                    map.FillEllipse(shadow,x-r,y-r+2,r*2,r*1.55f);
                    map.FillEllipse(crown,x-r*.77f,y-r,r*1.57f,r*1.36f);
                    if(i%4==0)map.FillEllipse(dot,x-.5f,y-r*.56f,1.4f,1.2f);
                }else if(water==5){
                    map.DrawLine(stroke,x,y,x-r*.67f,y-2*r);
                    map.DrawLine(stroke,x,y,x+r*.57f,y-r*1.72f);
                    map.FillEllipse(crown,x-r*.87f,y-r*.35f,r*1.77f,r*.70f);
                }else{
                    map.FillPolygon(shadow,new[]{new PointF(x-r,y+3),new PointF(x,y-r*1.9f),new PointF(x+r,y+3)});
                    map.FillPolygon(crown,new[]{new PointF(x-r*.67f,y+2),new PointF(x,y-r*1.55f),new PointF(x+r*.78f,y+2)});
                }
            }
        }
    }
    static void AtlasUrbanBlocks(Graphics map,GraphicsPath shore){
        using(var road=new Pen(C(0xa6a59a,72),2.7f))
        using(var block=new SolidBrush(C(0x829084,98)))
        using(var roof=new SolidBrush(C(0xa7ab90,89)))
        using(var shadow=new SolidBrush(C(0x283a35,190))){
            for(int i=0;i<9;i++){
                float y=21+i*56;map.DrawLine(road,0,y,814,y+31);
            }
            for(int i=0;i<17;i++){
                float x=18+i*54;map.DrawLine(road,x,0,x-45,498);
            }
            for(int y=31;y<498;y+=56)for(int x=22;x<820;x+=54){
                float xx=x-y*.077f,yy=y+x*.036f;
                if(shore.IsVisible(xx,yy))continue;
                map.FillRectangle(shadow,xx-1,yy+1,31,26);
                map.FillRectangle(block,xx,yy,27,23);map.FillRectangle(roof,xx+4,yy+3,17,7);
            }
        }
    }
    static void AtlasWaterMarks(Graphics map,GraphicsPath shore,int owner){
        Random rnd=new Random(6112+owner*619);
        using(var waves=new Pen(C(0x9bd5c5,93),.8f)){
            for(int i=0;i<170;i++){
                float x=(float)(rnd.NextDouble()*SectorAtlasW),y=(float)(rnd.NextDouble()*SectorAtlasH);
                if(!shore.IsVisible(x,y))continue;
                float l=7+rnd.Next(17),slope=owner==2?-l*.35f:owner==1||owner==8?3.5f:.6f;
                map.DrawLine(waves,x,y,x+l,y+slope);
                if(i%4==0)map.DrawLine(waves,x+l*.27f,y+4,x+l*.81f,y+slope+4);
            }
        }
    }
    void AtlasLandmark(Graphics map,SectorAtlasSpec spec,int water){
        PointF p=spec.LandmarkAt;float x=p.X,y=p.Y;
        var hold=g;g=map;
        try{
            if(water==6){
                PointF a=spec.Spots[2];
                using(var shadow=new Pen(C(0x182b29,206),9))
                using(var deck=new Pen(C(0xb8b99a,235),5.0f))
                using(var rhythm=new Pen(C(0x746e54,214),.9f)){
                    map.DrawLine(shadow,a.X-75,a.Y-108,a.X+37,a.Y+141);
                    map.DrawLine(deck,a.X-75,a.Y-108,a.X+37,a.Y+141);
                    for(int i=1;i<12;i++){
                        float t=i/12f,bx=a.X-75+t*112,by=a.Y-108+t*249;
                        map.DrawLine(rhythm,bx-6,by+2,bx+6,by-2);
                    }
                }
            }
            Oval(x,y,38,27,0x24382e,172,true);
            if(water==1){
                Box((int)x-10,(int)y-4,20,10,0xbbb18a);
                Line(x-12,y-4,x,y-14,0xcac09a,2.1f);Line(x,y-14,x+12,y-4,0xcac09a,2.1f);
                for(int i=0;i<4;i++){
                    double a=(i+.33)*Math.PI*.5;Line(x,y-6,x+Math.Sin(a)*13,y-6+Math.Cos(a)*13,0xe2d6a5,2);
                }
            }else if(water==9){
                Line(x,y-13,x-4,y+7,0xffdac0,3);Line(x,y-13,x+4,y+7,0xffdac0,3);
                Line(x-5,y-14,x+5,y-14,0xf6d867,2);Oval(x,y-11,6,6,0xf6d867,225,true);
                Line(x-8,y+7,x+8,y+7,0xf5c0a3,1.3f);
            }else if(water==2||water==7||water==8){
                Line(x-13,y+7,x-5,y-8,0xd7d1b3,2);Line(x-5,y-8,x+4,y+4,0xd7d1b3,2);
                Line(x,y+3,x+7,y-10,0xabc1a2,2);Line(x+7,y-10,x+15,y+7,0xabc1a2,2);
            }else if(water==5){
                for(int i=-2;i<=2;i++)Line(x+i*5,y+7,x+i*4-2,y-9+Math.Abs(i)*2,0xdfd08f,1.6f);
            }else {
                Line(x-13,y+7,x-6,y-9,0xc8d19b,2);Line(x-6,y-9,x+2,y+7,0xc8d19b,2);
                Line(x-3,y+7,x+6,y-6,0xd1d4a3,2);Line(x+6,y-6,x+13,y+7,0xd1d4a3,2);
            }
            int labelY=(int)y+(y>SectorAtlasH-50?-24:23);
            int labelX=Math.Max(81,Math.Min(SectorAtlasW-86,(int)x));
            int width=Math.Min(167,(int)map.MeasureString(spec.Landmark,Face(12,1)).Width+12);
            Box(labelX-width/2,labelY-10,width,20,0x26392e,200);
            Txt(spec.Landmark,labelX,labelY,12,0xe2d4a9,true,1,width-8);
        }finally{g=hold;}
    }
    void AtlasNavigation(Graphics map,int water){
        int W=SectorAtlasW,H=SectorAtlasH;
        using(var grid=new Pen(C(0xa7c8b3,45),1)){
            grid.DashStyle=DashStyle.Dot;
            for(int x=74;x<W;x+=94)map.DrawLine(grid,x,8,x,H-9);
            for(int y=67;y<H;y+=78)map.DrawLine(grid,8,y,W-8,y);
        }
        var hold=g;g=map;
        try{
            const int x=48,y=52;
            Oval(x,y,48,48,0x243a33,194,true);
            Oval(x,y,43,43,0xc4d0aa,160,false,1);
            using(var gold=new SolidBrush(C(ReferenceAccent)))
            using(var pale=new SolidBrush(C(0xb8d7ba,176))){
                g.FillPolygon(gold,new[]{new Point(x,y-15),new Point(x-7,y+6),new Point(x,y+1),new Point(x+7,y+6)});
                g.FillPolygon(pale,new[]{new Point(x,y+15),new Point(x-5,y+5),new Point(x,y+9),new Point(x+5,y+5)});
            }
            Txt("С",x,y-32,12,ReferenceText,true);
            Box(W-169,H-42,146,22,0x243b33,187);
            Txt("КАРТА / "+(water+1).ToString("00"),W-97,H-31,12,ReferenceText,true);
            for(int j=0;j<4;j++)Box(24+j*18,H-26,18,3,j%2==0?0xd9d3a9:0x526653);
            for(int i=0;i<8;i++){
                Box(75+i*94,1,1,7,0xc5cfa5,140);
                Box(75+i*94,H-8,1,7,0xc5cfa5,140);
            }
        }finally{g=hold;}
    }
}
