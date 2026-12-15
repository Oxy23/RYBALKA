using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
partial class Game {
    // Share a single byte limit between the bag's illustrations, shop cards
    // and inspection artwork. Never cache the whole catalogue at device size.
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
    Bitmap FindThumbnail(Tuple<int,int,int,int,int,int> key){
        LinkedListNode<Thumbnail> node;
        if(!thumbIndex.TryGetValue(key,out node))return null;
        if(node!=thumbLru.First){
            thumbLru.Remove(node);thumbLru.AddFirst(node);
        }
        return node.Value.image;
    }
    void StoreThumbnail(Tuple<int,int,int,int,int,int> key,Bitmap image){
        int bytes=checked(image.Width*image.Height*4);
        TrimThumbnails(ThumbnailBudget-bytes);
        var node=thumbLru.AddFirst(new Thumbnail{key=key,image=image,bytes=bytes});
        thumbIndex.Add(key,node);thumbnailBytes+=bytes;
    }
    void DrawThumbnail(Bitmap image,int x,int y){
        int dx=(int)Math.Round(x*ratio+ox),dy=(int)Math.Round(y*ratio+oy);
        var state0=g.Save();
        try{g.ResetTransform();g.DrawImageUnscaled(image,dx,dy);}
        finally{g.Restore(state0);}
    }
    void TackleThumbnail(int slot,int id,int x,int y,int w,int h){
        // A card visible during scroll is clipped by the caller. Build its
        // *entire* art in device pixels only once; never rescale the thumbnail
        // while rendering the grid. Non-viewport exports still use the vectors.
        if(g!=surface){TacklePortrait(slot,id,x,y,w,h);return;}
        int pw=Math.Max(1,(int)Math.Round(w*ratio)),ph=Math.Max(1,(int)Math.Round(h*ratio));
        if((long)pw*ph*4>ThumbnailBudget/2){TacklePortrait(slot,id,x,y,w,h);return;}
        var key=Tuple.Create(slot,id,w,h,pw,ph);
        Bitmap image=FindThumbnail(key);
        if(image==null){
            image=new Bitmap(pw,ph,PixelFormat.Format32bppPArgb);
            Graphics live=g;
            try{
                using(var target=Graphics.FromImage(image)){
                    g=target;target.ScaleTransform(pw/(float)w,ph/(float)h);
                    TacklePortrait(slot,id,0,0,w,h);
                }
            }catch{image.Dispose();throw;}
            finally{g=live;}
            StoreThumbnail(key,image);
        }
        DrawThumbnail(image,x,y);
    }
}
