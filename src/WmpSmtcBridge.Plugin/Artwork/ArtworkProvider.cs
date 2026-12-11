using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Windows.Storage.Streams;
using WmpSmtcBridge.Native;

namespace WmpSmtcBridge.Artwork
{
    internal sealed class ArtworkProvider
    {
        private const int ThumbnailSize = 512;
        private const int BiggerSizeOk = 0x1;
        private const int ThumbnailOnly = 0x8;

        private readonly Dictionary<string, ArtworkItem> _cache =
            new Dictionary<string, ArtworkItem>(StringComparer.OrdinalIgnoreCase);

        private readonly Queue<string> _order = new Queue<string>();

        public RandomAccessStreamReference GetArtwork(string sourceUrl)
        {
            var path = ToLocalPath(sourceUrl);
            if (path == null)
            {
                return null;
            }

            string key;
            try
            {
                var file = new FileInfo(path);
                if (!file.Exists)
                {
                    return null;
                }

                key = path + "|" + file.LastWriteTimeUtc.Ticks;
            }
            catch
            {
                return null;
            }

            ArtworkItem cached;
            if (_cache.TryGetValue(key, out cached))
            {
                return cached == null ? null : cached.Reference;
            }

            var item = LoadArtwork(path);
            Remember(key, item);
            return item == null ? null : item.Reference;
        }

        public void Dispose()
        {
            foreach (var item in _cache.Values)
            {
                if (item != null)
                {
                    try
                    {
                        item.Stream.Dispose();
                    }
                    catch
                    {
                    }
                }
            }

            _cache.Clear();
            _order.Clear();
        }

        private void Remember(string key, ArtworkItem item)
        {
            if (_cache.Count >= 16 && _order.Count > 0)
            {
                var oldest = _order.Dequeue();
                ArtworkItem removed;
                if (_cache.TryGetValue(oldest, out removed) && removed != null)
                {
                    try
                    {
                        removed.Stream.Dispose();
                    }
                    catch
                    {
                    }
                }

                _cache.Remove(oldest);
            }

            _cache[key] = item;
            _order.Enqueue(key);
        }

        private static ArtworkItem LoadArtwork(string path)
        {
            IntPtr itemPointer = IntPtr.Zero;
            try
            {
                var iid = typeof(IShellItemImageFactory).GUID;
                var hr = SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out itemPointer);
                if (hr != 0 || itemPointer == IntPtr.Zero)
                {
                    return null;
                }

                var factory = (IShellItemImageFactory)Marshal.GetObjectForIUnknown(itemPointer);
                IntPtr bitmapHandle;
                var imageHr = factory.GetImage(
                    new NativeMethods.Size(ThumbnailSize, ThumbnailSize),
                    BiggerSizeOk | ThumbnailOnly,
                    out bitmapHandle);

                if (imageHr != 0 || bitmapHandle == IntPtr.Zero)
                {
                    return null;
                }

                byte[] png;
                try
                {
                    using (var bitmap = System.Drawing.Image.FromHbitmap(bitmapHandle))
                    using (var memory = new MemoryStream())
                    {
                        bitmap.Save(memory, ImageFormat.Png);
                        png = memory.ToArray();
                    }
                }
                finally
                {
                    NativeMethods.DeleteObject(bitmapHandle);
                }

                if (png == null || png.Length == 0)
                {
                    return null;
                }

                var stream = new InMemoryRandomAccessStream();
                using (var writer = new DataWriter(stream))
                {
                    writer.WriteBytes(png);
                    writer.StoreAsync().AsTask().GetAwaiter().GetResult();
                    writer.DetachStream();
                }

                stream.Seek(0);
                var reference = RandomAccessStreamReference.CreateFromStream(stream);
                return new ArtworkItem(stream, reference);
            }
            catch (Exception exception)
            {
                BridgeLog.Error("Artwork load failed for " + path, exception);
                return null;
            }
            finally
            {
                if (itemPointer != IntPtr.Zero)
                {
                    Marshal.Release(itemPointer);
                }
            }
        }

        private static string ToLocalPath(string sourceUrl)
        {
            if (string.IsNullOrWhiteSpace(sourceUrl))
            {
                return null;
            }

            try
            {
                Uri uri;
                if (Uri.TryCreate(sourceUrl, UriKind.Absolute, out uri))
                {
                    return uri.IsFile ? uri.LocalPath : null;
                }
            }
            catch
            {
                return null;
            }

            return File.Exists(sourceUrl) ? sourceUrl : null;
        }

        private sealed class ArtworkItem
        {
            public ArtworkItem(InMemoryRandomAccessStream stream, RandomAccessStreamReference reference)
            {
                Stream = stream;
                Reference = reference;
            }

            public InMemoryRandomAccessStream Stream { get; }

            public RandomAccessStreamReference Reference { get; }
        }

        [ComImport]
        [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItemImageFactory
        {
            [PreserveSig]
            int GetImage(NativeMethods.Size size, int flags, out IntPtr bitmap);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHCreateItemFromParsingName(
            string path,
            IntPtr bindContext,
            ref Guid iid,
            out IntPtr item);
    }
}
