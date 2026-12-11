using System;
using Windows.Foundation;
using Windows.Media;
using Windows.Media.Playback;
using Windows.Storage.Streams;
using WmpSmtcBridge.Wmp;

namespace WmpSmtcBridge.Smtc
{
    internal sealed class SmtcController : IDisposable
    {
        private readonly MediaPlayer _player;
        private readonly SystemMediaTransportControls _controls;
        private readonly TypedEventHandler<SystemMediaTransportControls, SystemMediaTransportControlsButtonPressedEventArgs> _buttonHandler;
        private readonly TypedEventHandler<SystemMediaTransportControls, PlaybackPositionChangeRequestedEventArgs> _positionHandler;
        private bool _enabled;

        public event Action<SystemMediaTransportControlsButton> ButtonPressed;

        public event Action<TimeSpan> PositionRequested;

        public SmtcController()
        {
            _player = new MediaPlayer();
            _player.CommandManager.IsEnabled = false;
            _controls = _player.SystemMediaTransportControls;

            _controls.IsPlayEnabled = true;
            _controls.IsPauseEnabled = true;
            _controls.IsStopEnabled = true;
            _controls.IsNextEnabled = true;
            _controls.IsPreviousEnabled = true;
            _controls.IsFastForwardEnabled = false;
            _controls.IsRewindEnabled = false;

            _buttonHandler = (sender, args) =>
            {
                var handler = ButtonPressed;
                if (handler != null)
                {
                    handler(args.Button);
                }
            };
            _positionHandler = (sender, args) =>
            {
                var handler = PositionRequested;
                if (handler != null)
                {
                    handler(args.RequestedPlaybackPosition);
                }
            };

            _controls.ButtonPressed += _buttonHandler;
            _controls.PlaybackPositionChangeRequested += _positionHandler;

            _controls.PlaybackStatus = MediaPlaybackStatus.Closed;
            _controls.IsEnabled = false;
        }

        public void ShowMedia(WmpSnapshot snapshot, RandomAccessStreamReference thumbnail)
        {
            if (!_enabled)
            {
                _controls.IsEnabled = true;
                _enabled = true;
            }

            var updater = _controls.DisplayUpdater;
            updater.ClearAll();
            updater.Type = MediaPlaybackType.Music;

            var title = string.IsNullOrWhiteSpace(snapshot.Title) ? "Windows Media Player" : snapshot.Title;
            updater.MusicProperties.Title = title;
            updater.MusicProperties.Artist = snapshot.Artist ?? string.Empty;
            updater.MusicProperties.AlbumTitle = snapshot.Album ?? string.Empty;
            updater.Thumbnail = thumbnail;
            updater.Update();
        }

        public void SetPlaybackStatus(MediaPlaybackStatus status)
        {
            if (!_enabled)
            {
                return;
            }

            _controls.PlaybackStatus = status;
        }

        public void SetTimeline(double positionSeconds, double durationSeconds)
        {
            if (!_enabled || durationSeconds <= 0d)
            {
                return;
            }

            var duration = TimeSpan.FromSeconds(durationSeconds);
            var position = TimeSpan.FromSeconds(Math.Max(0d, Math.Min(positionSeconds, durationSeconds)));

            var timeline = new SystemMediaTransportControlsTimelineProperties
            {
                StartTime = TimeSpan.Zero,
                EndTime = duration,
                MinSeekTime = TimeSpan.Zero,
                MaxSeekTime = duration,
                Position = position
            };

            _controls.UpdateTimelineProperties(timeline);
        }

        public void Clear()
        {
            if (!_enabled)
            {
                return;
            }

            try
            {
                _controls.DisplayUpdater.ClearAll();
                _controls.PlaybackStatus = MediaPlaybackStatus.Closed;
                _controls.IsEnabled = false;
            }
            finally
            {
                _enabled = false;
            }
        }

        public void Dispose()
        {
            try
            {
                if (_enabled)
                {
                    _controls.IsEnabled = false;
                    _enabled = false;
                }

                _controls.ButtonPressed -= _buttonHandler;
                _controls.PlaybackPositionChangeRequested -= _positionHandler;
            }
            catch (Exception exception)
            {
                BridgeLog.Error("SMTC cleanup failed.", exception);
            }

            try
            {
                _player.Dispose();
            }
            catch (Exception exception)
            {
                BridgeLog.Error("MediaPlayer dispose failed.", exception);
            }
        }
    }
}
