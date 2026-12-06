using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace KillAny;

public partial class App : Application
{
    private const int TriggerHotkeyId = 1;
    private const int ExitHotkeyId = 2;
    private const string MutexName = @"Local\KillAny_5F6E6A9B_1C0F_4A6E";

    private Mutex? _mutex;
    private bool _ownsMutex;
    private HotkeyHost? _hotkeyHost;
    private KillAnyController? _controller;
    private bool _shuttingDown;

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

        base.OnStartup(e);

        Logger.Init();

        _mutex = new Mutex(true, MutexName, out _ownsMutex);
        if (!_ownsMutex)
        {
            Logger.Info("Another instance is already running; exiting.");
            Shutdown();
            return;
        }

        Settings settings = Settings.Load(out string settingsPath);
        Logger.Enabled = settings.Log;

        Logger.Info("=== KillAny starting ===");
        Logger.Info($"Base directory: {AppContext.BaseDirectory}");
        Logger.Info($"Settings: {settingsPath}");
        Logger.Info($"Administrator: {NativeMethods.IsAdministrator}");
        Logger.Info($"Sound: {(settings.SoundPath.Length == 0 ? "(missing)" : settings.SoundPath)}");
        Logger.Info($"Video: {(settings.VideoPath.Length == 0 ? "(missing)" : settings.VideoPath)}");
        Logger.Info($"MuteVideo={settings.MuteVideo}, AllMonitors={settings.AllMonitors}, Volume={settings.Volume}");

        foreach (string warning in settings.Warnings)
            Logger.Warn(warning);

        if (!NativeMethods.IsAdministrator)
        {
            Logger.Error("Not running elevated.");
            MessageBox.Show(
                "KillAny must run as administrator.\n\nRight-click the executable and choose 'Run as administrator'.",
                "KillAny",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown();
            return;
        }

        bool debugPrivilege = NativeMethods.EnableDebugPrivilege(out string? debugError);
        if (debugPrivilege)
            Logger.Info("SeDebugPrivilege enabled.");
        else
            Logger.Warn($"SeDebugPrivilege could not be enabled: {debugError}");

        if (!Hotkey.TryParse(settings.Hotkey, out Hotkey triggerHotkey))
        {
            Logger.Warn($"Invalid trigger hotkey '{settings.Hotkey}'; using {Settings.DefaultHotkey}.");
            Hotkey.TryParse(Settings.DefaultHotkey, out triggerHotkey);
        }

        if (!Hotkey.TryParse(settings.ExitHotkey, out Hotkey exitHotkey))
        {
            Logger.Warn($"Invalid exit hotkey '{settings.ExitHotkey}'; using {Settings.DefaultExitHotkey}.");
            Hotkey.TryParse(Settings.DefaultExitHotkey, out exitHotkey);
        }

        _controller = new KillAnyController(settings);
        _hotkeyHost = new HotkeyHost();
        _hotkeyHost.HotkeyPressed += OnHotkeyPressed;

        bool triggerOk = _hotkeyHost.Register(TriggerHotkeyId, triggerHotkey);
        bool exitOk = _hotkeyHost.Register(ExitHotkeyId, exitHotkey);

        if (!triggerOk || !exitOk)
        {
            Logger.Error($"Hotkey registration failed: trigger={triggerOk}, exit={exitOk}");

            var message = new StringBuilder();
            message.AppendLine("Hotkeys could not be registered.");
            if (!triggerOk)
                message.AppendLine($"The trigger hotkey ({triggerHotkey}) may be in use by another application.");
            if (!exitOk)
                message.AppendLine($"The exit hotkey ({exitHotkey}) is unavailable; you can close KillAny from Task Manager.");
            message.AppendLine();
            message.AppendLine("Change the hotkey / exitHotkey values in settings.json and start KillAny again.");

            MessageBox.Show(message.ToString(), "KillAny", MessageBoxButton.OK, MessageBoxImage.Warning);

            if (!triggerOk)
            {
                Shutdown();
                return;
            }
        }

        Logger.Info($"Trigger hotkey: {triggerHotkey} ({(triggerOk ? "ok" : "failed")})");
        Logger.Info($"Exit hotkey: {exitHotkey} ({(exitOk ? "ok" : "failed")})");
        Logger.Info($"Started hidden. PID={Environment.ProcessId}");
    }

    private void OnHotkeyPressed(int id)
    {
        if (id == TriggerHotkeyId)
        {
            _controller?.Trigger();
        }
        else if (id == ExitHotkeyId)
        {
            Logger.Info("Exit hotkey pressed.");
            RequestExit();
        }
    }

    private void RequestExit()
    {
        if (_shuttingDown)
            return;

        _shuttingDown = true;

        Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(() =>
        {
            try
            {
                _controller?.Abort();
            }
            catch (Exception ex)
            {
                Logger.Error("Abort on exit failed", ex);
            }

            Shutdown();
        }));
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Logger.Error("Unhandled dispatcher exception", e.Exception);
        e.Handled = true;
        _shuttingDown = true;

        try
        {
            _controller?.Abort();
        }
        catch
        {
            // Ignore.
        }

        Shutdown(1);
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
            Logger.Error("Unhandled domain exception", exception);
        else
            Logger.Error("Unhandled domain exception (non-Exception object).");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            _controller?.Dispose();
        }
        catch
        {
            // Ignore.
        }

        try
        {
            _hotkeyHost?.Dispose();
        }
        catch
        {
            // Ignore.
        }

        Logger.Info("=== KillAny stopped ===");

        if (_ownsMutex)
        {
            try
            {
                _mutex?.ReleaseMutex();
            }
            catch
            {
                // Ignore.
            }
        }

        _mutex?.Dispose();
        _mutex = null;

        base.OnExit(e);
    }
}
