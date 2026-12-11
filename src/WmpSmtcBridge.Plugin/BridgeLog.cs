using System;
using System.IO;
using System.Threading;

namespace WmpSmtcBridge
{
    internal static class BridgeLog
    {
        private static readonly object Gate = new object();
        private static readonly string DirectoryPath =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WmpSmtcBridge");

        public static string LogPath => Path.Combine(DirectoryPath, "bridge.log");

        public static void Info(string message)
        {
            Write("INFO", message);
        }

        public static void Error(string message, Exception exception = null)
        {
            Write("ERROR", exception == null ? message : message + " :: " + exception);
        }

        private static void Write(string level, string message)
        {
            try
            {
                lock (Gate)
                {
                    Directory.CreateDirectory(DirectoryPath);

                    var file = new FileInfo(LogPath);
                    if (file.Exists && file.Length > 512 * 1024)
                    {
                        var previous = LogPath + ".1";
                        if (File.Exists(previous))
                        {
                            File.Delete(previous);
                        }

                        File.Move(LogPath, previous);
                    }

                    var line = string.Format(
                        "{0:yyyy-MM-dd HH:mm:ss.fff} [{1}] pid={2} tid={3} bitness={4} {5}{6}",
                        DateTime.Now,
                        level,
                        System.Diagnostics.Process.GetCurrentProcess().Id,
                        Thread.CurrentThread.ManagedThreadId,
                        IntPtr.Size == 8 ? "x64" : "x86",
                        message,
                        Environment.NewLine);

                    File.AppendAllText(LogPath, line);
                }
            }
            catch
            {
                // Logging must never break the host player.
            }
        }
    }
}
