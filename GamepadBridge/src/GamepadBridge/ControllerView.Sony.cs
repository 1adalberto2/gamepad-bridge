using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using GamepadBridge.Core;

namespace GamepadBridge;

internal sealed partial class ControllerView
{
    // Authored against a 500 x 400 coordinate grid. The image itself retains its 3:2 aspect.
    private sealed record Skin(string Asset, Point[] Centers, Size[] Sizes, Point[] Dpad)
    {
        private Bitmap? bitmap;
        public Bitmap Image
        {
            get
            {
                if(bitmap is not null) return bitmap;
                using var stream=typeof(ControllerView).Assembly.GetManifestResourceStream($"art.{Asset}.png")!;
                using var original=new Bitmap(stream);
                return bitmap=new Bitmap(original);
            }
        }
    }

    private static Size[] Sizes(int face,int shoulder,int start,int stick,int trigger) =>
        [new(face,face),new(face,face),new(face,face),new(face,face),
         new(shoulder,18),new(shoulder,18),new(start,22),new(start,22),
         new(stick,stick),new(stick,stick),new(trigger,12),new(trigger,12)];

    private static readonly Skin PS2=new("ps2",
        [new(399,201),new(439,154),new(357,154),new(399,106),new(103,48),new(396,48),new(205,166),new(294,167),
         new(172,255),new(325,255),new(104,24),new(396,24)],Sizes(35,65,26,75,48),
        [new(102,123),new(103,185),new(80,154),new(130,154)]);
    private static readonly Skin PS3=new("ps3",
        [new(409,200),new(449,152),new(367,153),new(408,102),new(91,41),new(408,41),new(203,156),new(298,156),
         new(169,246),new(332,246),new(91,13),new(408,13)],Sizes(35,64,29,76,46),
        [new(93,124),new(93,184),new(68,154),new(119,154)]);
    private static readonly Skin PS4=new("ps4",
        [new(413,179),new(450,134),new(375,133),new(412,87),new(93,37),new(405,37),new(145,69),new(356,69),
         new(169,218),new(330,218),new(93,16),new(405,16)],Sizes(34,74,17,62,62),
        [new(89,96),new(89,166),new(62,135),new(116,135)]);
    private static readonly Skin PS5=new("ps5",
        [new(408,172),new(444,129),new(371,129),new(407,85),new(95,34),new(406,34),new(132,61),new(367,61),
         new(172,214),new(327,214),new(94,17),new(406,17)],Sizes(34,62,16,60,51),
        [new(94,99),new(94,163),new(69,129),new(122,129)]);

    private OutputModel model=OutputModel.Xbox;
    private bool ps2Layout;
    private bool connected=true;
    private long changedAt;
    private Skin? Artwork => ps2Layout ? PS2 : model==OutputModel.DS3 ? PS3 :
        model==OutputModel.DS4 ? PS4 : model==OutputModel.DS5 ? PS5 : null;
    private static readonly RectangleF ArtFrame=new(110,15,780,520);
    private static RectangleF ArtArea(Point p,Size size) => new(
        ArtFrame.X+(p.X-size.Width/2f)*ArtFrame.Width/500,
        ArtFrame.Y+(p.Y-size.Height/2f)*ArtFrame.Height/400,
        size.Width*ArtFrame.Width/500,size.Height*ArtFrame.Height/400);
    private static int HitArt(Skin skin,PointF local)
    {
        for(int i=0;i<skin.Centers.Length;i++)
            if(ArtArea(skin.Centers[i],skin.Sizes[i]).Contains(local)) return i;
        return -1;
    }
    public void SetConnected(bool next)
    {
        if(connected==next) return;
        connected=next;
        Invalidate();
    }
    public void SetModel(OutputModel next,bool usePS2=false)
    {
        if(model!=next || ps2Layout!=usePS2) changedAt=Environment.TickCount64;
        model=next;
        ps2Layout=usePS2;
        hover=selected=-1;
        AccessibleName=usePS2?"Layout DualShock 2":"Controle "+next.Name;
        Invalidate();
    }
    private void PaintArtwork(Graphics g,Skin skin)
    {
        var bitmap=skin.Image;
        g.InterpolationMode=InterpolationMode.HighQualityBilinear;
        g.DrawImage(bitmap,ArtFrame);
        for(int i=0;i<12;i++)
        {
            var area=ArtArea(skin.Centers[i],skin.Sizes[i]);
            if(i is 8 or 9)
            {
                var x=i==8?state.LX:state.RX;
                var y=i==8?state.LY:state.RY;
                if(x!=0 || y!=0)
                {
                    g.FillEllipse(Brushes.Black,area);
                    var moved=area;
                    moved.Offset(x/32768f*area.Width*.15f,-y/32768f*area.Height*.15f);
                    var saved=g.Save();
                    using var clip=new GraphicsPath();
                    clip.AddEllipse(moved);
                    g.SetClip(clip,CombineMode.Intersect);
                    var translated=ArtFrame;
                    translated.Offset(moved.X-area.X,moved.Y-area.Y);
                    g.DrawImage(bitmap,translated);
                    g.Restore(saved);
                    area=moved;
                }
            }
            bool down=i switch {10=>state.LT>0,11=>state.RT>0,_=>(state.Buttons&Targets[i].Mask)!=0};
            if(down || i==hover || i==selected) Highlight(g,area,down);
        }
        for(int i=0;i<4;i++)
            if((state.Buttons&(1<<i))!=0) Highlight(g,ArtArea(skin.Dpad[i],new Size(20,23)),true);
    }
    private static void Highlight(Graphics g,RectangleF area,bool pressed)
    {
        var color=pressed?Color.Aquamarine:Color.DeepSkyBlue;
        using var glow=new SolidBrush(Color.FromArgb(55,color));
        using var rim=new Pen(color,2.5f);
        g.FillEllipse(glow,area);
        g.DrawEllipse(rim,area);
    }
}
