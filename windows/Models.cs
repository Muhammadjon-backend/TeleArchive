using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Xml.Serialization;

namespace TeleArchiveNative
{
    internal static class TelegramDate
    {
        public static DateTime Parse(string text, long unixSeconds = 0)
        {
            if (!String.IsNullOrWhiteSpace(text))
            {
                DateTime parsed;
                if (HasExplicitOffset(text))
                {
                    DateTimeOffset offset;
                    if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out offset))
                        return offset.LocalDateTime;
                }
                if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out parsed))
                    return DateTime.SpecifyKind(parsed, DateTimeKind.Local);
            }
            if (unixSeconds > 0) return DateTimeOffset.FromUnixTimeSeconds(unixSeconds).LocalDateTime;
            return DateTime.MinValue;
        }

        private static bool HasExplicitOffset(string text)
        {
            string value = (text ?? "").Trim();
            if (value.EndsWith("Z", StringComparison.OrdinalIgnoreCase)) return true;
            int time = value.IndexOf('T');
            if (time < 0) time = value.IndexOf(' ');
            if (time < 0) return false;
            return value.IndexOf('+', time + 1) >= 0 || value.IndexOf('-', time + 1) >= 0;
        }
    }

    [Serializable]
    public sealed class AppSettings
    {
        public string Theme { get; set; }
        public double InterfaceScale { get; set; }
        public int MediaColumns { get; set; }
        public bool ChatListCollapsed { get; set; }
        public int ActiveArchive { get; set; }
        public bool SavedMessagesTabActive { get; set; }
        public string LastChatJsonPath { get; set; }
        public string LastSavedMessagesJsonPath { get; set; }
        public List<ArchiveEntry> Archives { get; set; }

        public AppSettings()
        {
            Theme = "Dark";
            InterfaceScale = 1.0;
            MediaColumns = 3;
            ActiveArchive = -1;
            Archives = new List<ArchiveEntry>();
        }
    }

    [Serializable]
    public sealed class ArchiveEntry
    {
        public string JsonPath { get; set; }
        public string DatabasePath { get; set; }
        public string ChatName { get; set; }
        public string ChatType { get; set; }
        public string DisplayName { get; set; }
        public long LastSequence { get; set; }
        public long MessageCount { get; set; }
        [XmlIgnore] public string LastPreview { get; set; }
        [XmlIgnore] public DateTime PreviewDate { get; set; }

        [XmlIgnore]
        public bool IsSavedMessages
        {
            get { return String.Equals(ChatType, "saved_messages", StringComparison.OrdinalIgnoreCase); }
        }

        [XmlIgnore]
        public bool Connected
        {
            get { return !String.IsNullOrWhiteSpace(JsonPath) && File.Exists(JsonPath); }
        }

        [XmlIgnore]
        public string EffectiveName
        {
            get
            {
                if (!String.IsNullOrWhiteSpace(DisplayName)) return DisplayName;
                if (IsSavedMessages) return "Избранное";
                if (!String.IsNullOrWhiteSpace(ChatName)) return ChatName;
                if (!String.IsNullOrWhiteSpace(JsonPath)) return Path.GetFileName(Path.GetDirectoryName(JsonPath));
                return "Архив";
            }
        }
    }

    public sealed class ArchiveMeta
    {
        public string Name { get; set; }
        public string Type { get; set; }
        public long ChatId { get; set; }
        public long MessageCount { get; set; }
        public long FirstSequence { get; set; }
        public long LastSequence { get; set; }
        public string FirstDate { get; set; }
        public string LastDate { get; set; }
        public bool HasFts { get; set; }
    }

    public sealed class MessageItem : INotifyPropertyChanged
    {
        private bool _highlighted;

        public long Sequence { get; set; }
        public long TelegramId { get; set; }
        public string Kind { get; set; }
        public string Action { get; set; }
        public string DateText { get; set; }
        public long DateUnix { get; set; }
        public string FromName { get; set; }
        public string FromId { get; set; }
        public bool Outgoing { get; set; }
        public string Text { get; set; }
        public long ReplyTo { get; set; }
        public string ReplySender { get; set; }
        public string ReplyText { get; set; }
        public string ReplyMediaType { get; set; }
        public string ReplyMediaPath { get; set; }
        public string ReplyThumbnailPath { get; set; }
        public string ReplyAbsoluteMediaPath { get; set; }
        public string ReplyAbsoluteThumbnailPath { get; set; }
        public bool ReplyOutgoing { get; set; }
        public string ForwardedFrom { get; set; }
        public string ForwardedFromId { get; set; }
        public string MediaPath { get; set; }
        public string ThumbnailPath { get; set; }
        public string FileName { get; set; }
        public string MimeType { get; set; }
        public string MediaType { get; set; }
        public int MediaWidth { get; set; }
        public int MediaHeight { get; set; }
        public string AlbumId { get; set; }
        public long PinnedTarget { get; set; }
        public bool IsAlbumContinuation { get; set; }
        public List<MessageItem> AlbumItems { get; set; }
        public int Duration { get; set; }
        public string Reactions { get; set; }
        public string ServiceText { get; set; }
        public string DayHeader { get; set; }
        public bool PersonalDialog { get; set; }
        public bool JoinedAbove { get; set; }
        public bool JoinedBelow { get; set; }
        public string DisplaySender { get; set; }
        public string AbsoluteMediaPath { get; set; }
        public string AbsoluteThumbnailPath { get; set; }
        public List<LinkItem> Links { get; set; }

        public static string MediaLabel(string type)
        {
            switch ((type ?? "").ToLowerInvariant())
            {
                case "photo": return "Фотография";
                case "video_file": return "Видео";
                case "video_message": return "Видеосообщение";
                case "voice_message": return "Голосовое сообщение";
                case "audio_file": return "Аудио";
                case "animation": return "GIF";
                case "sticker": return "Стикер";
                case "": return "Сообщение";
                default: return "Вложение";
            }
        }

        public bool IsService
        {
            get { return String.Equals(Kind, "service", StringComparison.OrdinalIgnoreCase); }
        }

        public DateTime Date
        {
            get { return TelegramDate.Parse(DateText, DateUnix); }
        }

        public string TimeText
        {
            get { return Date == DateTime.MinValue ? "" : Date.ToString("HH:mm"); }
        }

        public bool Highlighted
        {
            get { return _highlighted; }
            set
            {
                if (_highlighted == value) return;
                _highlighted = value;
                OnPropertyChanged("Highlighted");
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public void NotifyPresentationChanged() { OnPropertyChanged("Presentation"); }

        private void OnPropertyChanged(string name)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(name));
        }
    }

    public sealed class LinkItem
    {
        public int Start { get; set; }
        public int Length { get; set; }
        public string Label { get; set; }
        public string Url { get; set; }
    }

    public sealed class SearchResultItem
    {
        public long Sequence { get; set; }
        public long TelegramId { get; set; }
        public string DateText { get; set; }
        public string Text { get; set; }
        public string FromName { get; set; }
        public bool Outgoing { get; set; }
        public string MediaType { get; set; }
        public string DisplaySender { get; set; }

        public DateTime Date
        {
            get { return TelegramDate.Parse(DateText); }
        }
    }

    public sealed class SearchStatistics
    {
        public long Total { get; set; }
        public List<SenderSearchCount> Senders { get; set; }
        public SearchStatistics() { Senders = new List<SenderSearchCount>(); }
    }

    public sealed class SenderSearchCount
    {
        public string Sender { get; set; }
        public long Count { get; set; }
    }

    public sealed class MediaItem
    {
        public long Sequence { get; set; }
        public long TelegramId { get; set; }
        public string DateText { get; set; }
        public string MediaPath { get; set; }
        public string ThumbnailPath { get; set; }
        public string AbsoluteMediaPath { get; set; }
        public string AbsoluteThumbnailPath { get; set; }
        public string FileName { get; set; }
        public string MimeType { get; set; }
        public string MediaType { get; set; }
        public int MediaWidth { get; set; }
        public int MediaHeight { get; set; }
        public int Duration { get; set; }
        public long FileSize { get; set; }
        public string FromName { get; set; }
        public bool Outgoing { get; set; }

        public DateTime Date
        {
            get { return TelegramDate.Parse(DateText); }
        }
    }

    public sealed class CalendarDayItem
    {
        public DateTime Date { get; set; }
        public long Sequence { get; set; }
        public string PreviewPath { get; set; }
        public bool VideoPreview { get; set; }
    }

    public sealed class PlaybackActionRequest
    {
        public MessageItem Message { get; set; }
        public bool Play { get; set; }
        public bool AttachOnly { get; set; }
        public bool DetachOnly { get; set; }
        public object VisualKey { get; set; }
        public bool SeekRequested { get; set; }
        public TimeSpan SeekPosition { get; set; }
        public double? SeekFraction { get; set; }
        public Action PauseVisual { get; set; }
        public Action ResumeVisual { get; set; }
        public Action StopVisual { get; set; }
        public Action<double> SetVisualRate { get; set; }
        public Action<TimeSpan> SeekVisual { get; set; }
        public Action<TimeSpan, bool, double> SyncVisual { get; set; }
        public Action<TimeSpan, bool> UpdateProgressVisual { get; set; }
        public Action<TimeSpan> UpdateDurationVisual { get; set; }
        public Action<object> SetVideoSourceVisual { get; set; }
    }

    public sealed class MediaOpenRequest
    {
        public long Sequence { get; set; }
        public string Path { get; set; }
        public string MediaType { get; set; }
        public TimeSpan StartPosition { get; set; }
        public bool StartFullscreen { get; set; }
        public bool WasPlaying { get; set; }
        public Action<TimeSpan, bool> PlaybackReturned { get; set; }
    }

    public sealed class MediaRow
    {
        public List<MediaItem> Items { get; private set; }
        public int Columns { get; set; }

        public MediaRow()
        {
            Items = new List<MediaItem>();
            Columns = 3;
        }
    }

    public sealed class ImportProgress
    {
        public int Percent { get; set; }
        public string Status { get; set; }
        public long Messages { get; set; }
    }

    public static class PathTools
    {
        public static string ResolveMedia(string exportRoot, string relativePath)
        {
            if (String.IsNullOrWhiteSpace(relativePath)) return "";
            string normalized = relativePath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
            try
            {
                if (Path.IsPathRooted(normalized)) return File.Exists(normalized) ? normalized : "";
                string full = Path.GetFullPath(Path.Combine(exportRoot, normalized));
                string root = Path.GetFullPath(exportRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return "";
                return File.Exists(full) ? full : "";
            }
            catch { return ""; }
        }
    }
}
