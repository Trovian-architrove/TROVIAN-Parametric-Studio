using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;

namespace Trovian;

public sealed class StudioWindow:Form
{
    static readonly Color Ink=Color.FromArgb(17,23,29),Card=Color.FromArgb(30,39,48),Mint=Color.FromArgb(120,233,196),Light=Color.FromArgb(222,231,238);
    readonly FlowLayoutPanel stack=new(){Dock=DockStyle.Left,Width=315,AutoScroll=true,WrapContents=false,FlowDirection=FlowDirection.TopDown,BackColor=Card,Padding=new Padding(12)};
    readonly Canvas canvas=new(){Dock=DockStyle.Fill};
    readonly Label status=new(){Dock=DockStyle.Bottom,Height=65,Padding=new Padding(15,8,8,5)};
    readonly FlowLayoutPanel actions=new(){Dock=DockStyle.Bottom,Height=58,Padding=new Padding(8)};
    readonly Timer delay=new(){Interval=110};
    readonly List<Action> sync=new();
    readonly string[] materials;
    readonly UV2[] curve;
    readonly Button build,export;
    Settings s;
    bool loading;
    public Layout ResultLayout {get;private set;}
    public StudioWindow(Settings settings,string[] names,UV2[] path,bool update)
    {
        s=settings;materials=names;curve=path;
        Text="TROVIAN   /   Parametric Studio    1.0     •     Revit 2025";
        Font=new Font("Segoe UI",10);BackColor=Ink;ForeColor=Light;
        StartPosition=FormStartPosition.CenterParent;MinimumSize=new Size(840,600);
        Size=new Size(Math.Min(1220,Screen.PrimaryScreen.WorkingArea.Width),Math.Min(830,Screen.PrimaryScreen.WorkingArea.Height));
        var right=new Panel{Dock=DockStyle.Fill};
        var header=new Label{Text="T R O V I A N      /      PARAMETRIC STUDIO",Dock=DockStyle.Top,Height=62,Padding=new Padding(22,22,0,0),ForeColor=Mint,Font=new Font("Segoe UI",12,FontStyle.Bold)};
        right.Controls.AddRange(new Control[]{canvas,status,actions,header});
        Controls.Add(right);Controls.Add(stack);
        Button Btn(string text,int width,Action act,bool main=false){
            var b=new Button{Text=text,Width=width,Height=37,FlatStyle=FlatStyle.Flat,BackColor=main?Mint:Card,ForeColor=main?Ink:Light,Cursor=Cursors.Hand};
            b.FlatAppearance.BorderSize=0;
            b.Click+=(o,e)=>{try{act();}catch(Exception ex){MessageBox.Show(this,ex.Message,"TROVIAN");}};return b;
        }
        build=Btn(update?"Update run":"Place in Revit",135,()=>{RefreshLayout();if(ResultLayout!=null)DialogResult=DialogResult.OK;},true);
        export=Btn("DXF + CSV",108,()=>{
            RefreshLayout();if(ResultLayout==null||s.Form!=FormType.Perforated)return;
            using var f=new FolderBrowserDialog{Description="Choose parent folder for a new drawing set"};
            if(f.ShowDialog(this)==DialogResult.OK)MessageBox.Show(this,Export.Bundle(ResultLayout,f.SelectedPath),"Saved drawing set");
        });
        actions.Controls.AddRange(new Control[]{build,export,Btn("Save",78,()=>{
            using var f=new SaveFileDialog{Filter="Studio settings|*.json",FileName="Studio.json"};
            if(f.ShowDialog(this)==DialogResult.OK)File.WriteAllText(f.FileName,Export.Recipe(s));}),
            Btn("Load",78,()=>{using var f=new OpenFileDialog{Filter="Studio settings|*.json"};if(f.ShowDialog(this)==DialogResult.OK){
                var loaded=Export.Read(File.ReadAllText(f.FileName));loaded.Validate();s=loaded;Sync();}}),
            Btn("Reset",74,()=>{s=new Settings{Path=curve};Sync();})});
        void Title(string title)=>stack.Controls.Add(new Label{Text=title,ForeColor=Mint,Width=260,Height=33,TextAlign=ContentAlignment.BottomLeft,Margin=new Padding(3,6,0,7)});
        void Choice(string[] values,Func<int> get,Action<int> set){
            var c=new ComboBox{Width=260,DropDownStyle=ComboBoxStyle.DropDownList,BackColor=Ink,ForeColor=Light,FlatStyle=FlatStyle.Flat};
            c.Items.AddRange(values);stack.Controls.Add(c);
            c.SelectedIndexChanged+=(o,e)=>{if(!loading){set(c.SelectedIndex);Queue();}};
            sync.Add(()=>c.SelectedIndex=Math.Max(0,get()));
        }
        void Number(string label,string prop,int min,int max,int inc=1){
            var row=new Panel{Width=260,Height=29,Margin=new Padding(3,1,0,1)};
            var edit=new NumericUpDown{Minimum=min,Maximum=max,Increment=inc,Width=92,Left=166,TextAlign=HorizontalAlignment.Right,BackColor=Ink,ForeColor=Light,BorderStyle=BorderStyle.FixedSingle};
            var pi=typeof(Settings).GetProperty(prop);
            edit.ValueChanged+=(o,e)=>{if(!loading){pi.SetValue(s,(int)edit.Value);Queue();}};
            sync.Add(()=>{int v=Math.Clamp((int)pi.GetValue(s),min,max);pi.SetValue(s,v);edit.Value=v;});
            row.Controls.Add(new Label{Text=label,Width=165,Top=3});row.Controls.Add(edit);stack.Controls.Add(row);
        }
        Title("01    /    DESIGN");
        Choice(Enum.GetNames<FormType>(),()=>(int)s.Form,i=>{s.Form=(FormType)i;if(s.Form==FormType.Fins||s.Form==FormType.Relief||s.Form==FormType.Canopy)s.Pitch=Math.Max(150,s.Pitch);Sync();});
        Choice(Enum.GetNames<Pattern>(),()=>(int)s.Pattern,i=>s.Pattern=(Pattern)i);
        stack.Controls.Add(Btn("Load image   /   PNG, JPEG, BMP",260,()=>{
            using var f=new OpenFileDialog{Filter="Bitmap or logo|*.png;*.jpg;*.jpeg;*.bmp"};
            if(f.ShowDialog(this)!=DialogResult.OK)return;
            using var img=Image.FromFile(f.FileName);s.Mask=Masker.Read(s,img);s.Pattern=Pattern.Image;Sync();
        }));
        var caption=new TextBox{Width=260,MaxLength=100,BackColor=Ink,ForeColor=Light};
        sync.Add(()=>caption.Text=s.Caption);caption.TextChanged+=(o,e)=>{if(!loading){s.Caption=caption.Text;Queue();}};stack.Controls.Add(caption);
        var inv=new CheckBox{Text="Invert pattern",Width=250};
        inv.CheckedChanged+=(o,e)=>{if(!loading){s.Invert=inv.Checked;Queue();}};sync.Add(()=>inv.Checked=s.Invert);stack.Controls.Add(inv);
        Title("02    /    FIELD");
        Number("Focus X  %","X",0,100);Number("Focus Y  %","Y",0,100);
        Number("Fade  mm","Fade",10,50000,25);Number("Frequency","Frequency",1,24);
        Number("Rotation  °","Angle",-360,360,5);Number("Contrast  %","Contrast",10,500,5);
        Number("Cutoff  %","Threshold",0,100);
        Title("03    /    PANEL   •   mm");
        Number("Width per panel","Width",100,12000,50);Number("Height","Height",100,12000,50);
        Number("Panel count","Count",1,24);Number("Joint","Joint",0,500);
        Number("Thickness","Gauge",1,100);Number("Pitch","Pitch",6,600,5);
        Number("Min diameter","MinDia",2,598);Number("Max diameter","MaxDia",2,598);
        Number("Clear edge","Border",0,1000);
        Title("04    /    3D  +  MATERIAL");
        Number("Depth  mm","Depth",1,1200,5);Number("Fin angle  °","Tilt",0,85);
        Choice(new[]{"By category"}.Concat(materials).ToArray(),()=>Array.IndexOf(materials,s.Material)+1,i=>s.Material=i==0?"":materials[i-1]);
        stack.Controls.Add(new Label{Text=update?"Updates all panels in this run. Keep the panel count unchanged.":"Place using the lower-left corner. Front faces −Y. Canopy spans XY.",Width=253,Height=82,ForeColor=Mint});
        delay.Tick+=(o,e)=>RefreshLayout();
        canvas.MouseDown+=(o,e)=>{if(canvas.Frame.Contains(e.Location)){
            s.X=(int)Math.Round(100*(e.X-canvas.Frame.X)/canvas.Frame.Width);
            s.Y=(int)Math.Round(100*(1-(e.Y-canvas.Frame.Y)/canvas.Frame.Height));Sync();}};
        Sync();
    }
    void Queue(){delay.Stop();delay.Start();}
    void Sync(){loading=true;try{foreach(var a in sync)a();}finally{loading=false;}RefreshLayout();}
    void RefreshLayout(){
        delay.Stop();
        try{
            var l=new Layout(s);ResultLayout=l;
            status.ForeColor=Mint;
            status.Text=$"{s.Span} × {s.Height} mm    /    {s.Count} panels    /    "+
                (s.Form==FormType.Perforated?$"{l.Total:N0} holes    /    {l.Open:F2}% open":$"{s.Form}   •   intensity map")+
                Environment.NewLine+"Click preview to move focus.   •   All dimensions in mm.";
        }catch(Exception ex){ResultLayout=null;status.ForeColor=Color.Salmon;status.Text=ex.Message;}
        canvas.Data=ResultLayout;canvas.Invalidate();
        build.Enabled=ResultLayout!=null;export.Enabled=build.Enabled&&s.Form==FormType.Perforated;
    }
    protected override void Dispose(bool disposing){if(disposing)delay.Dispose();base.Dispose(disposing);}
    sealed class Canvas:Panel
    {
        public Layout Data;
        public RectangleF Frame {get;private set;}
        public Canvas(){DoubleBuffered=true;ResizeRedraw=true;Cursor=Cursors.Cross;}
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);var l=Data;if(l==null)return;var s=l.S;
            float k=Math.Min((Width-55f)/s.Span,(Height-55f)/s.Height);if(k<=0)return;
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            Frame=new RectangleF((Width-k*s.Span)/2,(Height-k*s.Height)/2,k*s.Span,k*s.Height);
            using var paper=new SolidBrush(Color.FromArgb(47,65,78));
            using var dots=new LinearGradientBrush(Frame,Color.FromArgb(255,243,202),Color.FromArgb(241,174,95),90f);
            for(int i=0;i<s.Count;i++){
                float x=Frame.X+k*i*(s.Width+s.Joint);
                g.FillRectangle(paper,x,Frame.Top,s.Width*k,s.Height*k);
                foreach(var h in l.Panels[i]){
                    float cx=x+(float)h.X*k,cy=Frame.Bottom-(float)h.Z*k;
                    if(s.Form==FormType.Perforated){float r=(float)h.R*k;g.FillEllipse(dots,cx-r,cy-r,2*r,2*r);}
                    else{
                        float w=s.Pitch*k*.92f,ht=s.Form==FormType.Fins?Frame.Height:w;
                        using var b=new SolidBrush(Color.FromArgb(20+(int)(235*h.R),Mint));
                        g.FillRectangle(b,cx-w/2,cy-ht/2,w,ht);
                    }
                }
            }
        }
    }
}
