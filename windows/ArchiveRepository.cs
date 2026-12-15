using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace TeleArchiveNative
{
    public sealed class ArchiveRepository
    {
        private const string MessageColumns = @"
m.seq, m.tg_id, m.kind, m.action, m.actor, m.date_text, m.date_unix, m.from_name, m.from_id,
m.outgoing, m.text, m.reply_to, m.forwarded_from, m.forwarded_from_id, m.media_path, m.thumb_path,
m.file_name, m.mime_type, m.media_type, m.duration, m.file_size, m.reactions, m.service_text, m.links, m.media_width, m.media_height,
m.album_id, m.pinned_target, COALESCE(r.from_name,''), COALESCE(r.text,''), COALESCE(r.outgoing,0),
COALESCE(r.media_type,''), COALESCE(r.media_path,''), COALESCE(r.thumb_path,'')";

        private readonly string _databasePath;
        private readonly string _exportRoot;
        private string _displayName;
        private readonly ArchiveMeta _meta;

        public ArchiveRepository(string databasePath, string jsonPath, string displayName)
        {
            _databasePath = databasePath;
            _exportRoot = Path.GetDirectoryName(jsonPath) ?? "";
            _displayName = displayName ?? "";
            _meta = ReadMeta(databasePath);
        }

        public ArchiveMeta Meta { get { return _meta; } }

        public string EffectiveName
        {
            get { return String.IsNullOrWhiteSpace(_displayName) ? _meta.Name : _displayName; }
        }

        public void SetDisplayName(string name)
        {
            _displayName = name == null ? "" : name.Trim();
        }

        public static ArchiveMeta ReadMeta(string databasePath)
        {
            Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using (SqliteDatabase db = new SqliteDatabase(databasePath))
            using (SqliteStatement statement = db.Prepare("SELECT key,value FROM meta;"))
            {
                while (statement.Read()) values[statement.Text(0)] = statement.Text(1);
            }
            return new ArchiveMeta
            {
                Name = Value(values, "name", "Чат"),
                Type = Value(values, "type", "personal_chat"),
                ChatId = Number(values, "chat_id", 0),
                MessageCount = Number(values, "message_count", 0),
                FirstSequence = Number(values, "message_count", 0) > 0 ? 0 : -1,
                LastSequence = Number(values, "message_count", 0) - 1,
                FirstDate = Value(values, "first_date", ""),
                LastDate = Value(values, "last_date", ""),
                HasFts = Value(values, "fts", "0") == "1"
            };
        }

        internal static void ReadListPreview(ArchiveEntry entry)
        {
            if (String.IsNullOrEmpty(entry.DatabasePath) || !File.Exists(entry.DatabasePath)) return;
            try
            {
                using (var db = new SqliteDatabase(entry.DatabasePath))
                using (var row = db.Prepare("SELECT substr(text,1,120),media_type,substr(service_text,1,120),date_text,date_unix,outgoing FROM messages ORDER BY seq DESC LIMIT 1"))
                {
                    if (!row.Read()) return;
                    string text = row.Text(0);
                    if (String.IsNullOrWhiteSpace(text)) text = row.Text(2);
                    if (String.IsNullOrWhiteSpace(text)) text = MessageItem.MediaLabel(row.Text(1));
                    entry.LastPreview = (row.Int(5) != 0 ? "Вы: " : "") + text.Replace('\r', ' ').Replace('\n', ' ').Trim();
                    entry.PreviewDate = TelegramDate.Parse(row.Text(3), row.Long(4));
                }
            }
            catch (InvalidOperationException) { /* An older or damaged index can still be reimported. */ }
        }

        public List<MessageItem> Latest(int count)
        {
            List<MessageItem> result = QueryMessages(
                "SELECT " + MessageColumns + " FROM messages m LEFT JOIN messages r ON r.tg_id=m.reply_to ORDER BY m.seq DESC LIMIT ?;",
                delegate(SqliteStatement statement) { statement.Bind(1, count); });
            result.Reverse();
            NormalizeMessages(result);
            return result;
        }

        public List<MessageItem> Window(long centerSequence, int before, int after)
        {
            long start = Math.Max(0, centerSequence - before);
            long end = Math.Min(_meta.LastSequence, centerSequence + after);
            List<MessageItem> result = QueryMessages(
                "SELECT " + MessageColumns + " FROM messages m LEFT JOIN messages r ON r.tg_id=m.reply_to WHERE m.seq BETWEEN ? AND ? ORDER BY m.seq;",
                delegate(SqliteStatement statement) { statement.Bind(1, start); statement.Bind(2, end); });
            NormalizeMessages(result);
            return result;
        }

        public List<MessageItem> Before(long sequence, int count)
        {
            List<MessageItem> result = QueryMessages(
                "SELECT " + MessageColumns + " FROM messages m LEFT JOIN messages r ON r.tg_id=m.reply_to WHERE m.seq < ? ORDER BY m.seq DESC LIMIT ?;",
                delegate(SqliteStatement statement) { statement.Bind(1, sequence); statement.Bind(2, count); });
            result.Reverse();
            NormalizeMessages(result);
            return result;
        }

        public List<MessageItem> After(long sequence, int count)
        {
            List<MessageItem> result = QueryMessages(
                "SELECT " + MessageColumns + " FROM messages m LEFT JOIN messages r ON r.tg_id=m.reply_to WHERE m.seq > ? ORDER BY m.seq LIMIT ?;",
                delegate(SqliteStatement statement) { statement.Bind(1, sequence); statement.Bind(2, count); });
            NormalizeMessages(result);
            return result;
        }

        public long SequenceForTelegramId(long telegramId)
        {
            using (SqliteDatabase db = OpenRead())
            using (SqliteStatement statement = db.Prepare("SELECT seq FROM messages WHERE tg_id=? LIMIT 1;"))
            {
                statement.Bind(1, telegramId);
                return statement.Read() ? statement.Long(0) : -1;
            }
        }

        public long SequenceForDate(DateTime date)
        {
            using (SqliteDatabase db = OpenRead())
            using (SqliteStatement statement = db.Prepare("SELECT seq FROM messages WHERE substr(date_text,1,10)=? ORDER BY seq LIMIT 1;"))
            {
                statement.Bind(1, date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                return statement.Read() ? statement.Long(0) : -1;
            }
        }

        public List<CalendarDayItem> CalendarDays(DateTime firstVisibleDay, DateTime lastVisibleDay)
        {
            DateTime startDate = firstVisibleDay.Date;
            DateTime endDate = lastVisibleDay.Date.AddDays(1);
            // Exported wall dates are also what MessageItem.Date displays. Converting
            // date_unix through the PC timezone shifted days and disabled the buttons.
            string start = startDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string end = endDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            Dictionary<string, CalendarDayItem> days = new Dictionary<string, CalendarDayItem>(StringComparer.Ordinal);

            using (SqliteDatabase db = OpenRead())
            using (SqliteStatement statement = db.Prepare(@"
SELECT substr(date_text,1,10), MIN(seq)
FROM messages
WHERE substr(date_text,1,10)>=? AND substr(date_text,1,10)<?
GROUP BY substr(date_text,1,10)
ORDER BY 1;"))
            {
                statement.Bind(1, start);
                statement.Bind(2, end);
                while (statement.Read())
                {
                    DateTime date;
                    string key = statement.Text(0);
                    if (!DateTime.TryParseExact(key, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date)) continue;
                    days[key] = new CalendarDayItem { Date = date.Date, Sequence = statement.Long(1), PreviewPath = "" };
                }
            }

            using (SqliteDatabase db = OpenRead())
            using (SqliteStatement statement = db.Prepare(@"
SELECT substr(date_text,1,10), media_type, media_path, thumb_path
FROM messages
WHERE substr(date_text,1,10)>=? AND substr(date_text,1,10)<? AND media_type IN ('photo','video_file')
ORDER BY seq;"))
            {
                statement.Bind(1, start);
                statement.Bind(2, end);
                while (statement.Read())
                {
                    string key = statement.Text(0);
                    CalendarDayItem day;
                    if (!days.TryGetValue(key, out day) || !String.IsNullOrWhiteSpace(day.PreviewPath)) continue;
                    string mediaType = statement.Text(1);
                    string mediaPath = statement.Text(2);
                    string thumbnailPath = statement.Text(3);
                    string candidate = String.Equals(mediaType, "video_file", StringComparison.OrdinalIgnoreCase)
                        ? thumbnailPath : (!String.IsNullOrWhiteSpace(thumbnailPath) ? thumbnailPath : mediaPath);
                    string preview = PathTools.ResolveMedia(_exportRoot, candidate);
                    if (String.IsNullOrWhiteSpace(preview) || !File.Exists(preview))
                    {
                        string original = PathTools.ResolveMedia(_exportRoot, mediaPath);
                        if (String.Equals(mediaType, "video_file", StringComparison.OrdinalIgnoreCase))
                        {
                            preview = original;
                            day.VideoPreview = true;
                        }
                        else if (File.Exists(original)) preview = original;
                    }
                    if (!String.IsNullOrWhiteSpace(preview) && File.Exists(preview)) day.PreviewPath = preview;
                }
            }

            List<CalendarDayItem> result = new List<CalendarDayItem>(days.Values);
            result.Sort(delegate(CalendarDayItem left, CalendarDayItem right) { return left.Date.CompareTo(right.Date); });
            return result;
        }

        public List<SearchResultItem> Search(string query, int count)
        {
            return Search(query, count, -1);
        }

        public List<SearchResultItem> Search(string query, int count, long beforeSequence)
        {
            string trimmed = (query ?? "").Trim();
            if (trimmed.Length == 0) return new List<SearchResultItem>();
            try
            {
                if (_meta.HasFts) return SearchFts(trimmed, count, beforeSequence);
            }
            catch { }
            return SearchLike(trimmed, count, beforeSequence);
        }

        private List<SearchResultItem> SearchFts(string query, int count, long beforeSequence)
        {
            string expression = SearchExpression(query);
            if (expression.Length == 0) return new List<SearchResultItem>();
            string sql = @"
SELECT m.seq,m.tg_id,m.date_text,m.text,m.from_name,m.outgoing,m.media_type
FROM messages_fts JOIN messages m ON m.seq=messages_fts.rowid
WHERE messages_fts MATCH ?" + (beforeSequence >= 0 ? " AND m.seq<?" : "") + " ORDER BY m.seq DESC LIMIT ?;";
            using (SqliteDatabase db = OpenRead())
            using (SqliteStatement statement = db.Prepare(sql))
            {
                int bind = 1;
                statement.Bind(bind++, expression);
                if (beforeSequence >= 0) statement.Bind(bind++, beforeSequence);
                statement.Bind(bind, count);
                return ReadSearch(statement);
            }
        }

        private List<SearchResultItem> SearchLike(string query, int count, long beforeSequence)
        {
            string sql = @"
SELECT seq,tg_id,date_text,text,from_name,outgoing,media_type
FROM messages WHERE (text LIKE ? ESCAPE '\' OR from_name LIKE ? ESCAPE '\')" +
                (beforeSequence >= 0 ? " AND seq<?" : "") + " ORDER BY seq DESC LIMIT ?;";
            using (SqliteDatabase db = OpenRead())
            using (SqliteStatement statement = db.Prepare(sql))
            {
                string pattern = "%" + query.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
                int bind = 1;
                statement.Bind(bind++, pattern);
                statement.Bind(bind++, pattern);
                if (beforeSequence >= 0) statement.Bind(bind++, beforeSequence);
                statement.Bind(bind, count);
                return ReadSearch(statement);
            }
        }

        private static string SearchExpression(string query)
        {
            List<string> tokens = new List<string>();
            foreach (Match match in Regex.Matches(query, @"[\p{L}\p{N}_]+", RegexOptions.CultureInvariant))
                tokens.Add("\"" + match.Value.Replace("\"", "\"\"") + "\"*");
            return String.Join(" AND ", tokens.ToArray());
        }

        public SearchStatistics SearchCounts(string query)
        {
            string trimmed = (query ?? "").Trim();
            if (trimmed.Length == 0) return new SearchStatistics();
            if (_meta.HasFts)
            {
                string expression = SearchExpression(trimmed);
                if (expression.Length == 0) return new SearchStatistics();
                try { return CountSearch("messages_fts JOIN messages m ON m.seq=messages_fts.rowid", "messages_fts MATCH ?", expression, false); }
                catch { }
            }
            string pattern = "%" + trimmed.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            return CountSearch("messages m", @"(m.text LIKE ? ESCAPE '\' OR m.from_name LIKE ? ESCAPE '\')", pattern, true);
        }

        private SearchStatistics CountSearch(string source, string condition, string parameter, bool repeatParameter)
        {
            SearchStatistics result = new SearchStatistics();
            string sql = "SELECT m.outgoing, MAX(m.from_name), COUNT(*) FROM " + source + " WHERE " + condition +
                " GROUP BY m.outgoing, CASE WHEN m.outgoing=1 THEN 'self' ELSE COALESCE(NULLIF(m.from_id,''),m.from_name) END ORDER BY COUNT(*) DESC;";
            using (SqliteDatabase db = OpenRead())
            using (SqliteStatement statement = db.Prepare(sql))
            {
                statement.Bind(1, parameter);
                if (repeatParameter) statement.Bind(2, parameter);
                while (statement.Read())
                {
                    long count = statement.Long(2);
                    result.Total += count;
                    result.Senders.Add(new SenderSearchCount { Sender = statement.Int(0) != 0 ? "Вы" : DisplayIncoming(statement.Text(1)), Count = count });
                }
            }
            return result;
        }

        private List<SearchResultItem> ReadSearch(SqliteStatement statement)
        {
            List<SearchResultItem> results = new List<SearchResultItem>();
            while (statement.Read())
            {
                bool outgoing = statement.Int(5) != 0;
                string sender = outgoing ? "Вы" : DisplayIncoming(statement.Text(4));
                results.Add(new SearchResultItem
                {
                    Sequence = statement.Long(0),
                    TelegramId = statement.Long(1),
                    DateText = statement.Text(2),
                    Text = statement.Text(3),
                    FromName = statement.Text(4),
                    Outgoing = outgoing,
                    MediaType = statement.Text(6),
                    DisplaySender = sender
                });
            }
            return results;
        }

        public List<MediaItem> Media(string filter, long beforeSequence, int count)
        {
            string sql = MediaSelect + " WHERE " + MediaCondition(filter) + (beforeSequence >= 0 ? " AND m.seq<?" : "") + " ORDER BY m.seq DESC LIMIT ?;";
            return QueryMedia(sql, delegate(SqliteStatement statement)
            {
                int bind = 1;
                if (beforeSequence >= 0) statement.Bind(bind++, beforeSequence);
                statement.Bind(bind, count);
            });
        }

        public int CountMedia(string filter)
        {
            using (SqliteDatabase db = OpenRead())
            using (SqliteStatement statement = db.Prepare("SELECT COUNT(*) FROM messages m WHERE " + MediaCondition(filter) + ";"))
            {
                return statement.Read() ? statement.Int(0) : 0;
            }
        }

        public List<MediaItem> MediaAround(string filter, long centerSequence, int eachSide)
        {
            string condition = MediaCondition(filter);
            List<MediaItem> newer = QueryMedia(MediaSelect + " WHERE " + condition + " AND m.seq>=? ORDER BY m.seq LIMIT ?;", delegate(SqliteStatement statement)
            {
                statement.Bind(1, centerSequence);
                statement.Bind(2, eachSide);
            });
            newer.Reverse();
            List<MediaItem> older = QueryMedia(MediaSelect + " WHERE " + condition + " AND m.seq<? ORDER BY m.seq DESC LIMIT ?;", delegate(SqliteStatement statement)
            {
                statement.Bind(1, centerSequence);
                statement.Bind(2, eachSide);
            });
            newer.AddRange(older);
            return newer;
        }

        public List<MediaItem> PlaybackAround(long centerSequence, int eachSide)
        {
            const string condition = "m.media_type IN ('voice_message','video_message','audio_file')";
            List<MediaItem> newer = QueryMedia(MediaSelect + " WHERE " + condition + " AND m.seq>=? ORDER BY m.seq LIMIT ?;", delegate(SqliteStatement statement)
            {
                statement.Bind(1, centerSequence);
                statement.Bind(2, eachSide);
            });
            List<MediaItem> older = QueryMedia(MediaSelect + " WHERE " + condition + " AND m.seq<? ORDER BY m.seq DESC LIMIT ?;", delegate(SqliteStatement statement)
            {
                statement.Bind(1, centerSequence);
                statement.Bind(2, eachSide);
            });
            newer.AddRange(older);
            newer.Sort(delegate(MediaItem left, MediaItem right) { return left.Sequence.CompareTo(right.Sequence); });
            return newer;
        }

        private const string MediaSelect = "SELECT m.seq,m.tg_id,m.date_text,m.media_path,m.thumb_path,m.file_name,m.mime_type,m.media_type,m.duration,m.file_size,m.media_width,m.media_height,m.from_name,m.outgoing FROM messages m";

        private static string MediaCondition(string filter)
        {
            switch ((filter ?? "photo").ToLowerInvariant())
            {
                case "visual": return "m.media_type IN ('photo','video_file')";
                case "video": return "m.media_type='video_file'";
                case "animation": return "m.media_type='animation'";
                case "round": return "m.media_type='video_message'";
                case "voice": return "m.media_type='voice_message'";
                case "audio": return "m.media_type='audio_file'";
                case "sticker": return "m.media_type='sticker'";
                case "file": return "m.media_path<>'' AND m.media_type NOT IN ('photo','video_file','video_message','animation','voice_message','audio_file','sticker')";
                default: return "m.media_type='photo'";
            }
        }

        private List<MediaItem> QueryMedia(string sql, Action<SqliteStatement> binder)
        {
            List<MediaItem> result = new List<MediaItem>();
            using (SqliteDatabase db = OpenRead())
            using (SqliteStatement statement = db.Prepare(sql))
            {
                if (binder != null) binder(statement);
                while (statement.Read())
                {
                    string mediaPath = statement.Text(3);
                    string thumbPath = statement.Text(4);
                    result.Add(new MediaItem
                    {
                        Sequence = statement.Long(0), TelegramId = statement.Long(1), DateText = statement.Text(2),
                        MediaPath = mediaPath, ThumbnailPath = thumbPath, FileName = statement.Text(5),
                        MimeType = statement.Text(6), MediaType = statement.Text(7), Duration = statement.Int(8), FileSize = statement.Long(9),
                        MediaWidth = statement.Int(10), MediaHeight = statement.Int(11),
                        FromName = statement.Text(12), Outgoing = statement.Int(13) != 0,
                        AbsoluteMediaPath = PathTools.ResolveMedia(_exportRoot, mediaPath),
                        AbsoluteThumbnailPath = PathTools.ResolveMedia(_exportRoot, thumbPath)
                    });
                }
            }
            return result;
        }

        public List<SearchResultItem> PinnedMessages()
        {
            const string sql = @"
SELECT m.seq,m.tg_id,m.date_text,m.text,m.from_name,m.outgoing,m.media_type
FROM messages p JOIN messages m ON m.tg_id=p.pinned_target
WHERE p.action='pin_message' AND p.pinned_target>0
GROUP BY m.tg_id
ORDER BY MAX(p.seq) DESC;";
            using (SqliteDatabase db = OpenRead())
            using (SqliteStatement statement = db.Prepare(sql))
            {
                return ReadSearch(statement);
            }
        }

        public List<MessageItem> PinnedMessageItems()
        {
            const string condition = @"
WHERE m.tg_id IN (
    SELECT pinned_target FROM messages
    WHERE action='pin_message' AND pinned_target>0
) OR (m.album_id<>'' AND m.album_id IN (
    SELECT pm.album_id
    FROM messages p JOIN messages pm ON pm.tg_id=p.pinned_target
    WHERE p.action='pin_message' AND p.pinned_target>0 AND pm.album_id<>''
))";
            List<MessageItem> result = QueryMessages(
                "SELECT " + MessageColumns + " FROM messages m LEFT JOIN messages r ON r.tg_id=m.reply_to " + condition + " ORDER BY m.seq;",
                null);
            NormalizeMessages(result);
            return result;
        }

        private List<MessageItem> QueryMessages(string sql, Action<SqliteStatement> binder)
        {
            List<MessageItem> result = new List<MessageItem>();
            using (SqliteDatabase db = OpenRead())
            using (SqliteStatement statement = db.Prepare(sql))
            {
                if (binder != null) binder(statement);
                while (statement.Read()) result.Add(MapMessage(statement));
            }
            return result;
        }

        private MessageItem MapMessage(SqliteStatement statement)
        {
            bool outgoing = statement.Int(9) != 0;
            bool replyOutgoing = statement.Int(30) != 0;
            string service = statement.Text(22);
            if (!String.IsNullOrWhiteSpace(_displayName) && !String.IsNullOrWhiteSpace(_meta.Name)) service = service.Replace(_meta.Name, EffectiveName);
            string mediaPath = statement.Text(14);
            string thumbnailPath = statement.Text(15);
            string replyMediaPath = statement.Text(32);
            string replyThumbnailPath = statement.Text(33);
            return new MessageItem
            {
                Sequence = statement.Long(0), TelegramId = statement.Long(1), Kind = statement.Text(2), Action = statement.Text(3),
                DateText = statement.Text(5), DateUnix = statement.Long(6), FromName = statement.Text(7), FromId = statement.Text(8),
                Outgoing = outgoing, Text = statement.Text(10), ReplyTo = statement.Long(11), ForwardedFrom = statement.Text(12),
                ForwardedFromId = statement.Text(13), MediaPath = mediaPath, ThumbnailPath = thumbnailPath, FileName = statement.Text(16),
                MimeType = statement.Text(17), MediaType = statement.Text(18), Duration = statement.Int(19), Reactions = statement.Text(21),
                MediaWidth = statement.Int(24), MediaHeight = statement.Int(25),
                AlbumId = statement.Text(26), PinnedTarget = statement.Long(27),
                ServiceText = service, Links = DecodeLinks(statement.Text(10), statement.Text(23)),
                ReplySender = replyOutgoing ? "Вы" : DisplayIncoming(statement.Text(28)), ReplyText = statement.Text(29),
                ReplyMediaType = statement.Text(31), ReplyMediaPath = replyMediaPath, ReplyThumbnailPath = replyThumbnailPath,
                ReplyAbsoluteMediaPath = PathTools.ResolveMedia(_exportRoot, replyMediaPath),
                ReplyAbsoluteThumbnailPath = PathTools.ResolveMedia(_exportRoot, replyThumbnailPath),
                PersonalDialog = _meta.Type == "personal_chat", ReplyOutgoing = replyOutgoing, DisplaySender = outgoing ? "Вы" : DisplayIncoming(statement.Text(7)),
                AbsoluteMediaPath = PathTools.ResolveMedia(_exportRoot, mediaPath),
                AbsoluteThumbnailPath = PathTools.ResolveMedia(_exportRoot, thumbnailPath)
            };
        }

        private static List<LinkItem> DecodeLinks(string text, string encoded)
        {
            List<LinkItem> result = new List<LinkItem>();
            foreach (string line in (encoded ?? "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = line.Split(new[] { ',' }, 3);
                int start;
                int length;
                if (parts.Length != 3 || !Int32.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out start) ||
                    !Int32.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out length)) continue;
                if (start < 0 || length <= 0 || start + length > (text ?? "").Length) continue;
                try
                {
                    string url = Encoding.UTF8.GetString(Convert.FromBase64String(parts[2]));
                    result.Add(new LinkItem { Start = start, Length = length, Label = text.Substring(start, length), Url = url });
                }
                catch { }
            }
            return result;
        }

        private string DisplayIncoming(string original)
        {
            bool personal = String.Equals(_meta.Type, "personal_chat", StringComparison.OrdinalIgnoreCase);
            if (personal) return EffectiveName;
            return String.IsNullOrWhiteSpace(original) ? EffectiveName : original;
        }

        public static void NormalizeMessages(IList<MessageItem> messages)
        {
            DateTime previous = DateTime.MinValue;
            for (int index = 0; index < messages.Count; index++)
            {
                messages[index].JoinedAbove = messages[index].JoinedBelow = false;
                messages[index].DayHeader = "";
                messages[index].IsAlbumContinuation = false;
                messages[index].AlbumItems = null;
            }
            foreach (MessageItem message in messages)
            {
                DateTime current = message.Date.Date;
                if (current != previous)
                {
                    message.DayHeader = DayLabel(current);
                    previous = current;
                }
                else message.DayHeader = "";
            }

            int start = 0;
            while (start < messages.Count)
            {
                MessageItem first = messages[start];
                if (String.IsNullOrWhiteSpace(first.AlbumId)) { start++; continue; }
                int end = start + 1;
                while (end < messages.Count && String.Equals(messages[end].AlbumId, first.AlbumId, StringComparison.Ordinal)) end++;
                if (end - start > 1)
                {
                    first.AlbumItems = new List<MessageItem>();
                    for (int index = start; index < end; index++)
                    {
                        first.AlbumItems.Add(messages[index]);
                        if (index > start) messages[index].IsAlbumContinuation = true;
                    }
                }
                start = end;
            }

            MessageItem prior = null;
            foreach (MessageItem message in messages)
            {
                if (message.IsAlbumContinuation) continue;
                if (prior != null && !prior.IsService && !message.IsService &&
                    prior.Sequence + (prior.AlbumItems == null ? 1 : prior.AlbumItems.Count) == message.Sequence &&
                    prior.Date.Date == message.Date.Date && prior.Outgoing == message.Outgoing &&
                    String.Equals(prior.FromId ?? prior.FromName, message.FromId ?? message.FromName, StringComparison.Ordinal) &&
                    message.Date >= prior.Date && message.Date - prior.Date <= TimeSpan.FromMinutes(5))
                {
                    prior.JoinedBelow = true;
                    message.JoinedAbove = true;
                }
                prior = message;
            }
        }

        private static string DayLabel(DateTime date)
        {
            if (date == DateTime.MinValue) return "";
            if (date == DateTime.Today) return "Сегодня";
            if (date == DateTime.Today.AddDays(-1)) return "Вчера";
            return date.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("ru-RU"));
        }

        private SqliteDatabase OpenRead()
        {
            SqliteDatabase db = new SqliteDatabase(_databasePath);
            try { db.Execute("PRAGMA query_only=ON; PRAGMA cache_size=-24000;"); } catch { }
            return db;
        }

        private static string Value(Dictionary<string, string> values, string key, string fallback)
        {
            string value;
            return values.TryGetValue(key, out value) ? value : fallback;
        }

        private static long Number(Dictionary<string, string> values, string key, long fallback)
        {
            string text;
            long value;
            return values.TryGetValue(key, out text) && Int64.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ? value : fallback;
        }
    }
}
