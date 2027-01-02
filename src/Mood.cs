using System;
using System.Diagnostics;
using System.Threading.Tasks;

partial class Roxy
{
    // Only an explicit race can borrow the laptop when ChatGPT isn't working.
    ChatActivity.State chat;
    bool exhausted, isolatedInstance, checkingChat, firstInvitation, invitationOpen;
    readonly Stopwatch lifetime=Stopwatch.StartNew();
    long nextProbe, lastReading, nextInvitation, quietUntil;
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
            if(chat==ChatActivity.State.Working)return "ChatGPT is working";
            if(chat==ChatActivity.State.Waiting)return "Waiting for a prompt";
            return "Standing by";
        }
    }
    void DescribeMood()
    {
        dog.ToolTip="Roxy · "+MoodText+" · Drag to move";
        System.Windows.Automation.AutomationProperties.SetName(dog,"Roxy · "+MoodText);
    }
    // Probe on a worker thread. Never queue extra probes behind a stalled UI provider.
    async void CheckChat()
    {
        if(isolatedInstance || quitting || !IsVisible || exhausted)return;
        long now=lifetime.ElapsedMilliseconds;
        if(chat!=ChatActivity.State.Unknown && now-lastReading>10000)
            SetChat(ChatActivity.State.Unknown);
        if(checkingChat || now<nextProbe)return;
        checkingChat=true;
        nextProbe=now+2000;
        ChatActivity.State found;
        try {found=await Task.Run(()=>ChatActivity.Read());}
        catch(Exception){found=ChatActivity.State.Unknown;}
        finally{checkingChat=false;}
        if(quitting || !IsVisible || exhausted || lifetime.ElapsedMilliseconds-now>8000)return;
        // Give a remounting composer a second chance during navigation.
        if(found==ChatActivity.State.Unknown && lifetime.ElapsedMilliseconds-lastReading<4000)return;
        lastReading=lifetime.ElapsedMilliseconds;
        SetChat(found);
    }
    void SetChat(ChatActivity.State value)
    {
        if(chat==value)return;
        var before=Home;
        chat=value;
        if(exhausted || round!=null)return;
        if(value==ChatActivity.State.Waiting)ScheduleInvitation();
        if(before!=Home || activity==Activity.Fetch || invitationOpen){
            DismissMessage();
            ReturnHome();
        }else DescribeMood();
    }
    static bool Spent(Bucket bucket,long now)
    {
        return bucket!=null && bucket.usedPercent>=100 &&
               (!bucket.resetsAt.HasValue || bucket.resetsAt>now);
    }
    void SetLimits(Bucket fiveHours,Bucket weekly,long now)
    {
        bool shortCap=Spent(fiveHours,now), longCap=Spent(weekly,now);
        bool asleep=shortCap || longCap;
        if(exhausted==asleep)return;
        exhausted=asleep;
        if(round!=null)return;
        DismissMessage();
        ReturnHome();
        if(asleep){
            string which=shortCap && longCap?"Both limits reached":shortCap?"5-hour limit reached":"Weekly limit reached";
            Say(which+". I’ll guard the countdown with my eyes closed.",9);
        }else {ScheduleInvitation();CheckChat();}
    }
    void ScheduleInvitation()
    {
        firstInvitation=true;
        nextInvitation=lifetime.ElapsedMilliseconds+12000;
    }
    void Invite()
    {
        if(!IsVisible || quitting || round!=null || exhausted ||
           chat!=ChatActivity.State.Waiting || !sounds.PromptNudges)return;
        int index;
        do{index=random.Next(invitations.Length);}while(index==lastLine);
        lastLine=index;
        firstInvitation=false;
        quietUntil=lifetime.ElapsedMilliseconds+random.Next(180,301)*1000;
        TakeBreak(Activity.Fetch);
        Say(invitations[index],8);
        invitationOpen=true;
    }
}
