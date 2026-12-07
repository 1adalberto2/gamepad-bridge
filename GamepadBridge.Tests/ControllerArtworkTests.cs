using System.Drawing;
using GamepadBridge.Core;

namespace GamepadBridge.Tests;

public class ControllerArtworkTests
{
    [Theory]
    [InlineData("dualshock-3", false,409,200)]
    [InlineData("dualshock-4-v2", false,413,179)]
    [InlineData("dualsense", false,408,172)]
    [InlineData("xbox-360-wired", true,399,201)]
    public void SouthButtonTracksDisplayScaleAndReturnsToNeutral(string id,bool classic,int cx,int cy)
    {
        using var view=new ControllerView();
        view.SetModel(OutputModel.Find(id),classic);
        // Finish the model-change fade before comparing neutral and pressed frames.
        Thread.Sleep(155);
        foreach(int dpi in new[]{96,120,144,192})
        {
            float multiplier=dpi/96f;
            view.Size=new Size((int)(500*multiplier),(int)(300*multiplier));
            float scale=Math.Min(view.Width/1000f,view.Height/550f);
            var point=new Point((int)((view.Width-1000*scale)/2+(110+cx*780f/500)*scale),
                (int)((view.Height-550*scale)/2+(15+cy*520f/400)*scale));
            Assert.Equal(0,view.Hit(point));
            using var frame=new Bitmap(view.Width,view.Height);
            frame.SetResolution(dpi,dpi);
            var neutral=new Pad(0,0,0,0,0,0,0);
            Color Pixel(Pad state)
            {
                view.Display(state);
                view.DrawToBitmap(frame,view.ClientRectangle);
                return frame.GetPixel(point.X,point.Y);
            }
            var idle=Pixel(neutral);
            Assert.NotEqual(idle,Pixel(neutral with { Buttons=0x1000 }));
            Assert.Equal(idle,Pixel(neutral));
        }
    }
}
