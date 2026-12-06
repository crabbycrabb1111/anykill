using System.IO;
using System.Windows.Media;
using System.Windows.Threading;

namespace KillAny;

internal sealed class KillAnyController : IDisposable
{
    private readonly Settings _settings;
    private readonly KillEngine _killEngine = new();
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _watchdog;

    private MediaPlayer? _soundPlayer;
    private OverlayWindow? _overlay;
    private bool _running;
    private bool _finished;
    private bool _aborted;
    private bool _videoTimerMode;
    private bool _videoFailed;
    private bool _fallbackTriggered;
    private DateTime _lastFinishedUtc = DateTime.MinValue;

    public KillAnyController(Settings settings)
    {
        _settings = settings;
        _dispatcher = Dispatcher.CurrentDispatcher;
        _watchdog = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(30)
        };
        _watchdog.Tick += Watchdog_Tick;
    }

    public void Trigger()
    {
        if (_running)
        {
            Logger.Info("Trigger ignored: sequence already running.");
            return;
        }

        if ((DateTime.UtcNow - _lastFinishedUtc).TotalSeconds < 1.0)
        {
            Logger.Info("Trigger ignored: cooldown.");
            return;
        }

        bool hasSound = !string.IsNullOrWhiteSpace(_settings.SoundPath);
        bool hasVideo = !string.IsNullOrWhiteSpace(_settings.VideoPath);

        Logger.Info("=== TRIGGER ===");
        Logger.Info($"Media: sound={hasSound}, video={hasVideo}, volume={_settings.Volume}");

        _running = true;
        _finished = false;
        _aborted = false;
        _fallbackTriggered = false;
        _videoFailed = false;
        _videoTimerMode = !hasSound;

        try
        {
            _overlay?.CloseOverlay();
        }
        catch
        {
            // Clear anything left over from a previous overlay window.
        }

        _overlay = null;

        if (!hasSound && !hasVideo)
        {
            StartKillOnly("Both media files are missing");
            return;
        }

        try
        {
            _overlay = new OverlayWindow(_settings);
            _overlay.VideoFinished += OnVideoFinished;
            _overlay.VideoFailed += OnVideoFailed;
            _overlay.VideoOpened += OnVideoOpened;
            _overlay.Show();

            if (hasVideo)
            {
                _overlay.StartVideo(
                    _settings.VideoPath,
                    mute: hasSound ? _settings.MuteVideo : false,
                    loop: hasSound);
            }

            if (hasSound)
            {
                SetWatchdog(TimeSpan.FromSeconds(30));
                StartSound();
            }
            else
            {
                SetWatchdog(TimeSpan.FromSeconds(60));
                Logger.Info("No sound file; video is the timer.");
            }
        }
        catch (Exception ex)
        {
            Logger.Error("Overlay sequence setup failed", ex);
            try
            {
                _overlay?.CloseOverlay();
            }
            catch
            {
                // Ignore.
            }

            _overlay = null;
            StartKillOnly("Overlay setup failed");
        }
    }

    private void StartSound()
    {
        DisposeSound();

        var player = new MediaPlayer
        {
            Volume = _settings.Volume / 100.0
        };

        _soundPlayer = player;
        player.MediaOpened += Sound_MediaOpened;
        player.MediaEnded += Sound_MediaEnded;
        player.MediaFailed += Sound_MediaFailed;

        try
        {
            player.Open(new Uri(Path.GetFullPath(_settings.SoundPath), UriKind.Absolute));
            player.Play();
            Logger.Info($"Sound started: {_settings.SoundPath}");
        }
        catch (Exception ex)
        {
            Logger.Error("Sound could not be started", ex);
            TryVideoFallback("sound start failed");
        }
    }

    private void Sound_MediaOpened(object? sender, EventArgs e)
    {
        if (_finished || _aborted || _soundPlayer is null)
            return;

        TimeSpan duration = _soundPlayer.NaturalDuration.HasTimeSpan
            ? _soundPlayer.NaturalDuration.TimeSpan
            : TimeSpan.Zero;

        Logger.Info($"Sound opened, duration={duration}");

        if (duration > TimeSpan.Zero)
            SetWatchdog(duration + TimeSpan.FromSeconds(2.5));
    }

    private void Sound_MediaEnded(object? sender, EventArgs e)
    {
        if (_finished || _aborted)
            return;

        Logger.Info("Sound ended.");
        QueueFinish("sound ended");
    }

    private void Sound_MediaFailed(object? sender, ExceptionEventArgs e)
    {
        Logger.Error("Sound playback failed", e.ErrorException);
        if (_finished || _aborted)
            return;

        try
        {
            _dispatcher.BeginInvoke(
                DispatcherPriority.Normal,
                new Action(() => TryVideoFallback("sound failed")));
        }
        catch (Exception ex)
        {
            Logger.Error("Could not queue sound fallback", ex);
            TryVideoFallback("sound failed");
        }
    }

    private void TryVideoFallback(string reason)
    {
        if (_finished || _aborted || _fallbackTriggered)
            return;

        _fallbackTriggered = true;
        DisposeSound();

        if (!_videoTimerMode && !_videoFailed && !string.IsNullOrWhiteSpace(_settings.VideoPath) && _overlay is not null)
        {
            _videoTimerMode = true;
            Logger.Warn($"{reason}; video becomes the timer.");
            SetWatchdog(TimeSpan.FromSeconds(120));
            _overlay.UseVideoAsTimer(unmute: true);
        }
        else
        {
            Logger.Warn($"{reason}; no usable video timer, finishing now.");
            QueueFinish("speaker fallback failed");
        }
    }

    private void OnVideoFinished()
    {
        if (_finished || _aborted)
            return;

        if (_videoTimerMode)
            QueueFinish("video ended");
    }

    private void OnVideoFailed()
    {
        _videoFailed = true;
        Logger.Warn("Overlay reported video failure.");

        if (_videoTimerMode && !_finished && !_aborted)
            QueueFinish("video failed");
    }

    private void OnVideoOpened(TimeSpan duration)
    {
        if (_finished || _aborted)
            return;

        Logger.Info($"Video duration reported: {duration}");

        if (_videoTimerMode && duration > TimeSpan.Zero)
            SetWatchdog(duration + TimeSpan.FromSeconds(3));
    }

    private void SetWatchdog(TimeSpan interval)
    {
        if (interval <= TimeSpan.Zero)
            interval = TimeSpan.FromSeconds(30);
        if (interval > TimeSpan.FromMinutes(15))
            interval = TimeSpan.FromMinutes(15);

        _watchdog.Stop();
        _watchdog.Interval = interval;
        _watchdog.Start();
    }

    private void Watchdog_Tick(object? sender, EventArgs e)
    {
        if (_finished || _aborted)
            return;

        Logger.Warn("Watchdog fired; finishing sequence.");
        QueueFinish("watchdog");
    }

    private void QueueFinish(string reason)
    {
        if (_finished || _aborted)
            return;

        try
        {
            _dispatcher.BeginInvoke(
                DispatcherPriority.Normal,
                new Action(() => Finish(reason)));
        }
        catch (Exception ex)
        {
            Logger.Error("Could not queue finish", ex);
            Finish(reason);
        }
    }

    private void Finish(string reason)
    {
        if (_finished || _aborted)
            return;

        _finished = true;
        _watchdog.Stop();
        DisposeSound();

        Logger.Info($"Presentation finished ({reason}). Killing AnyDesk.");

        OverlayWindow? overlay = _overlay;
        _overlay = null;

        try
        {
            overlay?.KeepLastFrame();
        }
        catch
        {
            // Ignore.
        }

        Task killTask = Task.Run(() =>
        {
            try
            {
                _killEngine.KillAnyDesk();
            }
            catch (Exception ex)
            {
                Logger.Error("Kill engine crashed", ex);
            }
        });

        _ = CompleteAfterKillAsync(overlay, killTask);
    }

    private async Task CompleteAfterKillAsync(OverlayWindow? overlay, Task killTask)
    {
        try
        {
            await Task.Delay(900).ConfigureAwait(false);

            await _dispatcher.InvokeAsync(() =>
            {
                try
                {
                    overlay?.CloseOverlay();
                }
                catch (Exception ex)
                {
                    Logger.Error("Overlay close failed", ex);
                }
            });
        }
        catch (Exception ex)
        {
            Logger.Error("Overlay close scheduling failed", ex);
        }

        try
        {
            await killTask.ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Logger.Error("Kill task failed", ex);
        }

        try
        {
            await _dispatcher.InvokeAsync(() =>
            {
                _running = false;
                _lastFinishedUtc = DateTime.UtcNow;
                Logger.Info("Sequence complete; ready for next trigger.");
            });
        }
        catch
        {
            // The application may be shutting down.
        }
    }

    private void StartKillOnly(string reason)
    {
        _finished = true;
        _watchdog.Stop();
        DisposeSound();

        Logger.Warn($"Skipping media ({reason}); killing AnyDesk now.");

        Task killTask = Task.Run(() =>
        {
            try
            {
                _killEngine.KillAnyDesk();
            }
            catch (Exception ex)
            {
                Logger.Error("Kill engine crashed", ex);
            }
        });

        _ = CompleteKillOnlyAsync(killTask);
    }

    private async Task CompleteKillOnlyAsync(Task killTask)
    {
        try
        {
            await killTask.ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Logger.Error("Kill-only task failed", ex);
        }

        try
        {
            await _dispatcher.InvokeAsync(() =>
            {
                _running = false;
                _lastFinishedUtc = DateTime.UtcNow;
                Logger.Info("Kill-only sequence complete.");
            });
        }
        catch
        {
            // The application may be shutting down.
        }
    }

    private void DisposeSound()
    {
        MediaPlayer? player = _soundPlayer;
        _soundPlayer = null;

        if (player is null)
            return;

        try
        {
            player.MediaOpened -= Sound_MediaOpened;
            player.MediaEnded -= Sound_MediaEnded;
            player.MediaFailed -= Sound_MediaFailed;
            player.Stop();
            player.Close();
        }
        catch
        {
            // Ignore.
        }
    }

    public void Abort()
    {
        if (_aborted)
            return;

        if (!_running && _overlay is null)
            return;

        _aborted = true;
        _finished = true;
        _watchdog.Stop();
        DisposeSound();

        OverlayWindow? overlay = _overlay;
        _overlay = null;

        try
        {
            overlay?.CloseOverlay();
        }
        catch (Exception ex)
        {
            Logger.Error("Overlay close on abort failed", ex);
        }

        _running = false;
        Logger.Info("Sequence aborted by user.");
    }

    public void Dispose()
    {
        try
        {
            Abort();
        }
        catch
        {
            // Ignore.
        }

        _watchdog.Tick -= Watchdog_Tick;
        _watchdog.Stop();
        DisposeSound();
    }
}
