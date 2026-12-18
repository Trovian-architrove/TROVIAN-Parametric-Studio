using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using static System.Math;

namespace Trovian;

public enum Pattern { Wave, Attractor, Twin, Ripple, Rotor, Weave, Dunes, Voronoi, Stars, Scatter, Curve, Image, Text }
public enum FormType { Perforated, Fins, Relief, Canopy }
public record struct Hole(double X,double Z,double R);
public record struct UV2(double U,double V);

public class Settings
{
    public Pattern Pattern {get;set;} = Pattern.Wave;
    public FormType Form {get;set;}
    public int Width {get;set;} = 1200;
    public int Height {get;set;} = 1200;
    public int Count {get;set;} = 2;
    public int Joint {get;set;} = 10;
    public int Gauge {get;set;} = 3;
    public int Pitch {get;set;} = 40;
    public int MinDia {get;set;} = 4;
    public int MaxDia {get;set;} = 30;
    public int Border {get;set;} = 15;
    public int X {get;set;} = 50;
    public int Y {get;set;} = 50;
    public int Fade {get;set;} = 750;
    public int Frequency {get;set;} = 3;
    public int Angle {get;set;}
    public int Contrast {get;set;} = 100;
    public int Depth {get;set;} = 120;
    public int Tilt {get;set;} = 55;
    public int Threshold {get;set;} = 8;
    public bool Invert {get;set;}
    public string Caption {get;set;} = "TROVIAN";
    public string Material {get;set;} = "";
    public UV2[] Path {get;set;} = Array.Empty<UV2>();
    public byte[] Mask {get;set;}
    public int Span => Count*Width+(Count-1)*Joint;
    public void Validate()
    {
        if(Width is <100 or >12000 || Height is <100 or >12000 || Count is <1 or >24 ||
           Pitch is <6 or >600 || Gauge is <1 or >100 || Joint is <0 or >500 ||
           Border is <0 or >1000 || Fade<1 || Depth<1 || Frequency<1 || Contrast<1)
            throw new ArgumentException("Check dimensions and spacing.");
        if(Form==FormType.Perforated && (MinDia<2 || MinDia>MaxDia || MaxDia>Pitch-2))
            throw new ArgumentException("Use Ø min ≥ 2 mm, Ø max ≥ min and at least 2 mm between openings.");
        if(Form==FormType.Fins && Depth+Gauge>Pitch-2)
            throw new ArgumentException("For fins, set pitch above depth + thickness + 2 mm.");
        if(Form==FormType.Relief && Pitch<20) throw new ArgumentException("Use at least 20 mm pitch for relief.");
        if(Pattern==Pattern.Curve && (Path==null || Path.Length<2)) throw new ArgumentException("Select a Revit model line or spline before opening Studio.");
        if(Pattern==Pattern.Image && Mask?.Length!=Masker.Size*Masker.Size) throw new ArgumentException("Load an image first.");
        if(Pattern==Pattern.Text && string.IsNullOrWhiteSpace(Caption)) throw new ArgumentException("Enter text to sample.");
    }
}

public static class Masker
{
    public const int Size=512;
    public static byte[] Read(Settings s,Image source=null)
    {
        using var bmp=new Bitmap(Size,Size);
        using(var g=Graphics.FromImage(bmp))
        {
            g.Clear(Color.White);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            double aspect=(double)s.Span/s.Height;
            if(source!=null)
            {
                double k=Min((double)s.Span/source.Width,(double)s.Height/source.Height);
                float w=(float)(k*source.Width*Size/s.Span), h=(float)(k*source.Height*Size/s.Height);
                g.DrawImage(source,(Size-w)/2,(Size-h)/2,w,h);
            }
            else
            {
                using var path=new GraphicsPath();
                path.AddString(s.Caption,FontFamily.GenericSansSerif,(int)FontStyle.Bold,120,new PointF(0,0),StringFormat.GenericTypographic);
                var b=path.GetBounds();
                if(b.Width<=0 || b.Height<=0)throw new ArgumentException("Text has no visible outlines.");
                float k=(float)(.9*Size/Max(b.Width,b.Height*aspect));
                float ky=(float)(k*aspect);
                using var m=new Matrix(k,0,0,ky,Size/2-k*(b.X+b.Width/2),Size/2-ky*(b.Y+b.Height/2));
                path.Transform(m);
                g.FillPath(Brushes.Black,path);
            }
        }
        var data=new byte[Size*Size];
        for(int i=0;i<data.Length;i++){
            Color c=bmp.GetPixel(i%Size,i/Size);
            data[i]=(byte)(255-(c.R*30+c.G*59+c.B*11)/100);
        }
        return data;
    }
}

public sealed class Layout
{
    public readonly Settings S;
    public readonly List<List<Hole>> Panels=new();
    public readonly List<UV2> Sites=new();
    public int Total=>Panels.Sum(p=>p.Count);
    public double Area(int i)=>Panels[i].Sum(h=>PI*h.R*h.R);
    public double Open=>100*Enumerable.Range(0,S.Count).Sum(Area)/(S.Count*(double)S.Width*S.Height);
    readonly byte[] mask;
    public Layout(Settings s)
    {
        S=s;
        s.Validate();
        mask=s.Pattern==Pattern.Text ? Masker.Read(s) : s.Mask;
        var random=new Random(731);
        for(int i=0;i<12*s.Frequency;i++)Sites.Add(new(random.NextDouble()*s.Span,random.NextDouble()*s.Height));
        int inset=s.Form==FormType.Perforated ? 2*s.Border+s.MaxDia : s.Pitch;
        int nx=1+(int)Floor((s.Width-inset)/(double)s.Pitch);
        int ny=s.Form==FormType.Fins ? 1 : 1+(int)Floor((s.Height-inset)/(double)s.Pitch);
        if(nx<1 || ny<1)throw new ArgumentException("No space for the grid. Reduce pitch or border.");
        int limit=s.Form switch { FormType.Relief=>1600,FormType.Fins=>800,FormType.Canopy=>6000,_=>20000 };
        if((long)nx*ny*s.Count>limit)throw new ArgumentException($"Limit {limit:N0} cells per run. Increase pitch.");
        for(int p=0;p<s.Count;p++)
        {
            var panel=new List<Hole>();
            Panels.Add(panel);
            for(int j=0;j<ny;j++)for(int i=0;i<nx;i++)
            {
                double x=(s.Width+(2*i+1-nx)*s.Pitch)*.5,z=(s.Height+(2*j+1-ny)*s.Pitch)*.5;
                double f=Field(x+p*(s.Width+s.Joint),z);
                if(s.Form==FormType.Perforated && f*100<s.Threshold)continue;
                double value=s.Form==FormType.Perforated ? Round((s.MinDia+(s.MaxDia-s.MinDia)*f)*2)/4 : f;
                panel.Add(new(x,z,value));
            }
        }
    }
    static double Sq(double a)=>a*a;
    public double Field(double x,double z)
    {
        var s=S;
        double a=s.Angle*PI/180, dx=x-s.Span*s.X/100.0,dz=z-s.Height*s.Y/100.0;
        double u=dx*Cos(a)+dz*Sin(a),v=dz*Cos(a)-dx*Sin(a);
        double d=Sqrt(u*u+v*v),r=d/s.Fade, k=PI*s.Frequency/s.Height;
        double f;
        switch(s.Pattern)
        {
            case Pattern.Attractor: f=1-r;break;
            case Pattern.Twin: f=1-Sqrt(Sq(Abs(u)-s.Span*.22)+v*v)/s.Fade;break;
            case Pattern.Ripple: f=.5+.5*Cos(2*PI*r*s.Frequency);break;
            case Pattern.Rotor: f=(.5+.5*Cos(s.Frequency*Atan2(v,u)-8*r*r))*Min(1,Max(0,4*(1-r)));break;
            case Pattern.Weave: f=.5+.5*Sin(u*k)*Cos(v*k);break;
            case Pattern.Dunes: f=.5+.5*Cos(v*k*2+3*Sin(u*k*.55)+Sin(v*k*.65));break;
            case Pattern.Stars:
                double m=Abs(u*k/PI-Round(u*k/PI)),n=Abs(v*k/PI-Round(v*k/PI));
                f=Exp(-Sq((Max(Max(m,n),(m+n)/Sqrt(2))-.35)*13));break;
            case Pattern.Voronoi:
                double b=double.MaxValue,c=double.MaxValue;
                foreach(var site in Sites){
                    double q=Sq(u+s.Span*.5-site.U)+Sq(v+s.Height*.5-site.V);
                    if(q<b){c=b;b=q;}else if(q<c)c=q;
                }
                f=Exp(-Sq((Sqrt(c)-Sqrt(b))*10/s.Fade));break;
            case Pattern.Scatter: double h=Sin(u*12.9898+v*78.233)*43758.5453; f=h-Floor(h);break;
            case Pattern.Curve:
                double best=double.MaxValue;
                for(int i=1;i<s.Path.Length;i++){
                    var p=s.Path[i-1];var end=s.Path[i];
                    double ex=(end.U-p.U)*s.Span,ez=(end.V-p.V)*s.Height;
                    double px=u+(.5-p.U)*s.Span,pz=v+(.5-p.V)*s.Height;
                    double t=Clamp((px*ex+pz*ez)/Max(1e-9,ex*ex+ez*ez),0,1);
                    best=Min(best,Sq(px-t*ex)+Sq(pz-t*ez));
                }
                f=Exp(-best/Sq(s.Fade));break;
            case Pattern.Image:case Pattern.Text:
                int ix=(int)Floor((u/s.Span+.5)*Masker.Size),iy=(int)Floor((.5-v/s.Height)*Masker.Size);
                f=ix<0||ix>=Masker.Size||iy<0||iy>=Masker.Size?0:mask[iy*Masker.Size+ix]/255.0;break;
            default:
                double y=s.Height*.23*Sin(k*u*.57);
                f=Max(Exp(-Sq((v-y)*5/s.Fade)),.72*Exp(-Sq((v+.75*y-.13*s.Height)*9/s.Fade)));break;
        }
        f=Clamp(f,0,1);
        return Pow(s.Invert?1-f:f,s.Contrast/100.0);
    }
}
