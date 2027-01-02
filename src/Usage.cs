using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows;

partial class Roxy {
    class Bucket {
        public double? usedPercent {get;set;}
        public int? windowDurationMins {get;set;}
        public long? resetsAt {get;set;}
        public bool Current(long now){
            return usedPercent.HasValue && !double.IsNaN(usedPercent.Value) && !double.IsInfinity(usedPercent.Value)
                && usedPercent>=0 && (!resetsAt.HasValue || resetsAt>now);
        }
        public bool Long {get{return windowDurationMins>=1440;}}
        public string Label {
            get {
                int n=windowDurationMins??0;
                if(n<=0)return "Usage";
                if(Math.Abs(n-300)<=15)return "5-hour";
                if(Math.Abs(n-10080)<=504)return "Weekly";
                if(n>=40320 && n<=44640)return "Monthly";
                if(n%1440==0)return n/1440+" days";
                if(n%60==0)return n/60+" hr";
                return n+" min";
            }
        }
        public double Display {get{return Math.Floor(Math.Min(100,usedPercent.Value)*10)/10;}}
    }
    class Credits {public bool hasCredits {get;set;} public bool unlimited {get;set;}}
    class Limit {
        public Bucket primary {get;set;}
        public Bucket secondary {get;set;}
        public Credits credits {get;set;}
        public bool? spendControlReached {get;set;}
        public string rateLimitReachedType {get;set;}
        public void Windows(out Bucket first,out Bucket second){
            first=primary;second=secondary;
            if((first==null && second!=null && !second.Long) || (first!=null && first.Long && second==null)
                || (first!=null && second!=null && first.windowDurationMins>second.windowDurationMins)){
                var tmp=first;first=second;second=tmp;
            }
        }
    }
    class ResetCredits {public long availableCount {get;set;}}
    class Result {
        public ResetCredits rateLimitResetCredits {get;set;}
        public bool? ordinaryUsageAllowed {get;set;}
        public Limit rateLimits {get;set;}
        public Dictionary<string,Limit> rateLimitsByLimitId {get;set;}
        public Limit Selected {
            get{
                Limit item;
                if(rateLimitsByLimitId!=null && rateLimitsByLimitId.TryGetValue("codex",out item) && item!=null)return item;
                if(rateLimits==null)throw new InvalidDataException();
                return rateLimits;
            }
        }
    }
    class Failure {public int code {get;set;} public string message {get;set;}}
    class Reply {public int? id {get;set;} public Result result {get;set;} public Failure error {get;set;}}
    static async Task<Reply> Read(TextReader input,int id,int timeout=15000){
        var js=new JavaScriptSerializer();
        using(var cancel=new CancellationTokenSource()){
            var expiry=Task.Delay(timeout,cancel.Token);
            try {
                for(;;){
                    var line=input.ReadLineAsync();
                    if(expiry.IsCompleted || await Task.WhenAny(line,expiry)!=line)throw new TimeoutException();
                    var value=await line;
                    if(value==null)throw new EndOfStreamException();
                    if(String.IsNullOrWhiteSpace(value))continue;
                    Reply obj;
                    try{obj=js.Deserialize<Reply>(value);}
                    catch(Exception ex){throw new InvalidDataException("Invalid Codex response",ex);}
                    if(obj==null || obj.id!=id)continue;
                    if(obj.error!=null){
                        string msg=(obj.error.message??"").ToLowerInvariant();
                        if(obj.error.code==401 || msg.Contains("sign in") || msg.Contains("login") ||
                           msg.Contains("auth") || msg.Contains("log in"))throw new UnauthorizedAccessException();
                        throw new InvalidDataException("Codex RPC "+obj.error.code);
                    }
                    if(obj.result==null)throw new InvalidDataException();
                    return obj;
                }
            }finally{cancel.Cancel();}
        }
    }
    static string Dir {get{return AppDomain.CurrentDomain.BaseDirectory;}}
    Process api;
    int seq=1;
    readonly object apiLock=new object();
    static void ReleaseApi(Process proc){
        if(proc==null)return;
        try{proc.StandardInput.Close();if(!proc.WaitForExit(800))proc.Kill();}
        catch(InvalidOperationException){}catch(IOException){}catch(System.ComponentModel.Win32Exception){}
        finally{proc.Dispose();}
    }
    void StopApi(){
        Process proc;
        lock(apiLock){proc=api;api=null;}
        if(proc!=null)Task.Run(()=>ReleaseApi(proc));
    }
    // Only one refresh is active. Process startup, pipe I/O and teardown stay off the dispatcher.
    async Task<Result> Query(){
        Process p;
        lock(apiLock){p=api;}
        if(p==null || p.HasExited){
            StopApi();
            var start=new ProcessStartInfo(CodexLocator.Find(),"app-server --stdio"){
                UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,
                RedirectStandardError=true,CreateNoWindow=true,WorkingDirectory=Dir};
            p=Process.Start(start);
            bool abort;
            lock(apiLock){abort=quitting;if(!abort)api=p;}
            if(abort){ReleaseApi(p);throw new OperationCanceledException();}
            p.BeginErrorReadLine();
            p.StandardInput.AutoFlush=true;
            p.StandardInput.WriteLine("{\"id\":1,\"method\":\"initialize\",\"params\":{\"clientInfo\":{\"name\":\"roxy_usage\",\"title\":\"Roxy Usage\",\"version\":\""+BuildVersion.Value+"\"}}}");
            await Read(p.StandardOutput,1);
            p.StandardInput.WriteLine("{\"method\":\"initialized\"}");
        }
        p.StandardInput.WriteLine("{\"id\":"+(++seq)+",\"method\":\"account/rateLimits/read\",\"params\":{}}");
        return (await Read(p.StandardOutput,seq)).result;
    }
    static string Reason(Exception ex){
        if(ex is FileNotFoundException)return "Install Codex";
        if(ex is UnauthorizedAccessException)return "Sign in to Codex";
        if(ex is TimeoutException)return "Timed out";
        if(ex is InvalidDataException)return "Invalid reply";
        if(ex is EndOfStreamException)return "Disconnected";
        return "Offline";
    }
    Bucket shortBucket,longBucket;
    bool pending;
    readonly System.Windows.Controls.TextBlock info=Text("",11.5,"B8CAD2");
    readonly System.Windows.Controls.TextBlock companionStatus=Text("",11.5,"5CE3CA",true);
    long noticeUntil;
    string currentStatus="Connecting…";
    void Notice(string message){
        status.Text=message;noticeUntil=lifetime.ElapsedMilliseconds+8000;
        status.ToolTip=message;
    }
    void SetStatus(string message){
        currentStatus=message;
        if(lifetime.ElapsedMilliseconds>=noticeUntil){status.Text=message;status.ToolTip=message;}
    }
    void Apply(Result response,long now){
        var lim=response.Selected;
        lim.Windows(out shortBucket,out longBucket);
        five.Set(shortBucket,now);week.Set(longBucket,now);
        bool missing=shortBucket==null || longBucket==null;
        info.Visibility=companionStatus.Visibility=missing?Visibility.Visible:Visibility.Collapsed;
        companionStatus.Text=MoodText;
        info.Text=shortBucket==null && longBucket==null?"No usage windows reported":
            lim.credits!=null && lim.credits.unlimited?"Unlimited credits":
            lim.credits!=null && lim.credits.hasCredits?"Credits available":"";
        if(missing && (shortBucket!=null || longBucket!=null) && response.rateLimitResetCredits!=null)
            info.Text="Available resets · "+response.rateLimitResetCredits.availableCount;
        SetLimits(shortBucket,longBucket,now,response.ordinaryUsageAllowed,lim);
        Alert(shortBucket,longBucket,now);
        TickBoth(now);
    }
    async Task Update(){
        if(quitting)return;
        if(busy){pending=true;return;}
        busy=true;
        try{
            do{
                pending=false;SetStatus("Refreshing…");
                try{
                    var result=await Task.Run(()=>Query());
                    if(quitting)return;
                    error=null;
                    Apply(result,DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                    last=DateTime.Now;SetStatus("Updated "+last.ToString("h:mm tt"));
                }catch(Exception ex){
                    StopApi();
                    if(quitting)return;
                    error=Reason(ex);
                    SetStatus(last==default(DateTime)?error:"Stale · "+last.ToString("h:mm tt"));
                    info.Text=error+" · retrying";info.Visibility=Visibility.Visible;
                    if(last==default(DateTime)){five.Visibility=week.Visibility=Visibility.Collapsed;usage="Usage unavailable";}
                    RefreshTip();
                }
            }while(pending && !quitting);
        }finally{busy=false;}
    }
    bool TickBoth(){return TickBoth(DateTimeOffset.UtcNow.ToUnixTimeSeconds());}
    bool TickBoth(long now){
        if(noticeUntil!=0 && lifetime.ElapsedMilliseconds>=noticeUntil){noticeUntil=0;SetStatus(currentStatus);}
        bool due=five.Tick(now) | week.Tick(now);
        if(due){
            if(busy)pending=true;
            RefreshUsage(shortBucket,longBucket,now);
        }
        if(menu!=null && menu.Visible)RefreshMenu();
        return due;
    }
}
