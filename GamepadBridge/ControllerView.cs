using System.Drawing.Drawing2D;
using GamepadBridge.Core;

namespace GamepadBridge;

internal sealed partial class ControllerView : Control
{
    // Coordinates on the reference photograph. Project() also places the hit targets.
    private record Target(int X, int Y, int W, int H, string Name, int Mask);
    private static readonly Target[] Targets =
    [
        new(1458,861,130,126,"A",4096), new(1576,737,128,126,"B",8192),
        new(1336,737,128,126,"X",16384), new(1458,622,128,126,"Y",32768),
        new(563,432,330,82,"LB",256), new(1437,432,330,82,"RB",512),
        new(873,737,84,86,"Voltar",32), new(1129,737,84,86,"Iniciar",16),
        new(543,743,221,223,"L3",64), new(1234,1010,221,223,"R3",128),
        new(569,330,218,96,"LT",0), new(1431,330,218,96,"RT",0)
    ];
    private static readonly Lazy<Bitmap> Face = new(RenderFace);
    private Pad state = new(0,0,0,0,0,0,0);
    private int hover = -1;
    private int selected = -1;
    public event Action<int>? Picked;

    public ControllerView()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        AccessibleName = "Controle Xbox";
        BackColor = Color.FromArgb(26,35,45);
    }

    // The upper edge recedes and the face is foreshortened toward the viewer.
    private static PointF Project(float x,float y)
    {
        float depth = (y-400)/1250f;
        return new(500+(x-1000)*(.45f+.045f*depth), 70+(y-400)*.36f);
    }

    private static Bitmap RenderFace()
    {
        using var stream = typeof(ControllerView).Assembly.GetManifestResourceStream("controller.png")!;
        using var source = new Bitmap(stream);
        var result = new Bitmap(1000,550);
        using var g = Graphics.FromImage(result);
        // Scan the silhouette, retaining interior highlights and the opening between the grips.
        for (int y=398; y<1630; y+=2)
        {
            int leftEdge=90, rightEdge=1910;
            while(leftEdge<rightEdge && source.GetPixel(leftEdge,y).R>218) leftEdge+=2;
            while(rightEdge>leftEdge && source.GetPixel(rightEdge,y).R>218) rightEdge-=2;
            void Strip(int start,int end)
            {
                if(end<=start) return;
                var left=Project(start,y);
                var right=Project(end,y+2);
                g.DrawImage(source,new RectangleF(left.X,left.Y,right.X-left.X,1.45f),
                    new RectangleF(start,y,end-start,2),GraphicsUnit.Pixel);
            }
            if(y>1200 && source.GetPixel(1000,y).R>218)
            {
                int l=1000,r=1000;
                while(l>leftEdge && source.GetPixel(l,y).R>218) l-=2;
                while(r<rightEdge && source.GetPixel(r,y).R>218) r+=2;
                Strip(leftEdge,l); Strip(r,rightEdge);
            }
            else if(y<440 && source.GetPixel(1000,y).R>218)
            {
                int l=1000,r=1000;
                while(l>leftEdge && source.GetPixel(l,y).R>218) l-=2;
                while(r<rightEdge && source.GetPixel(r,y).R>218) r+=2;
                Strip(leftEdge,l); Strip(r,rightEdge);
            }
            else Strip(leftEdge,rightEdge);
        }
        return result;
    }

    private float ScaleFactor => Math.Min(Width/1000f,Height/550f);
    private RectangleF Area(Target t)
    {
        var a=Project(t.X-t.W/2,t.Y-t.H/2);
        var b=Project(t.X+t.W/2,t.Y+t.H/2);
        return RectangleF.FromLTRB(a.X,a.Y,b.X,b.Y);
    }
    internal int Hit(Point p)
    {
        float s=ScaleFactor;
        if (s<=0) return -1;
        var local=new PointF((p.X-(Width-1000*s)/2)/s,(p.Y-(Height-550*s)/2)/s);
        if(Artwork is { } skin) return HitArt(skin,local);
        return Array.FindIndex(Targets,t=>Area(t).Contains(local));
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int next=Picked is null ? -1 : Hit(e.Location);
        Cursor=next>=0 ? Cursors.Hand : Cursors.Default;
        if (hover!=next) { hover=next; Invalidate(); }
    }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover=-1; Invalidate(); }
    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        int slot=Hit(e.Location);
        if(e.Button==MouseButtons.Left && slot>=0) Picked?.Invoke(slot);
    }
    public void SelectSlot(int slot) { selected=slot; Invalidate(); }
    public void Display(Pad next) { if(next!=state || changedAt!=0) { state=next; Invalidate(); } }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g=e.Graphics;
        float s=ScaleFactor;
        if(s<=0) return;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TranslateTransform((Width-1000*s)/2,(Height-550*s)/2);
        g.ScaleTransform(s,s);
        using var shadow=new SolidBrush(Color.FromArgb(80,0,0,0));
        g.FillEllipse(shadow,125,452,750,52);
        if(Artwork is { } skin) { PaintArtwork(g,skin); PaintTransition(g); return; }
        g.DrawImageUnscaled(Face.Value,0,0);
        using var font=new Font("Segoe UI",16,FontStyle.Bold,GraphicsUnit.Pixel);
        using var format=new StringFormat { Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center };
        for(int i=0;i<Targets.Length;i++)
        {
            var t=Targets[i];
            var r=Area(t);
            bool shoulder=i is 4 or 5 or 10 or 11;
            bool down=i switch { 10=>state.LT>0,11=>state.RT>0,_=>(state.Buttons&t.Mask)!=0 };
            if(shoulder)
            {
                using var key=new GraphicsPath();
                float h=r.Height;
                key.AddArc(r.X,r.Y,h,h,90,180);
                key.AddArc(r.Right-h,r.Y,h,h,270,180);
                key.CloseFigure();
                using var finish=new LinearGradientBrush(r,Color.FromArgb(91,99,110),Color.FromArgb(20,24,31),90);
                g.FillPath(finish,key);
                g.DrawPath(Pens.SlateGray,key);
                g.DrawString(t.Name,font,Brushes.WhiteSmoke,r,format);
            }
            if(down || i==selected || i==hover)
            {
                var color=down ? Color.Aquamarine : Color.DeepSkyBlue;
                using var glow=new SolidBrush(Color.FromArgb(65,color));
                using var rim=new Pen(color,4);
                g.FillEllipse(glow,r);
                g.DrawEllipse(rim,r);
            }
            if(i is 8 or 9)
            {
                short x=i==8?state.LX:state.RX, y=i==8?state.LY:state.RY;
                if(x!=0 || y!=0)
                    g.FillEllipse(Brushes.Aquamarine,r.X+r.Width/2+x/32768f*30-6,r.Y+r.Height/2-y/32768f*25-6,12,12);
            }
        }
        foreach(var (mask,x,y) in Directions)
            if((state.Buttons&mask)!=0)
            {
                var p=Project(x,y);
                g.FillEllipse(Brushes.Aquamarine,p.X-9,p.Y-9,18,18);
            }
        PaintTransition(g);
    }
    private void PaintTransition(Graphics g)
    {
        if(!connected)
        {
            using var shade=new SolidBrush(Color.FromArgb(90,BackColor));
            g.FillRectangle(shade,0,0,1000,550);
        }
        if(changedAt==0) return;
        long elapsed=Environment.TickCount64-changedAt;
        if(elapsed>=140) { changedAt=0; return; }
        using var veil=new SolidBrush(Color.FromArgb((int)(110*(140-elapsed)/140),BackColor));
        g.FillRectangle(veil,0,0,1000,550);
    }
    private static readonly (int,int,int)[] Directions=[(1,763,935),(2,763,1100),(4,676,1015),(8,850,1015)];
}
