using System.Runtime.InteropServices;
using GamepadBridge.Core;

namespace GamepadBridge;

internal sealed class Sdl : IDisposable
{
    private IntPtr device;
    private uint id;
    private readonly bool initialized;
    public string Description { get; private set; } = "Controle USB desconectado";
    public bool Connected => device != IntPtr.Zero;
    public int HatCount { get; private set; }
    public event Action<string>? Changed;
    private long nextScan;

    public Sdl()
    {
        SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS", "1");
        initialized = SDL_Init(0x200);
        if (!initialized)
            throw new InvalidOperationException(Error());
    }

    public Raw Poll()
    {
        SDL_PumpEvents();
        SDL_UpdateJoysticks();
        SDL_FlushEvents(0, 0xFFFF);
        if (Connected && !SDL_JoystickConnected(device))
        {
            Close();
            Changed?.Invoke("Controle desconectado");
            return Raw.Neutral;
        }

        if (!Connected && Environment.TickCount64 >= nextScan)
        {
            nextScan = Environment.TickCount64 + 500;
            Open();
        }

        if (!Connected) return Raw.Neutral;
        var axes = new short[Math.Clamp(SDL_GetNumJoystickAxes(device), 0, 256)];
        var buttons = new bool[Math.Clamp(SDL_GetNumJoystickButtons(device), 0, 256)];
        for (int i = 0; i < axes.Length; i++) axes[i] = SDL_GetJoystickAxis(device, i);
        for (int i = 0; i < buttons.Length; i++) buttons[i] = SDL_GetJoystickButton(device, i);
        byte hat = HatCount > 0 ? SDL_GetJoystickHat(device, 0) : (byte)0;
        return new(axes, buttons, hat);
    }

    private void Open()
    {
        IntPtr ids = SDL_GetJoysticks(out int count);
        try
        {
            for (int i = 0; ids != IntPtr.Zero && i < count; i++)
            {
                uint candidate = unchecked((uint)Marshal.ReadInt32(ids, i * sizeof(uint)));
                if (SDL_GetJoystickVendorForID(candidate) != 0x0079 ||
                    SDL_GetJoystickProductForID(candidate) != 0x0006) continue;
                device = SDL_OpenJoystick(candidate);
                if (!Connected)
                {
                    Changed?.Invoke("Falha ao abrir joystick: " + Error());
                    return;
                }
                id = candidate;
                HatCount = SDL_GetNumJoystickHats(device);
                var name = Marshal.PtrToStringUTF8(SDL_GetJoystickName(device));
                ushort revision = SDL_GetJoystickProductVersion(device);
                string revisionText = revision == 0 ? "REV indisponível no SDL" : $"REV {revision:X4}";
                Description = $"{name} · 0079:0006 · {revisionText} · SDL ID {id}";
                Changed?.Invoke(Description);
                return;
            }
        }
        finally { SDL_free(ids); }
    }

    private void Close()
    {
        if (Connected) SDL_CloseJoystick(device);
        device = IntPtr.Zero;
        HatCount = 0;
        Description = "Controle USB desconectado";
    }

    public void Dispose()
    {
        Close();
        if (initialized) SDL_Quit();
    }

    private static string Error() => Marshal.PtrToStringUTF8(SDL_GetError()) ?? "Erro no SDL";
    private const string Dll = "SDL3.dll";

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)] private static extern bool SDL_Init(uint flags);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)] private static extern bool SDL_SetHint(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string key, [MarshalAs(UnmanagedType.LPUTF8Str)] string value);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_PumpEvents();
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_FlushEvents(uint min, uint max);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_UpdateJoysticks();
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_GetJoysticks(out int count);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_free(IntPtr memory);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern ushort SDL_GetJoystickVendorForID(uint id);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern ushort SDL_GetJoystickProductForID(uint id);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_OpenJoystick(uint id);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern ushort SDL_GetJoystickProductVersion(IntPtr joystick);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_GetJoystickName(IntPtr joystick);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)] private static extern bool SDL_JoystickConnected(IntPtr joystick);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_GetNumJoystickAxes(IntPtr joystick);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_GetNumJoystickButtons(IntPtr joystick);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_GetNumJoystickHats(IntPtr joystick);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern short SDL_GetJoystickAxis(IntPtr joystick, int axis);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)] private static extern bool SDL_GetJoystickButton(IntPtr joystick, int button);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern byte SDL_GetJoystickHat(IntPtr joystick, int hat);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_CloseJoystick(IntPtr joystick);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_GetError();
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_Quit();
}
