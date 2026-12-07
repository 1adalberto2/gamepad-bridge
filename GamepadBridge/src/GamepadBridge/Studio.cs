using System.Drawing.Drawing2D;

namespace GamepadBridge;

internal static class Studio
{
    public static readonly Color Canvas = Color.FromArgb(14,20,30);
    public static readonly Color Panel = Color.FromArgb(25,36,51);
    public static readonly Color Line = Color.FromArgb(53,71,89);
    public static readonly Color Accent = Color.FromArgb(107,221,230);
    public static readonly Color Muted = Color.FromArgb(167,185,204);
    public static readonly Color Green = Color.FromArgb(123,230,178);

    public static Label Caption(string title) => new() { Text = title, AutoSize = true,
        Font = new Font("Segoe UI Semibold",10), ForeColor = Muted, BackColor = Color.Transparent,
        Margin = new Padding(1,0,0,7) };

    public static GraphicsPath Round(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        int d = radius*2;
        path.AddArc(bounds.Left,bounds.Top,d,d,180,90);
        path.AddArc(bounds.Right-d,bounds.Top,d,d,270,90);
        path.AddArc(bounds.Right-d,bounds.Bottom-d,d,d,0,90);
        path.AddArc(bounds.Left,bounds.Bottom-d,d,d,90,90);
        path.CloseFigure();
        return path;
    }
}

internal sealed class StudioCard : FlowLayoutPanel
{
    public StudioCard()
    {
        DoubleBuffered=true;
        ResizeRedraw=true;
        AutoSize=true;
        FlowDirection=FlowDirection.TopDown;
        WrapContents=false;
        BackColor=Studio.Canvas;
        Padding=new Padding(19,15,19,16);
        Margin=new Padding(0,0,0,14);
    }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Studio.Canvas);
        if(Width<30 || Height<30) return;
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using var outline=Studio.Round(new Rectangle(1,1,Width-4,Height-5),12);
        using var fill=new LinearGradientBrush(ClientRectangle,Studio.Panel,Color.FromArgb(21,30,44),20);
        using var edge=new Pen(Studio.Line);
        e.Graphics.FillPath(fill,outline);
        e.Graphics.DrawPath(edge,outline);
    }
}

internal sealed class AxisMeter : Control
{
    private readonly short[] values=new short[4];
    private static readonly string[] Names=["LX","LY","RX","RY"];
    public AxisMeter() { DoubleBuffered=true; Height=106; BackColor=Studio.Panel; AccessibleName="Posição dos analógicos mapeados"; }
    public void UpdateValues(short lx,short ly,short rx,short ry)
    {
        if(values[0]==lx && values[1]==ly && values[2]==rx && values[3]==ry) return;
        values[0]=lx; values[1]=ly; values[2]=rx; values[3]=ry; Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        for(int i=0;i<4;i++)
        {
            int y=5+i*25, width=Math.Max(2,Width-118), mid=46+width/2;
            int end=mid+(int)(values[i]/32768f*width/2);
            TextRenderer.DrawText(e.Graphics,Names[i],Font,new Point(4,y),Studio.Muted);
            using var track=new SolidBrush(Studio.Line);
            using var fill=new SolidBrush(Studio.Accent);
            e.Graphics.FillRectangle(track,46,y+7,width,5);
            e.Graphics.FillRectangle(fill,Math.Min(mid,end),y+6,Math.Max(2,Math.Abs(end-mid)),7);
            TextRenderer.DrawText(e.Graphics,values[i].ToString(),Font,new Point(Width-65,y),Color.WhiteSmoke);
        }
    }
}
internal sealed class StudioSwitch : CheckBox
{
    public StudioSwitch()
    {
        AutoSize=false;
        Size=new Size(330,38);
        Cursor=Cursors.Hand;
        BackColor=Studio.Panel;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer,true);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using var track=Studio.Round(new Rectangle(3,9,40,20),10);
        using var fill=new SolidBrush(Checked ? Studio.Accent : Studio.Line);
        e.Graphics.FillPath(fill,track);
        e.Graphics.FillEllipse(Checked ? Brushes.MidnightBlue : Brushes.WhiteSmoke,Checked ? 25 : 6,12,14,14);
        TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(53,0,Width-54,Height),
            Enabled ? ForeColor : Studio.Muted,TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        if(Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics,ClientRectangle,ForeColor,BackColor);
    }
}
