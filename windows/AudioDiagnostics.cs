using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows;
using Microsoft.Win32;

namespace TeleArchiveNative
{
    internal static class AudioDiagnostics
    {
        public static void Run(string path)
        {
            if (String.IsNullOrWhiteSpace(path))
            {
                OpenFileDialog dialog = new OpenFileDialog
                {
                    Title = "Проверить голосовое или аудиофайл",
                    Filter = "Аудио и видеосообщения|*.ogg;*.opus;*.oga;*.mp3;*.m4a;*.wav;*.mp4|Все файлы|*.*"
                };
                if (dialog.ShowDialog() != true) return;
                path = dialog.FileName;
            }
            StringBuilder report = new StringBuilder();
            report.AppendLine("TeleArchive " + Program.Version + " — аудиодиагностика");
            report.AppendLine("Windows: " + Environment.OSVersion + "; .NET: " + Environment.Version);
            report.AppendLine("Файл: " + Path.GetFileName(path));
            try
            {
                string pcm = PcmAudioCache.PrepareAsync(path).GetAwaiter().GetResult();
                using (PcmAudioPlayer player = new PcmAudioPlayer(pcm))
                {
                    report.AppendLine("Декодирование: OK; длительность " + player.Duration.TotalSeconds.ToString("0.000") + " с");
                    player.Volume = 0.6;
                    player.Play(); Thread.Sleep(400); player.Pause();
                    if (player.Position.TotalSeconds < 0.05) throw new InvalidOperationException("Аудиоустройство не подтвердило воспроизведение");
                    report.AppendLine("Аудиовывод: OK");
                    TimeSpan target = TimeSpan.FromSeconds(player.Duration.TotalSeconds * 0.6);
                    player.Seek(target, true); Thread.Sleep(250); player.Pause();
                    double delta = (player.Position - target).TotalSeconds;
                    if (delta < -0.01 || delta > 0.7) throw new InvalidOperationException("Перемотка не подтверждена: " + delta.ToString("0.000"));
                    report.AppendLine("Перемотка: OK; запрошено " + target.TotalSeconds.ToString("0.000") + ", фактически " + player.Position.TotalSeconds.ToString("0.000") + " с");
                }
            }
            catch (Exception error) { report.AppendLine("ОШИБКА: " + error); }
            PlaybackDiagnostics.Write(report.ToString());
            MessageBox.Show(report.ToString() + "\nОтчёт сохранён:\n" + PlaybackDiagnostics.LogPath,
                "Проверка аудио", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
