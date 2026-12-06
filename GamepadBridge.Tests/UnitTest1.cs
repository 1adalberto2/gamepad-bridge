using GamepadBridge.Core;

namespace GamepadBridge.Tests;

public class ProfileTests
{
    [Fact]
    public void BindingSwapsOccupiedButtonsWithoutChangingOriginalProfile()
    {
        var original = Profile.Default();
        var updated = original.Bind(0, original.Buttons[1]);
        Assert.True(updated.Valid);
        Assert.Equal(original.Buttons[1], updated.Buttons[0]);
        Assert.Equal(original.Buttons[0], updated.Buttons[1]);
        Assert.Equal(updated.Buttons, updated.Bind(0, updated.Buttons[0]).Buttons);
    }

    [Theory]
    [InlineData(-32768, -32768)]
    [InlineData(-3500, 0)]
    [InlineData(0, 0)]
    [InlineData(3500, 0)]
    [InlineData(32767, 32767)]
    public void AxisAppliesDeadZoneAndRange(short raw, short expected)
    {
        Assert.Equal(expected, new Axis(0).Read(new Raw([raw], [], 0)));
    }

    [Fact]
    public void DefaultMapsButtonTriggerAndDiagonal()
    {
        bool[] buttons = new bool[12];
        buttons[1] = buttons[6] = true;
        var mapped = Profile.Default().Map(new Raw([0, -32768, 0, 0], buttons, 3));
        Assert.Equal(new Pad(0, 32767, 0, 0, 0x1009, 255, 0), mapped);
    }

    [Fact]
    public void EmptyInputNeutralizesPreviousState()
    {
        var profile = Profile.Default();
        Assert.NotEqual(new Pad(0, 0, 0, 0, 0, 0, 0), profile.Map(new Raw([-32768], [true], 4)));
        Assert.Equal(new Pad(0, 0, 0, 0, 0, 0, 0), profile.Map(Raw.Neutral));
    }

    [Fact]
    public void ProfileRoundTripsAndRejectsInvalidUpdate()
    {
        string directory = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string path = Path.Combine(directory, "profile.json");
            var profile = Profile.Default();
            profile.Save(path);
            var invalid = profile with { Buttons = Enumerable.Repeat(1, 12).ToArray() };
            Assert.Throws<InvalidDataException>(() => invalid.Save(path));
            Assert.Equal(profile.Axes, Profile.Load(path).Axes);
            Assert.Equal(profile.Buttons, Profile.Load(path).Buttons);
            File.WriteAllText(path, """{"Version":2,"Axes":[],"Buttons":[]}""");
            Assert.Throws<InvalidDataException>(() => Profile.Load(path));
        }
        finally { Directory.Delete(directory, recursive: true); }
    }
}
