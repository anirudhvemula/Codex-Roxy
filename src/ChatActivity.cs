using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows.Automation;

// Inspect desktop composer controls and the live thread activity button. No edit values,
// chat text, window titles, screenshots, or keyboard events.
internal static class ChatActivity
{
    internal enum State { Unknown, Waiting, Working, Approval }

    static readonly Condition Edit=new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit);
    static readonly Condition VisibleButton=new AndCondition(
        new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
        new PropertyCondition(AutomationElement.IsOffscreenProperty,false));
    static Condition Named(params string[] names){
        return new AndCondition(VisibleButton,new OrCondition(names.Select(n=>(Condition)
            new PropertyCondition(AutomationElement.NameProperty,n,PropertyConditionFlags.IgnoreCase)).ToArray()));
    }
    static readonly Condition TaskLabel=Named("Thinking","Working","Generating","Answering",
        "Running command","Running commands","Writing code","Reading files","Editing files","Searching","Analyzing");
    static readonly Condition Approve=Named("Allow once","Approve once","Allow this time","Approve");
    static readonly Condition Reject=Named("Deny","Reject","Decline");
    internal static bool Marker(string cls){
        string tokens=" "+(cls??"")+" ";
        return tokens.Contains(" absolute ") && tokens.Contains(" inset-0 ") && tokens.Contains(" cursor-interaction ");
    }
    static bool LiveTask(AutomationElement window){
        foreach(AutomationElement b in window.FindAll(TreeScope.Descendants,TaskLabel)){
            try{
                if(!Marker(b.Current.ClassName))continue;
                var p=b;
                for(int i=0;i<4;i++){
                    p=TreeWalker.ControlViewWalker.GetParent(p);
                    if(p==null)break;
                    if((" "+p.Current.ClassName+" ").Contains(" thread-scroll-container "))return true;
                }
            }catch(ElementNotAvailableException){}catch(COMException){}
        }
        return false;
    }
    static bool NeedsApproval(AutomationElement window){
        foreach(AutomationElement accept in window.FindAll(TreeScope.Descendants,Approve)){
            try{
                var group=TreeWalker.ControlViewWalker.GetParent(accept);
                if(group!=null && group.Current.ControlType!=ControlType.Document &&
                   group.Current.ControlType!=ControlType.Window &&
                   group.FindFirst(TreeScope.Descendants,Reject)!=null)return true;
            }catch(ElementNotAvailableException){}catch(COMException){}
        }
        return false;
    }
    internal static State Classify(string label)
    {
        switch((label??"").Trim().ToLowerInvariant()){
            case "stop": case "stop generating": case "stop response": case "stop streaming":
            case "stop turn": case "interrupt": case "queue": case "queue message": case "steer":
                return State.Working;
            case "dictate": case "send": case "send message": case "send prompt":
            case "start voice mode": case "use voice mode":
                return State.Waiting;
            default:return State.Unknown;
        }
    }

    internal static State Inspect(AutomationElement window)
    {
        if(NeedsApproval(window))return State.Approval;
        var result=State.Unknown;
        foreach(AutomationElement edit in window.FindAll(TreeScope.Descendants,Edit)){
            try{
                if(edit.Current.IsOffscreen || !edit.Current.IsEnabled)continue;
                if(!(" "+edit.Current.ClassName+" ").Contains(" ProseMirror ") && edit.Current.AutomationId!="prompt-textarea")continue;
                var panel=edit;
                for(int depth=0;depth<3;depth++){
                    panel=TreeWalker.ControlViewWalker.GetParent(panel);
                    if(panel==null || panel.Current.ControlType==ControlType.Document ||
                       panel.Current.ControlType==ControlType.Window || (" "+panel.Current.ClassName+" ").Contains(" thread-scroll-container "))break;
                    var cache=new CacheRequest();
                    cache.Add(AutomationElement.NameProperty);
                    bool working=false,voice=false,ready=false;
                    using(cache.Activate()){
                        foreach(AutomationElement button in panel.FindAll(TreeScope.Descendants,VisibleButton)){
                            var label=button.Cached.Name??"";
                            var state=Classify(label);
                            working|=state==State.Working;ready|=state==State.Waiting;
                            voice|=label=="Stop dictation" || label=="Cancel dictation" || label=="End voice mode";
                        }
                    }
                    if(voice)break;
                    if(working)return State.Working;
                    if(ready){result=State.Waiting;break;}
                }
            }catch(ElementNotAvailableException){}catch(InvalidOperationException){}catch(COMException){}
        }
        if(result==State.Unknown && LiveTask(window))return State.Working;
        return result;
    }

    delegate bool Visitor(IntPtr handle,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visitor visitor,IntPtr data);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out int pid);
    internal static State Read(string name)
    {
        var ids=new HashSet<int>();
        foreach(var proc in Process.GetProcessesByName(name))using(proc)ids.Add(proc.Id);
        if(ids.Count==0)return State.Unknown;
        var handles=new List<IntPtr>();
        EnumWindows(delegate(IntPtr h,IntPtr ignored){
            int pid;GetWindowThreadProcessId(h,out pid);
            if(ids.Contains(pid) && IsWindowVisible(h))handles.Add(h);
            return true;
        },IntPtr.Zero);
        var result=State.Unknown;
        foreach(var h in handles){
            try{
                var window=AutomationElement.FromHandle(h);
                if(window==null)continue;
                var state=Inspect(window);
                if(state>result)result=state;
                if(state==State.Approval)break;
            }catch(ElementNotAvailableException){}catch(InvalidOperationException){}
             catch(COMException){}catch(System.ComponentModel.Win32Exception){}catch(ArgumentException){}
        }
        return result;
    }
    // Bound outstanding calls to one per app, even if a provider never returns.
    internal sealed class Probe {
        readonly Func<State> read;
        Task<State> pending;
        internal Probe(Func<State> work){read=work;}
        internal async Task<State> Sample(int timeout){
            if(pending!=null && !pending.IsCompleted)return State.Unknown;
            var current=pending=Task.Run(()=>{try{return read();}catch(Exception){return State.Unknown;}});
            if(await Task.WhenAny(current,Task.Delay(timeout))!=current)return State.Unknown;
            return await current;
        }
    }
}
