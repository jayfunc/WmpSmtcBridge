using System;
using System.Runtime.InteropServices;

namespace WmpSmtcBridge.Wmp
{
    internal sealed class WmpSnapshot
    {
        public bool HasMedia { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Artist { get; set; } = string.Empty;
        public string Album { get; set; } = string.Empty;
        public string SourceUrl { get; set; } = string.Empty;
        public double DurationSeconds { get; set; }
        public double PositionSeconds { get; set; }
        public int PlayState { get; set; }

        public string MediaKey =>
            (SourceUrl ?? string.Empty) + "\u001f" +
            (Title ?? string.Empty) + "\u001f" +
            (Artist ?? string.Empty) + "\u001f" +
            (Album ?? string.Empty);
    }

    internal static class WmpReader
    {
        public static WmpSnapshot Read(object core)
        {
            var snapshot = new WmpSnapshot();
            dynamic wmp = core;

            object mediaObject;
            try
            {
                mediaObject = wmp.currentMedia;
            }
            catch (COMException)
            {
                throw;
            }

            if (mediaObject == null)
            {
                snapshot.HasMedia = false;
                return snapshot;
            }

            dynamic media = mediaObject;
            snapshot.HasMedia = true;
            snapshot.Title = GetText(() => media.name);
            snapshot.SourceUrl = GetText(() => media.sourceURL);
            snapshot.Album = GetItemInfo(media, "WM/AlbumTitle");

            var artist = GetItemInfo(media, "Author");
            if (string.IsNullOrWhiteSpace(artist))
            {
                artist = GetItemInfo(media, "WM/AlbumArtist");
            }

            snapshot.Artist = artist;

            snapshot.DurationSeconds = GetDouble(() => media.duration);
            snapshot.PlayState = GetInt(() => wmp.playState);
            snapshot.PositionSeconds = GetDouble(() => wmp.controls.currentPosition);

            return snapshot;
        }

        private static string GetItemInfo(dynamic media, string attribute)
        {
            try
            {
                var value = media.getItemInfo(attribute);
                return value == null ? string.Empty : Convert.ToString(value) ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string GetText(Func<object> getter)
        {
            try
            {
                var value = getter();
                return value == null ? string.Empty : Convert.ToString(value) ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static double GetDouble(Func<object> getter)
        {
            try
            {
                var value = getter();
                return value == null ? 0d : Convert.ToDouble(value);
            }
            catch
            {
                return 0d;
            }
        }

        private static int GetInt(Func<object> getter)
        {
            try
            {
                var value = getter();
                return value == null ? 0 : Convert.ToInt32(value);
            }
            catch
            {
                return 0;
            }
        }
    }
}
