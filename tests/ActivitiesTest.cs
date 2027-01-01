using System;
using System.Threading.Tasks;
using System.Windows;
using Forms=System.Windows.Forms;

partial class Roxy
{
    static void Require(bool result,string label)
    {
        if(!result)throw new Exception(label);
        Console.WriteLine("PASS  "+label);
    }
    static void CheckRoutes()
    {
        var area=new Rect(-1920,40,1920,960);
        var path=WalkLayer.Route(area,new Rect(-400,700,112,118),190);
        Require(path.X==-190 && path.Y==0,"Free space to the left");
        path=WalkLayer.Route(area,new Rect(-1910,700,112,118),210);
        Require(path.X==210 && path.Y<0,"Walk above the card near the left edge");
        path=WalkLayer.Route(area,new Rect(-1910,44,112,118),190);
        Require(path.X==190 && path.Y>0,"Walk below the card in the top-left corner");
        path=WalkLayer.Route(new Rect(0,0,200,140),new Rect(0,0,112,118),180);
        Require(path.Length==0,"Use a seated trick if there is no room");
    }
    async Task CheckActivities()
    {
        sounds.Muted=true;
        StartDesktop();
        await Task.Delay(400);
        Require(IsVisible && !ShowInTaskbar && !ShowActivated && tray.Visible,"Visible widget and tray, no taskbar button");
        Require(anim.IsEnabled && ambience.IsEnabled,"Timers on");
        double x=Left,y=Top;
        nextBreakMs=0;frame=0;Step();
        Require(activity==Activity.Watch,"First automatic pause");
        foreach(Activity name in breaks.Keys) {
            TakeBreak(name);
            for(int n=0;n<breaks[name].Length;n++) {
                RequireFrame(name,n);
                Step();
            }
            Require(activity==Activity.Typing && dog.Source==laptop[0],"Return from "+name);
        }
        nextBreakMs=0;frame=0;Step();
        Require(activity==Activity.Walk && walk!=null && walk.IsVisible && !walk.ShowInTaskbar &&
                !walk.IsHitTestVisible && !walk.ShowActivated,"Second break is a click-through walk");
        await Task.Delay(5700);
        Require(walk==null && dog.Opacity==1 && activity==Activity.Typing && Left==x && Top==y,
                "Return to the original spot with fixed meters");
        TakeBreak(Activity.Walk);
        StartRace();
        await Task.Delay(150);
        TakeBreak(Activity.Bounce);
        Require(walk==null && activity==Activity.Typing && track.IsKeyboardFocused,"Race cancels walks and prevents breaks");
        EndRace();
        TakeBreak(Activity.Walk);
        HideWidget();
        Require(!IsVisible && tray.Visible && !anim.IsEnabled && !ambience.IsEnabled && walk==null,"Hiding clears walks and pauses animations");
        showSignal.Set();
        await Task.Delay(1250);
        Require(IsVisible && !ShowInTaskbar && anim.IsEnabled,"Relaunch signal restores the desktop widget");
        var play=(Forms.ToolStripMenuItem)menu.Items["TakeBreak"];
        play.DropDownItems[2].PerformClick();
        Require(activity==Activity.Bounce,"Manual tray trick");
    }
    void RequireFrame(Activity name,int index)
    {
        var pose=breaks[name][index];
        if(activity!=name || dog.Source==null || dog.Source!=sprites[pose.Row,pose.Column])
            throw new Exception("Incorrect pose for "+name+" at "+index);
    }
    [STAThread] public static void CheckDesktop()
    {
        CheckRoutes();
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        var roxy=new Roxy();
        app.Startup+=async delegate{
            try { await roxy.CheckActivities(); }
            catch(Exception ex) { Console.Error.WriteLine(ex);Environment.ExitCode=1; }
            finally { roxy.Quit(); }
        };
        app.Run();
        Require(roxy.tray==null && !roxy.ticker.IsEnabled,"Clean exit");
    }
}
class TestRunner
{
    [STAThread] public static void Main() { Roxy.CheckDesktop(); }
}
