using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;

partial class Game {
    void BaitPortraitTests(StringBuilder log){
        const int W=107,H=94,C=12;
        var outlines=new HashSet<string>();
        var art=new HashSet<string>();
        int all=foods.Length+ShopLimit(9)+ShopLimit(10),rows=(all+C-1)/C;
        Graphics old=g;
        try{
            using(var sheet=new Bitmap(C*113,rows*104,PixelFormat.Format32bppPArgb)){
                using(var canvas=Graphics.FromImage(sheet)){
                    canvas.Clear(Color.FromArgb(31,35,38));
                    for(int i=0;i<all;i++){
                        int legacy=i-foods.Length,slot=legacy<ShopLimit(9)?9:10;
                        int model=legacy<0?i:legacy-(slot==10?ShopLimit(9):0);
                        string name=legacy<0?foods[i]:ItemName(slot,model);
                        using(var icon=new Bitmap(W,H,PixelFormat.Format32bppPArgb)){
                            using(var draw=Graphics.FromImage(icon)){
                                g=draw;if(legacy<0)BaitPortrait(i,0,0,W,H,true);else IceTacklePortrait(slot,model,0,0,W,H,true);
                            }
                            var mask=new byte[(W*H+7)/8];int body=0;
                            for(int y=0;y<H;y++)for(int x=0;x<W;x++){
                                if(icon.GetPixel(x,y).A<120)continue;
                                int k=y*W+x;
                                mask[k/8]|=(byte)(1<<(k%8));
                                body++;
                            }
                            Check(body>=48,"bait drawing visibly fills card: "+name);
                            Check(outlines.Add(Convert.ToBase64String(mask)),"bait silhouette duplicated: "+name);
                            using(var draw=Graphics.FromImage(icon)){
                                draw.Clear(Color.Transparent);g=draw;if(legacy<0)BaitPortrait(i,0,0,W,H);else IceTacklePortrait(slot,model,0,0,W,H);
                            }
                            using(var png=new MemoryStream()){
                                icon.Save(png,ImageFormat.Png);
                                Check(art.Add(Convert.ToBase64String(png.ToArray())),"bait render duplicated: "+name);
                            }
                            int sx=i%C*113,sy=i/C*104;
                            canvas.DrawImageUnscaled(icon,sx+3,sy+2);
                            g=canvas;
                            Txt(name,sx+56,sy+96,10,Light,true,0,107);
                        }
                    }
                }
                Directory.CreateDirectory("tests");
                sheet.Save("tests/bait-portraits.png",ImageFormat.Png);
            }
        }finally{g=old;}
        log.AppendLine(outlines.Count+" distinct monochrome bait and ice tackle silhouettes at 107 px / "+art.Count+" color portraits OK");
    }
}
