using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

// The race only advances on text events in its own focused panel.
internal sealed class TypingRound
{
    public readonly string Target;
    public int Typed { get; private set; }
    public int Opponent { get; private set; }
    public bool Finished { get { return Typed == Target.Length || Opponent == Target.Length; } }
    public bool Won { get { return Typed == Target.Length; } }
    public TypingRound(string target) { Target = target; }
    public void Tick(long ms)
    {
        if (!Finished) Opponent = (int)Math.Min(Target.Length, ms / 360L);
    }
    public bool Type(char c, long ms)
    {
        Tick(ms);
        if (Finished || Target[Typed] != c) return false;
        Typed++;
        return true;
    }

    public static void Check()
    {
        var a = new TypingRound("x()");
        if (a.Type('y',0) || !a.Type('x',100) || a.Typed != 1 || !a.Type('(',360)
            || a.Opponent != 1 || !a.Type(')',1000) || !a.Won) throw new Exception("Race win");
        var b = new TypingRound("go");
        b.Type('g',0);
        if (b.Type('o',720) || b.Won || !b.Finished) throw new Exception("Race timeout");
    }
}

partial class Roxy
{
    static readonly string[] snippets = {
        "git fetch treats", "while (true) bark();", "return goodBoy;", "dog.fetch(ball);",
        "if (bug) dig();", "print('woof!')", "let naps = 42;", "git switch paws",
        "snacks.push(bone);", "await walk(dog);", "tail.wag(100);", "bugs.pop();"
    };
    readonly Random random = new Random();
    readonly Stopwatch stopwatch = new Stopwatch();
    readonly DispatcherTimer raceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };
    readonly StackPanel normal = new StackPanel();
    readonly StackPanel track = new StackPanel { Focusable=true, Visibility=Visibility.Collapsed, Background=Brushes.Transparent };
    readonly TextBlock target = Text("",15,"FFFFFF",true);
    readonly TextBlock feedback = Text("",11,"C6D9E0");
    readonly TextBlock score = Text("",11,"C6D9E0",true);
    readonly TextBlock raceLink = Text("Race Roxy  ›",12,"5CE3CA",true);
    readonly Border humanBar = new Border(), dogBar = new Border();
    TypingRound round;
    int wins, defeats;

    void AddLane(string label, Border bar, string color)
    {
        var row = new StackPanel { Orientation=Orientation.Horizontal, Margin=new Thickness(0,2,0,0) };
        var name = Text(label,11,color,true);
        name.Width = 38;
        row.Children.Add(name);
        bar.Background=ColorOf(color); bar.HorizontalAlignment=HorizontalAlignment.Left;
        bar.CornerRadius = new CornerRadius(3);
        row.Children.Add(new Border { Width=174, Height=6, CornerRadius=new CornerRadius(3),
            Background=ColorOf("384C58"), Child=bar });
        track.Children.Add(row);
    }
    void BuildRace(StackPanel card, StackPanel pet)
    {
        raceLink.Cursor=Cursors.Hand;
        raceLink.TextAlignment=TextAlignment.Center;
        raceLink.ToolTip="Race Roxy by typing a short code snippet";
        var link = new Border { Background=ColorOf("172833"), CornerRadius=new CornerRadius(10),
            Padding=new Thickness(10,4,10,5), HorizontalAlignment=HorizontalAlignment.Center, Child=raceLink };
        link.MouseLeftButtonDown += (s,e)=>{e.Handled=true;if (round==null) StartRace();else EndRace();};
        pet.Children.Add(link);
        normal.Children.Add(five); normal.Children.Add(week);
        normal.Children.Add(info);normal.Children.Add(companionStatus);
        companionStatus.Margin=new Thickness(0,6,0,0);companionStatus.Visibility=Visibility.Collapsed;
        info.TextTrimming=TextTrimming.CharacterEllipsis;
        info.Visibility=Visibility.Collapsed;
        five.Visibility=week.Visibility=Visibility.Collapsed;
        feedback.TextWrapping=TextWrapping.Wrap;
        card.Children.Add(normal); card.Children.Add(track);
        target.FontFamily=new FontFamily("Consolas");
        target.Margin=new Thickness(0,2,0,4);
        track.Children.Add(score); track.Children.Add(target);
        AddLane("You",humanBar,"5CE3CA"); AddLane("Roxy",dogBar,"FFC66F");
        feedback.Margin=new Thickness(0,5,0,6);
        track.Children.Add(feedback);
        track.MouseLeftButtonDown+=(s,e)=>{ e.Handled=true; if(round!=null && round.Finished)StartRace();else track.Focus(); };
        track.PreviewTextInput += (s,e)=>{
            e.Handled=true;
            if (round==null || round.Finished || e.Text.Length!=1 || Char.IsControl(e.Text[0])) return;
            if (!stopwatch.IsRunning) stopwatch.Start();
            bool valid = round.Type(e.Text[0],stopwatch.ElapsedMilliseconds);
            RenderRace(valid);
        };
        track.PreviewKeyDown += (s,e)=>{
            if (e.Key==Key.Space && AcceptSpace(Keyboard.Modifiers) && round!=null && !round.Finished) {
                e.Handled=true; if(!stopwatch.IsRunning) stopwatch.Start();
                RenderRace(round.Type(' ',stopwatch.ElapsedMilliseconds));
            } else if(e.Key==Key.Enter && round!=null && round.Finished){e.Handled=true;StartRace();}
        };
        track.LostKeyboardFocus+=delegate{PauseRace();};
        Deactivated+=delegate{PauseRace();};
        track.GotKeyboardFocus+=delegate{ResumeRace();};
        Activated+=delegate{if(track.IsKeyboardFocused)ResumeRace();};
        raceTimer.Tick+=delegate{
            if(round!=null && round.Finished){if(lifetime.ElapsedMilliseconds>=returnAt)EndRace();return;}
            if(round==null || round.Finished)return;
            round.Tick(stopwatch.ElapsedMilliseconds);
            dogBar.Width=174.0*round.Opponent/round.Target.Length;
            if(round.Finished)RenderRace(true);
        };
    }
    long returnAt;
    bool paused;
    static bool AcceptSpace(ModifierKeys keys){return (keys&~ModifierKeys.Shift)==0;}
    void PauseRace(){
        if(round==null||round.Finished||!stopwatch.IsRunning)return;
        stopwatch.Stop();paused=true;raceTimer.Stop();feedback.Text="Paused · click to resume";
    }
    void ResumeRace(){
        if(!paused || round==null || round.Finished)return;
        paused=false;stopwatch.Start();raceTimer.Start();feedback.Text="Keep going!";
    }
    void StartRace()
    {
        if(!IsVisible) ShowWidget();
        Activate();
        string next;
        do { next=snippets[random.Next(snippets.Length)]; } while(round!=null && round.Target==next);
        paused=false;round=new TypingRound(next);
        DismissMessage();
        ReturnHome();
        normal.Visibility=Visibility.Collapsed;
        track.Visibility=Visibility.Visible;
        track.Focus(); Keyboard.Focus(track);
        raceLink.Text="‹  Usage";
        stopwatch.Reset();raceTimer.Start();RenderRace(true);
    }
    void RenderRace(bool valid)
    {
        score.Text="YOU  "+wins+"    /    ROXY  "+defeats;
        target.Inlines.Clear();
        target.Inlines.Add(new System.Windows.Documents.Run(round.Target.Substring(0,round.Typed)){Foreground=ColorOf("5CE3CA")});
        if (!round.Finished) {
            target.Inlines.Add(new System.Windows.Documents.Run(round.Target.Substring(round.Typed,1)){
                Background=ColorOf(valid?"FFC66F":"FF887E"),Foreground=ColorOf("172833")});
            target.Inlines.Add(round.Target.Substring(round.Typed+1));
        } else target.Inlines.Add(round.Target.Substring(round.Typed));
        humanBar.Width=174.0*round.Typed/round.Target.Length;
        dogBar.Width=174.0*round.Opponent/round.Target.Length;
        if(round.Finished) {
            stopwatch.Stop();returnAt=lifetime.ElapsedMilliseconds+10000;raceTimer.Start();
            if(round.Won) { wins++; PlayCue("toy"); } else defeats++;
            score.Text="YOU  "+wins+"    /    ROXY  "+defeats;
            feedback.Text=(round.Won?"You win!":"Roxy wins!")+"  Enter for rematch";
        } else feedback.Text=!stopwatch.IsRunning?"Type the line to start.":valid?"Keep going!":"Try the highlighted character again.";
    }
    void EndRace()
    {
        bool wasRacing=round!=null;
        raceTimer.Stop();paused=false;stopwatch.Reset();round=null;
        if(wasRacing){ReturnHome();ScheduleInvitation();}
        track.Visibility=Visibility.Collapsed;normal.Visibility=Visibility.Visible;
        raceLink.Text="Race Roxy  ›";
    }
}
