using GamepadBridge.Core;
using System.Text.Json;

namespace GamepadBridge;

static class Program
{
    internal static readonly string Data = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Gamepad Bridge");
    internal static readonly string LogPath = Path.Combine(Data, "bridge.log");

    internal static void Log(string message)
    {
        try
        {
            if (File.Exists(LogPath) && new FileInfo(LogPath).Length > 1_000_000)
                File.Move(LogPath, LogPath + ".old", overwrite: true);
            File.AppendAllText(LogPath, $"{DateTimeOffset.Now:O} {message}{Environment.NewLine}");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    [STAThread]
    static int Main(string[] args)
    {
        if (args is ["--check-usbip"] or ["--install-usbip"])
        {
            try
            {
                if (HIDMaestro.HMContext.IsUsbipBackendAvailable) return 0;
                if (args[0] == "--check-usbip") return 1;
                HIDMaestro.HMContext.InstallUsbipBackend();
                return HIDMaestro.HMContext.IsUsbipBackendAvailable ? 0 : 2;
            }
            catch (Exception ex) { Directory.CreateDirectory(Data); Log(ex.ToString()); return 2; }
        }
        if (args is ["--request-exit"])
        {
            try { using var signal=EventWaitHandle.OpenExisting(@"Local\GamepadBridge.Exit"); signal.Set(); }
            catch (WaitHandleCannotBeOpenedException) { }
            catch (UnauthorizedAccessException) { return 1; }
            return 0;
        }
        Directory.CreateDirectory(Data);
        if (args is ["--probe", var path])
        {
            try
            {
                using var sdl = new Sdl();
                var transitions = new List<string>();
                sdl.Changed += transitions.Add;
                var samples = new List<Raw>();
                for (int i = 0; i < 100; i++)
                {
                    samples.Add(sdl.Poll());
                    Thread.Sleep(20);
                }

                File.WriteAllText(path, JsonSerializer.Serialize(new
                {
                    sdl.Connected, sdl.Description, sdl.HatCount,
                    Last = samples[^1], DistinctStates = samples.Select(sample => JsonSerializer.Serialize(sample)).Distinct().Count(),
                    Transitions = transitions
                }, new JsonSerializerOptions { WriteIndented = true }));
                return sdl.Connected ? 0 : 1;
            }
            catch (Exception ex)
            {
                Log(ex.ToString());
                return 2;
            }
        }

        using var instance = new Mutex(true, @"Local\GamepadBridge.DragonRise", out bool first);
        if (!first) return 0;
        ApplicationConfiguration.Initialize();
        try
        {
            using var sdl = new Sdl();
            using var form = new Form1(sdl);
            using var exitSignal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\GamepadBridge.Exit");
            using var checkExit=new System.Windows.Forms.Timer { Interval=250 };
            checkExit.Tick += (_,_) => { if(exitSignal.WaitOne(0)) Application.Exit(); };
            checkExit.Start();
            Application.Run(form);
            return 0;
        }
        catch (Exception ex)
        {
            Log(ex.ToString());
            MessageBox.Show(ex.Message, "Gamepad Bridge");
            return 2;
        }
    }
}
