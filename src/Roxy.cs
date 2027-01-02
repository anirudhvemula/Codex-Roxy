using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Input;
using System.Reflection;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

partial class Roxy : Window {
    class Bucket { public double? usedPercent {get;set;} public int windowDurationMins {get;set;} public long? resetsAt {get;set;} }
    class Limit { public Bucket primary {get;set;} public Bucket secondary {get;set;} }
    class Result { public Limit rateLimits {get;set;} public Dictionary<string,Limit> rateLimitsByLimitId {get;set;} }
    class Reply { public int? id {get;set;} public Result result {get;set;} }
    static string Dir {get{return AppDomain.CurrentDomain.BaseDirectory;}}
    static async Task<Reply> Read(Process p,int id) {
        var js=new JavaScriptSerializer();
        for(;;) {
            var line=p.StandardOutput.ReadLineAsync();
            if(await Task.WhenAny(line,Task.Delay(15000))!=line)throw new TimeoutException();
            var value=await line;
            if(value==null)throw new EndOfStreamException();
            var obj=js.Deserialize<Reply>(value);
            if(obj.id==id)return obj;
        }
    }
    Process api;
    int seq=1;
    void StopApi(){
        var proc=api;api=null;
        if(proc==null)return;
        try{proc.StandardInput.Close(); if(!proc.WaitForExit(800))proc.Kill();}catch{}
        proc.Dispose();
    }
    async Task<Limit> Query(){
        if(api==null||api.HasExited){
            StopApi();
            var start=new ProcessStartInfo(CodexLocator.Find(),"app-server --stdio"){UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true,WorkingDirectory=Dir};
            api=Process.Start(start);
            api.BeginErrorReadLine();
            api.StandardInput.AutoFlush=true;
            api.StandardInput.WriteLine(@"{""id"":1,""method"":""initialize"",""params"":{""clientInfo"":{""name"":""roxy_usage"",""title"":""Roxy Usage"",""version"":""1.6.0""}}}");
            await Read(api,1);
            api.StandardInput.WriteLine(@"{""method"":""initialized""}");
        }
        api.StandardInput.WriteLine("{\"id\":"+(++seq)+",\"method\":\"account/rateLimits/read\",\"params\":{}}");
        var data=(await Read(api,seq)).result;
        Limit v;
        if(data.rateLimitsByLimitId!=null && data.rateLimitsByLimitId.TryGetValue("codex",out v))return v;
        if(data.rateLimits==null)throw new InvalidDataException();
        return data.rateLimits;
    }
    static Brush ColorOf(string c){return (Brush)new BrushConverter().ConvertFromString("#"+c);}
    static TextBlock Text(string msg,double size,string color,bool bold=false){
        return new TextBlock {Text=msg,FontSize=size,Foreground=ColorOf(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
    }
    class Meter:StackPanel {
        TextBlock used,left,clock;
        long? deadline;
        long? requested;
        static string FormatTime(long? target,long now){
            if(!target.HasValue)return "Time unavailable";
            if(target.Value<=now)return "Reset due";
            var dt=TimeSpan.FromSeconds(target.Value-now);
            return (dt.Days>0?dt.Days+"d ":"")+dt.ToString(@"hh\:mm\:ss",CultureInfo.InvariantCulture);
        }
        public bool Tick(long now) {
            clock.Text=FormatTime(deadline,now);
            if(!deadline.HasValue||now<deadline.Value)return false;
            used.Text="— used";left.Text="— left";fill.Width=0;
            if(requested==deadline)return false;
            requested=deadline;
            return true;
        }
        public static void Check(){
            var m=new Meter("5-hour","5CE3CA");
            if(FormatTime(93605,0)!="1d 02:00:05"||FormatTime(3600,1)!="00:59:59"||
               FormatTime(0,1)!="Reset due"||FormatTime(null,1)!="Time unavailable")throw new Exception("Timer format");
            m.deadline=99;
            if(m.Tick(98)||!m.Tick(99)||m.Tick(100))throw new Exception("Reset refresh");
        }
        Border fill;
        string accent;
        public Meter(string name,string color){
            accent=color;
            var row=new DockPanel();
            var label=Text(name,12,"EDF4F7",true); label.Width=57;
            row.Children.Add(label);
            used=Text("— used",12,"B8CAD2");row.Children.Add(used);
            left=Text("— left",13,accent,true);left.TextAlignment=TextAlignment.Right;row.Children.Add(left);
            Children.Add(row);
            fill=new Border{CornerRadius=new CornerRadius(3),Background=ColorOf(accent),Width=0,HorizontalAlignment=HorizontalAlignment.Left};
            Children.Add(new Border{Width=220,Height=5,Background=ColorOf("384C58"),CornerRadius=new CornerRadius(3),Margin=new Thickness(0,4,0,3),Child=fill});
            var timerRow=new DockPanel{Margin=new Thickness(0,0,0,8)};
            timerRow.Children.Add(Text("Resets in",11.5,"B8CAD2"));
            clock=Text("—",12.5,accent,true);
            clock.TextAlignment=TextAlignment.Right;
            clock.FontFamily=new FontFamily("Consolas");
            timerRow.Children.Add(clock);
            Children.Add(timerRow);
        }
        public void Set(Bucket w){
            deadline=w==null?null:w.resetsAt;
            bool high=w!=null && w.usedPercent>=90;
            left.Foreground=fill.Background=ColorOf(high?"FF917F":accent);
            used.Foreground=ColorOf(high?"FF917F":"B8CAD2");
            if(deadline!=requested)requested=null;
            if(w==null||!w.usedPercent.HasValue){used.Text="— used";left.Text="— left";fill.Width=0;ToolTip="Usage unavailable";return;}
            var pct=Math.Min(100,Math.Max(0,w.usedPercent.Value));
            used.Text=pct.ToString("0.#")+"% used";left.Text=(100-pct).ToString("0.#")+"% left";
            fill.Width=220*(100-pct)/100;
            ToolTip=w.resetsAt.HasValue?"Resets "+DateTimeOffset.FromUnixTimeSeconds(w.resetsAt.Value).ToLocalTime().ToString("ddd, d MMM · h:mm tt"):"Reset time unavailable";
        }
        public string Summary { get { return used.Text+"   "+left.Text+"   "+clock.Text; } }
        public override string ToString(){return Summary+"   "+ToolTip;}
    }
    Meter five=new Meter("5-hour","5CE3CA"),week=new Meter("Weekly","FFC66F");
    TextBlock status=Text("Connecting…",11,"AFBEC7");
    bool busy;
    DateTime last;
    string error;
    async Task Update(){
        if(busy||quitting)return;
        busy=true;
        status.Text="Refreshing…";
        try {
            var lim=await Query();
            var windows=new[]{lim.primary,lim.secondary};
            var shortWindow=windows.FirstOrDefault(x=>x!=null&&x.windowDurationMins==300);
            var longWindow=windows.FirstOrDefault(x=>x!=null&&x.windowDurationMins==10080);
            five.Set(shortWindow);week.Set(longWindow);
            SetLimits(shortWindow,longWindow,DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            TickBoth();last=DateTime.Now;error=null;status.Text="Updated "+last.ToString("h:mm tt");
            Alert(shortWindow,longWindow);
        } catch(Exception ex) {
            StopApi();error=ex.GetType().Name;
            status.Text=last==default(DateTime)?"Offline · retrying":"Stale · "+last.ToString("h:mm tt");
            usage=status.Text;RefreshTip();
        } finally {busy=false;}
    }
    bool TickBoth(){
        var now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        bool due=five.Tick(now) | week.Tick(now);
        if(menu!=null && menu.Visible)RefreshMenu();
        return due;
    }
    DispatcherTimer ticker=new DispatcherTimer();
    Image dog=new Image{Width=112,Height=118};
    DispatcherTimer anim=new DispatcherTimer(),refresh=new DispatcherTimer();
    static TextBlock ActionIcon(string caption,string hint){
        var t=Text(caption,16,"D2DFE6");t.Cursor=Cursors.Hand;t.ToolTip=hint;t.Padding=new Thickness(5,0,3,2);
        t.MouseEnter+=delegate{t.Foreground=Brushes.White;};t.MouseLeave+=delegate{t.Foreground=ColorOf("D2DFE6");};return t;
    }
    Roxy(bool isolated=false){
        isolatedInstance=isolated;
        stopSignal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,
            isolated?null:@"Local\CodexRoxyQuit");
        showSignal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,
            isolated?null:@"Local\CodexRoxyShow");
        Title="Roxy · Codex usage";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;Topmost=true;SizeToContent=SizeToContent.WidthAndHeight;FontFamily=new FontFamily("Segoe UI");
        ShowInTaskbar=false; ShowActivated=false;
        LoadAnimations();
        var root=new StackPanel{Orientation=Orientation.Horizontal};
        var pet=new StackPanel { VerticalAlignment=VerticalAlignment.Center };
        dog.MouseEnter+=delegate{Greet();};
        var stage=new Grid {Width=112,Height=118};
        stage.Children.Add(dog);stage.Children.Add(props);
        pet.Children.Add(stage);root.Children.Add(pet);
        var card=new StackPanel{Width=220,Height=132};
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
        var placement=new WindowPlacement(this);
        MouseLeftButtonDown+=(s,e)=>{
            if(e.ButtonState!=MouseButtonState.Pressed)return;
            if(activity==Activity.Walk)ReturnHome();
            DragMove();
            placement.Remember();
        };
        KeyDown+=(s,e)=>{if(e.Key==Key.Escape){if(round!=null)EndRace();else HideWidget();e.Handled=true;}};
        ticker.Interval=TimeSpan.FromSeconds(1);
        ticker.Tick+=async(s,e)=>{
            if(stopSignal.WaitOne(0)){Quit();return;}
            if(showSignal.WaitOne(0))ShowWidget();
            CheckChat();
            CheckIn();
            if(TickBoth()&&!busy)await Update();
        };
        anim.Tick+=delegate{Step();};refresh.Interval=TimeSpan.FromSeconds(60);refresh.Tick+=async(s,e)=>await Update();
        LocationChanged+=delegate{DismissMessage();if(activity==Activity.Walk)ReturnHome();};
        Loaded+=delegate{placement.Restore();};
        Closing+=(s,e)=>{if(!quitting){e.Cancel=true;HideWidget();}};
        Closed+=delegate{placement.Dispose();};
    }
    async Task Test(string path){
        try{
            await Update();if(error!=null)throw new Exception(error);
            await Update();if(error!=null)throw new Exception(error);
            Meter.Check();
            WindowPlacement.Check();
            SoundSettings.Check();TypingRound.Check();
            UpdateSoundControls();
            var before=five+"\n"+week;
            await Task.Delay(1500);
            TickBoth();
            File.WriteAllText(path,before+"\n"+five+"\n"+week);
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
        if(args.Length==1&&args[0]=="--quit"){
            System.Threading.EventWaitHandle signal;
            if(System.Threading.EventWaitHandle.TryOpenExisting(@"Local\CodexRoxyQuit",out signal))
                using(signal)signal.Set();
            return;
        }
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
