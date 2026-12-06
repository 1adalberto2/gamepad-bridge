using System.Text.Json;

namespace GamepadBridge.Core;

public record Raw(short[] Axes, bool[] Buttons, byte Hat)
{
    public static Raw Neutral { get; } = new([], [], 0);
}

public record Axis(int Index, int Min = -32768, int Center = 0, int Max = 32767,
    int DeadZone = 3500, bool Invert = false)
{
    public short Read(Raw input)
    {
        if ((uint)Index >= input.Axes.Length) return 0;
        int delta = input.Axes[Index] - Center;
        int span = delta < 0 ? Center - Min : Max - Center;
        if (Math.Abs(delta) <= DeadZone) return 0;
        double ratio = Math.Clamp((Math.Abs(delta) - DeadZone) / (double)(span - DeadZone), 0, 1);
        bool negative = (delta < 0) != Invert;
        return (short)Math.Round(ratio * (negative ? -32768 : 32767));
    }

    public bool Valid => Index is >= 0 and < 256 && Min >= -32768 && Max <= 32767 &&
        Min < Center && Center < Max && DeadZone >= 0 &&
        DeadZone < Math.Min(Center - Min, Max - Center);
}

public record Pad(short LX, short LY, short RX, short RY, ushort Buttons, byte LT, byte RT);

public record Profile(Axis[] Axes, int[] Buttons, int Version = 1)
{
    public static Profile Default() => new(
        [new(0), new(1, Invert: true), new(2), new(3, Invert: true)],
        [1, 2, 0, 3, 4, 5, 8, 9, 10, 11, 6, 7]);

    public bool Valid => Version == 1 && Axes is { Length: 4 } &&
        Axes.All(axis => axis is { Valid: true }) &&
        Buttons is { Length: 12 } && Buttons.All(index => index is >= -1 and < 256) &&
        Buttons.Where(index => index >= 0).Distinct().Count() == Buttons.Count(index => index >= 0);

    private static readonly ushort[] Masks =
        [0x1000, 0x2000, 0x4000, 0x8000, 0x0100, 0x0200, 0x0020, 0x0010, 0x0040, 0x0080];

    public Profile Bind(int slot, int physical)
    {
        if ((uint)slot >= Buttons.Length || physical is < 0 or > 255) throw new ArgumentOutOfRangeException();
        var next = (int[])Buttons.Clone();
        int other = Array.IndexOf(next, physical);
        if (other >= 0) next[other] = next[slot];
        next[slot] = physical;
        return this with { Buttons = next };
    }

    public Pad Map(Raw input)
    {
        bool Pressed(int slot) => (uint)Buttons[slot] < input.Buttons.Length && input.Buttons[Buttons[slot]];
        // SDL hat flags and XInput D-pad flags use different bit ordering.
        ushort buttons = (ushort)((input.Hat & 1) | ((input.Hat & 2) << 2) |
            ((input.Hat & 4) >> 1) | ((input.Hat & 8) >> 1));
        for (int i = 0; i < Masks.Length; i++)
            if (Pressed(i)) buttons |= Masks[i];

        return new(Axes[0].Read(input), Axes[1].Read(input), Axes[2].Read(input), Axes[3].Read(input),
            buttons, Pressed(10) ? (byte)255 : (byte)0, Pressed(11) ? (byte)255 : (byte)0);
    }

    public static Profile Load(string path)
    {
        var profile = JsonSerializer.Deserialize<Profile>(File.ReadAllText(path));
        return profile is { Valid: true } ? profile : throw new InvalidDataException("Perfil inválido.");
    }

    public void Save(string path)
    {
        if (!Valid) throw new InvalidDataException("Confira os limites dos eixos e os botões repetidos.");
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, path, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }
}
