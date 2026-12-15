using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
partial class Game {
    // All catalogue artwork is immutable. Keep its vectors for high resolution
    // renders, not for every pointer hover. Text, quantities, ownership and
    // the highlight are drawn separately, so a purchase never stales the tile.
    const int ThumbnailBudget=24*1024*1024;
    sealed class Thumbnail {
        internal Tuple<int,int,int,int,int,int> key;
        internal Bitmap image;
        internal int bytes;
    }
    readonly LinkedList<Thumbnail> thumbLru=new LinkedList<Thumbnail>();
    readonly Dictionary<Tuple<int,int,int,int,int,int>,LinkedListNode<Thumbnail>> thumbIndex
        =new Dictionary<Tuple<int,int,int,int,int,int>,LinkedListNode<Thumbnail>>();
    int thumbnailBytes;
    void TrimThumbnails(int target){
        while(thumbnailBytes>target&&thumbLru.Count!=0){
            Thumbnail entry=thumbLru.Last.Value;
            thumbLru.RemoveLast();thumbIndex.Remove(entry.key);
            thumbnailBytes-=entry.bytes;entry.image.Dispose();
        }
    }
    void TackleThumbnail(int slot,int id,int x,int y,int w,int h){
        // A card visible during scroll is clipped by the caller. Build its
        // *entire* art in device pixels only once; never rescale the thumbnail
        // while rendering the grid. Non-viewport exports still use the vectors.
        if(g!=surface){TacklePortrait(slot,id,x,y,w,h);return;}
        int pw=Math.Max(1,(int)Math.Round(w*ratio)),ph=Math.Max(1,(int)Math.Round(h*ratio));
        int dx=(int)Math.Round(x*ratio+ox),dy=(int)Math.Round(y*ratio+oy);
        int bytes=checked(pw*ph*4);
        if(bytes>ThumbnailBudget/2){TacklePortrait(slot,id,x,y,w,h);return;}
        var key=Tuple.Create(slot,id,w,h,pw,ph);
        LinkedListNode<Thumbnail> node;
        if(!thumbIndex.TryGetValue(key,out node)){
            TrimThumbnails(ThumbnailBudget-bytes);
            var image=new Bitmap(pw,ph,PixelFormat.Format32bppPArgb);
            Graphics live=g;
            try{
                using(var target=Graphics.FromImage(image)){
                    g=target;target.ScaleTransform(pw/(float)w,ph/(float)h);
                    TacklePortrait(slot,id,0,0,w,h);
                }
            }catch{image.Dispose();throw;}
            finally{g=live;}
            node=thumbLru.AddFirst(new Thumbnail{key=key,image=image,bytes=bytes});
            thumbIndex.Add(key,node);thumbnailBytes+=bytes;
        }else if(node!=thumbLru.First){
            thumbLru.Remove(node);thumbLru.AddFirst(node);
        }
        var state0=g.Save();
        try{g.ResetTransform();g.DrawImageUnscaled(node.Value.image,dx,dy);}
        finally{g.Restore(state0);}
    }
}
