using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Input;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Globalization;

partial class Roxy : Window {
    static readonly Dictionary<string,Brush> palette=new Dictionary<string,Brush>();
    static Brush ColorOf(string c){
        Brush b;
        if(!palette.TryGetValue(c,out b)){
            b=(Brush)new BrushConverter().ConvertFromString("#"+c);b.Freeze();palette[c]=b;
        }
        return b;
    }
    static TextBlock Text(string msg,double size,string color,bool bold=false){
        return new TextBlock {Text=msg,FontSize=size,Foreground=ColorOf(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
    }
    class Meter:StackPanel {
        TextBlock used,left,clock,label,caption;
        public string Label {get{return label.Text;}}
        long? deadline;
        long? requested;
        static string FormatTime(long? target,long now){
            if(!target.HasValue)return "Unavailable";
            if(target.Value<=now)return "Reset due";
            var dt=TimeSpan.FromSeconds(target.Value-now);
            return (dt.Days>0?dt.Days+"d ":"")+dt.ToString(@"hh\:mm\:ss",CultureInfo.InvariantCulture);
        }
        public bool Tick(long now) {
            caption.Text=!deadline.HasValue?"Reset time":deadline>now?"Resets in":"";
            clock.Text=FormatTime(deadline,now);
            if(!deadline.HasValue||now<deadline.Value)return false;
            ClearUsage();
            if(requested==deadline)return false;
            requested=deadline;
            return true;
        }
        public static void Check(){
            var m=new Meter("5-hour","5CE3CA");
            if(FormatTime(93605,0)!="1d 02:00:05"||FormatTime(3600,1)!="00:59:59"||
               FormatTime(0,1)!="Reset due"||FormatTime(null,1)!="Unavailable")throw new Exception("Timer format");
            m.deadline=99;
            if(m.Tick(98)||!m.Tick(99)||m.Tick(100))throw new Exception("Reset refresh");
        }
        Border fill;
        string accent;
        public Meter(string name,string color){
            accent=color;
            var row=new DockPanel();
            label=Text(name,12,"EDF4F7",true); label.Width=57;
            row.Children.Add(label);
            used=Text("— used",12,"B8CAD2");row.Children.Add(used);
            left=Text("— left",13,accent,true);left.TextAlignment=TextAlignment.Right;row.Children.Add(left);
            Children.Add(row);
            fill=new Border{CornerRadius=new CornerRadius(3),Background=ColorOf(accent),Width=0,HorizontalAlignment=HorizontalAlignment.Left};
            Children.Add(new Border{Width=220,Height=5,Background=ColorOf("384C58"),CornerRadius=new CornerRadius(3),Margin=new Thickness(0,4,0,3),Child=fill});
            var timerRow=new DockPanel{Margin=new Thickness(0,0,0,8)};
            caption=Text("Resets in",11.5,"B8CAD2");timerRow.Children.Add(caption);
            clock=Text("—",12.5,accent,true);
            clock.TextAlignment=TextAlignment.Right;
            clock.FontFamily=new FontFamily("Consolas");
            timerRow.Children.Add(clock);
            Children.Add(timerRow);
        }
        void ClearUsage(){
            used.Text="— used";left.Text="— left";fill.Width=0;
            left.Foreground=fill.Background=ColorOf(accent);used.Foreground=ColorOf("B8CAD2");
            ToolTip="Usage unavailable";
        }
        public void Set(Bucket w,long now){
            Visibility=w==null?Visibility.Collapsed:Visibility.Visible;
            deadline=w==null?null:w.resetsAt;
            if(deadline<0 || deadline>253402300799L)deadline=null;
            if(deadline!=requested)requested=null;
            if(w!=null)label.Text=w.Label;
            if(w==null||!w.Current(now)){ClearUsage();return;}
            bool high=w.usedPercent>=90;
            left.Foreground=fill.Background=ColorOf(high?"FF917F":accent);
            used.Foreground=ColorOf(high?"FF917F":"B8CAD2");
            var pct=w.Display;
            used.Text=pct.ToString("0.#")+"% used";left.Text=(100-pct).ToString("0.#")+"% left";
            fill.Width=220*(100-pct)/100;
            ToolTip=deadline.HasValue?"Resets "+DateTimeOffset.FromUnixTimeSeconds(deadline.Value).ToLocalTime().ToString("ddd, d MMM · h:mm tt"):"Reset time unavailable";
        }
        public string Summary { get { return used.Text+"   "+left.Text+"   "+clock.Text; } }
        public override string ToString(){return Summary+"   "+ToolTip;}
    }
    Meter five=new Meter("5-hour","5CE3CA"),week=new Meter("Weekly","FFC66F");
    TextBlock status=Text("Connecting…",11,"AFBEC7");
    bool busy;
    DateTime last;
    string error;
    DispatcherTimer ticker=new DispatcherTimer();
    Image dog=new Image{Width=112,Height=118};
    DispatcherTimer anim=new DispatcherTimer(),refresh=new DispatcherTimer();
    static TextBlock ActionIcon(string caption,string hint){
        var t=Text(caption,16,"D2DFE6");t.Cursor=Cursors.Hand;t.ToolTip=hint;t.Padding=new Thickness(5,0,3,2);
        t.MouseEnter+=delegate{t.Foreground=Brushes.White;};t.MouseLeave+=delegate{t.Foreground=ColorOf("D2DFE6");};return t;
    }
    Roxy(bool isolated=false){
        isolatedInstance=isolated;
        sounds=isolated?new SoundSettings():SoundSettings.Load(SoundSettings.FileName);
        stopSignal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,
            isolated?null:@"Local\CodexRoxyQuit");
        showSignal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,
            isolated?null:@"Local\CodexRoxyShow");
        Title="Roxy · Codex usage";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;Topmost=true;SizeToContent=SizeToContent.WidthAndHeight;FontFamily=new FontFamily("Segoe UI");
        ShowInTaskbar=false; ShowActivated=false;
        SourceInitialized+=delegate{SetToolWindow();};
        LoadAnimations();
        var root=new StackPanel{Orientation=Orientation.Horizontal};
        var pet=new StackPanel { VerticalAlignment=VerticalAlignment.Center };
        dog.MouseEnter+=delegate{Greet();};
        var stage=new Grid {Width=112,Height=118};
        stage.Children.Add(dog);stage.Children.Add(props);
        pet.Children.Add(stage);root.Children.Add(pet);
        var card=new StackPanel{Width=220,MinHeight=132};
        status.TextTrimming=TextTrimming.CharacterEllipsis;
        var top=new DockPanel{Margin=new Thickness(0,0,0,4)};
        var close=ActionIcon("×","Hide in notification area");close.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;HideWidget();};
        var reload=ActionIcon("↻","Refresh now");reload.MouseLeftButtonDown+=async(s,e)=>{e.Handled=true;await Update();};
        soundButton.FontFamily=new FontFamily("Segoe MDL2 Assets");soundButton.FontSize=14;
        soundButton.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;ToggleMute();};
        foreach(var el in new[]{close,reload,soundButton}){DockPanel.SetDock(el,Dock.Right);top.Children.Add(el);}
        var title=Text("Roxy",13,"FFFFFF",true);title.Margin=new Thickness(0,0,10,0);top.Children.Add(title);top.Children.Add(status);
        card.Children.Add(top);BuildRace(card,pet);
        root.Children.Add(new Border{Background=ColorOf("172833"),CornerRadius=new CornerRadius(16),Padding=new Thickness(14,7,14,5),Child=card,VerticalAlignment=VerticalAlignment.Center});
        Content=root;
        PrepareMessages(root);
        var placement=new WindowPlacement(this,isolated,Notice);
        MouseLeftButtonDown+=(s,e)=>{
            if(e.ButtonState!=MouseButtonState.Pressed)return;
            if(activity==Activity.Walk)ReturnHome();
            double x=Left,y=Top;
            try{DragMove();}catch(InvalidOperationException){return;}
            if(Left!=x || Top!=y)placement.Remember();
        };
        KeyDown+=(s,e)=>{if(e.Key==Key.Escape){if(round!=null)EndRace();else HideWidget();e.Handled=true;}};
        ticker.Interval=TimeSpan.FromSeconds(1);
        ticker.Tick+=async(s,e)=>{
            if(stopSignal.WaitOne(0)){Quit();return;}
            if(showSignal.WaitOne(0))ShowWidget();
            RecoverSettings();
            CheckPresentation();
            CheckChat();
            if(!isolatedInstance)CheckIn();
            if(!isolatedInstance && TickBoth()&&!busy)await Update();
        };
        anim.Tick+=delegate{Step();};refresh.Interval=TimeSpan.FromSeconds(60);refresh.Tick+=async(s,e)=>await Update();
        LocationChanged+=delegate{DismissMessage();if(activity==Activity.Walk)ReturnHome();};
        Loaded+=delegate{placement.Restore();};
        Closing+=(s,e)=>{if(!quitting){e.Cancel=true;HideWidget();}};
        Closed+=delegate{placement.Dispose();};
    }
    string VisibleReadings(){
        string s="";
        foreach(var m in new[]{five,week})if(m.Visibility==Visibility.Visible)s+=m.Label+"   "+m+"\n";
        return s.TrimEnd();
    }
    async Task Test(string path){
        try{
            await Update();if(error!=null)throw new Exception(error);
            await Update();if(error!=null)throw new Exception(error);
            Meter.Check();
            WindowPlacement.Check();
            SoundSettings.Check();TypingRound.Check();
            UpdateSoundControls();
            var before=VisibleReadings();
            await Task.Delay(1500);
            TickBoth();
            File.WriteAllText(path,before+"\n"+VisibleReadings());
            var ui=(FrameworkElement)Content;
            ui.Measure(new Size(500,300));ui.Arrange(new Rect(ui.DesiredSize));ui.UpdateLayout();
            var rendered=new RenderTargetBitmap((int)Math.Ceiling(ui.ActualWidth*2),(int)Math.Ceiling(ui.ActualHeight*2),192,192,PixelFormats.Pbgra32);
            rendered.Render(ui);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(rendered));
            using(var f=File.Create(Path.ChangeExtension(path,"png")))png.Save(f);
            normal.Visibility=Visibility.Collapsed;track.Visibility=Visibility.Visible;
            round=new TypingRound("git fetch treats");stopwatch.Start();
            foreach(char c in "git fetch")round.Type(c,1300);
            raceLink.Text="‹  Usage";RenderRace(true);ui.UpdateLayout();
            var race=new RenderTargetBitmap((int)Math.Ceiling(ui.ActualWidth*2),(int)Math.Ceiling(ui.ActualHeight*2),192,192,PixelFormats.Pbgra32);
            race.Render(ui);
            var shot=new PngBitmapEncoder();shot.Frames.Add(BitmapFrame.Create(race));
            using(var f=File.Create(Path.ChangeExtension(path,"race.png")))shot.Save(f);
        }catch(Exception e){File.WriteAllText(path,"FAILED "+e.Message);Environment.ExitCode=1;}finally{StopApi();Dispatcher.InvokeShutdown();}
    }
    [STAThread] static void Main(string[] args){
        if(args.Length==1 && (args[0]=="--quit" || args[0]=="--quit-installed")){
            Environment.ExitCode=RequestExit(args[0]=="--quit-installed");return;
        }
        AppDomain.CurrentDomain.UnhandledException+=(s,e)=>{
            var ex=e.ExceptionObject as Exception;if(ex!=null)LocalState.Failure(ex);
        };
        if(args.Length==2&&args[0]=="--test"){
            System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            var widget=new Roxy(true);var op=widget.Test(args[1]);Dispatcher.Run();GC.KeepAlive(op);return;
        }
        using(var singleton=new System.Threading.Mutex(false,@"Local\RoxyCodexMeter_v1")){
            try { if(!singleton.WaitOne(0)){
                System.Threading.EventWaitHandle signal;
                if(System.Threading.EventWaitHandle.TryOpenExisting(@"Local\CodexRoxyShow",out signal))
                    using(signal)signal.Set();
                return;
            } }
            catch(System.Threading.AbandonedMutexException) { /* The previous instance ended unexpectedly. */ }
            try{
                var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
                var widget=new Roxy();app.MainWindow=widget;
                app.Startup+=async delegate{widget.StartDesktop();await widget.Update();};
                app.SessionEnding+=delegate{widget.Quit();};
                app.Run();
            }finally{singleton.ReleaseMutex();}
        }
    }
}
