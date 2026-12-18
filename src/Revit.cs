using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.Attributes;
using static System.Math;
using WF=System.Windows.Forms;
using W=System.Windows.Media;
using WB=System.Windows.Media.Imaging;

namespace Trovian;

public class App:IExternalApplication
{
    public Result OnStartup(UIControlledApplication app)
    {
        const string tab="TROVIAN";
        try{app.CreateRibbonTab(tab);}catch(Autodesk.Revit.Exceptions.ArgumentException){}
        var panel=app.CreateRibbonPanel(tab,"Parametric Studio");
        var b=new PushButtonData("TRVStudio2025","Pattern\nStudio",typeof(App).Assembly.Location,typeof(StudioCommand).FullName);
        b.ToolTip="Place a panel run. Preselect a Studio panel to update it, or a curve to attract perforations.";
        var visual=new W.DrawingVisual();
        using(var dc=visual.RenderOpen()){
            dc.DrawRoundedRectangle(new W.SolidColorBrush(W.Color.FromRgb(22,37,47)),null,new System.Windows.Rect(0,0,32,32),5,5);
            var pen=new W.Pen(new W.SolidColorBrush(W.Color.FromRgb(116,236,195)),1.65);
            for(int j=0;j<3;j++){
                double x=5+3.8*j,y=5+4*j;
                dc.DrawGeometry(null,pen,W.Geometry.Parse(FormattableString.Invariant($"M{x},26 L{x},19 Q{x},{y+6} 16,{y} Q{32-x},{y+6} {32-x},19 L{32-x},26 Z")));
            }
        }
        var icon=new WB.RenderTargetBitmap(32,32,96,96,W.PixelFormats.Pbgra32);
        icon.Render(visual);icon.Freeze();b.LargeImage=icon;
        panel.AddItem(b);return Result.Succeeded;
    }
    public Result OnShutdown(UIControlledApplication app)=>Result.Succeeded;
}

[Transaction(TransactionMode.Manual)]
public class StudioCommand:IExternalCommand
{
    const string Key="Trovian.Studio.v1/";
    const double mm=1/304.8;
    sealed class Owner:WF.IWin32Window {public IntPtr Handle {get;init;}}
    public record Tag(int Index,double X,double Y,double Z,Settings Options);
    static Tag Read(DirectShape d)=>JsonSerializer.Deserialize<Tag>(d.ApplicationDataId);
    static UV2[] Project(CurveElement e){
        var c=e.GeometryCurve;
        var pts=Enumerable.Range(0,101).Select(i=>c.IsBound?c.Evaluate(i/100.0,true):c.Evaluate(2*PI*i/100,false)).ToList();
        Func<XYZ,double>[] axes={p=>p.X,p=>p.Y,p=>p.Z};
        var active=axes.Where(f=>pts.Max(f)-pts.Min(f)>1e-7).ToArray();
        var x=active.Length>1?active[0]:axes[0];
        var y=active.Length>1?active.Last():active.FirstOrDefault()==axes[2]?axes[2]:axes[1];
        double a=pts.Min(x),b=pts.Min(y),w=pts.Max(x)-a,h=pts.Max(y)-b;
        return pts.Select(p=>new UV2(w<1e-7?.5:(x(p)-a)/w,h<1e-7?.5:(y(p)-b)/h)).ToArray();
    }
    public Result Execute(ExternalCommandData data,ref string message,ElementSet elements)
    {
        var ui=data.Application.ActiveUIDocument;
        if(ui==null||ui.Document.IsFamilyDocument){message="Open a Revit project.";return Result.Failed;}
        var doc=ui.Document;
        try{
            var selected=ui.Selection.GetElementIds().Select(id=>doc.GetElement(id)).ToList();
            var runs=selected.OfType<DirectShape>().Where(d=>d.ApplicationId?.StartsWith(Key)==true).Select(d=>d.ApplicationId).Distinct().ToList();
            if(runs.Count>1)throw new InvalidOperationException("Select just one Studio run.");
            var existing=runs.Count==0?new List<DirectShape>():new FilteredElementCollector(doc).OfClass(typeof(DirectShape)).Cast<DirectShape>()
                .Where(d=>d.ApplicationId==runs[0]).OrderBy(d=>Read(d).Index).ToList();
            var tag=existing.Count>0?Read(existing[0]):null;
            var s=tag?.Options??new Settings();
            if(tag!=null && (s.Count!=existing.Count || existing.Where((d,i)=>Read(d).Index!=i||d.Pinned||d.GroupId!=ElementId.InvalidElementId).Any()))
                throw new InvalidOperationException("The run has missing, copied, grouped or pinned panels. Restore its original membership before updating.");
            var line=selected.OfType<CurveElement>().FirstOrDefault();
            if(line!=null){s.Path=Project(line);s.Pattern=Pattern.Curve;}
            var materials=new FilteredElementCollector(doc).OfClass(typeof(Material)).Cast<Material>().OrderBy(m=>m.Name).ToList();
            using var dialog=new StudioWindow(s,materials.Select(m=>m.Name).ToArray(),s.Path,tag!=null);
            if(dialog.ShowDialog(new Owner{Handle=data.Application.MainWindowHandle})!=WF.DialogResult.OK)return Result.Cancelled;
            var layout=dialog.ResultLayout;s=layout.S;
            XYZ origin;
            if(tag!=null){
                if(s.Count!=existing.Count)throw new InvalidOperationException("Keep the same panel count for updates. Clear selection to create a different run.");
                if(TaskDialog.Show("TROVIAN","Rebuild this run at its original insertion point? Manual moves and rotations will be reset.",TaskDialogCommonButtons.Yes|TaskDialogCommonButtons.No)!=TaskDialogResult.Yes)return Result.Cancelled;
                origin=new XYZ(tag.X,tag.Y,tag.Z);
            }else origin=ui.Selection.PickPoint("Pick the lower-left corner on the active work plane. Esc cancels.");
            string key=runs.FirstOrDefault()??Key+Guid.NewGuid().ToString("N");
            var mat=materials.FirstOrDefault(m=>m.Name==s.Material)?.Id??ElementId.InvalidElementId;
            var ids=new List<ElementId>();
            using(var tr=new Transaction(doc,"TROVIAN • "+s.Pattern)){
                tr.Start();
                for(int i=0;i<s.Count;i++){
                    var d=tag!=null?existing[i]:DirectShape.CreateElement(doc,new ElementId(BuiltInCategory.OST_GenericModel));
                    d.ApplicationId=key;
                    d.ApplicationDataId=JsonSerializer.Serialize(new Tag(i,origin.X,origin.Y,origin.Z,i==0?s:null));
                    string mark=$"TRV-{key.Substring(Key.Length,6)}-P{i+1:00}";
                    d.Name=mark+" "+s.Pattern;
                    d.SetShape(Geometry(layout,i,origin,mat));
                    d.get_Parameter(BuiltInParameter.ALL_MODEL_MARK)?.Set(mark);
                    d.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set(s.Form==FormType.Perforated?
                        $"{layout.Panels[i].Count} holes | {100*layout.Area(i)/(s.Width*s.Height):F2}% open | {s.Width} × {s.Height} × {s.Gauge} mm":s.Form.ToString());
                    ids.Add(d.Id);
                }
                if(tr.Commit()!=TransactionStatus.Committed)throw new Exception("Revit could not commit the panel run.");
            }
            ui.Selection.SetElementIds(ids);return Result.Succeeded;
        }catch(Autodesk.Revit.Exceptions.OperationCanceledException){return Result.Cancelled;}
        catch(Exception ex){message=ex.Message;return Result.Failed;}
    }
    public static List<GeometryObject> Geometry(Layout l,int index,XYZ start,ElementId material)
    {
        var s=l.S;var cells=l.Panels[index];double offset=index*(s.Width+s.Joint);
        XYZ P(double x,double y,double z)=>start+new XYZ((offset+x)*mm,y*mm,z*mm);
        var options=new SolidOptions(material,ElementId.InvalidElementId);
        var result=new List<GeometryObject>();
        CurveLoop Quad(XYZ a,XYZ b,XYZ c,XYZ d){
            var loop=new CurveLoop();
            foreach(var pair in new[]{(a,b),(b,c),(c,d),(d,a)})loop.Append(Line.CreateBound(pair.Item1,pair.Item2));
            return loop;
        }
        if(s.Form==FormType.Perforated){
            var loops=new List<CurveLoop>{Quad(P(0,0,0),P(s.Width,0,0),P(s.Width,0,s.Height),P(0,0,s.Height))};
            foreach(var h in cells){
                var hole=new CurveLoop();
                for(int j=0;j<2;j++)hole.Append(Arc.Create(P(h.X,0,h.Z),h.R*mm,PI*j,PI*(j+1),XYZ.BasisX,XYZ.BasisZ));
                loops.Add(hole);
            }
            result.Add(GeometryCreationUtilities.CreateExtrusionGeometry(loops,XYZ.BasisY,s.Gauge*mm,options));
        }else if(s.Form==FormType.Canopy){
            int nx=s.Width/s.Pitch,ny=s.Height/s.Pitch;
            var builder=new TessellatedShapeBuilder();
            builder.OpenConnectedFaceSet(true);
            XYZ Node(int i,int j,int top){
                double x=(double)s.Width*i/nx,y=(double)s.Height*j/ny;
                return P(x,y,s.Depth*l.Field(offset+x,y)+top*s.Gauge);
            }
            void Tri(XYZ a,XYZ b,XYZ c)=>builder.AddFace(new TessellatedFace(new List<XYZ>{a,b,c},material));
            void Wall(XYZ a,XYZ b,XYZ A,XYZ B){Tri(a,b,B);Tri(a,B,A);}
            for(int i=0;i<nx;i++)for(int j=0;j<ny;j++){
                var a=Node(i,j,0);var b=Node(i+1,j,0);var c=Node(i+1,j+1,0);var d=Node(i,j+1,0);
                var A=Node(i,j,1);var B=Node(i+1,j,1);var C=Node(i+1,j+1,1);var D=Node(i,j+1,1);
                Tri(A,B,C);Tri(A,C,D);Tri(c,b,a);Tri(d,c,a);
                if(j==0)Wall(a,b,A,B);if(i==nx-1)Wall(b,c,B,C);
                if(j==ny-1)Wall(c,d,C,D);if(i==0)Wall(d,a,D,A);
            }
            builder.CloseConnectedFaceSet();builder.Target=TessellatedShapeBuilderTarget.AnyGeometry;
            builder.Fallback=TessellatedShapeBuilderFallback.Mesh;builder.Build();
            result.AddRange(builder.GetBuildResult().GetGeometricalObjects());
        }else foreach(var h in cells){
            if(s.Form==FormType.Fins){
                double a=(2*h.R-1)*s.Tilt*PI/180;
                var v=new XYZ(Sin(a),Cos(a),0)*(s.Depth*mm/2);
                var w=new XYZ(Cos(a),-Sin(a),0)*(s.Gauge*mm/2);
                var o=P(h.X,0,0);
                var loop=Quad(o-v-w,o+v-w,o+v+w,o-v+w);
                result.Add(GeometryCreationUtilities.CreateExtrusionGeometry(new[]{loop},XYZ.BasisZ,s.Height*mm,options));
            }else{
                double r=s.Pitch*.46;
                var loop=Quad(P(h.X-r,0,h.Z-r),P(h.X+r,0,h.Z-r),P(h.X+r,0,h.Z+r),P(h.X-r,0,h.Z+r));
                result.Add(GeometryCreationUtilities.CreateExtrusionGeometry(new[]{loop},-XYZ.BasisY,(s.Gauge+h.R*s.Depth)*mm,options));
            }
        }
        return result;
    }
}
