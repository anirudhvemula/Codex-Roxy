using System;
using System.IO;
using System.Media;
using System.Reflection;
using System.Web.Script.Serialization;

internal sealed class SoundSettings
{
    public SoundSettings() { BreakMinutes=50; DogJokes=true; PromptNudges=true; }
    public bool PromptNudges { get; set; }
    public bool DogJokes { get; set; }
    public int BreakMinutes { get; set; }
    public bool Muted { get; set; }
    public bool AlertsOnly { get; set; }
    public long? FiveHourAlert { get; set; }
    public long? WeeklyAlert { get; set; }

    internal static readonly string FileName = Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "Codex-Roxy", "sound.json");

    internal static SoundSettings Load(string path)
    {
        try {
            if (File.Exists(path))
                return new JavaScriptSerializer().Deserialize<SoundSettings>(File.ReadAllText(path)) ?? new SoundSettings();
        } catch (Exception) { return new SoundSettings { Muted = true }; }
        return new SoundSettings();
    }

    internal bool Save(string path)
    {
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path + ".tmp", new JavaScriptSerializer().Serialize(this));
            if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
            else File.Move(path + ".tmp", path);
            return true;
        } catch (IOException) { return false; }
          catch (UnauthorizedAccessException) { return false; }
    }

    // A deadline identifies a window. A missing deadline uses zero until usage drops.
    internal bool Observe(bool weekly, double? pct, long? reset, long now)
    {
        if (!pct.HasValue || (reset.HasValue && reset.Value <= now)) return false;
        long? prior = weekly ? WeeklyAlert : FiveHourAlert;
        long? next = prior;
        bool alert = false;
        if (pct.Value >= 90) {
            if (!prior.HasValue || (prior.Value > 0 && prior.Value <= now)) {
                next = reset ?? 0;
                alert = true;
            } else if (prior.Value == 0 && reset.HasValue) next = reset;
        } else if (prior.HasValue && prior.Value <= now) next = null;
        if (weekly) WeeklyAlert = next;
        else FiveHourAlert = next;
        return alert;
    }

    internal bool Allows(string cue) { return !Muted && (cue == "bark" || !AlertsOnly); }

    internal static void Check()
    {
        string file = Path.Combine(Path.GetTempPath(), "roxy-sound-" + Guid.NewGuid() + ".json");
        try {
            var s = new SoundSettings();
            if (s.Observe(false,89.9,200,100) || !s.Observe(false,90,200,101)
                || s.Observe(false,99,200,102) || !s.Observe(true,93,700,103)
                || s.Observe(false,null,null,104) || s.Observe(true,99,700,105))
                throw new Exception("Independent threshold checks failed");
            s.Muted = true; s.BreakMinutes=90; s.DogJokes=false; s.PromptNudges=false;
            if (!s.Save(file)) throw new Exception("Mute save failed");
            s = Load(file);
            if (s.BreakMinutes!=90 || s.DogJokes || s.PromptNudges) throw new Exception("Companion preferences lost");
            if (!s.Muted || s.Allows("bark") || s.Allows("keys") || s.Allows("toy")
                || s.Observe(false,92,200,106) || s.Observe(false,100,200,201)
                || !s.Observe(false,91,400,202)) throw new Exception("Mute or rollover failed");
            s.Muted = false; s.AlertsOnly = true;
            if (s.Observe(false,98,400,203) || !s.Allows("bark") || s.Allows("keys")
                || !s.Observe(false,92,null,401) || s.Observe(false,95,null,402)
                || s.Observe(false,95,600,403)) throw new Exception("Deduplication failed");
            foreach (var cue in new[]{"bark","keys","toy"}) {
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(cue+".wav"))
                using (var player = new SoundPlayer(stream)) player.Load();
            }
        } finally { File.Delete(file); }
    }
}
