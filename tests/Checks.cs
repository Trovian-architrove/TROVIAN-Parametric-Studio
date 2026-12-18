using System;
using System.IO;
using System.Linq;
using System.Drawing;
using Trovian;

static class Checks
{
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    [STAThread] static void Main(string[] args)
    {
        var s=new Settings();
        using(var b=new Bitmap(100,50))
        {
            using var g=Graphics.FromImage(b);
            g.Clear(Color.White);g.FillEllipse(Brushes.Black,10,5,80,40);
            s.Mask=Masker.Read(s,b);
        }
        s.Path=new UV2[]{new(0,.25),new(.5,.95),new(1,.15)};
        foreach(Pattern p in Enum.GetValues<Pattern>())
        {
            s.Pattern=p;
            var l=new Layout(s);
            Check(l.Total>0 && l.Open>0 && l.Open<100,p+" count");
            var copy=new Layout(Export.Read(Export.Recipe(s)));
            for(int i=0;i<s.Count;i++){
                Check(copy.Panels[i].SequenceEqual(l.Panels[i]),p+" roundtrip");
                var dxf=Export.Dxf(l,i);
                Check(dxf.Split("\r\nCIRCLE\r\n").Length-1==l.Panels[i].Count && dxf.EndsWith("EOF\r\n"),p+" DXF");
                foreach(var h in l.Panels[i]){
                    Check(h.R>=2&&h.R<=15&&h.X-h.R>=15&&h.X+h.R<=1185&&h.Z-h.R>=15&&h.Z+h.R<=1185,p+" margins");
                }
            }
            Console.WriteLine($"{p}  {l.Total} holes  {l.Open:F2}%");
        }
        try{new Layout(new Settings{Pitch=30,MaxDia=30});throw new Exception("Overlap accepted");}catch(ArgumentException){}
        try{new Layout(new Settings{Count=24,Width=12000,Height=12000});throw new Exception("Oversize accepted");}catch(ArgumentException){}
        var l2=new Layout(new Settings{Width=2400,Height=1200,Count=1,Pitch=30,MinDia=4,MaxDia=24,Border=3,Pattern=Pattern.Attractor,Threshold=0});
        Check(l2.Total==3200,"Dynamo grid");
        if(args.Length>0){
            var f=Export.Bundle(l2,args[0]);
            Check(File.ReadLines(Path.Combine(f,"Holes.csv")).Count()==3201,"CSV");
            using var ui=new StudioWindow(new Settings(),new[]{"Aluminium"},Array.Empty<UV2>(),false);
            ui.Size=new Size(1190,800); ui.ShowInTaskbar=false; ui.Opacity=0; ui.Show(); ui.Refresh();
            using var shot=new Bitmap(ui.Width,ui.Height);
            ui.DrawToBitmap(shot,new Rectangle(0,0,ui.Width,ui.Height));
            shot.Save(Path.Combine(args[0],"Preview.png"));
        }
        Console.WriteLine("PASS");
    }
}
