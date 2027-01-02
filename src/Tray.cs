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
    readonly SoundSettings sounds = SoundSettings.Load(SoundSettings.FileName);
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
    bool started, quitting;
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
        if (tray==null || !sounds.Allows(cue) || (cue!="bark" && DateTime.UtcNow<priorityUntil)) return;
        try {
            StopCue();
            playing = Assembly.GetExecutingAssembly().GetManifestResourceStream(cue+".wav");
            player = new SoundPlayer(playing);
            player.Load(); player.Play();
            if(cue=="bark")priorityUntil=DateTime.UtcNow.AddSeconds(3);
        } catch(Exception) { StopCue(); status.Text="Audio unavailable"; }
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
        string s="Roxy"+(sounds.Muted?" (muted)":"")+" · "+usage;
        tray.Text=s.Substring(0,Math.Min(63,s.Length));
        if (menu.Visible) RefreshMenu();
    }
    void RefreshMenu()
    {
        reading.Text="Codex  ·  "+status.Text;
        moodLine.Text="Roxy  ·  "+MoodText;
        shortSummary.Text="5-hour    "+five.Summary;
        weeklySummary.Text="Weekly   "+week.Summary;
    }
    void SaveSound()
    {
        if(!sounds.Save(SoundSettings.FileName)) status.Text="Settings not saved";
        UpdateSoundControls();
    }
    void ToggleMute()
    {
        sounds.Muted=!sounds.Muted;
        if (sounds.Muted) StopCue();
        SaveSound();
    }
    void Alert(Bucket shortWindow, Bucket longWindow)
    {
        if(tray==null || quitting)return;
        long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long? oldFive=sounds.FiveHourAlert,oldWeek=sounds.WeeklyAlert;
        bool a=shortWindow!=null && sounds.Observe(false,shortWindow.usedPercent,shortWindow.resetsAt,now);
        bool b=longWindow!=null && sounds.Observe(true,longWindow.usedPercent,longWindow.resetsAt,now);
        if(oldFive!=sounds.FiveHourAlert || oldWeek!=sounds.WeeklyAlert)SaveSound();
        usage="5h "+UsageText(shortWindow)+" · Week "+UsageText(longWindow)+" used";
        bool high=(shortWindow!=null && shortWindow.usedPercent>=90) || (longWindow!=null && longWindow.usedPercent>=90);
        tray.Icon=high?warning:icon;
        RefreshTip();
        if(!a && !b)return;
        PlayCue("bark");
        if(!sounds.Muted)
            tray.ShowBalloonTip(4500,"Roxy · 90% usage alert",
                (a&&b?"Both limits have":a?"Your 5-hour limit has":"Your weekly limit has")+
                " reached 90% usage. Click for reset times.", Forms.ToolTipIcon.None);
    }
    static string UsageText(Bucket w)
    {
        return w!=null && w.usedPercent.HasValue?w.usedPercent.Value.ToString("0.#")+"%":"—";
    }
    void ShowWidget()
    {
        if (!IsVisible) Show();
        Activate();
    }
    void HideWidget()
    {
        EndRace(); Hide();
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
            test.Enabled=!sounds.Muted;
        };
        tray.MouseClick+=(s,e)=>{ if(e.Button==Forms.MouseButtons.Left)ToggleWidget(); };
        tray.BalloonTipClicked+=delegate{EndRace();ShowWidget();};
        UpdateSoundControls(); tray.Visible=true;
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
                DismissMessage();anim.Stop();ambience.Stop();
                chat=ChatActivity.State.Unknown;nextProbe=0;
                ReturnHome();homeTime.Reset();
            }
        };
        ticker.Start();refresh.Start();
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
