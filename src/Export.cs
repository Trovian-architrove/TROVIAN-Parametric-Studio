using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Globalization;
using System.Text.Json;

namespace Trovian;

public static class Export
{
    public static readonly JsonSerializerOptions Options=new(){WriteIndented=true,IgnoreReadOnlyProperties=true};
    public static string Recipe(Settings s)=>JsonSerializer.Serialize(s,Options);
    public static Settings Read(string json)=>JsonSerializer.Deserialize<Settings>(json,Options)??throw new InvalidDataException("Empty preset.");
    static string N(double d)=>d.ToString("0.######",CultureInfo.InvariantCulture);
    public static string Dxf(Layout l,int index)
    {
        if(l.S.Form!=FormType.Perforated)throw new ArgumentException("DXF requires flat perforated panels.");
        var s=l.S;
        var b=new StringBuilder();
        void Pair(int id,string v)=>b.Append(id).Append("\r\n").Append(v).Append("\r\n");
        void XY(int id,double x,double y){Pair(id,N(x));Pair(id+10,N(y));Pair(id+20,"0");}
        Pair(0,"SECTION");Pair(2,"HEADER");Pair(9,"$ACADVER");Pair(1,"AC1009");Pair(0,"ENDSEC");
        Pair(0,"SECTION");Pair(2,"TABLES");Pair(0,"TABLE");Pair(2,"LAYER");Pair(70,"3");
        foreach(string name in new[]{"0","EDGE","BORE"}){
            Pair(0,"LAYER");Pair(2,name);Pair(70,"0");Pair(62,name=="BORE"?"4":"7");Pair(6,"CONTINUOUS");
        }
        Pair(0,"ENDTAB");Pair(0,"ENDSEC");Pair(0,"SECTION");Pair(2,"ENTITIES");
        int[] xs={0,s.Width,s.Width,0,0},ys={0,0,s.Height,s.Height,0};
        for(int i=0;i<4;i++){Pair(0,"LINE");Pair(8,"EDGE");XY(10,xs[i],ys[i]);XY(11,xs[i+1],ys[i+1]);}
        foreach(var h in l.Panels[index]){
            Pair(0,"CIRCLE");Pair(8,"BORE");XY(10,h.X,h.Z);Pair(40,N(h.R));
        }
        Pair(0,"ENDSEC");Pair(0,"EOF");return b.ToString();
    }
    public static string Bundle(Layout l,string folder)
    {
        var s=l.S;
        var dir=Directory.CreateDirectory(Path.Combine(folder,"TRV-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"))).FullName;
        var csv=new StringBuilder("Panel,Width_mm,Height_mm,Thickness_mm,Holes,Open_pct,Net_m2,Net_volume_m3,Min_web_bound_mm,Clear_edge_mm\r\n");
        var list=new StringBuilder("Panel,X_mm,Y_mm,Diameter_mm\r\n");
        for(int i=0;i<s.Count;i++){
            string mark=$"P{i+1:00}";
            var cells=l.Panels[i];
            double area=(double)s.Width*s.Height,net=area-l.Area(i);
            double edge=cells.Count==0?0:cells.Min(h=>Math.Min(Math.Min(h.X,s.Width-h.X),Math.Min(h.Z,s.Height-h.Z))-h.R);
            csv.AppendLine(string.Join(",",mark,s.Width,s.Height,s.Gauge,cells.Count,N(100*l.Area(i)/area),N(net/1e6),N(net*s.Gauge/1e9),s.Pitch-s.MaxDia,N(edge)));
            foreach(var h in cells)list.AppendLine($"{mark},{N(h.X)},{N(h.Z)},{N(h.R*2)}");
            File.WriteAllText(Path.Combine(dir,mark+"-mm.dxf"),Dxf(l,i),Encoding.ASCII);
        }
        File.WriteAllText(Path.Combine(dir,"Panels.csv"),csv.ToString());
        File.WriteAllText(Path.Combine(dir,"Holes.csv"),list.ToString());
        File.WriteAllText(Path.Combine(dir,"Settings.json"),Recipe(s));
        File.WriteAllText(Path.Combine(dir,"Readme.txt"),"R12 DXF. Import at 1 unit = 1 mm. Origins at lower left, viewed from the front. EDGE = perimeter, BORE = through holes. Nominal geometry only. Check kerf, tolerances, joints and fixing zones before manufacturing.");
        return dir;
    }
}
