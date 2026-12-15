using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TeleArchiveNative
{
    // Small, silent H.264 files. GIF previews never decode the full-size source
    // in each visible tile. Round-message keyframes are 250 ms apart for seeking.
    internal static class VideoProxyCache
    {
        private static readonly SemaphoreSlim Workers = new SemaphoreSlim(2);
        private static readonly object Gate = new object();
        private static readonly Dictionary<string, Task<string>> Jobs = new Dictionary<string, Task<string>>(StringComparer.OrdinalIgnoreCase);

        public static Task<string> PrepareAsync(string source, bool round)
        {
            if (String.IsNullOrWhiteSpace(source) || !File.Exists(source)) throw new FileNotFoundException("Видео не найдено", source);
            FileInfo file = new FileInfo(source);
            string key = Path.GetFullPath(source) + "|" + file.Length + "|" + file.LastWriteTimeUtc.Ticks + "|" + round;
            lock (Gate)
            {
                Task<string> job;
                if (Jobs.TryGetValue(key, out job) && !job.IsFaulted && !job.IsCanceled) return job;
                job = Task.Run(delegate
                {
                    Workers.Wait();
                    try
                    {
                        string executable = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "media-tools", "ffmpeg.exe");
                        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), SettingsStore.ProfileName, "motion-previews");
                        Directory.CreateDirectory(folder);
                        byte[] hash;
                        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes("proxy-v1|" + key));
                        string output = Path.Combine(folder, BitConverter.ToString(hash).Replace("-", "").Substring(0, 32) + ".mp4");
                        if (File.Exists(output) && new FileInfo(output).Length > 256) return output;
                        Generate(executable, source, output, round);
                        return output;
                    }
                    finally { Workers.Release(); }
                });
                Jobs[key] = job;
                return job;
            }
        }

        internal static string Arguments(string source, string output, bool round)
        {
            int size = round ? 384 : 224;
            int fps = round ? 24 : 12;
            string scale = "fps=" + fps.ToString(CultureInfo.InvariantCulture) + ",scale=" + size + ":" + size
                + ":force_original_aspect_ratio=decrease:force_divisible_by=2,setsar=1";
            return "-hide_banner -loglevel error -nostdin -y -threads 1 -filter_threads 1 -i " + Quote(source)
                + " -map 0:v:0 -an -sn -dn -vf " + Quote(scale)
                + " -c:v libx264 -preset veryfast -crf 24 -threads 1 -pix_fmt yuv420p -g " + (round ? "6" : "24")
                + " -keyint_min " + (round ? "6" : "24") + " -sc_threshold 0 -movflags +faststart -f mp4 " + Quote(output);
        }

        internal static void Generate(string executable, string source, string output, bool round)
        {
            if (!File.Exists(executable)) throw new FileNotFoundException("Встроенный декодер не установлен", executable);
            string temporary = output + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                ProcessStartInfo info = new ProcessStartInfo
                {
                    FileName = executable, Arguments = Arguments(source, temporary, round), UseShellExecute = false,
                    CreateNoWindow = true, RedirectStandardError = true, WindowStyle = ProcessWindowStyle.Hidden
                };
                using (Process process = Process.Start(info))
                {
                    try { process.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
                    Task<string> errors = process.StandardError.ReadToEndAsync();
                    if (!process.WaitForExit(120000)) { process.Kill(); throw new TimeoutException("Подготовка превью заняла слишком много времени"); }
                    string error = errors.GetAwaiter().GetResult();
                    if (process.ExitCode != 0 || !File.Exists(temporary) || new FileInfo(temporary).Length < 256)
                        throw new InvalidDataException("Не удалось подготовить видео: " + error);
                }
                if (File.Exists(output)) File.Delete(output);
                File.Move(temporary, output);
            }
            finally { try { if (File.Exists(temporary)) File.Delete(temporary); } catch { } }
        }

        // Windows command-line escaping; never invoke a command shell.
        private static string Quote(string value)
        {
            StringBuilder result = new StringBuilder("\"");
            int slashes = 0;
            foreach (char c in value ?? "")
            {
                if (c == '\\') { slashes++; continue; }
                if (c == '"') result.Append('\\', slashes * 2 + 1);
                else result.Append('\\', slashes);
                result.Append(c); slashes = 0;
            }
            result.Append('\\', slashes * 2); result.Append('"');
            return result.ToString();
        }
    }
}
