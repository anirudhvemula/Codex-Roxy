using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;
using Screen = System.Windows.Forms.Screen;
using Box = System.Drawing.Rectangle;

// Store work-area offsets in physical pixels, including for monitors left of the primary.
internal sealed class WindowPlacement : IDisposable
{
    public sealed class Position
    {
        public string Monitor { get; set; }
        public int? OriginX {get;set;}
        public int? OriginY {get;set;}
        public int X { get; set; }
        public int Y { get; set; }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Bounds { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr hwnd, out Bounds bounds);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
    const uint KeepSizeAndZOrderWithoutActivation = 0x0001 | 0x0004 | 0x0010;
    readonly Window window;
    readonly Action<string> report;
    readonly bool isolated;
    readonly string file = Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "Codex-Roxy", "position.json");
    bool disposed;

    public WindowPlacement(Window target,bool test,Action<string> notice)
    {
        window = target;isolated=test;report=notice;
        SystemEvents.DisplaySettingsChanged += OnDisplaysChanged;
    }

    static int Fit(int offset, int available)
    {
        return Math.Max(0, Math.Min(offset, available));
    }

    static Box Resolve(Position saved, Box area, int width, int height)
    {
        int x = saved == null ? area.Width - width - 24 : saved.X;
        int y = saved == null ? area.Height - height - 24 : saved.Y;
        return new Box(area.X + Fit(x, area.Width - width),
                       area.Y + Fit(y, area.Height - height), width, height);
    }

    static Position Load(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            var data = new JavaScriptSerializer().Deserialize<Position>(File.ReadAllText(path));
            return data == null || String.IsNullOrEmpty(data.Monitor) ? null : data;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (ArgumentException) { return null; }
        catch (InvalidOperationException) { return null; }
        catch (FormatException) { return null; }
        catch (OverflowException) { return null; }
    }

    static void Save(string path, Position position){LocalState.Save(path,position);}

    void Move(bool remember)
    {
        if (disposed) return;
        var hwnd = new WindowInteropHelper(window).Handle;
        Bounds bounds;
        if (!GetWindowRect(hwnd, out bounds)) return;
        var current = Box.FromLTRB(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
        Position saved;
        Screen screen;
        if (remember)
        {
            screen = Screen.FromRectangle(current);
            saved = new Position { Monitor = screen.DeviceName,
                X = current.X - screen.WorkingArea.X, Y = current.Y - screen.WorkingArea.Y };
        }
        else
        {
            saved = isolated?null:Load(file);
            screen = saved == null ? null : Screen.AllScreens.FirstOrDefault(s => s.DeviceName == saved.Monitor);
            if(saved!=null && saved.OriginX.HasValue && saved.OriginY.HasValue){
                var previous=Screen.AllScreens.FirstOrDefault(s=>s.Bounds.X==saved.OriginX && s.Bounds.Y==saved.OriginY);
                if(previous!=null)screen=previous;
            }
            if (screen == null) { screen = Screen.PrimaryScreen; saved = null; }
        }
        if (screen == null) return;
        var area = screen.WorkingArea;
        var target = Resolve(saved, area, current.Width, current.Height);
        if (!SetWindowPos(hwnd, IntPtr.Zero, target.X, target.Y, 0, 0, KeepSizeAndZOrderWithoutActivation)) return;
        if (!remember || isolated) return;
        try
        {
            Save(file, new Position { Monitor = screen.DeviceName, OriginX=screen.Bounds.X, OriginY=screen.Bounds.Y, X = target.X - area.X, Y = target.Y - area.Y });
        }
        catch (IOException) { report("Position not saved"); }
        catch (UnauthorizedAccessException) { report("Position not saved"); }
    }

    public void Restore() { Move(false); }
    public void Remember() { Move(true); }
    void OnDisplaysChanged(object sender, EventArgs args)
    {
        if (!window.Dispatcher.HasShutdownStarted) window.Dispatcher.BeginInvoke(new Action(Restore));
    }
    public void Dispose()
    {
        disposed = true;
        SystemEvents.DisplaySettingsChanged -= OnDisplaysChanged;
    }

    internal static void Check()
    {
        var path = Path.Combine(Path.GetTempPath(), "roxy-test-" + Guid.NewGuid() + ".json");
        try
        {
            var area = new Box(-1920, 40, 1920, 1040);
            var p = new Position { Monitor = "test", X = 260, Y = 120 };
            Save(path, p);
            if (Resolve(Load(path), area, 332, 144) != new Box(-1660, 160, 332, 144))
                throw new Exception("Saved position mismatch");
            p.X = Int32.MaxValue; p.Y = -240;
            Save(path, p);
            if (Resolve(Load(path), area, 332, 144) != new Box(-332, 40, 332, 144))
                throw new Exception("Screen bounds mismatch");
            File.WriteAllText(path, "invalid");
            if (Resolve(Load(path), area, 332, 144) != new Box(-356, 912, 332, 144))
                throw new Exception("Fallback position mismatch");
        }
        finally { File.Delete(path); }
    }
}
