using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Interop;
using System.Runtime.InteropServices;

partial class Roxy {
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")]
    static extern int GetStyle(IntPtr window,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")]
    static extern int SetStyle(IntPtr window,int index,int style);
    [DllImport("shell32.dll")]
    static extern int SHQueryUserNotificationState(out int state);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [StructLayout(LayoutKind.Sequential)]
    struct Area {public int left,top,right,bottom;}
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Area r);
    bool autoHidden;
    static bool Presentation(){
        int state;
        if(SHQueryUserNotificationState(out state)==0 && (state==3 || state==4))return true;
        var h=GetForegroundWindow();
        Area rect;
        if(h==IntPtr.Zero || h==GetShellWindow() || !GetWindowRect(h,out rect))return false;
        var screen=System.Windows.Forms.Screen.FromHandle(h).Bounds;
        return rect.left==screen.Left && rect.top==screen.Top && rect.right==screen.Right && rect.bottom==screen.Bottom;
    }
    void CheckPresentation(){
        if(isolatedInstance || quitting || (!IsVisible && !autoHidden))return;
        if(sounds.HideFullscreen && Presentation()){
            if(IsVisible && round==null){autoHidden=true;Hide();}
        }else if(autoHidden){autoHidden=false;Show();}
    }
    void SetToolWindow(){
        var handle=new WindowInteropHelper(this).Handle;
        SetStyle(handle,-20,(GetStyle(handle,-20)|0x80)&~0x40000);
    }
    static int RequestExit(bool installedOnly){
        if(installedOnly){
            string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs","Codex-Roxy","Roxy.exe");
            bool found=false;
            foreach(var p in Process.GetProcessesByName("Roxy"))using(p){
                try{found|=String.Equals(file,p.MainModule.FileName,StringComparison.OrdinalIgnoreCase);}
                catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
            }
            if(!found)return 0;
        }
        EventWaitHandle signal;
        if(!EventWaitHandle.TryOpenExisting(@"Local\CodexRoxyQuit",out signal))return 0;
        using(signal)signal.Set();
        Mutex mutex;
        if(!Mutex.TryOpenExisting(@"Local\RoxyCodexMeter_v1",out mutex))return 0;
        using(mutex){
            try{if(!mutex.WaitOne(7000))return 1;}catch(AbandonedMutexException){}
            mutex.ReleaseMutex();
        }
        return 0;
    }
}
