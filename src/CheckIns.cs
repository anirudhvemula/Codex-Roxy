using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

partial class Roxy
{
    [StructLayout(LayoutKind.Sequential)]
    struct LastInput { public uint Size, Tick; }
    [DllImport("user32.dll")]
    static extern bool GetLastInputInfo(ref LastInput input);

    // Only elapsed durations in memory. Sample once per second from the existing ticker.
    sealed class ActiveTime
    {
        uint? previous;
        public long Work, Humor;
        public bool Sample(uint now,uint idle)
        {
            uint elapsed=previous.HasValue?unchecked(now-previous.Value):0;
            previous=now;
            if(idle>=300000 || elapsed>=300000) Work=Humor=0;
            if(idle>=60000 || elapsed>5000)return false;
            Work+=elapsed;
            Humor+=elapsed;
            return true;
        }
        public void Clear(){ previous=null;Work=Humor=0; }
    }
    readonly ActiveTime active=new ActiveTime();
    readonly Popup bubble=new Popup { Placement=PlacementMode.Top, AllowsTransparency=true,
        IsHitTestVisible=false, Focusable=false, StaysOpen=true };
    readonly TextBlock words=Text("",13,"F5FCFD",true);
    readonly DispatcherTimer speechTimer=new DispatcherTimer();
    int jokeDelay, lastJoke=-1;
    static readonly string[] jokes={
        "I ran git fetch. Still waiting for you to throw git again.",
        "My code passed the sniff test. Apparently CI has other requirements.",
        "I tried pair programming. We both wanted the mouse.",
        "My favorite keyboard shortcut? Ctrl + Treat.",
        "I fixed the bug. It was a flea.",
        "I named my branch stick. Now I refuse to drop it.",
        "I joined a stand-up. They told me to sit.",
        "I asked for a code review. They said, “Who’s a good dev?”",
        "I pushed to main. Now I’m in the doghouse.",
        "My pull request is mostly about the leash.",
        "I took a byte out of the laptop. Still hungry.",
        "I was told to stay. So I’m still on the same commit."
    };
    void PrepareMessages(FrameworkElement anchor)
    {
        words.TextWrapping=TextWrapping.Wrap;
        words.MaxWidth=268;
        bubble.PlacementTarget=anchor;
        bubble.Child=new Border { Child=words, Background=ColorOf("172833"),
            BorderBrush=ColorOf("5CE3CA"),BorderThickness=new Thickness(1.5),
            CornerRadius=new CornerRadius(14),Padding=new Thickness(14,9,14,10),
            Margin=new Thickness(3,5,3,5) };
        speechTimer.Tick+=delegate{DismissMessage();};
        ResetJokes();
    }
    void ResetJokes()
    {
        active.Humor=0;
        jokeDelay=random.Next(20,41)*60000;
    }
    void DismissMessage()
    {
        invitationOpen=false;
        speechTimer.Stop();
        bubble.IsOpen=false;
    }
    void Say(string text,int seconds)
    {
        if(quitting || !IsVisible || round!=null)return;
        DismissMessage();
        words.Text=text;
        bubble.IsOpen=true;
        speechTimer.Interval=TimeSpan.FromSeconds(seconds);
        speechTimer.Start();
    }
    void TellJoke()
    {
        if(quitting || !IsVisible || round!=null || exhausted)return;
        int next;
        do{next=random.Next(jokes.Length);}while(next==lastJoke);
        lastJoke=next;
        ResetJokes();
        TakeBreak(Activity.Tilt);
        Say(jokes[next],8);
    }
    void CheckIn()
    {
        if(!IsVisible || (sounds.BreakMinutes==0 && !sounds.DogJokes && !sounds.PromptNudges)){
            active.Clear();return;
        }
        var input=new LastInput { Size=(uint)Marshal.SizeOf(typeof(LastInput)) };
        if(!GetLastInputInfo(ref input))return;
        uint now=unchecked((uint)Environment.TickCount);
        SampleActivity(now,unchecked(now-input.Tick));
    }
    void SampleActivity(uint now,uint idle){
        if(active.Sample(now,idle))ConsiderMessage();
    }
    void ConsiderInvitation()
    {
        if(activity==Activity.Wait && !bubble.IsOpen && !menu.Visible &&
           lifetime.ElapsedMilliseconds>=Math.Max(nextInvitation,quietUntil))Invite();
    }
    void ConsiderMessage()
    {
        if(!IsVisible || round!=null || activity!=Home || bubble.IsOpen || menu.Visible)return;
        if(sounds.BreakMinutes>0 && active.Work>=sounds.BreakMinutes*60000L){
            active.Work=0;
            quietUntil=lifetime.ElapsedMilliseconds+300000;
            ResetJokes();
            TakeBreak(Activity.Coffee);
            Say(sounds.BreakMinutes+" active minutes! Let’s stretch our legs and grab some water.",14);
        }else if(!exhausted && sounds.DogJokes && active.Humor>=jokeDelay)TellJoke();
        else ConsiderInvitation();
    }
    void AddCompanionMenu()
    {
        var nudge=new Forms.ToolStripMenuItem("Prompt nudges"){
            Checked=sounds.PromptNudges, CheckOnClick=true, Name="PromptNudges"};
        nudge.Click+=delegate{
            sounds.PromptNudges=nudge.Checked;
            if(!nudge.Checked && invitationOpen){DismissMessage();ReturnHome();}
            ScheduleInvitation();SaveSound();
        };
        menu.Items.Add(nudge);
        var reminders=new Forms.ToolStripMenuItem("Break reminders"){Name="Reminders"};
        foreach(int minutes in new[]{30,50,90,0}){
            int interval=minutes;
            var choice=new Forms.ToolStripMenuItem(interval==0?"Off":interval+" active minutes");
            choice.Tag=interval;choice.Checked=sounds.BreakMinutes==interval;
            choice.Click+=delegate{
                sounds.BreakMinutes=interval;
                active.Work=0;
                foreach(Forms.ToolStripMenuItem item in reminders.DropDownItems)item.Checked=item==choice;
                SaveSound();
            };
            reminders.DropDownItems.Add(choice);
        }
        menu.Items.Add(reminders);
        var humor=new Forms.ToolStripMenuItem("Occasional dog jokes"){
            Checked=sounds.DogJokes, CheckOnClick=true, Name="Jokes"};
        humor.Click+=delegate{sounds.DogJokes=humor.Checked;ResetJokes();SaveSound();};
        menu.Items.Add(humor);
        menu.Opening+=delegate{
            nudge.Checked=sounds.PromptNudges;humor.Checked=sounds.DogJokes;
            foreach(Forms.ToolStripMenuItem item in reminders.DropDownItems)item.Checked=(int)item.Tag==sounds.BreakMinutes;
        };
    }
}
