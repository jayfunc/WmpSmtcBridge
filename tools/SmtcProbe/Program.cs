using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Windows.Media.Control;
using Windows.Storage.Streams;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        var command = args.Length > 0 ? args[0].ToLowerInvariant() : "list";
        var targetFilter = args.Length > 1 ? args[1] : null;
        var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        var sessions = manager.GetSessions();

        Console.WriteLine("sessions=" + sessions.Count);
        foreach (var session in sessions)
        {
            var info = session.GetPlaybackInfo();
            Console.WriteLine("SOURCE " + session.SourceAppUserModelId);
            Console.WriteLine("  status=" + info.PlaybackStatus);
            try
            {
                var props = await session.TryGetMediaPropertiesAsync();
                Console.WriteLine("  title=" + props.Title);
                Console.WriteLine("  artist=" + props.Artist);
                Console.WriteLine("  album=" + props.AlbumTitle);
                Console.WriteLine("  art=" + (props.Thumbnail == null ? "<null>" : "present"));
            }
            catch (Exception exception)
            {
                Console.WriteLine("  props error: " + exception.Message);
            }

            var timeline = session.GetTimelineProperties();
            Console.WriteLine("  position=" + timeline.Position + " end=" + timeline.EndTime);
        }

        if (command == "list")
        {
            return 0;
        }

        var candidates = targetFilter == null
            ? sessions
            : sessions.Where(s => s.SourceAppUserModelId.IndexOf(targetFilter, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();

        if (candidates.Count != 1)
        {
            Console.WriteLine("expected exactly one session matching '" + (targetFilter ?? "<any>") + "', found " + candidates.Count);
            return 1;
        }

        var target = candidates[0];
        if (command == "art")
        {
            if (args.Length < 3)
            {
                Console.WriteLine("art requires an output path");
                return 2;
            }

            var props = await target.TryGetMediaPropertiesAsync();
            if (props.Thumbnail == null)
            {
                Console.WriteLine("no artwork");
                return 3;
            }

            using (var stream = await props.Thumbnail.OpenReadAsync())
            using (var file = File.Create(args[2]))
            {
                await stream.AsStreamForRead().CopyToAsync(file);
            }

            Console.WriteLine("saved " + new FileInfo(args[2]).Length + " bytes");
            return 0;
        }

        if (command == "seek")
        {
            if (args.Length < 3)
            {
                Console.WriteLine("seek requires seconds");
                return 2;
            }

            var seconds = double.Parse(args[2]);
            var seekResult = await target.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(seconds).Ticks);
            Console.WriteLine("seek to " + seconds + "s result=" + seekResult);
            return seekResult ? 0 : 3;
        }

        bool result;
        switch (command)
        {
            case "toggle":
                result = await target.TryTogglePlayPauseAsync();
                break;
            case "play":
                result = await target.TryPlayAsync();
                break;
            case "pause":
                result = await target.TryPauseAsync();
                break;
            case "stop":
                result = await target.TryStopAsync();
                break;
            case "next":
                result = await target.TrySkipNextAsync();
                break;
            case "prev":
                result = await target.TrySkipPreviousAsync();
                break;
            default:
                Console.WriteLine("unknown command: " + command);
                return 2;
        }

        Console.WriteLine(command + " on " + target.SourceAppUserModelId + " result=" + result);
        return result ? 0 : 3;
    }
}
