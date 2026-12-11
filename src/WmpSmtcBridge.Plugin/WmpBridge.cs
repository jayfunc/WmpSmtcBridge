using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using Windows.Media;
using WmpSmtcBridge.Artwork;
using WmpSmtcBridge.Native;
using WmpSmtcBridge.Smtc;
using WmpSmtcBridge.Wmp;

namespace WmpSmtcBridge
{
    internal sealed class WmpBridge : IDisposable
    {
        private const string WindowClassName = "WmpSmtcBridge.HiddenWindow";
        private const uint TimerIntervalMilliseconds = 500;

        private static readonly object ClassLock = new object();
        private static readonly NativeMethods.WindowProc WindowProcDelegate = WindowProc;
        private static bool _classRegistered;
        private static WmpBridge _active;

        private readonly IntPtr _corePointer;
        private object _core;
        private IntPtr _hwnd;
        private int _windowThreadId;
        private SmtcController _smtc;
        private ArtworkProvider _artwork;
        private string _lastMediaKey = string.Empty;
        private MediaPlaybackStatus _lastStatus = (MediaPlaybackStatus)(-1);
        private double _pendingSeekSeconds = double.NaN;
        private bool _hasPublishedMedia;
        private bool _timerLogged;
        private int _consecutiveErrors;
        private DateTime _lastErrorLog = DateTime.MinValue;
        private bool _disposed;
        private bool _cleaned;

        public WmpBridge(IntPtr corePointer)
        {
            _corePointer = corePointer;
        }

        public void Start()
        {
            try
            {
                _core = Marshal.GetObjectForIUnknown(_corePointer);
                BridgeLog.Info("IWMPCore attached on tid=" + Thread.CurrentThread.ManagedThreadId);

                CreateHiddenWindow();

                _artwork = new ArtworkProvider();
                _smtc = new SmtcController();
                _smtc.ButtonPressed += OnSmtcButtonPressed;
                _smtc.PositionRequested += OnSmtcPositionRequested;

                Poll();
            }
            catch (Exception exception)
            {
                BridgeLog.Error("Bridge start failed.", exception);
                Dispose();
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            if (_hwnd != IntPtr.Zero && _windowThreadId != Thread.CurrentThread.ManagedThreadId)
            {
                var delivered = SendShutdownToWindow();
                if (!delivered)
                {
                    DisposeCore();
                }
            }
            else
            {
                DisposeCore();
            }
        }

        private static void EnsureWindowClassRegistered()
        {
            lock (ClassLock)
            {
                if (_classRegistered)
                {
                    return;
                }

                var windowClass = new NativeMethods.WindowClassEx
                {
                    Size = (uint)Marshal.SizeOf(typeof(NativeMethods.WindowClassEx)),
                    WindowProc = Marshal.GetFunctionPointerForDelegate(WindowProcDelegate),
                    Instance = NativeMethods.GetModuleHandle(null),
                    ClassName = WindowClassName
                };

                var atom = NativeMethods.RegisterClassEx(ref windowClass);
                if (atom == 0)
                {
                    var error = Marshal.GetLastWin32Error();
                    if (error != 1410)
                    {
                        throw new Win32Exception(error);
                    }
                }

                _classRegistered = true;
            }
        }

        private void CreateHiddenWindow()
        {
            EnsureWindowClassRegistered();

            var instance = NativeMethods.GetModuleHandle(null);
            _hwnd = NativeMethods.CreateWindowEx(
                0,
                WindowClassName,
                "WMP SMTC Bridge",
                0,
                0,
                0,
                0,
                0,
                IntPtr.Zero,
                IntPtr.Zero,
                instance,
                IntPtr.Zero);

            if (_hwnd == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "CreateWindowEx failed.");
            }

            _windowThreadId = Thread.CurrentThread.ManagedThreadId;
            _active = this;
            NativeMethods.SetTimer(_hwnd, NativeMethods.TimerId, TimerIntervalMilliseconds, IntPtr.Zero);
            BridgeLog.Info("Hidden window created. hwnd=" + _hwnd.ToString("X") + " tid=" + _windowThreadId);
        }

        private static IntPtr WindowProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam)
        {
            var bridge = _active;
            if (bridge != null && bridge._hwnd == hwnd && !bridge._disposed)
            {
                try
                {
                    switch (message)
                    {
                        case NativeMethods.WmTimer:
                            bridge.OnTick();
                            return IntPtr.Zero;

                        case NativeMethods.WmAppButton:
                            bridge.HandleButton((SystemMediaTransportControlsButton)wParam.ToInt32());
                            return IntPtr.Zero;

                        case NativeMethods.WmAppSeek:
                            bridge.ApplyPendingSeek();
                            return IntPtr.Zero;

                        case NativeMethods.WmAppShutdown:
                            bridge.DisposeCore();
                            return IntPtr.Zero;
                    }
                }
                catch (Exception exception)
                {
                    BridgeLog.Error("Window message handler failed. message=" + message, exception);
                }
            }

            return NativeMethods.DefWindowProc(hwnd, message, wParam, lParam);
        }

        private void OnTick()
        {
            if (!_timerLogged)
            {
                _timerLogged = true;
                BridgeLog.Info("Poll timer is running.");
            }

            if (_disposed)
            {
                return;
            }

            Poll();
        }

        private void Poll()
        {
            if (_core == null || _smtc == null)
            {
                return;
            }

            WmpSnapshot snapshot;
            try
            {
                snapshot = WmpReader.Read(_core);
                _consecutiveErrors = 0;
            }
            catch (Exception exception)
            {
                HandlePollError(exception);
                return;
            }

            if (!snapshot.HasMedia)
            {
                ClearPublishedMedia();
                return;
            }

            var mediaChanged = !string.Equals(snapshot.MediaKey, _lastMediaKey, StringComparison.Ordinal);
            if (mediaChanged)
            {
                var artwork = _artwork.GetArtwork(snapshot.SourceUrl);
                _smtc.ShowMedia(snapshot, artwork);
                _lastMediaKey = snapshot.MediaKey;
                _hasPublishedMedia = true;
                BridgeLog.Info(
                    "Media changed. title='" + snapshot.Title + "' artist='" + snapshot.Artist +
                    "' album='" + snapshot.Album + "' source='" + snapshot.SourceUrl +
                    "' artwork=" + (artwork != null ? "yes" : "no"));
            }

            var status = MapPlaybackStatus(snapshot.PlayState, _lastStatus);
            if (mediaChanged || status != _lastStatus)
            {
                _smtc.SetPlaybackStatus(status);
                _lastStatus = status;
            }

            _smtc.SetTimeline(snapshot.PositionSeconds, snapshot.DurationSeconds);
        }

        private void HandlePollError(Exception exception)
        {
            _consecutiveErrors++;

            if ((DateTime.Now - _lastErrorLog).TotalSeconds >= 10)
            {
                _lastErrorLog = DateTime.Now;
                BridgeLog.Error("Polling WMP failed (" + _consecutiveErrors + " consecutive).", exception);
            }

            if (_consecutiveErrors >= 6)
            {
                ClearPublishedMedia();
            }
        }

        private void ClearPublishedMedia()
        {
            if (!_hasPublishedMedia)
            {
                return;
            }

            _hasPublishedMedia = false;
            _lastMediaKey = string.Empty;
            _lastStatus = (MediaPlaybackStatus)(-1);

            try
            {
                _smtc.Clear();
                BridgeLog.Info("No current media. SMTC session cleared.");
            }
            catch (Exception exception)
            {
                BridgeLog.Error("SMTC clear failed.", exception);
            }
        }

        private void OnSmtcButtonPressed(SystemMediaTransportControlsButton button)
        {
            if (_hwnd != IntPtr.Zero)
            {
                NativeMethods.PostMessage(_hwnd, NativeMethods.WmAppButton, new IntPtr((int)button), IntPtr.Zero);
            }
        }

        private void OnSmtcPositionRequested(TimeSpan position)
        {
            _pendingSeekSeconds = position.TotalSeconds;

            if (_hwnd != IntPtr.Zero)
            {
                NativeMethods.PostMessage(_hwnd, NativeMethods.WmAppSeek, IntPtr.Zero, IntPtr.Zero);
            }
        }

        private void HandleButton(SystemMediaTransportControlsButton button)
        {
            if (_core == null)
            {
                return;
            }

            try
            {
                dynamic wmp = _core;
                dynamic controls = wmp.controls;

                switch (button)
                {
                    case SystemMediaTransportControlsButton.Play:
                        controls.play();
                        _smtc.SetPlaybackStatus(MediaPlaybackStatus.Playing);
                        _lastStatus = MediaPlaybackStatus.Playing;
                        break;

                    case SystemMediaTransportControlsButton.Pause:
                        controls.pause();
                        _smtc.SetPlaybackStatus(MediaPlaybackStatus.Paused);
                        _lastStatus = MediaPlaybackStatus.Paused;
                        break;

                    case SystemMediaTransportControlsButton.Stop:
                        controls.stop();
                        _smtc.SetPlaybackStatus(MediaPlaybackStatus.Stopped);
                        _lastStatus = MediaPlaybackStatus.Stopped;
                        break;

                    case SystemMediaTransportControlsButton.Next:
                        controls.next();
                        break;

                    case SystemMediaTransportControlsButton.Previous:
                        controls.previous();
                        break;

                    default:
                        BridgeLog.Info("Unhandled SMTC button: " + button);
                        return;
                }

                BridgeLog.Info("SMTC button forwarded: " + button);
                Poll();
            }
            catch (Exception exception)
            {
                BridgeLog.Error("SMTC button failed: " + button, exception);
            }
        }

        private void ApplyPendingSeek()
        {
            var seconds = _pendingSeekSeconds;
            _pendingSeekSeconds = double.NaN;

            if (double.IsNaN(seconds) || _core == null)
            {
                return;
            }

            try
            {
                dynamic wmp = _core;
                wmp.controls.currentPosition = seconds;
                BridgeLog.Info("Seek forwarded: " + seconds.ToString("0.###") + "s");
                Poll();
            }
            catch (Exception exception)
            {
                BridgeLog.Error("Seek failed.", exception);
            }
        }

        private static MediaPlaybackStatus MapPlaybackStatus(int playState, MediaPlaybackStatus previous)
        {
            switch (playState)
            {
                case 3:
                    return MediaPlaybackStatus.Playing;
                case 2:
                case 10:
                    return MediaPlaybackStatus.Paused;
                case 1:
                case 8:
                    return MediaPlaybackStatus.Stopped;
                case 7:
                case 9:
                    return MediaPlaybackStatus.Changing;
                case 4:
                case 5:
                case 6:
                    return (int)previous < 0 || previous == MediaPlaybackStatus.Closed
                        ? MediaPlaybackStatus.Playing
                        : previous;
                default:
                    return (int)previous < 0 ? MediaPlaybackStatus.Stopped : previous;
            }
        }

        private bool SendShutdownToWindow()
        {
            try
            {
                var result = NativeMethods.SendMessageTimeout(
                    _hwnd,
                    NativeMethods.WmAppShutdown,
                    IntPtr.Zero,
                    IntPtr.Zero,
                    NativeMethods.SmtoAbortIfHung,
                    2000,
                    out _);

                return result != IntPtr.Zero;
            }
            catch (Exception exception)
            {
                BridgeLog.Error("Sending shutdown to window failed.", exception);
                return false;
            }
        }

        private void DisposeCore()
        {
            if (_cleaned)
            {
                return;
            }

            _cleaned = true;

            try
            {
                if (_hwnd != IntPtr.Zero)
                {
                    NativeMethods.KillTimer(_hwnd, NativeMethods.TimerId);
                    NativeMethods.DestroyWindow(_hwnd);
                    _hwnd = IntPtr.Zero;
                }
            }
            catch (Exception exception)
            {
                BridgeLog.Error("Window cleanup failed.", exception);
            }

            if (_smtc != null)
            {
                _smtc.ButtonPressed -= OnSmtcButtonPressed;
                _smtc.PositionRequested -= OnSmtcPositionRequested;
                _smtc.Dispose();
                _smtc = null;
            }

            if (_artwork != null)
            {
                _artwork.Dispose();
                _artwork = null;
            }

            if (_core != null)
            {
                try
                {
                    Marshal.FinalReleaseComObject(_core);
                }
                catch (Exception exception)
                {
                    BridgeLog.Error("Releasing IWMPCore failed.", exception);
                }

                _core = null;
            }

            if (_active == this)
            {
                _active = null;
            }

            BridgeLog.Info("Bridge disposed.");
        }
    }
}
