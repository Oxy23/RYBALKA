using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Game {
    const double FramePeriod=1.0/80;
    const uint AllInput=0x04ff,InputAvailable=4;
    [DllImport("kernel32.dll",EntryPoint="CreateWaitableTimerExW")]
    static extern IntPtr CreateTimer(IntPtr attributes,IntPtr name,uint flags,uint access);
    [DllImport("kernel32.dll")] static extern bool SetWaitableTimer(IntPtr handle,ref long due,int repeat,IntPtr callback,IntPtr state,bool resume);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("user32.dll")] static extern uint MsgWaitForMultipleObjectsEx(uint count,IntPtr[] handles,uint timeout,uint mask,uint flags);
    [StructLayout(LayoutKind.Sequential)]
    struct NativeMessage {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wparam,lparam;
        public uint time;
        public int x,y;
        public uint privateData;
    }
    [DllImport("user32.dll", EntryPoint="PeekMessageW")]
    static extern bool HasMessage(out NativeMessage message,IntPtr hwnd,uint min,uint max,uint remove);
    readonly IntPtr[] frameTimer=new IntPtr[1];
    double nextFrame;

    void StartLoop(){
        // High resolution auto-reset timer. Older Windows versions use the message timeout.
        try{frameTimer[0]=CreateTimer(IntPtr.Zero,IntPtr.Zero,2,0x100002);}
        catch(EntryPointNotFoundException){}
        previous=nextFrame=watch.Elapsed.TotalSeconds;
        Application.Idle+=PumpFrames;
    }
    void StopLoop(){
        Application.Idle-=PumpFrames;
        if(frameTimer[0]!=IntPtr.Zero){CloseHandle(frameTimer[0]);frameTimer[0]=IntPtr.Zero;}
    }
    void WaitForFrame(double remaining){
        long due=-Math.Max(1L,(long)(remaining*10000000));
        uint timeout=(uint)Math.Ceiling(remaining*1000);
        if(frameTimer[0]!=IntPtr.Zero&&SetWaitableTimer(frameTimer[0],ref due,0,IntPtr.Zero,IntPtr.Zero,false))
            MsgWaitForMultipleObjectsEx(1,frameTimer,timeout+2,AllInput,InputAvailable);
        else MsgWaitForMultipleObjectsEx(0,null,timeout,AllInput,InputAvailable);
    }
    void PumpFrames(object sender,EventArgs args){
        NativeMessage pending;
        while(!IsDisposed&&IsHandleCreated&&(loopTest||hasFocus)&&WindowState!=FormWindowState.Minimized){
            // Return to WinForms as soon as there is input, even during a frame wait.
            if(HasMessage(out pending,IntPtr.Zero,0,0,0))return;
            double now=watch.Elapsed.TotalSeconds;
            if(now<nextFrame){WaitForFrame(nextFrame-now);continue;}
            // Keep simulation time independent of render duration. Never queue catch-up frames.
            nextFrame=Math.Max(nextFrame+FramePeriod,now+FramePeriod*.75);
            double dt=Clamp(now-previous,0,.08);previous=now;
            if(loopTest){
                if(!AdvanceTrial(now))return;
                QueueTrialInput(now);
            }else if(!menu&&overlay==0&&!paused){
                var pointer=PointToClient(Cursor.Position);
                mx=(int)((pointer.X-ox)/ratio);my=(int)((pointer.Y-oy)/ratio);
            }
            Step(dt);
            Invalidate(false);
            Update();
        }
    }
}
