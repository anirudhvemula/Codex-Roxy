using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Interop;

partial class Roxy
{
    // Exercise real UI Automation with synthetic controls. No access to personal chats.
    sealed class PromptBox:TextBox
    {
        protected override AutomationPeer OnCreateAutomationPeer(){return new PromptPeer(this);}
        sealed class PromptPeer:TextBoxAutomationPeer
        {
            internal PromptPeer(TextBox box):base(box){}
            protected override string GetClassNameCore(){return "ProseMirror";}
        }
    }
    sealed class ThreadArea:GroupBox
    {
        protected override AutomationPeer OnCreateAutomationPeer(){return new ThreadPeer(this);}
        sealed class ThreadPeer:GroupBoxAutomationPeer
        {
            internal ThreadPeer(GroupBox box):base(box){}
            protected override string GetClassNameCore(){return "panel thread-scroll-container peer/transcript";}
        }
    }
    sealed class TaskIndicator:Button
    {
        protected override AutomationPeer OnCreateAutomationPeer(){return new IndicatorPeer(this);}
        sealed class IndicatorPeer:ButtonAutomationPeer
        {
            internal IndicatorPeer(Button button):base(button){}
            protected override string GetClassNameCore(){return "absolute inset-0 cursor-interaction rounded-md bg-transparent focus-visible:ring-2";}
        }
    }
    async Task CheckComposer()
    {
        var w=new Window {ShowInTaskbar=false,ShowActivated=false,Title="Roxy status test",
            Width=235,Height=155,WindowStartupLocation=WindowStartupLocation.CenterScreen};
        var root=new StackPanel();
        var box=new GroupBox { Header="Composer" };
        var panel=new StackPanel();
        panel.Children.Add(new PromptBox());
        var action=new Button {Content="Send"};
        panel.Children.Add(new Button {Content="Dictate"});
        panel.Children.Add(action);
        box.Content=panel;
        root.Children.Add(new Button {Content="Stop"});
        root.Children.Add(box);
        w.Content=root;
        w.Show();
        try{
            IntPtr handle=new WindowInteropHelper(w).Handle;
            Func<ChatActivity.State> probe=()=>ChatActivity.Inspect(AutomationElement.FromHandle(handle));
            await Task.Delay(150);
            Require(await Task.Run(probe)==ChatActivity.State.Waiting,"Send is idle despite unrelated Stop button");
            action.Content="Cancel dictation";w.UpdateLayout();
            Require(await Task.Run(probe)!=ChatActivity.State.Working,"Dictation is not a work request");
            action.Content="Stop";
            w.UpdateLayout();
            Require(await Task.Run(probe)==ChatActivity.State.Working,"Composer Stop overrides Dictate");
            SetChat(await Task.Run(probe));
            Require(activity==Activity.Typing && dog.Source==laptop[0],"Working signal reaches laptop");
            action.Content="Queue";
            w.UpdateLayout();
            Require(await Task.Run(probe)==ChatActivity.State.Working,"Queued input while working");
            root.Children.Remove(box);
            w.UpdateLayout();
            Require(await Task.Run(probe)==ChatActivity.State.Unknown,"No composer is unconfirmed");
            var decisions=new GroupBox();
            var actions=new StackPanel();
            actions.Children.Add(new Button{Content="Allow once"});
            actions.Children.Add(new Button{Content="Deny"});
            decisions.Content=actions;root.Children.Add(decisions);w.UpdateLayout();
            Require(await Task.Run(probe)==ChatActivity.State.Approval,"Paired approval controls");
            root.Children.Remove(decisions);
            var indicator=new TaskIndicator {Content="Running command"};
            root.Children.Add(indicator);
            w.UpdateLayout();
            Require(await Task.Run(probe)==ChatActivity.State.Unknown,"Unrelated progress is ignored");
            root.Children.Remove(indicator);
            root.Children.Add(new ThreadArea {Content=indicator});
            w.UpdateLayout();
            Require(await Task.Run(probe)==ChatActivity.State.Working,"Running command with obscured composer");
            indicator.Content="Thinking";
            w.UpdateLayout();
            Require(await Task.Run(probe)==ChatActivity.State.Working,"Thinking with obscured composer");
            indicator.Content="Worked for 30s";
            w.UpdateLayout();
            Require(await Task.Run(probe)==ChatActivity.State.Unknown,"Completed task does not keep Roxy typing");
            root.Children.Clear();root.Children.Add(box);
            action.Content="Send";
            w.UpdateLayout();
            Require(await Task.Run(probe)==ChatActivity.State.Waiting,"Idle after the dialog closes");
            SetChat(await Task.Run(probe));
            for(int i=0;i<4;i++){
                await Task.Delay(1000);
                SetChat(await Task.Run(probe));
                Require(IsVisible && anim.IsEnabled && activity==Activity.Wait &&
                    MoodText=="Waiting for a prompt","Stable idle sample "+(i+1)+"/4");
            }
        }finally{w.Close();}
    }
    async Task CheckMoods()
    {
        sounds.DogJokes=false;sounds.PromptNudges=true;
        ShowWidget();
        await CheckComposer();
        SetChat(ChatActivity.State.Unknown);
        nextInvitation=quietUntil=0;ConsiderMessage();
        Require(activity==Activity.Wait && !bubble.IsOpen,"No typing or begging without a chat signal");
        SetChat(ChatActivity.State.Waiting);
        ConsiderMessage();
        Require(activity==Activity.Wait && !bubble.IsOpen,"Give the user time to read");
        nextInvitation=0;ConsiderMessage();
        Require(activity==Activity.Fetch && props.Source!=null && bubble.IsOpen,"Fetch a prompt");
        Greet();
        Require(activity==Activity.Happy,"Pet the prompt retriever");
        ReturnHome();DismissMessage();ConsiderMessage();
        Require(activity==Activity.Wait && !bubble.IsOpen,"No repeated prompt during cooldown");
        quietUntil=0;sounds.PromptNudges=false;ConsiderMessage();
        Require(activity==Activity.Wait && !bubble.IsOpen,"Optional prompt nudges");
        sounds.PromptNudges=true;
        SampleActivity(70000,65000);
        Require(!bubble.IsOpen && quietUntil==0,"No prompt nudges while away");
        SampleActivity(71000,0);
        Require(bubble.IsOpen && invitationOpen,"Nudge on return");
        SetChat(ChatActivity.State.Working);
        Require(activity==Activity.Typing && dog.Source==laptop[0] && !bubble.IsOpen && props.Source==null,
            "New prompt clears invitation and resumes typing");
        TakeBreak(Activity.Walk);SetChat(ChatActivity.State.Waiting);
        Require(walk==null && activity==Activity.Wait,"Finish work during a walk");
        SetChat(ChatActivity.State.Working);
        TakeBreak(Activity.Walk);
        var retiring=walk;
        int closes=0;
        retiring.Closing+=delegate{closes++;SetChat(ChatActivity.State.Waiting);};
        ReturnHome();
        Require(closes==1 && walk==null && !retiring.IsVisible && activity==Activity.Wait &&
            dog.Opacity==1 && anim.IsEnabled,"Idle during walk cleanup closes the layer once");
        TakeBreak(Activity.Coffee);
        for(int i=0;i<breaks[Activity.Coffee].Length;i++)Step();
        Require(activity==Activity.Wait,"After coffee the idle puppy keeps waiting");
        SetChat(ChatActivity.State.Working);
        var a=new Bucket{usedPercent=99,resetsAt=200};
        var b=new Bucket{usedPercent=70,resetsAt=500};
        SetLimits(a,b,100);
        Require(activity==Activity.Typing,"99 percent is still available");
        a.usedPercent=100;SetLimits(a,b,100);
        Require(activity==Activity.Sleep && dog.Source==sprites[5,0] && bubble.IsOpen,"Exhaustion starts with a sad look");
        for(int n=0;n<4;n++)Step();
        Require(props.Source!=null && dog.Source==sprites[0,3],"Tuck into blanket");
        SetChat(ChatActivity.State.Waiting);TakeBreak(Activity.Walk);Greet();Invite();
        Require(activity==Activity.Sleep && walk==null,"No nudges or walks during a limit nap");
        b.usedPercent=100;SetLimits(a,b,101);SetLimits(a,b,200);
        Require(activity==Activity.Sleep,"Wait for both limits to reset");
        HideWidget();ShowWidget();
        Require(activity==Activity.Sleep,"Sleep survives hide and reopen");
        SetChat(ChatActivity.State.Working);SetLimits(a,b,500);
        Require(activity==Activity.Sleep,"Expired readings cannot grant access");
        SetLimits(null,null,501,true);
        Require(activity==Activity.Typing && props.Source==null,"Server confirms recovery");
        SetChat(ChatActivity.State.Waiting);StartRace();
        SetLimits(null,new Bucket{usedPercent=100},600);
        Require(activity==Activity.Typing && round!=null,"A manual race remains playable");
        EndRace();Require(activity==Activity.Sleep,"Return from the race to a weekly limit nap");
        SetLimits(null,new Bucket{usedPercent=1},700,true);
        Require(activity==Activity.Wait,"Wake to idle when capacity returns");
    }
}
