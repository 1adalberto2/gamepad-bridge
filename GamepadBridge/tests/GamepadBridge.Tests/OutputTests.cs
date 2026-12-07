using GamepadBridge.Core;
using HIDMaestro;

namespace GamepadBridge.Tests;

public class OutputTests
{
    [Theory]
    [InlineData("xbox-360-wired","A")]
    [InlineData("dualshock-3","× Cruz")]
    [InlineData("dualshock-4-v2","× Cruz")]
    [InlineData("dualsense","× Cruz")]
    public void OfficialProfileEncodesTheSamePhysicalBinding(string id,string south)
    {
        var model=OutputModel.Find(id);
        Assert.Equal(id,model.Id);
        Assert.Equal(south,model.Slots[0]);
        using var context=new HMContext(HMBackend.Usbip);
        context.LoadDefaultProfiles();
        var profile=context.GetProfile(id);
        Assert.NotNull(profile);
        var custom=Profile.Default().Bind(0,4);
        var pressed=new bool[12];
        pressed[4]=true;
        pressed[custom.Buttons[10]]=true;
        var pad=custom.Map(new Raw([32767,-32768,0,0],pressed,3));
        var frame=VirtualPad.Encode(profile,pad);
        Assert.Equal(HMButton.A|HMButton.LeftTriggerClick,frame.Buttons);
        Assert.Equal(HMHat.NorthEast,frame.Hat);
        var expected=HMGamepadStateHelpers.StandardAxes(profile,1,0,.5f,.5f,1,0);
        Assert.Equal(expected,frame.Axes);
        var neutral=VirtualPad.Encode(profile,custom.Map(Raw.Neutral));
        Assert.Equal(HMButton.None,neutral.Buttons);
        Assert.Equal(HMHat.None,neutral.Hat);
        Assert.Equal(HMGamepadStateHelpers.StandardAxes(profile),neutral.Axes);
    }
}
