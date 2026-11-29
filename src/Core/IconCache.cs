using System;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AOToolbox.Core
{
    public class AsyncItemIcon : INotifyPropertyChanged
    {
        private ImageSource _source;
        public ImageSource Source
        {
            get { return _source; }
            set
            {
                if (!ReferenceEquals(_source, value))
                {
                    _source = value;
                    PropertyChangedEventHandler handler = PropertyChanged;
                    if (handler != null)
                    {
                        handler(this, new PropertyChangedEventArgs("Source"));
                    }
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public class IconCache
    {
        private readonly string _iconsDir;
        private readonly HttpClient _http;
        private readonly ConcurrentDictionary<string, AsyncItemIcon> _memCache;
        private readonly SemaphoreSlim _downloadSem;

        public IconCache(string baseDir, HttpClient http)
        {
            _iconsDir = Path.Combine(baseDir, "cache", "icons");
            if (!Directory.Exists(_iconsDir))
            {
                Directory.CreateDirectory(_iconsDir);
            }
            _http = http;
            _memCache = new ConcurrentDictionary<string, AsyncItemIcon>(StringComparer.OrdinalIgnoreCase);
            _downloadSem = new SemaphoreSlim(6);
        }

        public int CachedDiskFilesCount
        {
            get
            {
                try { return Directory.GetFiles(_iconsDir, "*.png").Length; }
                catch { return 0; }
            }
        }

        public void ClearDiskCache()
        {
            try
            {
                string[] files = Directory.GetFiles(_iconsDir, "*.png");
                for (int i = 0; i < files.Length; i++)
                {
                    try { File.Delete(files[i]); } catch { }
                }
            }
            catch { }
        }

        public AsyncItemIcon GetIcon(string itemId, int quality, string iconUrl)
        {
            string safeKey = string.Format("{0}_q{1}", itemId.Replace('@', '_'), quality);
            AsyncItemIcon existing;
            if (_memCache.TryGetValue(safeKey, out existing))
            {
                return existing;
            }

            AsyncItemIcon holder = new AsyncItemIcon();
            if (!_memCache.TryAdd(safeKey, holder))
            {
                return _memCache[safeKey];
            }

            string filePath = Path.Combine(_iconsDir, safeKey + ".png");
            Task.Run(async () =>
            {
                try
                {
                    byte[] bytes = null;
                    if (File.Exists(filePath))
                    {
                        bytes = File.ReadAllBytes(filePath);
                    }
                    else if (!string.IsNullOrEmpty(iconUrl))
                    {
                        await _downloadSem.WaitAsync().ConfigureAwait(false);
                        try
                        {
                            using (HttpResponseMessage resp = await _http.GetAsync(iconUrl).ConfigureAwait(false))
                            {
                                if (resp.IsSuccessStatusCode)
                                {
                                    bytes = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                                    if (bytes != null && bytes.Length > 64)
                                    {
                                        try { File.WriteAllBytes(filePath, bytes); } catch { }
                                    }
                                }
                            }
                        }
                        finally
                        {
                            _downloadSem.Release();
                        }
                    }

                    if (bytes != null && bytes.Length > 64)
                    {
                        BitmapImage bmp = new BitmapImage();
                        using (MemoryStream ms = new MemoryStream(bytes))
                        {
                            bmp.BeginInit();
                            bmp.CacheOption = BitmapCacheOption.OnLoad;
                            bmp.DecodePixelWidth = 48;
                            bmp.StreamSource = ms;
                            bmp.EndInit();
                            bmp.Freeze();
                        }

                        Application app = Application.Current;
                        if (app != null)
                        {
                            var unused = app.Dispatcher.BeginInvoke(new Action(() =>
                            {
                                holder.Source = bmp;
                            }));
                        }
                    }
                }
                catch
                {
                }
            });

            return holder;
        }
    }
}
