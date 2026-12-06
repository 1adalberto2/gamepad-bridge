using System.Drawing.Drawing2D;
using GamepadBridge.Core;

namespace GamepadBridge;

internal sealed partial class ControllerView
{
    private OutputModel model=OutputModel.Xbox;
    private long changedAt;
    public void SetModel(OutputModel next)
    {
        if(model!=next) changedAt=Environment.TickCount64;
        model=next;
        hover=selected=-1;
        AccessibleName="Controle "+next.Name;
        Invalidate();
    }

    private static readonly Rectangle[] SonyKeys =
    [
        new(735,211,52,52),new(789,160,52,52),new(681,160,52,52),new(735,109,52,52),
        new(155,66,158,35),new(687,66,158,35),new(345,134,46,31),new(609,134,46,31),
        new(299,246,108,108),new(593,246,108,108),new(179,28,112,34),new(709,28,112,34)
    ];

    private void PaintSony(Graphics g)
    {
        bool white=model==OutputModel.DS5;
        using var body=new GraphicsPath();
        body.AddBezier(223,84,128,85,102,153,82,279);
        body.AddBezier(82,279,49,486,92,white?535:464,166,440);
        body.AddBezier(166,440,230,346,257,308,316,330);
        body.AddBezier(316,330,413,382,433,333,500,337);
        body.AddBezier(500,337,567,333,587,382,684,330);
        body.AddBezier(684,330,743,308,770,346,834,440);
        body.AddBezier(834,440,908,white?535:464,951,486,918,279);
        body.AddBezier(918,279,898,153,872,85,777,84);
        body.AddBezier(777,84,632,84,620,101,500,99);
        body.AddBezier(500,99,380,101,368,84,223,84);
        body.CloseFigure();
        using var shell=new LinearGradientBrush(new Rectangle(65,75,870,420),
            white?Color.WhiteSmoke:Color.FromArgb(84,92,110),white?Color.SlateGray:Color.FromArgb(20,23,33),70);
        g.FillPath(shell,body);
        using var edge=new Pen(white?Color.LightSlateGray:Color.DimGray,3);
        g.DrawPath(edge,body);
        using var inset=new GraphicsPath();
        inset.AddBezier(352,109,418,100,582,100,648,109);
        inset.AddBezier(648,109,620,181,615,209,582,216);
        inset.AddLine(582,216,418,216);
        inset.AddBezier(418,216,385,209,380,181,352,109);
        inset.CloseFigure();
        using var light=new Pen(white?Color.DeepSkyBlue:Color.CornflowerBlue,5);
        g.DrawPath(light,inset);
        g.FillPath(white?Brushes.Gainsboro:Brushes.DarkSlateGray,inset);
        using var format=new StringFormat {Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
        using var glyph=new Font("Segoe UI Symbol",30,FontStyle.Bold,GraphicsUnit.Pixel);
        using var label=new Font("Segoe UI",13,FontStyle.Bold,GraphicsUnit.Pixel);
        for(int i=0;i<SonyKeys.Length;i++)
        {
            Rectangle r=SonyKeys[i];
            bool pressed=i switch {10=>state.LT>0,11=>state.RT>0,_=>(state.Buttons&Targets[i].Mask)!=0};
            using var cap=new LinearGradientBrush(r,pressed?Color.MediumAquamarine:Color.FromArgb(77,81,93),Color.FromArgb(16,19,28),80);
            using var path=Studio.Round(r,Math.Min(r.Height/2,i is 4 or 5 or 10 or 11 ? 12 : 52));
            g.FillPath(cap,path);
            using var ring=new Pen(pressed?Color.Aquamarine:i==hover || i==selected?Color.DeepSkyBlue:Color.DimGray,3);
            g.DrawPath(ring,path);
            if(i is 8 or 9)
            {
                int dx=(i==8?state.LX:state.RX)*13/32768,dy=(i==8?state.LY:state.RY)*13/32768;
                g.FillEllipse(Brushes.DarkSlateGray,r.X+14+dx,r.Y+14-dy,80,80);
                g.DrawEllipse(edge,r.X+14+dx,r.Y+14-dy,80,80);
            }
            string text=i<4?model.Slots[i][..1]:model.Slots[i];
            Brush ink=i switch {0=>Brushes.LightSkyBlue,1=>Brushes.Salmon,2=>Brushes.Plum,3=>Brushes.Aquamarine,_=>Brushes.WhiteSmoke};
            g.DrawString(text,i<4?glyph:label,ink,r,format);
        }
        foreach(var (mask,x,y) in new[]{(1,225,139),(2,225,212),(4,190,175),(8,260,175)})
        {
            using var key=Studio.Round(new Rectangle(x-17,y-14,34,28),6);
            g.FillPath((state.Buttons&mask)!=0?Brushes.Aquamarine:Brushes.DarkSlateGray,key);
        }
    }
}
