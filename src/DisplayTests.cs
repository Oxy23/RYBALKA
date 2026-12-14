using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using System.Windows.Forms;
partial class Game {
    // Exercise the real presentation path including the last GDI copy.
    void DisplayTests(StringBuilder report){
        season=1;SelectWater(0);StartTrip();SetGear(0);ax=702;ay=431;mx=702;my=431;
        var original=Bounds;
        FormBorderStyle=FormBorderStyle.None;
        foreach(Size requested in new[]{new Size(1440,810),new Size(1366,768),new Size(1000,790),new Size(1573,780),new Size(1920,1080)}){
            ClientSize=requested;
            int w=ClientSize.Width,h=ClientSize.Height;
            using(Bitmap capture=new Bitmap(w,h,PixelFormat.Format32bppRgb)){
                using(Graphics dst=Graphics.FromImage(capture)){
                    dst.Clear(Color.Fuchsia);
                    int reference=0;
                    for(int i=0;i<12;i++){
                        if(i==11)mx=702;else mx=401+i*41;
                        Step(.016);OnPaint(new PaintEventArgs(dst,ClientRectangle));dst.Flush();
                        Check(frame.Size==requested&&frame.Size==capture.Size,"native frame resolution");
                        int sample=capture.GetPixel(w/2,h/2).ToArgb();
                        Check(sample!=Color.Fuchsia.ToArgb()&&sample!=C(Ink).ToArgb(),"missing scene");
                        if(ox>0||oy>0)Check(capture.GetPixel(0,0).ToArgb()==C(Ink).ToArgb(),"unpainted margin");
                        int signature=0;
                        for(int row=29;row<58;row++)for(int col=36;col<220;col+=3)
                            signature=unchecked(signature*31+capture.GetPixel((int)(ox+col*ratio),(int)(oy+row*ratio)).ToArgb());
                        if(i==0)reference=signature;
                        Check(reference==signature,"unstable HUD");
                    }
                    var mouse=new MouseEventArgs(MouseButtons.None,0,(int)(ox+ratio*702),(int)(oy+ratio*431),0);
                    MovePoint(mouse);Check(Math.Abs(mx-702)<=2&&Math.Abs(my-431)<=2,"scaled input");
                    capture.Save("tests/display-"+w+".png",ImageFormat.Png);
                    if(w==1920){
                        PanelMode(3);ShopSelect(7);
                        OnPaint(new PaintEventArgs(dst,ClientRectangle));dst.Flush();
                        capture.Save("tests/display-shop.png",ImageFormat.Png);PanelMode(0);
                        PanelMode(1);OnPaint(new PaintEventArgs(dst,ClientRectangle));
                        int first=selected;mx=315;my=191;ClickGame();
                        Check(selected!=first&&cachedPanel==0,"journal selection");
                        OnPaint(new PaintEventArgs(dst,ClientRectangle));
                        mx=559;my=607;ClickGame();
                        Check(bookPage==1&&cachedPanel==0,"journal next page");
                        OnPaint(new PaintEventArgs(dst,ClientRectangle));
                        Check(cachedPanel==1,"journal cached");
                        PanelMode(0);bathymetry=true;OnPaint(new PaintEventArgs(dst,ClientRectangle));
                        int chartId=bgId;bathymetry=false;
                        OnPaint(new PaintEventArgs(dst,ClientRectangle));
                        Check(bgId!=chartId,"depth map toggle");
                        report.AppendLine("Journal selection / page change / depth chart refresh OK");
                    }
                }
            }
            report.AppendLine("Output "+w+"x"+h+" / scale "+ratio+" / margins "+ox+" "+oy);
        }
        FormBorderStyle=FormBorderStyle.Sizable;
        Bounds=original;
        FullScreen();Check(full&&ClientSize==Screen.FromControl(this).Bounds.Size,"F11 on");
        FullScreen();Check(!full&&Bounds==original,"F11 off");
        report.AppendLine("Native frames / stable HUD / input / margins / F11 OK");
    }
}
