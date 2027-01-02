using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Automation;

// Inspect only controls in the desktop composer. Do not request edit values,
// chat text, window titles, screenshots, or keyboard events.
internal static class ChatActivity
{
    internal enum State { Unknown, Waiting, Working }

    static readonly Condition Prompt=new AndCondition(
        new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit),
        new PropertyCondition(AutomationElement.ClassNameProperty,"ProseMirror"));
    static readonly Condition Button=new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button);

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
        var result=State.Unknown;
        foreach(AutomationElement edit in window.FindAll(TreeScope.Descendants,Prompt)){
            var panel=TreeWalker.ControlViewWalker.GetParent(edit);
            if(panel==null || panel.Current.ControlType==ControlType.Document ||
                panel.Current.ControlType==ControlType.Window) continue;
            foreach(AutomationElement button in panel.FindAll(TreeScope.Descendants,Button)){
                State state=Classify(button.Current.Name);
                if(state==State.Working)return state;
                if(state==State.Waiting && !edit.Current.IsOffscreen && edit.Current.IsEnabled)
                    result=state;
            }
        }
        return result;
    }

    internal static State Read()
    {
        var result=State.Unknown;
        foreach(string app in new[]{"ChatGPT","Codex"}){
            var processes=Process.GetProcessesByName(app);
            try{
                foreach(var process in processes){
                    try{
                        IntPtr handle=process.MainWindowHandle;
                        if(handle==IntPtr.Zero)continue;
                        var window=AutomationElement.FromHandle(handle);
                        if(window==null)continue;
                        var state=Inspect(window);
                        if(state==State.Working)return state;
                        if(state==State.Waiting)result=state;
                    }catch(ElementNotAvailableException){}
                     catch(InvalidOperationException){}
                     catch(COMException){}
                     catch(System.ComponentModel.Win32Exception){}
                }
            }finally{foreach(var process in processes)process.Dispose();}
        }
        return result;
    }
}
