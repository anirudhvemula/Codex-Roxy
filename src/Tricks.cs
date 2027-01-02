using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class Roxy
{
    readonly Image props=new Image { IsHitTestVisible=false };
    static Pose[] NapPoses()
    {
        var sequence=new List<Pose> {new Pose(0,2,570)};
        for(int i=0;i<32;i++)sequence.Add(new Pose(0,3,325));
        sequence.Add(new Pose(0,4,530));
        return sequence.ToArray();
    }
    long nextGreeting;
    void Greet()
    {
        if(activity==Activity.Attention || activity==Activity.Fetch)TakeBreak(Activity.Happy);
        else if((activity==Activity.Typing || activity==Activity.Wait) && lifetime.ElapsedMilliseconds>=nextGreeting){
            nextGreeting=lifetime.ElapsedMilliseconds+4000;
            TakeBreak(Activity.Wave);
        }
    }
    static Transform PoseTransform(Activity action,int index)
    {
        if(action==Activity.Bounce)return Transform.Identity;
        if(action==Activity.Nap)
            return new ScaleTransform(1.11,1.04+.036*Math.Cos(index*Math.PI/4));
        return new ScaleTransform(1.11,1.11);
    }

    // Same view box as the embedded animation frames, independent of screen DPI.
    static readonly ImageSource[] blankets=new ImageSource[24];
    static ImageSource DrawProps(Activity action,int index)
    {
        if(action!=Activity.Nap)return CreateProps(action,index);
        int slot=index%blankets.Length;
        return blankets[slot]??(blankets[slot]=CreateProps(action,slot));
    }
    static ImageSource CreateProps(Activity action,int index)
    {
        if(action!=Activity.Coffee && action!=Activity.Nap && action!=Activity.Fetch &&
           action!=Activity.Attention && action!=Activity.Happy)return null;
        var art=new DrawingGroup();
        using(var dc=art.Open()){
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,192,208));
            if(action==Activity.Coffee)DrawCoffee(dc,index);
            if(action==Activity.Fetch)DrawBall(dc,index);
            if(action==Activity.Nap)DrawNap(dc,index);
            if(action==Activity.Attention || action==Activity.Happy){
                bool happy=action==Activity.Happy;
                double size=(happy?1.25:1)+(index%2)*.14;
                dc.PushTransform(new TranslateTransform(155,35-(happy?index*5:0)));
                dc.PushTransform(new ScaleTransform(size,size));
                dc.DrawEllipse(ColorOf("FFFEF4"),new Pen(ColorOf("42281E"),2),new Point(),20,18);
                if(happy)DrawHeart(dc,0,0,1.1);
                else {
                    dc.DrawGeometry(null,new Pen(ColorOf("126B72"),5),
                        Geometry.Parse("M -7,-4 C -7,-14 9,-13 6,-4 Q 5,-1 0,1 L 0,4"));
                    dc.DrawEllipse(ColorOf("126B72"),null,new Point(0,10),2.8,2.8);
                }
                dc.Pop();dc.Pop();
            }
        }
        art.Freeze();var image=new DrawingImage(art);image.Freeze();return image;
    }
    static void DrawBall(DrawingContext dc,int index)
    {
        // Bounce up from the floor, then settle just below his nose.
        double[] x={151,131,112,96}, y={181,147,119,128};
        int step=Math.Min(index,3);
        dc.PushTransform(new TranslateTransform(x[step],y[step]));
        dc.PushTransform(new RotateTransform(index<4?(index-3)*38:0));
        dc.DrawEllipse(ColorOf("008A8C"),new Pen(ColorOf("302826"),3),new Point(),22,22);
        dc.DrawGeometry(ColorOf("0EA6A7"),null,Geometry.Parse("M -19,0 A 19,19 0 0 1 18,-5 Q 9,14 -19,0 Z"));
        dc.DrawGeometry(null,new Pen(ColorOf("AEF5C7"),2.6),
            Geometry.Parse("M -16,-12 Q 0,-6 16,-12 M -16,12 Q 0,6 16,12"));
        dc.DrawGeometry(null,new Pen(Brushes.White,3.3),
            Geometry.Parse("M -11,-6 L -4,0 -11,6 M 0,5 L 11,5"));
        dc.Pop();dc.Pop();
    }
    static void DrawHeart(DrawingContext dc,double x,double y,double size)
    {
        dc.PushTransform(new TranslateTransform(x,y));
        dc.PushTransform(new ScaleTransform(size,size));
        dc.DrawGeometry(ColorOf("FF7970"),new Pen(ColorOf("763632"),1.5),
            Geometry.Parse("M 0,10 C -24,-5 -7,-15 0,-6 C 8,-15 23,-5 0,10 Z"));
        dc.Pop();dc.Pop();
    }
    static void DrawCoffee(DrawingContext dc,int index)
    {
        double[] heights={151,139,120,111,108,110,120,138,150};
        double[] tilt={0,0,-3,-7,-10,-6,-2,0,0};
        var outline=new Pen(ColorOf("44241B"),3);
        var teal=ColorOf("0A979A");
        // Cover the seated pose's front legs with a hoodie while both paws hold the cup.
        dc.DrawGeometry(ColorOf("274B62"),outline,Geometry.Parse(
            "M 54,171 Q 55,127 96,130 Q 137,127 138,171 L 133,194 Q 131,201 96,201 Q 61,201 59,194 Z"));
        dc.DrawGeometry(ColorOf("3B6C82"),new Pen(ColorOf("183143"),2),
            Geometry.Parse("M 80,168 L 112,168 119,187 Q 96,192 73,187 Z"));
        foreach(int side in new[]{-1,1}){
            dc.PushTransform(new TranslateTransform(96,0));
            dc.PushTransform(new ScaleTransform(side,1));
            dc.DrawEllipse(ColorOf("FFDA92"),outline,new Point(34,189),16,11);
            dc.DrawGeometry(null,new Pen(outline.Brush,2),Geometry.Parse("M 31,191 L 30,199 M 39,191 L 40,199"));
            dc.Pop();dc.Pop();
        }
        dc.PushTransform(new TranslateTransform(96,heights[index]));
        dc.PushTransform(new RotateTransform(tilt[index]));
        for(int i=0;i<2;i++) {
            dc.PushTransform(new TranslateTransform(25+i*12,-6-((index+i)%3)*4));
            var steam=Geometry.Parse("M 0,0 C 21,-6 1,-22 22,-28");
            dc.DrawGeometry(null,new Pen(ColorOf("786151"),6),steam);
            dc.DrawGeometry(null,new Pen(Brushes.White,3.5),steam);
            dc.Pop();
        }
        dc.DrawEllipse(null,new Pen(outline.Brush,12),new Point(32,23),14,13);
        dc.DrawEllipse(null,new Pen(teal,6),new Point(32,23),14,13);
        dc.DrawGeometry(teal,outline,Geometry.Parse("M -32,0 L -28,35 Q -27,46 -15,47 L 15,47 Q 27,46 28,35 L 32,0 Z"));
        dc.DrawEllipse(ColorOf("FFF2D4"),outline,new Point(),32,8);
        dc.DrawEllipse(ColorOf("683721"),null,new Point(0,1),26,4);
        DrawHeart(dc,0,26,1.15);
        foreach(int side in new[]{-1,1}){
            dc.PushTransform(new ScaleTransform(side,1));
            dc.DrawEllipse(ColorOf("FFCA71"),outline,new Point(31,29),12,12);
            dc.DrawGeometry(null,new Pen(outline.Brush,2),Geometry.Parse("M 25,23 L 20,25 M 25,30 L 20,33"));
            dc.Pop();
        }
        dc.Pop();dc.Pop();
    }
    static void DrawNap(DrawingContext dc,int index)
    {
        var edge=new Pen(ColorOf("203450"),3);
        double breath=3*Math.Cos(index*Math.PI/4);
        dc.PushTransform(new TranslateTransform(0,-breath));
        dc.DrawGeometry(ColorOf("405B99"),edge,
            Geometry.Parse("M 42,186 Q 45,126 96,135 Q 145,126 150,186 Q 150,198 138,198 L 54,198 Q 42,198 42,186 Z"));
        dc.DrawGeometry(ColorOf("85E3D6"),edge,
            Geometry.Parse("M 48,153 Q 50,125 96,133 Q 144,125 144,153 Q 96,144 48,153 Z"));
        foreach(int x in new[]{64,96,128}){
            dc.PushTransform(new TranslateTransform(x,x==96?165:181));
            dc.DrawGeometry(ColorOf("FFE5A7"),null,Geometry.Parse("M 0,-9 L 3,-2 9,0 3,2 0,9 -3,2 -9,0 -3,-2 Z"));
            dc.Pop();
        }
        dc.Pop();
        for(int n=0;n<3;n++){
            double phase=((index+4*n)%12)/12.0;
            dc.PushOpacity(Math.Sin(Math.PI*phase));
            dc.PushTransform(new TranslateTransform(132+46*phase,53-56*phase));
            dc.PushTransform(new ScaleTransform(.48+.55*phase,.48+.55*phase));
            var z=Geometry.Parse("M 0,0 L 14,0 0,15 14,15");
            dc.DrawGeometry(null,new Pen(ColorOf("203450"),7),z);
            dc.DrawGeometry(null,new Pen(ColorOf("F0FFFA"),4),z);
            dc.Pop();dc.Pop();dc.Pop();
        }
    }
}
