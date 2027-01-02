using System;
using System.Diagnostics;
using System.Threading.Tasks;

partial class Roxy
{
    // Only an explicit race can borrow the laptop when ChatGPT isn't working.
    ChatActivity.State chat;
    bool exhausted, isolatedInstance, checkingChat, invitationOpen;
    readonly Stopwatch lifetime=Stopwatch.StartNew();
    long nextInvitation, quietUntil;
    int lastLine=-1;
    static readonly string[] invitations={
        "I know fetch. You know prompts. Team up?",
        "Throw me a prompt! I promise to bring most of it back.",
        "I’ve been sitting like a good boy. Can we build something now?",
        "One tiny prompt? I even brought my own cursor.",
        "You say “fetch.” I hear “git fetch.” What’s next?",
        "My paws are free. Got a bug I can sniff out?",
        "Is that a new idea in your head, or did I hear the treat bag?"
    };
    Activity Home {
        get {
            if(round!=null)return Activity.Typing;
            if(exhausted)return Activity.Sleep;
            return chat==ChatActivity.State.Working ? Activity.Typing : Activity.Wait;
        }
    }
    string MoodText {
        get {
            if(round!=null)return "Racing you";
            if(exhausted)return "Napping until reset";
            if(chat==ChatActivity.State.Approval)return "Needs your approval";
            if(chat==ChatActivity.State.Working)return "ChatGPT is working";
            if(chat==ChatActivity.State.Waiting)return "Waiting for a prompt";
            return "Standing by";
        }
    }
    void DescribeMood()
    {
        companionStatus.Text=MoodText;
        dog.ToolTip="Roxy · "+MoodText+" · Drag to move";
        System.Windows.Automation.AutomationProperties.SetName(dog,"Roxy · "+MoodText);
    }
    readonly ChatActivity.Probe desktop=new ChatActivity.Probe(()=>ChatActivity.Read("ChatGPT"));
    readonly ChatActivity.Probe codex=new ChatActivity.Probe(()=>ChatActivity.Read("Codex"));
    int epoch,misses;
    void InvalidateChat(){epoch++;misses=0;checkingChat=false;}
    void AcceptReading(int version,ChatActivity.State state){
        if(version!=epoch || quitting || !IsVisible || exhausted)return;
        if(state==ChatActivity.State.Unknown && ++misses<3)return;
        misses=0;SetChat(state);
    }
    async void CheckChat()
    {
        if(isolatedInstance || quitting || !IsVisible || exhausted || checkingChat)return;
        checkingChat=true;
        int version=epoch;
        try{
            var both=await Task.WhenAll(desktop.Sample(1400),codex.Sample(1400));
            AcceptReading(version,both[0]>both[1]?both[0]:both[1]);
        }finally{if(epoch==version)checkingChat=false;}
    }
    void SetChat(ChatActivity.State value)
    {
        if(chat==value)return;
        var before=Home;
        bool leavingApproval=chat==ChatActivity.State.Approval;
        chat=value;
        if(exhausted || round!=null)return;
        if(value==ChatActivity.State.Waiting)ScheduleInvitation();
        if(invitationOpen || leavingApproval && words.Text=="ChatGPT needs your approval.")DismissMessage();
        if(value==ChatActivity.State.Approval && !bubble.IsOpen)Say("ChatGPT needs your approval.",10);
        if(bubble.IsOpen && (activity==Activity.Coffee || activity==Activity.Tilt)){DescribeMood();return;}
        if(before!=Home || activity==Activity.Fetch){
            ReturnHome();
        }else DescribeMood();
    }
    static bool Spent(Bucket bucket,long now){
        return bucket!=null && bucket.Current(now) && bucket.usedPercent>=100;
    }
    void SetLimits(Bucket fiveHours,Bucket weekly,long now,bool? allowed=null,Limit snapshot=null)
    {
        bool shortCap=Spent(fiveHours,now),longCap=Spent(weekly,now);
        bool blocked=snapshot!=null && (snapshot.spendControlReached==true ||
            !String.IsNullOrEmpty(snapshot.rateLimitReachedType));
        bool credits=snapshot!=null && snapshot.credits!=null &&
            (snapshot.credits.hasCredits || snapshot.credits.unlimited);
        // Missing permission data cannot establish recovery. Never wake from the clock alone.
        bool asleep=blocked || (!credits && (allowed.HasValue ? !allowed.Value : exhausted || shortCap || longCap));
        if(exhausted==asleep)return;
        exhausted=asleep;
        InvalidateChat();
        if(round!=null)return;
        DismissMessage();
        ReturnHome();
        if(asleep){
            Say("Usage paused. I’ll guard the countdown with my eyes closed.",9);
        }else {ScheduleInvitation();CheckChat();}
    }
    void ScheduleInvitation()
    {
        nextInvitation=lifetime.ElapsedMilliseconds+12000;
    }
    void Invite()
    {
        if(!IsVisible || quitting || round!=null || exhausted ||
           chat!=ChatActivity.State.Waiting || !sounds.PromptNudges)return;
        int index;
        do{index=random.Next(invitations.Length);}while(index==lastLine);
        lastLine=index;
        quietUntil=lifetime.ElapsedMilliseconds+random.Next(180,301)*1000;
        TakeBreak(Activity.Fetch);
        Say(invitations[index],8);
        invitationOpen=true;
    }
}
