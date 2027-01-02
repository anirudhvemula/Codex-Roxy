using System;
using System.IO;
using System.Media;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

partial class Roxy
{
    SoundSettings sounds;
    long retrySettingsAt;
    void RecoverSettings(){
        if(!sounds.Locked || isolatedInstance || lifetime.ElapsedMilliseconds<retrySettingsAt)return;
        retrySettingsAt=lifetime.ElapsedMilliseconds+5000;
        var restored=SoundSettings.Load(SoundSettings.FileName);
        if(restored.Locked)return;
        sounds=restored;UpdateSoundControls();Notice("Settings restored");
        Alert(shortBucket,longBucket,DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    }
    readonly Forms.ToolStripMenuItem mute = new Forms.ToolStripMenuItem("Mute all sounds");
    readonly Forms.ToolStripMenuItem alertsOnly = new Forms.ToolStripMenuItem("Bark only");
    readonly Forms.ToolStripMenuItem toggle = new Forms.ToolStripMenuItem("Show Roxy");
    readonly DispatcherTimer ambience = new DispatcherTimer();
    readonly System.Windows.Controls.TextBlock soundButton = ActionIcon("\uE767","Mute all sounds");
    Forms.NotifyIcon tray;
    Forms.ContextMenuStrip menu;
    Stream iconData;
    Drawing.Icon icon;
    Drawing.Icon warning;
    readonly Forms.ToolStripMenuItem reading = new Forms.ToolStripMenuItem { Enabled=false };
    readonly Forms.ToolStripMenuItem moodLine = new Forms.ToolStripMenuItem { Enabled=false };
    readonly Forms.ToolStripMenuItem shortSummary = new Forms.ToolStripMenuItem();
    readonly Forms.ToolStripMenuItem weeklySummary = new Forms.ToolStripMenuItem();
    SoundPlayer player;
    Stream playing;
    DateTime priorityUntil;
    bool started;
    volatile bool quitting;
    string usage = "Checking Codex usage";
    readonly System.Threading.EventWaitHandle stopSignal,showSignal;

    void StartDesktop()
    {
        SetUpTray();
        Show();
    }

    void StopCue()
    {
        if (player!=null) { player.Stop(); player.Dispose(); player=null; }
        if (playing!=null) { playing.Dispose(); playing=null; }
    }
    void PlayCue(string cue)
    {
        if (tray==null || isolatedInstance || sounds.Locked || !sounds.Allows(cue) || (cue!="bark" && DateTime.UtcNow<priorityUntil)) return;
        try {
            StopCue();
            playing = Assembly.GetExecutingAssembly().GetManifestResourceStream(cue+".wav");
            player = new SoundPlayer(playing);
            player.Load(); player.Play();
            if(cue=="bark")priorityUntil=DateTime.UtcNow.AddSeconds(3);
        } catch(Exception) { StopCue(); Notice("Audio unavailable"); }
    }
    void UpdateSoundControls()
    {
        mute.Checked=sounds.Muted;
        alertsOnly.Checked=sounds.AlertsOnly;
        alertsOnly.Enabled=!sounds.Muted;
        soundButton.Text=sounds.Muted?"\uE74F":"\uE767";
        soundButton.Foreground=ColorOf(sounds.Muted?"FFC66F":"D2DFE6");
        soundButton.ToolTip=sounds.Muted?"Unmute Roxy":"Mute all sounds";
        RefreshTip();
    }
    void RefreshTip()
    {
        if(tray==null)return;
        string s="Roxy"+(sounds.Muted?" (muted)":"")+
            (error==null?"":last==default(DateTime)?" · "+error:" · stale")+" · "+usage;
        tray.Text=s.Substring(0,Math.Min(63,s.Length));
        if (menu.Visible) RefreshMenu();
    }
    void RefreshMenu()
    {
        reading.Text="Codex  ·  "+status.Text+(error==null?"":" · "+error);
        shortSummary.Available=five.Visibility==Visibility.Visible;
        weeklySummary.Available=week.Visibility==Visibility.Visible;
        moodLine.Text="Roxy  ·  "+MoodText;
        shortSummary.Text=five.Label+"    "+five.Summary;
        weeklySummary.Text=week.Label+"    "+week.Summary;
    }
    void SaveSound()
    {
        if(!isolatedInstance && !sounds.Save(SoundSettings.FileName))Notice("Settings not saved");
        UpdateSoundControls();
    }
    void ToggleMute()
    {
        if(sounds.Locked){Notice("Settings locked");return;}
        sounds.Muted=!sounds.Muted;
        if (sounds.Muted) StopCue();
        SaveSound();
    }
    void RefreshUsage(Bucket a,Bucket b,long now){
        var parts=new System.Collections.Generic.List<string>();
        bool high=false;
        foreach(var item in new[]{a,b}){
            if(item==null)continue;
            parts.Add(item.Label+" "+(item.Current(now)?item.Display.ToString("0.#")+"%":"—"));
            high|=item.Current(now)&&item.usedPercent>=90;
        }
        usage=parts.Count==0?"Usage unavailable":String.Join(" · ",parts)+" used";
        if(tray!=null)tray.Icon=high?warning:icon;
        RefreshTip();
    }
    void Alert(Bucket a,Bucket b,long now){
        if(quitting)return;
        RefreshUsage(a,b,now);
        if(tray==null || sounds.Locked)return;
        long? oldFive=sounds.FiveHourAlert,oldWeek=sounds.WeeklyAlert;
        bool first=a!=null && a.Current(now) && sounds.Observe(false,a.usedPercent,a.resetsAt,now);
        bool second=b!=null && b.Current(now) && sounds.Observe(true,b.usedPercent,b.resetsAt,now);
        if(oldFive!=sounds.FiveHourAlert || oldWeek!=sounds.WeeklyAlert)SaveSound();
        if(!first && !second)return;
        PlayCue("bark");
        if(!sounds.Muted && !isolatedInstance)
            tray.ShowBalloonTip(4500,"Roxy · 90% usage alert",
                (first&&second?"Both limits have":(first?a:b).Label+" limit has")+
                " reached 90% usage. Click for reset times.", Forms.ToolTipIcon.None);
    }
    void ShowWidget()
    {
        autoHidden=false;
        if (!IsVisible) Show();
        Activate();
    }
    void HideWidget()
    {
        autoHidden=false;EndRace(); Hide();
    }
    void ToggleWidget() { if(IsVisible) HideWidget(); else ShowWidget(); }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr icon);
    static Drawing.Icon WarningIcon(Drawing.Icon original)
    {
        using(var b=original.ToBitmap())
        using(var g=Drawing.Graphics.FromImage(b)) {
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillEllipse(Drawing.Brushes.White,17,17,15,15);
            g.FillEllipse(Drawing.Brushes.OrangeRed,19,19,11,11);
            IntPtr handle=b.GetHicon();
            try { using(var temp=Drawing.Icon.FromHandle(handle)) return (Drawing.Icon)temp.Clone(); }
            finally { DestroyIcon(handle); }
        }
    }
    void SetUpTray()
    {
        if(started)return;
        started=true;
        menu=new Forms.ContextMenuStrip();
        iconData=Assembly.GetExecutingAssembly().GetManifestResourceStream("roxy.ico");
        icon=new Drawing.Icon(iconData,32,32);
        warning=WarningIcon(icon);
        tray=new Forms.NotifyIcon { Icon=icon, ContextMenuStrip=menu };
        menu.Items.Add(moodLine);
        menu.Items.Add(reading);
        foreach (var line in new[]{shortSummary,weeklySummary}) {
            line.Click+=delegate{EndRace();ShowWidget();};
            menu.Items.Add(line);
        }
        menu.Items.Add(new Forms.ToolStripSeparator());
        toggle.Click+=delegate{ToggleWidget();};menu.Items.Add(toggle);
        var play=new Forms.ToolStripMenuItem("Take a break"){Name="TakeBreak"};
        play.DropDownItems.Add("Look at me",null,delegate{ShowWidget();TakeBreak(Activity.Watch);});
        play.DropDownItems.Add("Go for a walk",null,delegate{ShowWidget();TakeBreak(Activity.Walk);});
        play.DropDownItems.Add("Jump",null,delegate{ShowWidget();TakeBreak(Activity.Bounce);});
        play.DropDownItems.Add("Look around",null,delegate{ShowWidget();TakeBreak(Activity.Look);});
        play.DropDownItems.Add("Coffee break",null,delegate{ShowWidget();TakeBreak(Activity.Coffee);});
        play.DropDownItems.Add("Take a nap",null,delegate{ShowWidget();TakeBreak(Activity.Nap);});
        play.DropDownItems.Add("Ask for pets",null,delegate{ShowWidget();TakeBreak(Activity.Attention);});
        play.DropDownItems.Add("Tell a dog joke",null,delegate{ShowWidget();TellJoke();});
        menu.Items.Add(play);
        AddCompanionMenu();
        var fullscreen=new Forms.ToolStripMenuItem("Hide in full screen"){
            Checked=sounds.HideFullscreen, CheckOnClick=true};
        fullscreen.Click+=delegate{sounds.HideFullscreen=fullscreen.Checked;SaveSound();CheckPresentation();};
        menu.Items.Add(fullscreen);
        menu.Items.Add("Race Roxy",null,delegate{StartRace();});
        menu.Items.Add("Refresh usage",null,async delegate{await Update();});
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(mute); mute.Click+=delegate{ToggleMute();};
        menu.Items.Add(alertsOnly);
        alertsOnly.Click+=delegate{sounds.AlertsOnly=!sounds.AlertsOnly; StopCue();SaveSound();};
        var test=menu.Items.Add("Test bark",null,delegate{PlayCue("bark");});
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Quit Roxy",null,delegate{Quit();});
        menu.Opening+=delegate{
            RefreshMenu();
            toggle.Text=IsVisible?"Hide Roxy":"Show Roxy";
            play.Enabled=round==null && !exhausted;
            fullscreen.Checked=sounds.HideFullscreen;
            test.Enabled=!sounds.Muted && !sounds.Locked;
            foreach(string key in new[]{"PromptNudges","Jokes","Reminders"})menu.Items[key].Enabled=!sounds.Locked;
            mute.Enabled=fullscreen.Enabled=!sounds.Locked;
            alertsOnly.Enabled=!sounds.Locked && !sounds.Muted;
        };
        tray.MouseClick+=(s,e)=>{ if(e.Button==Forms.MouseButtons.Left)ToggleWidget(); };
        tray.BalloonTipClicked+=delegate{EndRace();ShowWidget();};
        UpdateSoundControls(); tray.Visible=true;
        if(sounds.Locked)Notice("Settings locked");
        else if(sounds.Recovered)Notice("Settings recovered");
        ambience.Tick+=delegate{
            if(IsVisible && round==null && !exhausted && activity!=Activity.Nap)
                PlayCue(activity!=Activity.Typing||random.Next(4)==0?"toy":"keys");
            ambience.Interval=TimeSpan.FromMinutes(random.Next(5,13));
        };
        ambience.Interval=TimeSpan.FromMinutes(random.Next(5,13));
        IsVisibleChanged+=delegate{
            if(IsVisible){
                ReturnHome();ScheduleInvitation();anim.Start();ambience.Start();CheckChat();
            }else {
                active.Clear();InvalidateChat();DismissMessage();anim.Stop();ambience.Stop();
                chat=ChatActivity.State.Unknown;
                ReturnHome();homeTime.Reset();
            }
        };
        ticker.Start();if(!isolatedInstance)refresh.Start();
    }
    void Quit()
    {
        if(quitting)return;
        quitting=true;
        DismissMessage();
        if(walk!=null)ReturnHome();
        ticker.Stop();refresh.Stop();anim.Stop();raceTimer.Stop();ambience.Stop();
        if (tray!=null) {tray.Visible=false; tray.Dispose(); tray=null; }
        if (menu!=null)menu.Dispose();
        if (icon!=null)icon.Dispose();
        if (warning!=null)warning.Dispose();
        if (iconData!=null)iconData.Dispose();
        StopCue();StopApi();stopSignal.Dispose();showSignal.Dispose();
        Application.Current.Shutdown();
    }
}
