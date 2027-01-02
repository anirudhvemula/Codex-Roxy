using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Screen = System.Windows.Forms.Screen;

// A short-lived, click-through walking area. The meters and their saved position never move.
internal sealed class WalkLayer : Window
{
    const int ExStyle=-20, Transparent=0x20, NoActivate=0x08000000, ToolWindow=0x80;
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")]
    static extern int ReadStyle(IntPtr hwnd,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")]
    static extern int WriteStyle(IntPtr hwnd,int index,int style);

    readonly Stopwatch elapsed=new Stopwatch();
    readonly TranslateTransform shift=new TranslateTransform();
    readonly Image puppy;
    readonly BitmapSource[,] art;
    readonly double dx,dy,leg;
    const int Pause=980;

    // Prefer the clear side of the widget. At the left edge, bound over or below the card.
    internal static Vector Route(Rect area,Rect home,int distance)
    {
        double left=home.Left-area.Left-6;
        if(left>=80)return new Vector(-Math.Min(distance,left),0);
        double right=Math.Min(distance,area.Right-home.Right-6);
        if(right<80)return new Vector();
        if(home.Top-area.Top>=home.Height+12)return new Vector(right,-home.Height-10);
        if(area.Bottom-home.Bottom>=home.Height+38)return new Vector(right,home.Height+34);
        return new Vector();
    }
    internal static WalkLayer Begin(Window owner,Image dog,BitmapSource[,] art,int distance)
    {
        if(!dog.IsLoaded || dog.ActualWidth<=0)return null;
        var source=PresentationSource.FromVisual(dog);
        if(source==null || source.CompositionTarget==null)return null;
        var transform=source.CompositionTarget.TransformFromDevice;
        var origin=transform.Transform(dog.PointToScreen(new Point()));
        var bounds=Screen.FromHandle(new WindowInteropHelper(owner).Handle).WorkingArea;
        var area=new Rect(transform.Transform(new Point(bounds.Left,bounds.Top)),
                          transform.Transform(new Point(bounds.Right,bounds.Bottom)));
        var home=new Rect(origin,dog.RenderSize);
        Vector route=Route(area,home,distance);
        if(route.Length==0)return null;
        var layer=new WalkLayer(owner,home,route,art);
        layer.Show();
        layer.elapsed.Start();
        return layer;
    }
    WalkLayer(Window owner, Rect home, Vector route, BitmapSource[,] sprites)
    {
        art=sprites;dx=route.X;dy=route.Y;
        leg= Math.Max(950,Math.Abs(dx)*7.5)+(dy==0?0:460);
        Owner=owner;
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;Background=Brushes.Transparent;
        Topmost=true;ShowActivated=false;ShowInTaskbar=false;IsHitTestVisible=false;
        WindowStartupLocation=WindowStartupLocation.Manual;
        Left=home.Left+Math.Min(0,dx); Top=home.Top+Math.Min(0,dy);
        Width=home.Width+Math.Abs(dx); Height=home.Height+Math.Abs(dy);
        var transforms=new TransformGroup();
        transforms.Children.Add(new ScaleTransform(1.11,1.11,home.Width/2,home.Height));
        transforms.Children.Add(shift);
        puppy=new Image { Width=home.Width, Height=home.Height, RenderTransform=transforms };
        Left-=home.Width*.06;Top-=home.Height*.12;
        Width+=home.Width*.12;Height+=home.Height*.12;
        Canvas.SetLeft(puppy,home.Width*.06);Canvas.SetTop(puppy,home.Height*.12);
        var canvas=new Canvas();canvas.Children.Add(puppy);Content=canvas;
        SourceInitialized+=delegate{
            var hwnd=new WindowInteropHelper(this).Handle;
            WriteStyle(hwnd,ExStyle,ReadStyle(hwnd,ExStyle)|Transparent|NoActivate|ToolWindow);
        };
        Advance();
    }
    internal bool Advance()
    {
        double t=elapsed.Elapsed.TotalMilliseconds;
        if(t>=2*leg+Pause)return false;
        bool returning=t>=leg+Pause;
        bool resting=t>=leg && !returning;
        double along=resting?leg:returning?2*leg+Pause-t:t;
        double turn=dy==0?0:460;
        double progress=Math.Max(0,(along-turn)/(leg-turn));
        double vertical=turn==0?0:Math.Min(1,along/turn);
        shift.X=dx*progress-Math.Min(0,dx);
        shift.Y=dy*vertical*vertical*(3-2*vertical)-Math.Min(0,dy);
        if(resting)puppy.Source=art[6,t-leg<300?1:t-leg<700?3:0];
        else if(along<turn)puppy.Source=art[4,(int)((returning?turn-along:along)*5/turn)%5];
        else {
            bool right=(dx>0)!=returning;
            double phase=returning?1-progress:progress;
            puppy.Source=art[right?1:2,((int)(phase*12))%8];
        }
        return true;
    }
}
