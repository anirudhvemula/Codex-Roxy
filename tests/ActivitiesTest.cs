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
    static async Task WaitUntil(Func<bool> ready,int ms=8000){
        var start=System.Diagnostics.Stopwatch.StartNew();
        while(!ready() && start.ElapsedMilliseconds<ms)await Task.Delay(50);
        if(!ready())throw new TimeoutException("Widget test timeout");
    }
    async Task CheckActivities()
    {
        sounds.Muted=true;
        SetChat(ChatActivity.State.Working);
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
        await WaitUntil(()=>walk==null);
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
        await WaitUntil(()=>IsVisible);
        Require(IsVisible && !ShowInTaskbar && anim.IsEnabled,"Relaunch signal restores the desktop widget");
        SetChat(ChatActivity.State.Working);
        var play=(Forms.ToolStripMenuItem)menu.Items["TakeBreak"];
        play.DropDownItems[2].PerformClick();
        Require(activity==Activity.Bounce,"Manual tray trick");
        await CheckCompanion(play);
    }
    async Task CheckCompanion(Forms.ToolStripMenuItem play)
    {
        var clock=new ActiveTime();
        clock.Sample(uint.MaxValue-999,0);
        clock.Sample(0,0);
        Require(clock.Work==1000,"Windows tick wrap");
        clock.Sample(1000,60000);
        Require(clock.Work==1000,"No time added while idle");
        clock.Sample(2000,300000);
        Require(clock.Work==0,"Five idle minutes reset the clock");
        clock.Sample(3000,0);clock.Sample(400000,0);
        Require(clock.Work==0,"Suspend resets the clock");
        play.DropDownItems[4].PerformClick();
        Require(activity==Activity.Coffee && props.Source!=null,"Coffee mug visible");
        play.DropDownItems[5].PerformClick();
        Require(activity==Activity.Nap && props.Source!=null,"Nap with blanket");
        play.DropDownItems[6].PerformClick();Greet();
        Require(activity==Activity.Happy && props.Source!=null,"Respond to petting");
        ReturnHome();
        Require(props.Source==null,"Clear decorations");
        active.Clear();sounds.BreakMinutes=50;sounds.DogJokes=false;
        for(uint i=0;i<3000000;i+=1000)active.Sample(i,10);
        ConsiderMessage();
        Require(!bubble.IsOpen,"No early reminder or disabled joke");
        active.Sample(3000000,20);
        ConsiderMessage();
        await Task.Delay(150);
        Require(bubble.IsOpen && words.Text.Contains("50 active") && words.ActualWidth>0 &&
                active.Work==0 && activity==Activity.Coffee,"Reminder after 50 active minutes");
        SetChat(ChatActivity.State.Waiting);
        Require(bubble.IsOpen && activity==Activity.Coffee,"Reminder survives response completion");
        SetChat(ChatActivity.State.Working);
        StartRace();
        active.Work=3000000;
        ConsiderMessage();
        Require(!bubble.IsOpen && active.Work==3000000 && !speechTimer.IsEnabled,"Race defers check-ins");
        EndRace();
        sounds.BreakMinutes=0;
        ConsiderMessage();
        Require(!bubble.IsOpen,"Reminders off");
        sounds.DogJokes=true;active.Humor=jokeDelay;
        ConsiderMessage();
        string first=words.Text;
        Require(bubble.IsOpen && active.Humor==0 && lastJoke>=0,"Timed joke");
        SetChat(ChatActivity.State.Waiting);
        Require(bubble.IsOpen && words.Text==first,"Joke survives response completion");
        play.DropDownItems[7].PerformClick();
        Require(words.Text!=first && bubble.IsOpen,"Manual joke does not repeat");
        active.Work=5000;HideWidget();
        Require(active.Work==0,"Hide clears immediately");
        Require(!bubble.IsOpen && !speechTimer.IsEnabled,"Hide closes messages");
        await CheckMoods();
        await CheckReview();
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
        Meter.Check();WindowPlacement.Check();SoundSettings.Check();TypingRound.Check();
        Require(true,"Timer, placement, sounds and race work offline");
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        var roxy=new Roxy(true);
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
