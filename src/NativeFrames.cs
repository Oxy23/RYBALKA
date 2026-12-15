using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
partial class Game {
    // Win32: draw directly into the top-down DIB selected in a reusable DC.
    // Present once with SRCCOPY; do not encode, resize or convert an alpha plane
    // on every frame. GDI+ owns the Graphics, not these external bytes.
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,ref Dib info,uint usage,out IntPtr bits,IntPtr section,uint offset);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr dest,int dx,int dy,int w,int h,IntPtr src,int sx,int sy,uint op);
    [DllImport("gdi32.dll")] static extern bool GdiFlush();
    [DllImport("kernel32.dll",EntryPoint="RtlMoveMemory")] static extern void CopyPixels(IntPtr dest,IntPtr src,UIntPtr length);
    static readonly bool nativeFrames=Environment.OSVersion.Platform==PlatformID.Win32NT;
    IntPtr scenePixels,dialogPixels;
    sealed class DibSurface : IDisposable {
        internal IntPtr dc,pixels;
        internal Dib info;
        IntPtr bitmap,original;
        internal DibSurface(int w,int h){
            info=new Dib{size=40,planes=1,bits=32,width=w,height=-h,bytes=checked(w*h*4)};
            if(nativeFrames){
                bitmap=CreateDIBSection(IntPtr.Zero,ref info,0,out pixels,IntPtr.Zero,0);
                if(bitmap!=IntPtr.Zero&&pixels!=IntPtr.Zero){
                    dc=CreateCompatibleDC(IntPtr.Zero);
                    if(dc!=IntPtr.Zero){
                        original=SelectObject(dc,bitmap);
                        if(original!=IntPtr.Zero&&original!=new IntPtr(-1))return;
                        original=IntPtr.Zero;
                    }
                }
                FreeDib();
            }
            pixels=Marshal.AllocHGlobal(info.bytes);
        }
        void FreeDib(){
            if(original!=IntPtr.Zero){SelectObject(dc,original);original=IntPtr.Zero;}
            if(dc!=IntPtr.Zero){DeleteDC(dc);dc=IntPtr.Zero;}
            if(bitmap!=IntPtr.Zero){DeleteObject(bitmap);bitmap=IntPtr.Zero;}
            pixels=IntPtr.Zero;
        }
        public void Dispose(){
            if(bitmap!=IntPtr.Zero)FreeDib();
            else if(pixels!=IntPtr.Zero){Marshal.FreeHGlobal(pixels);pixels=IntPtr.Zero;}
        }
        internal Bitmap AsBitmap(){
            return new Bitmap(info.width,-info.height,info.width*4,PixelFormat.Format32bppPArgb,pixels);
        }
        internal void Present(IntPtr dest,int w,int h){
            if(dc!=IntPtr.Zero&&BitBlt(dest,0,0,w,h,dc,0,0,0x00CC0020)){
                // Complete any batched GDI reads before the next direct write.
                GdiFlush();return;
            }
            // Some remote and printer-backed DCs cannot blit compatible bitmaps.
            SetDIBitsToDevice(dest,0,0,w,h,0,0,0,h,pixels,ref info,0);
        }
    }
    static void ReleaseBackdrop(ref Bitmap image,ref IntPtr memory){
        if(image!=null){image.Dispose();image=null;}
        if(memory!=IntPtr.Zero){Marshal.FreeHGlobal(memory);memory=IntPtr.Zero;}
    }
    static void SizeBackdrop(ref Bitmap image,ref IntPtr memory,int w,int h){
        ReleaseBackdrop(ref image,ref memory);
        if(!nativeFrames){image=new Bitmap(w,h,PixelFormat.Format32bppPArgb);return;}
        memory=Marshal.AllocHGlobal(checked(w*h*4));
        try{image=new Bitmap(w,h,w*4,PixelFormat.Format32bppPArgb,memory);}
        catch{ReleaseBackdrop(ref image,ref memory);throw;}
    }
    void RestoreBackdrop(Bitmap source){
        // Never bypass GDI+ when drawing into a dialog layer, export or
        // differently-sized test image. Both native caches use the frame stride.
        IntPtr data=source==background?scenePixels:source==dialogBase?dialogPixels:IntPtr.Zero;
        if(data!=IntPtr.Zero&&g==surface&&rawFrame!=null&&source.Width==rawFrame.info.width&&source.Height==-rawFrame.info.height){
            CopyPixels(rawFrame.pixels,data,new UIntPtr((uint)rawFrame.info.bytes));
        }else{
            g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;
            g.DrawImageUnscaled(source,0,0);
        }
        g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceOver;
    }
}
