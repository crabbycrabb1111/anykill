using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace KillAny;

public partial class OverlayWindow : Window
{
    private readonly Settings _settings;
    private readonly DispatcherTimer _topmostTimer;

    private bool _allowClose;
    private bool _closing;
    private bool _loop;
    private bool _videoFailed;
    private string _videoPath = string.Empty;

    public event Action? VideoFinished;
    public event Action<TimeSpan>? VideoOpened;
    public event Action? VideoFailed;

    internal OverlayWindow(Settings settings)
    {
        InitializeComponent();

        _settings = settings;
        Cursor = Cursors.None;
        Video.Cursor = Cursors.None;
        ApplyInitialBounds();

        _topmostTimer = new DispatcherTimer(DispatcherPriority.Normal)
        {
            Interval = TimeSpan.FromMilliseconds(400)
        };
        _topmostTimer.Tick += (_, _) => KeepOnTop();

        Loaded += OnLoaded;
        Deactivated += OnDeactivated;
    }

    private void ApplyInitialBounds()
    {
        if (_settings.AllMonitors)
        {
            Left = SystemParameters.VirtualScreenLeft;
            Top = SystemParameters.VirtualScreenTop;
            Width = SystemParameters.VirtualScreenWidth;
            Height = SystemParameters.VirtualScreenHeight;
        }
        else
        {
            Left = 0;
            Top = 0;
            Width = SystemParameters.PrimaryScreenWidth;
            Height = SystemParameters.PrimaryScreenHeight;
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        int exStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
        NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, exStyle | NativeMethods.WS_EX_TOOLWINDOW);
        ApplyPhysicalBounds(hwnd);
    }

    private void ApplyPhysicalBounds(IntPtr hwnd)
    {
        int x;
        int y;
        int width;
        int height;

        if (_settings.AllMonitors)
        {
            x = NativeMethods.GetSystemMetrics(NativeMethods.SM_XVIRTUALSCREEN);
            y = NativeMethods.GetSystemMetrics(NativeMethods.SM_YVIRTUALSCREEN);
            width = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXVIRTUALSCREEN);
            height = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYVIRTUALSCREEN);
        }
        else
        {
            x = 0;
            y = 0;
            width = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
            height = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
        }

        if (width <= 0)
            width = 1920;
        if (height <= 0)
            height = 1080;

        NativeMethods.SetWindowPos(
            hwnd,
            NativeMethods.HWND_TOPMOST,
            x,
            y,
            width,
            height,
            NativeMethods.SWP_SHOWWINDOW | NativeMethods.SWP_NOOWNERZORDER);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _topmostTimer.Start();
        try
        {
            Activate();
            Focus();
            Keyboard.Focus(this);
        }
        catch
        {
            // The video still plays even if focus cannot be acquired.
        }
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        if (_closing)
            return;

        Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() =>
        {
            if (_closing)
                return;

            try
            {
                Activate();
            }
            catch
            {
                // The window may be closing.
            }
        }));
    }

    private void KeepOnTop()
    {
        if (_closing)
            return;

        try
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                NativeMethods.SetWindowPos(
                    hwnd,
                    NativeMethods.HWND_TOPMOST,
                    0,
                    0,
                    0,
                    0,
                    NativeMethods.SWP_NOMOVE |
                    NativeMethods.SWP_NOSIZE |
                    NativeMethods.SWP_NOACTIVATE |
                    NativeMethods.SWP_NOOWNERZORDER);
            }

            if (!IsActive)
                Activate();
        }
        catch
        {
            // Ignore during shutdown.
        }
    }

    public void StartVideo(string path, bool mute, bool loop)
    {
        _videoPath = path;
        _loop = loop;
        Video.IsMuted = mute;

        if (string.IsNullOrWhiteSpace(path))
        {
            _videoFailed = true;
            return;
        }

        try
        {
            Video.Source = new Uri(Path.GetFullPath(path), UriKind.Absolute);
            Video.Play();
        }
        catch (Exception ex)
        {
            _videoFailed = true;
            Logger.Error("Video could not be started", ex);
            VideoFailed?.Invoke();
        }
    }

    public void UseVideoAsTimer(bool unmute)
    {
        _loop = false;
        Video.IsMuted = !unmute;

        if (_videoFailed || string.IsNullOrWhiteSpace(_videoPath))
            return;

        try
        {
            Video.Position = TimeSpan.Zero;
            Video.Play();
        }
        catch (Exception ex)
        {
            Logger.Error("Video could not be restarted as timer", ex);
        }
    }

    public void KeepLastFrame()
    {
        _loop = false;
        try
        {
            Video.Pause();
        }
        catch
        {
            // The media may already be closed.
        }
    }

    public void CloseOverlay()
    {
        if (_closing)
            return;

        _closing = true;
        _allowClose = true;
        _topmostTimer.Stop();

        try
        {
            Video.Stop();
            Video.Source = null;
        }
        catch
        {
            // Ignore.
        }

        try
        {
            Close();
        }
        catch
        {
            // Ignore.
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            base.OnClosing(e);
            return;
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _closing = true;
        _topmostTimer.Stop();

        try
        {
            Video.Stop();
            Video.Source = null;
        }
        catch
        {
            // Ignore.
        }

        base.OnClosed(e);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        e.Handled = true;
        base.OnPreviewKeyDown(e);
    }

    protected override void OnPreviewKeyUp(KeyEventArgs e)
    {
        e.Handled = true;
        base.OnPreviewKeyUp(e);
    }

    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        e.Handled = true;
        base.OnPreviewMouseDown(e);
    }

    protected override void OnPreviewMouseUp(MouseButtonEventArgs e)
    {
        e.Handled = true;
        base.OnPreviewMouseUp(e);
    }

    private void Video_MediaOpened(object sender, RoutedEventArgs e)
    {
        if (_closing)
            return;

        try
        {
            Video.Play();
        }
        catch (Exception ex)
        {
            Logger.Error("Video play after open failed", ex);
        }

        TimeSpan duration = Video.NaturalDuration.HasTimeSpan
            ? Video.NaturalDuration.TimeSpan
            : TimeSpan.Zero;

        Logger.Info($"Video opened: {_videoPath}, duration={duration}");
        if (duration > TimeSpan.Zero)
            VideoOpened?.Invoke(duration);
    }

    private void Video_MediaEnded(object sender, RoutedEventArgs e)
    {
        if (_closing)
            return;

        if (_loop)
        {
            try
            {
                Video.Position = TimeSpan.Zero;
                Video.Play();
            }
            catch (Exception ex)
            {
                Logger.Error("Video loop failed", ex);
            }

            return;
        }

        Logger.Info("Video ended.");
        VideoFinished?.Invoke();
    }

    private void Video_MediaFailed(object sender, ExceptionRoutedEventArgs e)
    {
        _videoFailed = true;
        Logger.Error("Video playback failed", e.ErrorException);
        VideoFailed?.Invoke();
    }
}
