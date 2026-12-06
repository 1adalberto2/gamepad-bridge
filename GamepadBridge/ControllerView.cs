using System.Drawing.Drawing2D;
using GamepadBridge.Core;

namespace GamepadBridge;

internal sealed class ControllerView : Control
{
    private Pad state = new(0,0,0,0,0,0,0);
    private readonly Font labelFont = new("Segoe UI", 10, FontStyle.Bold);
    public ControllerView()
    {
        DoubleBuffered = true;
        BackColor = Color.FromArgb(26,35,45);
        AccessibleName = "Visualização do controle mapeado";
    }

    public void Display(Pad next)
    {
        if (next == state) return;
        state = next;
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) labelFont.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float scale = Math.Min(Width / 520f, Height / 265f);
        g.TranslateTransform((Width - 520*scale)/2, (Height - 265*scale)/2);
        g.ScaleTransform(scale, scale);
        using var shell = new GraphicsPath();
        shell.AddBezier(108,55, 75,60, 54,165, 52,207);
        shell.AddBezier(52,207, 49,256, 83,258, 115,216);
        shell.AddBezier(115,216, 147,169, 166,190, 200,185);
        shell.AddLine(200,185,320,185);
        shell.AddBezier(320,185, 354,190, 373,169, 405,216);
        shell.AddBezier(405,216, 437,258, 471,256, 468,207);
        shell.AddBezier(468,207, 466,165, 445,60, 412,55);
        shell.AddBezier(412,55, 350,30, 332,61, 260,57);
        shell.AddBezier(260,57, 188,61, 170,30, 108,55);
        shell.CloseFigure();
        using var paint = new LinearGradientBrush(new Point(0,45), new Point(0,245), Color.FromArgb(104,127,150), Color.FromArgb(48,62,83));
        using var shadow = new SolidBrush(Color.FromArgb(65,0,0,0));
        g.TranslateTransform(0,8);
        g.FillPath(shadow,shell);
        g.TranslateTransform(0,-8);
        paint.InterpolationColors = new ColorBlend { Positions = [0f,.14f,.5f,.86f,1f],
            Colors = [Color.FromArgb(167,188,203),Color.FromArgb(87,111,137),Color.FromArgb(56,75,99),Color.FromArgb(45,58,81),Color.FromArgb(25,33,49)] };
        g.FillPath(paint,shell);
        using var edge = new Pen(Color.FromArgb(145,169,187),2);
        g.DrawPath(edge,shell);
        using var active = new SolidBrush(Color.FromArgb(113,251,203));
        using var well = new SolidBrush(Color.FromArgb(23,33,45));
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        void Key(int x,int y,int w,int h,string title,bool pressed,Color? ink = null)
        {
            var area = new Rectangle(x-w/2,y-h/2,w,h);
            g.FillEllipse(shadow,area.X,area.Y+3,w,h);
            using var cap = new LinearGradientBrush(area, pressed ? Color.White : Color.FromArgb(68,82,100),
                pressed ? active.Color : well.Color,90f);
            g.FillEllipse(cap,area);
            using var rim = new Pen(pressed ? Color.Aquamarine : ink ?? Color.FromArgb(112,133,152),1.4f);
            g.DrawEllipse(rim,area);
            using var text = new SolidBrush(pressed ? Color.Black : ink ?? Color.WhiteSmoke);
            g.DrawString(title,labelFont,text,area,format);
        }
        bool On(int mask) => (state.Buttons & mask) != 0;
        void Stick(int x,int y,short dx,short dy,int mask,string title)
        {
            g.FillEllipse(well,x-27,y-27,54,54);
            int cx = x + (int)(dx/32768f*12), cy = y - (int)(dy/32768f*12);
            g.DrawEllipse(edge,cx-16,cy-16,32,32);
            Key(cx,cy,30,30,On(mask) ? title + "3" : title,On(mask) || dx != 0 || dy != 0);
        }
        Stick(136,102,state.LX,state.LY,64,"L");
        Stick(322,148,state.RX,state.RY,128,"R");
        Key(383,81,28,28,"Y",On(0x8000),Color.Gold);
        Key(406,104,28,28,"B",On(0x2000),Color.Salmon);
        Key(360,104,28,28,"X",On(0x4000),Color.LightSkyBlue);
        Key(383,127,28,28,"A",On(0x1000),Color.LightGreen);
        Key(200,128,24,24,"▲",On(1)); Key(200,168,24,24,"▼",On(2));
        Key(180,148,24,24,"◀",On(4)); Key(220,148,24,24,"▶",On(8));
        Key(234,94,40,25,"Voltar",On(32)); Key(286,94,46,25,"Iniciar",On(16));
        Key(129,54,52,25,"LB",On(256)); Key(391,54,52,25,"RB",On(512));
        Key(133,27,48,26,"LT",state.LT>0); Key(387,27,48,26,"RT",state.RT>0);
    }
}

