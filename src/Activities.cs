using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Roxy
{
    enum Activity { Typing, Watch, Walk, Wave, Tilt, Bounce, Look, Groove, Inspect }
    readonly Queue<Activity> upcoming = new Queue<Activity>();
    readonly Stopwatch codingTime = new Stopwatch();
    readonly BitmapSource[,] sprites = new BitmapSource[11,8];
    readonly BitmapSource[] laptop = new BitmapSource[6];
    static readonly int[] typeDelay = {180,190,200,130,180,400};
    static readonly int[] rowLengths = {6,8,8,4,5,8,6,6,6,8,8};
    Activity activity;
    int frame, nextBreakMs = 8500;
    WalkLayer walk;
    struct Pose
    {
        public int Row, Column, Delay;
        public Pose(int row, int column, int delay) { Row=row; Column=column; Delay=delay; }
    }
    static Pose Gaze(int direction, int delay)
    {
        return new Pose(9+direction/8, direction%8, delay);
    }
    static Pose[] Row(int row, params int[] delays)
    {
        Pose[] result=new Pose[delays.Length];
        for(int i=0;i<delays.Length;i++) result[i]=new Pose(row,i,delays[i]);
        return result;
    }
    static readonly Dictionary<Activity,Pose[]> breaks = new Dictionary<Activity,Pose[]> {
        { Activity.Watch, Row(0,1350,450,110,120,110,1650) },
        { Activity.Wave, Row(3,150,155,190,250) },
        { Activity.Tilt, Row(6,250,210,250,1050,260,490) },
        { Activity.Bounce, Row(4,210,125,160,135,330) },
        { Activity.Groove, Row(7,230,185,240,180,190,280) },
        { Activity.Inspect, Row(8,300,250,470,270,450,340) },
        { Activity.Look, new[] {
            new Pose(0,0,460), Gaze(13,260), Gaze(12,640), Gaze(13,130), Gaze(14,130),
            Gaze(15,140), Gaze(0,480), Gaze(1,140), Gaze(2,130), Gaze(3,130), Gaze(4,680),
            Gaze(5,160), Gaze(6,170), Gaze(7,170), Gaze(8,430), new Pose(0,0,380) } }
    };

    static BitmapImage LoadArt(string resource)
    {
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(resource)){
            var image=new BitmapImage();
            image.BeginInit(); image.CacheOption=BitmapCacheOption.OnLoad;
            image.StreamSource=stream; image.EndInit(); image.Freeze();
            return image;
        }
    }
    void LoadAnimations()
    {
        var atlas=LoadArt("poses.png");
        for(int r=0;r<rowLengths.Length;r++)
            for(int c=0;c<rowLengths[r];c++){
                var pose=new CroppedBitmap(atlas,new Int32Rect(c*192,r*208,192,208));
                pose.Freeze(); sprites[r,c]=pose;
            }
        for(int i=0;i<laptop.Length;i++)laptop[i]=LoadArt("typing"+i);
        dog.RenderTransformOrigin=new Point(.5,1);
        upcoming.Enqueue(Activity.Watch);
        upcoming.Enqueue(Activity.Walk);
        Step();
    }
    Activity NextActivity()
    {
        if(upcoming.Count==0) {
            var bag=new List<Activity>{Activity.Tilt,Activity.Look,Activity.Wave,
                Activity.Groove,Activity.Inspect,Activity.Bounce,Activity.Watch,Activity.Walk};
            while(bag.Count>0){
                int index=random.Next(bag.Count);
                upcoming.Enqueue(bag[index]);bag.RemoveAt(index);
            }
        }
        return upcoming.Dequeue();
    }
    void ResumeTyping()
    {
        activity=Activity.Typing;
        if(walk!=null){walk.Close();walk=null;}
        dog.Opacity=1;dog.RenderTransform=Transform.Identity;
        frame=0;codingTime.Restart();
        Step();
    }
    void TakeBreak(Activity what)
    {
        if(!IsVisible || quitting || round!=null || what==Activity.Typing)return;
        if(walk!=null)ResumeTyping();
        codingTime.Reset();
        nextBreakMs=random.Next(22000,46001);
        activity=what;frame=0;
        if(what==Activity.Walk) {
            walk=WalkLayer.Begin(this,dog,sprites,random.Next(150,221));
            if(walk==null)activity=Activity.Tilt;
            else dog.Opacity=0;
        }
        Step();
    }
    void Step()
    {
        if(activity==Activity.Typing) {
            if(round==null && frame==0 && codingTime.ElapsedMilliseconds>=nextBreakMs) {
                TakeBreak(NextActivity());return;
            }
            dog.Source=laptop[frame];
            anim.Interval=TimeSpan.FromMilliseconds(round!=null&&!round.Finished?105:typeDelay[frame]);
            frame=(frame+1)%laptop.Length;
        } else if(activity==Activity.Walk) {
            if(walk.Advance())anim.Interval=TimeSpan.FromMilliseconds(25);
            else ResumeTyping();
        } else {
            Pose[] clip=breaks[activity];
            if(frame>=clip.Length){ResumeTyping();return;}
            var pose=clip[frame++];
            dog.RenderTransform=activity==Activity.Bounce?Transform.Identity:new ScaleTransform(1.11,1.11);
            dog.Source=sprites[pose.Row,pose.Column];
            anim.Interval=TimeSpan.FromMilliseconds(pose.Delay);
        }
    }
}
