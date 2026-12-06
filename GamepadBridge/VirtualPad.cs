using GamepadBridge.Core;
using HIDMaestro;

namespace GamepadBridge;

internal sealed class VirtualPad : IDisposable
{
    private readonly HMContext context;
    private readonly HMController controller;
    private readonly HMProfile profile;
    private Pad? last;
    private static readonly Pad Neutral = new(0, 0, 0, 0, 0, 0, 0);
    private static readonly (ushort Mask, HMButton Button)[] Buttons =
    [
        (0x1000, HMButton.A), (0x2000, HMButton.B), (0x4000, HMButton.X), (0x8000, HMButton.Y),
        (0x0100, HMButton.LeftBumper), (0x0200, HMButton.RightBumper), (0x0020, HMButton.Back),
        (0x0010, HMButton.Start), (0x0040, HMButton.LeftStick), (0x0080, HMButton.RightStick)
    ];

    public VirtualPad()
    {
        if (!HMContext.IsUsbipBackendAvailable)
            throw new InvalidOperationException("Saída indisponível. O transporte USB/IP do HIDMaestro não está instalado.");

        context = new HMContext(HMBackend.Usbip);
        try
        {
            context.LoadDefaultProfiles();
            profile = context.GetProfile("xbox-360-wired") ?? throw new InvalidOperationException("Perfil Xbox ausente.");
            controller = context.CreateController(profile, "gamepad-bridge", HMBackend.Usbip);
        }
        catch
        {
            context.Dispose();
            throw;
        }
        Program.Log("Saída Xbox 360 criada via USB/IP");
    }

    public void Send(Pad pad)
    {
        if (last == pad) return;
        var buttons = HMButton.None;
        foreach (var (mask, button) in Buttons)
            if ((pad.Buttons & mask) != 0) buttons |= button;

        var hat = (pad.Buttons & 15) switch
        {
            1 => HMHat.North, 9 => HMHat.NorthEast, 8 => HMHat.East, 10 => HMHat.SouthEast,
            2 => HMHat.South, 6 => HMHat.SouthWest, 4 => HMHat.West, 5 => HMHat.NorthWest,
            _ => HMHat.None
        };
        static float Unit(short value) => 0.5f + value / (value < 0 ? 65536f : 65534f);
        // The HIDMaestro standard stick inputs use the Windows HID Y convention (+Y down).
        controller.SubmitState(new HMGamepadState
        {
            Buttons = buttons,
            Hat = hat,
            Axes = HMGamepadStateHelpers.StandardAxes(profile, Unit(pad.LX), 1 - Unit(pad.LY),
                Unit(pad.RX), 1 - Unit(pad.RY), pad.LT / 255f, pad.RT / 255f)
        });
        last = pad;
    }

    public void Dispose()
    {
        try { Send(Neutral); }
        finally
        {
            try { controller.Dispose(); }
            finally { context.Dispose(); }
        }
        Program.Log("Saída Xbox 360 encerrada");
    }
}
