using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace TeleArchiveNative
{
    internal static class CalendarPreviewCache
    {
        private static readonly SemaphoreSlim Gate = new SemaphoreSlim(2);

        public static string VideoThumbnail(string path)
        {
            if (String.IsNullOrWhiteSpace(path) || !File.Exists(path)) return "";
            Gate.Wait();
            try
            {
                FileInfo file = new FileInfo(path);
                byte[] hash;
                using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(
                    Path.GetFullPath(path) + "|" + file.Length.ToString(CultureInfo.InvariantCulture) + "|" + file.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture)));
                string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), SettingsStore.ProfileName, "video-previews");
                Directory.CreateDirectory(directory);
                string output = Path.Combine(directory, BitConverter.ToString(hash).Replace("-", "").Substring(0, 32) + ".png");
                if (File.Exists(output)) return output;
                BitmapSource bitmap = ShellThumbnail.Load(path, 160) ?? FirstFrame(path);
                if (bitmap == null) return "";
                string temporary = output + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    PngBitmapEncoder encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(bitmap));
                    using (FileStream stream = File.Create(temporary)) encoder.Save(stream);
                    if (!File.Exists(output)) File.Move(temporary, output);
                    return output;
                }
                finally { if (File.Exists(temporary)) File.Delete(temporary); }
            }
            catch (Exception error) { PlaybackDiagnostics.Write("video preview: " + error.Message); return ""; }
            finally { Gate.Release(); }
        }

        private static BitmapSource FirstFrame(string path)
        {
            BitmapSource result = null;
            Thread thread = new Thread(delegate()
            {
                MediaPlayer player = new MediaPlayer { Volume = 0 };
                Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
                DispatcherTimer timeout = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
                Action finish = delegate { timeout.Stop(); player.Close(); dispatcher.BeginInvokeShutdown(DispatcherPriority.Normal); };
                timeout.Tick += delegate { finish(); };
                player.MediaFailed += delegate { finish(); };
                player.MediaOpened += delegate
                {
                    if (player.NaturalVideoWidth <= 0 || player.NaturalVideoHeight <= 0) { finish(); return; }
                    player.Position = TimeSpan.FromMilliseconds(150);
                    player.Play();
                    DispatcherTimer capture = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
                    capture.Tick += delegate
                    {
                        capture.Stop();
                        try
                        {
                            int width = 160;
                            int height = Math.Max(1, Math.Min(300, width * player.NaturalVideoHeight / player.NaturalVideoWidth));
                            DrawingVisual visual = new DrawingVisual();
                            using (DrawingContext drawing = visual.RenderOpen()) drawing.DrawVideo(player, new Rect(0, 0, width, height));
                            RenderTargetBitmap bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
                            bitmap.Render(visual); bitmap.Freeze(); result = bitmap;
                        }
                        catch { }
                        finish();
                    };
                    capture.Start();
                };
                try { timeout.Start(); player.Open(new Uri(Path.GetFullPath(path), UriKind.Absolute)); Dispatcher.Run(); }
                catch { }
                finally { player.Close(); }
            });
            thread.IsBackground = true;
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start(); thread.Join();
            return result;
        }
    }
}
