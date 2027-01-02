using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

partial class Roxy {
    sealed class Notifications:TextReader {
        public override async Task<string> ReadLineAsync(){await Task.Delay(5);return "{}";}
    }
    static async Task ExpectFailure<T>(string json) where T:Exception {
        try{await Read(new StringReader(json),2,300);}
        catch(T){Require(true,typeof(T).Name+" for invalid reply");return;}
        throw new Exception("Expected "+typeof(T).Name);
    }
    static void CheckPreferences(){
        var dir=Path.Combine(Path.GetTempPath(),"roxy-"+Guid.NewGuid());
        Directory.CreateDirectory(dir);
        var path=Path.Combine(dir,"sound.json");
        try{
            var preferences=new SoundSettings {Muted=true,BreakMinutes=90};
            Require(preferences.Save(path) && preferences.Save(path),"Atomic preference save");
            using(var file=File.Open(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
                var locked=SoundSettings.Load(path);
                Require(locked.Locked && !locked.Save(path),"Locked file is never overwritten");
            }
            File.WriteAllText(path,"{broken");
            var restored=SoundSettings.Load(path);
            Require(restored.Recovered && restored.Muted && restored.BreakMinutes==90 &&
                restored.Save(path) && Directory.GetFiles(dir,"*.damaged").Length==1,"Recover from backup and preserve damaged file");
            File.WriteAllText(path,"{\"BreakMinutes\":-8}");
            Require(SoundSettings.Load(path).BreakMinutes==50,"Validate break interval");
        }finally{foreach(string file in Directory.GetFiles(dir))File.Delete(file);Directory.Delete(dir);}
    }
    async Task CheckReview(){
        Require(isolatedInstance && !refresh.IsEnabled,"No live polling in offline tests");
        CheckPreferences();
        Require(Reason(new FileNotFoundException())=="Install Codex" && Reason(new TimeoutException())=="Timed out"
            && Reason(new UnauthorizedAccessException())=="Sign in to Codex","Distinct connectivity messages");
        var s=new SoundSettings();
        Require(s.Observe(false,92,500,1) && !s.Observe(false,89,500,2) &&
            !s.Observe(false,93,500,3) && !s.Observe(false,2,500,4) &&
            s.Observe(false,99,500,5),"Early reset re-arms without threshold chatter");
        await ExpectFailure<InvalidDataException>("not-json");
        await ExpectFailure<InvalidDataException>("{\"id\":2,\"error\":{\"code\":-1}}");
        await ExpectFailure<UnauthorizedAccessException>("{\"id\":2,\"error\":{\"code\":401}}");
        await ExpectFailure<EndOfStreamException>("\nnull\n");
        bool timed=false;
        try{await Read(new Notifications(),2,60);}catch(TimeoutException){timed=true;}
        Require(timed,"Notifications cannot extend the total deadline");
        var reply=await Read(new StringReader("\nnull\n{}\n{\"id\":2,\"result\":{\"ordinaryUsageAllowed\":true,\"rateLimits\":{\"primary\":{\"windowDurationMins\":null,\"usedPercent\":14}}}}"),2);
        Apply(reply.result,100);
        Require(five.Label=="Usage" && five.Summary.Contains("14% used") && week.Visibility==Visibility.Collapsed,
            "Null duration, single-window account");
        var a=new Bucket{usedPercent=89.96,windowDurationMins=299,resetsAt=150};
        var b=new Bucket{usedPercent=99.96,windowDurationMins=43200,resetsAt=200};
        var lim=new Limit{primary=b,secondary=a};
        var response=new Result{rateLimits=lim,ordinaryUsageAllowed=true};
        Apply(response,100);
        Require(five.Label=="5-hour" && week.Label=="Monthly" && five.Summary.Contains(89.9.ToString("0.#")+"%") &&
            week.Summary.Contains(99.9.ToString("0.#")+"%") && tray.Icon==warning,"Flexible windows and honest thresholds");
        busy=true;TickBoth(200);busy=false;
        Require(pending && tray.Icon==icon && !usage.Contains("%") && !week.Summary.Contains("%"),"Expiration clears tray and queues busy refresh");
        pending=false;Apply(response,201);
        Require(tray.Icon==icon && !pending,"Expired server sample causes no refresh loop");
        a.usedPercent=double.NaN;b.usedPercent=double.PositiveInfinity;
        Apply(response,101);
        Require(!five.Summary.Contains("%") && !week.Summary.Contains("%"),"Nonfinite usage is unavailable");
        a.usedPercent=100;b.usedPercent=5;
        Apply(response,101);
        Require(!exhausted,"Explicit access beats 100 percent");
        response.ordinaryUsageAllowed=false;lim.credits=new Credits{hasCredits=true};
        Apply(response,102);
        Require(!exhausted,"Available credits allow continued work");
        lim.spendControlReached=true;Apply(response,103);
        Require(exhausted,"Server block overrides credits");
        DismissMessage();active.Work=3000000;sounds.BreakMinutes=50;
        ConsiderMessage();
        Require(bubble.IsOpen && activity==Activity.Sleep,"Break reminders continue during a cap");
        DismissMessage();SetLimits(null,null,250,true);
        Require(!ChatActivity.Marker(null) && ChatActivity.Classify(null)==ChatActivity.State.Unknown,"Null control properties");
        SetChat(ChatActivity.State.Working);
        int old=epoch;InvalidateChat();AcceptReading(old,ChatActivity.State.Waiting);
        AcceptReading(epoch,ChatActivity.State.Unknown);AcceptReading(epoch,ChatActivity.State.Unknown);
        Require(chat==ChatActivity.State.Working,"Ignore stale and transient samples");
        AcceptReading(epoch,ChatActivity.State.Unknown);
        Require(chat==ChatActivity.State.Unknown,"Three misses enter standby");
        var gate=new ManualResetEventSlim();
        int calls=0;
        var slow=new ChatActivity.Probe(()=>{Interlocked.Increment(ref calls);gate.Wait(2000);return ChatActivity.State.Waiting;});
        var healthy=new ChatActivity.Probe(()=>ChatActivity.State.Working);
        try{
            var values=await Task.WhenAll(slow.Sample(100),healthy.Sample(500));
            Require(values[0]==ChatActivity.State.Unknown && values[1]==ChatActivity.State.Working &&
                await slow.Sample(50)==ChatActivity.State.Unknown && calls==1,"One stalled provider cannot stall or flood both probes");
        }finally{gate.Set();}
        Require(AcceptSpace(ModifierKeys.None) && !AcceptSpace(ModifierKeys.Control) && !AcceptSpace(ModifierKeys.Alt),"Modified space remains available");
        Require(Object.ReferenceEquals(DrawProps(Activity.Nap,0),DrawProps(Activity.Nap,24)),"Frozen nap frames reused");
        StartRace();stopwatch.Start();PauseRace();
        Require(!stopwatch.IsRunning && !raceTimer.IsEnabled,"Race pauses when focus leaves");
        ResumeRace();round.Tick(60000);RenderRace(true);returnAt=0;
        await WaitUntil(()=>round==null);
        Require(normal.IsVisible,"End screen returns to meters");
    }
}
