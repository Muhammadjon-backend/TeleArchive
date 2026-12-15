using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace TeleArchiveNative
{
    public sealed class TelegramImporter
    {
        private const string SchemaVersion = "5";
        private const string InsertSql = @"
INSERT INTO messages (
    seq, tg_id, kind, action, actor, date_text, date_unix, from_name, from_id, outgoing,
    text, reply_to, forwarded_from, forwarded_from_id, media_path, thumb_path, file_name,
    mime_type, media_type, duration, file_size, reactions, service_text, links, media_width, media_height,
    album_id, pinned_target
) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?);";

        public ArchiveMeta ImportOrReuse(string jsonPath, string databasePath, IProgress<ImportProgress> progress, CancellationToken token, bool savedMessagesOnly = false)
        {
            FileInfo source = new FileInfo(jsonPath);
            if (!source.Exists) throw new FileNotFoundException("Файл result.json не найден.", jsonPath);
            if (IsCurrent(databasePath, source))
            {
                Report(progress, 100, "Архив уже проиндексирован", 0);
                ArchiveMeta cached = ArchiveRepository.ReadMeta(databasePath);
                if (savedMessagesOnly && !IsSavedMessages(cached.Type)) throw MissingSavedMessages();
                return cached;
            }

            string buildingPath = databasePath + ".building";
            if (File.Exists(buildingPath)) File.Delete(buildingPath);

            ArchiveMeta meta;
            try
            {
                meta = BuildDatabase(jsonPath, buildingPath, source, progress, token, savedMessagesOnly);
                token.ThrowIfCancellationRequested();
                if (File.Exists(databasePath)) File.Replace(buildingPath, databasePath, null);
                else File.Move(buildingPath, databasePath);
            }
            catch
            {
                if (File.Exists(buildingPath)) File.Delete(buildingPath);
                throw;
            }
            return meta;
        }

        private static bool IsSavedMessages(string type)
        {
            return String.Equals(type, "saved_messages", StringComparison.OrdinalIgnoreCase);
        }

        private static InvalidDataException MissingSavedMessages()
        {
            return new InvalidDataException("В этом JSON нет чата «Избранное». Экспортируйте «Избранное» в Telegram Desktop в формате JSON либо выберите общий экспорт, который включает его. Обычная переписка не содержит списка отправленных в избранное сообщений.");
        }

        private static bool IsCurrent(string databasePath, FileInfo source)
        {
            if (!File.Exists(databasePath)) return false;
            try
            {
                using (SqliteDatabase db = new SqliteDatabase(databasePath))
                using (SqliteStatement statement = db.Prepare("SELECT key,value FROM meta WHERE key IN ('source_signature','schema_version','type','saved_messages_version');"))
                {
                    string signature = "";
                    string schema = "";
                    string chatType = "";
                    string savedVersion = "";
                    while (statement.Read())
                    {
                        if (statement.Text(0) == "source_signature") signature = statement.Text(1);
                        else if (statement.Text(0) == "schema_version") schema = statement.Text(1);
                        else if (statement.Text(0) == "type") chatType = statement.Text(1);
                        else if (statement.Text(0) == "saved_messages_version") savedVersion = statement.Text(1);
                    }
                    string expected = source.Length.ToString(CultureInfo.InvariantCulture) + ":" + source.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture);
                    return String.Equals(signature, expected, StringComparison.Ordinal) && String.Equals(schema, SchemaVersion, StringComparison.Ordinal)
                        && (!IsSavedMessages(chatType) || savedVersion == "1");
                }
            }
            catch { return false; }
        }

        private ArchiveMeta BuildDatabase(string jsonPath, string databasePath, FileInfo source, IProgress<ImportProgress> progress, CancellationToken token, bool savedMessagesOnly)
        {
            Report(progress, 1, "Создаём локальный индекс…", 0);
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = Int32.MaxValue;
            serializer.RecursionLimit = 256;

            using (TelegramMessageStream stream = new TelegramMessageStream(jsonPath))
            {
                stream.OpenMessagesArray(token);
                RootMetadata root = ParseRootMetadata(stream.RootPrefix, serializer);
                if (savedMessagesOnly && !IsSavedMessages(root.Type)) throw MissingSavedMessages();
                if (IsSavedMessages(root.Type)) root.Name = "Избранное";
                long sequence = 0;
                long firstUnix = 0;
                long lastUnix = 0;
                string firstDate = "";
                string lastDate = "";

                using (SqliteDatabase db = new SqliteDatabase(databasePath))
                {
                    CreateSchema(db);
                    db.Execute("BEGIN IMMEDIATE;");
                    using (SqliteStatement insert = db.Prepare(InsertSql))
                    {
                        string json;
                        while (stream.ReadNextMessage(out json))
                        {
                            token.ThrowIfCancellationRequested();
                            IDictionary<string, object> message;
                            try { message = serializer.DeserializeObject(json) as IDictionary<string, object>; }
                            catch { message = null; }
                            if (message == null) continue;
                            string kind = GetString(message, "type");
                            if (String.Equals(kind, "unsupported", StringComparison.OrdinalIgnoreCase)) continue;

                            string dateText = GetString(message, "date");
                            long dateUnix = GetLong(message, "date_unixtime");
                            if (firstUnix == 0) { firstUnix = dateUnix; firstDate = dateText; }
                            lastUnix = dateUnix;
                            lastDate = dateText;

                            BindMessage(insert, message, sequence, root);
                            insert.Execute();
                            insert.Reset();
                            sequence++;

                            if (sequence % 5000 == 0)
                            {
                                db.Execute("COMMIT; BEGIN IMMEDIATE;");
                                int percent = Math.Max(2, Math.Min(88, stream.Percent));
                                Report(progress, percent, "Импортировано " + sequence.ToString("N0", CultureInfo.GetCultureInfo("ru-RU")) + " сообщений", sequence);
                            }
                        }
                    }
                    db.Execute("COMMIT;");

                    Report(progress, 90, "Создаём индексы поиска…", sequence);
                    db.Execute("CREATE UNIQUE INDEX idx_messages_tgid ON messages(tg_id);" +
                               "CREATE INDEX idx_messages_date ON messages(date_unix);" +
                               "CREATE INDEX idx_messages_media ON messages(media_type, seq DESC);" +
                               "CREATE INDEX idx_messages_album ON messages(album_id, seq);" +
                               "CREATE INDEX idx_messages_pins ON messages(action, pinned_target);");

                    bool hasFts = false;
                    try
                    {
                        db.Execute("CREATE VIRTUAL TABLE messages_fts USING fts5(text, from_name, content='messages', content_rowid='seq');");
                        db.Execute("INSERT INTO messages_fts(rowid, text, from_name) SELECT seq, text, from_name FROM messages;");
                        hasFts = true;
                    }
                    catch
                    {
                        try { db.Execute("DROP TABLE IF EXISTS messages_fts;"); } catch { }
                        try
                        {
                            db.Execute("CREATE VIRTUAL TABLE messages_fts USING fts4(text, from_name);" +
                                       "INSERT INTO messages_fts(docid, text, from_name) SELECT seq, text, from_name FROM messages;");
                            hasFts = true;
                        }
                        catch
                        {
                            try { db.Execute("DROP TABLE IF EXISTS messages_fts;"); } catch { }
                        }
                    }

                    SetMeta(db, "name", root.Name);
                    SetMeta(db, "type", root.Type);
                    SetMeta(db, "chat_id", root.Id.ToString(CultureInfo.InvariantCulture));
                    SetMeta(db, "message_count", sequence.ToString(CultureInfo.InvariantCulture));
                    SetMeta(db, "first_date", firstDate);
                    SetMeta(db, "last_date", lastDate);
                    SetMeta(db, "first_unix", firstUnix.ToString(CultureInfo.InvariantCulture));
                    SetMeta(db, "last_unix", lastUnix.ToString(CultureInfo.InvariantCulture));
                    SetMeta(db, "fts", hasFts ? "1" : "0");
                    SetMeta(db, "schema_version", SchemaVersion);
                    if (IsSavedMessages(root.Type)) SetMeta(db, "saved_messages_version", "1");
                    SetMeta(db, "source_signature", source.Length.ToString(CultureInfo.InvariantCulture) + ":" + source.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture));
                    db.Execute("PRAGMA optimize;");

                    Report(progress, 100, "Готово", sequence);
                    return new ArchiveMeta
                    {
                        Name = root.Name,
                        Type = root.Type,
                        ChatId = root.Id,
                        MessageCount = sequence,
                        FirstSequence = sequence > 0 ? 0 : -1,
                        LastSequence = sequence - 1,
                        FirstDate = firstDate,
                        LastDate = lastDate,
                        HasFts = hasFts
                    };
                }
            }
        }

        private static void CreateSchema(SqliteDatabase db)
        {
            db.Execute(@"
PRAGMA journal_mode=DELETE;
PRAGMA synchronous=NORMAL;
PRAGMA temp_store=MEMORY;
CREATE TABLE meta (key TEXT PRIMARY KEY, value TEXT NOT NULL);
CREATE TABLE messages (
    seq INTEGER PRIMARY KEY,
    tg_id INTEGER NOT NULL,
    kind TEXT,
    action TEXT,
    actor TEXT,
    date_text TEXT,
    date_unix INTEGER,
    from_name TEXT,
    from_id TEXT,
    outgoing INTEGER NOT NULL,
    text TEXT,
    reply_to INTEGER,
    forwarded_from TEXT,
    forwarded_from_id TEXT,
    media_path TEXT,
    thumb_path TEXT,
    file_name TEXT,
    mime_type TEXT,
    media_type TEXT,
    duration INTEGER,
    file_size INTEGER,
    reactions TEXT,
    service_text TEXT,
    links TEXT,
    media_width INTEGER,
    media_height INTEGER,
    album_id TEXT,
    pinned_target INTEGER
);");
        }

        private static void BindMessage(SqliteStatement insert, IDictionary<string, object> message, long sequence, RootMetadata root)
        {
            string kind = GetString(message, "type");
            string from = GetString(message, "from");
            string fromId = GetString(message, "from_id");
            bool outgoing = !String.Equals(kind, "service", StringComparison.OrdinalIgnoreCase)
                && (IsSavedMessages(root.Type) ||
                    (!String.Equals(fromId, "user" + root.Id.ToString(CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)
                    && !String.Equals(from, root.Name, StringComparison.Ordinal)));
            string photo = GetString(message, "photo");
            string file = GetString(message, "file");
            string mediaType = GetString(message, "media_type");
            if (!String.IsNullOrWhiteSpace(photo) && String.IsNullOrWhiteSpace(mediaType)) mediaType = "photo";
            string action = GetString(message, "action");
            string actor = GetString(message, "actor");
            TextExtraction extraction = ExtractText(Get(message, "text"));

            insert.Bind(1, sequence);
            insert.Bind(2, GetLong(message, "id"));
            insert.Bind(3, kind);
            insert.Bind(4, action);
            insert.Bind(5, actor);
            insert.Bind(6, GetString(message, "date"));
            insert.Bind(7, GetLong(message, "date_unixtime"));
            insert.Bind(8, from);
            insert.Bind(9, fromId);
            insert.Bind(10, outgoing ? 1 : 0);
            insert.Bind(11, extraction.Text);
            insert.Bind(12, GetLong(message, "reply_to_message_id"));
            string forwardedFrom = GetString(message, "forwarded_from");
            if (String.IsNullOrWhiteSpace(forwardedFrom)) forwardedFrom = GetString(message, "saved_from");
            insert.Bind(13, forwardedFrom);
            insert.Bind(14, GetString(message, "forwarded_from_id"));
            insert.Bind(15, !String.IsNullOrWhiteSpace(photo) ? photo : file);
            insert.Bind(16, GetString(message, "thumbnail"));
            insert.Bind(17, GetString(message, "file_name"));
            insert.Bind(18, GetString(message, "mime_type"));
            insert.Bind(19, mediaType);
            insert.Bind(20, (int)GetLong(message, "duration_seconds"));
            long fileSize = GetLong(message, "file_size");
            if (fileSize == 0) fileSize = GetLong(message, "photo_file_size");
            insert.Bind(21, fileSize);
            insert.Bind(22, FlattenReactions(Get(message, "reactions")));
            insert.Bind(23, BuildServiceText(kind, action, actor, message));
            insert.Bind(24, extraction.EncodedLinks);
            insert.Bind(25, (int)GetLong(message, "width"));
            insert.Bind(26, (int)GetLong(message, "height"));
            string albumId = GetString(message, "grouped_id");
            if (String.IsNullOrWhiteSpace(albumId)) albumId = GetString(message, "media_group_id");
            if (String.IsNullOrWhiteSpace(albumId) && (mediaType == "photo" || mediaType == "video_file"))
            {
                long dateUnix = GetLong(message, "date_unixtime");
                if (dateUnix > 0)
                {
                    albumId = "auto:" + dateUnix.ToString(CultureInfo.InvariantCulture) + ":" + fromId + ":" + GetString(message, "forwarded_from_id");
                }
            }
            insert.Bind(27, albumId);
            insert.Bind(28, GetLong(message, "message_id"));
        }

        private static string BuildServiceText(string kind, string action, string actor, IDictionary<string, object> message)
        {
            if (!String.Equals(kind, "service", StringComparison.OrdinalIgnoreCase)) return "";
            string who = String.IsNullOrWhiteSpace(actor) ? "Участник" : actor;
            if (action == "pin_message") return who + " закрепил(а) сообщение";
            if (action == "phone_call")
            {
                long duration = GetLong(message, "duration_seconds");
                return duration > 0 ? "Звонок · " + duration + " сек." : "Звонок";
            }
            if (action == "take_screenshot") return who + " сделал(а) снимок экрана";
            if (action == "set_chat_wallpaper" || action == "set_same_chat_wallpaper") return who + " изменил(а) фон чата";
            string text = FlattenText(Get(message, "text"));
            return String.IsNullOrWhiteSpace(text) ? "Событие в чате" : text;
        }

        private static string FlattenReactions(object value)
        {
            IEnumerable list = value as IEnumerable;
            if (list == null || value is string) return "";
            List<string> reactions = new List<string>();
            foreach (object item in list)
            {
                IDictionary<string, object> dictionary = item as IDictionary<string, object>;
                if (dictionary == null) continue;
                string emoji = GetString(dictionary, "emoji");
                long count = GetLong(dictionary, "count");
                if (!String.IsNullOrWhiteSpace(emoji)) reactions.Add(count > 1 ? emoji + " " + count : emoji);
            }
            return String.Join("   ", reactions.ToArray());
        }

        internal static string FlattenText(object value)
        {
            return ExtractText(value).Text;
        }

        private static TextExtraction ExtractText(object value)
        {
            StringBuilder text = new StringBuilder();
            List<LinkSpan> links = new List<LinkSpan>();
            AppendText(value, text, links);
            AddPlainLinks(text.ToString(), links);
            links.Sort(delegate(LinkSpan left, LinkSpan right) { return left.Start.CompareTo(right.Start); });
            StringBuilder encoded = new StringBuilder();
            int previousEnd = -1;
            foreach (LinkSpan link in links)
            {
                if (link.Start < 0 || link.Length <= 0 || link.Start < previousEnd || String.IsNullOrWhiteSpace(link.Url)) continue;
                if (encoded.Length > 0) encoded.Append('\n');
                string url = Convert.ToBase64String(Encoding.UTF8.GetBytes(link.Url));
                encoded.Append(link.Start.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(link.Length.ToString(CultureInfo.InvariantCulture)).Append(',').Append(url);
                previousEnd = link.Start + link.Length;
            }
            return new TextExtraction { Text = text.ToString(), EncodedLinks = encoded.ToString() };
        }

        private static void AppendText(object value, StringBuilder text, List<LinkSpan> links)
        {
            if (value == null) return;
            string direct = value as string;
            if (direct != null) { text.Append(direct); return; }
            IDictionary<string, object> dictionary = value as IDictionary<string, object>;
            if (dictionary != null)
            {
                int start = text.Length;
                string label = FlattenSimple(Get(dictionary, "text"));
                text.Append(label);
                string type = GetString(dictionary, "type");
                string url = "";
                if (type == "text_link") url = GetString(dictionary, "href");
                else if (type == "link") url = label;
                else if (type == "email") url = "mailto:" + label;
                else if (type == "phone") url = "tel:" + label;
                else if (type == "mention" && label.StartsWith("@", StringComparison.Ordinal)) url = "https://t.me/" + label.Substring(1);
                url = NormalizeUrl(url);
                if (!String.IsNullOrWhiteSpace(url) && label.Length > 0) links.Add(new LinkSpan { Start = start, Length = label.Length, Url = url });
                return;
            }
            IEnumerable list = value as IEnumerable;
            if (list != null)
            {
                foreach (object part in list) AppendText(part, text, links);
                return;
            }
            text.Append(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "");
        }

        private static string FlattenSimple(object value)
        {
            if (value == null) return "";
            string direct = value as string;
            if (direct != null) return direct;
            IDictionary<string, object> dictionary = value as IDictionary<string, object>;
            if (dictionary != null) return FlattenSimple(Get(dictionary, "text"));
            IEnumerable list = value as IEnumerable;
            if (list == null) return Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
            StringBuilder result = new StringBuilder();
            foreach (object part in list) result.Append(FlattenSimple(part));
            return result.ToString();
        }

        private static void AddPlainLinks(string text, List<LinkSpan> links)
        {
            foreach (Match match in Regex.Matches(text ?? "", @"(?i)\b(?:https?://|www\.)[^\s<>]+", RegexOptions.CultureInvariant))
            {
                int length = match.Length;
                while (length > 0 && ".,!?;:)]}'\"".IndexOf(match.Value[length - 1]) >= 0) length--;
                if (length <= 0) continue;
                bool overlaps = links.Exists(delegate(LinkSpan item) { return match.Index < item.Start + item.Length && match.Index + length > item.Start; });
                if (!overlaps) links.Add(new LinkSpan { Start = match.Index, Length = length, Url = NormalizeUrl(match.Value.Substring(0, length)) });
            }
        }

        private static string NormalizeUrl(string value)
        {
            string url = (value ?? "").Trim();
            if (url.StartsWith("www.", StringComparison.OrdinalIgnoreCase)) url = "https://" + url;
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri)) return "";
            string scheme = uri.Scheme.ToLowerInvariant();
            return scheme == "http" || scheme == "https" || scheme == "mailto" || scheme == "tel" || scheme == "tg" ? uri.AbsoluteUri : "";
        }

        private sealed class TextExtraction
        {
            public string Text;
            public string EncodedLinks;
        }

        private sealed class LinkSpan
        {
            public int Start;
            public int Length;
            public string Url;
        }

        private static RootMetadata ParseRootMetadata(string prefix, JavaScriptSerializer serializer)
        {
            string name = ExtractJsonString(prefix, "name", serializer);
            string type = ExtractJsonString(prefix, "type", serializer);
            Match idMatch = Regex.Match(prefix, "\\\"id\\\"\\s*:\\s*(-?\\d+)", RegexOptions.CultureInvariant);
            long id = 0;
            if (idMatch.Success) Int64.TryParse(idMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out id);
            return new RootMetadata
            {
                Name = String.IsNullOrWhiteSpace(name) ? "Чат" : name,
                Type = String.IsNullOrWhiteSpace(type) ? "personal_chat" : type,
                Id = id
            };
        }

        private static string ExtractJsonString(string source, string property, JavaScriptSerializer serializer)
        {
            Match match = Regex.Match(source, "\\\"" + Regex.Escape(property) + "\\\"\\s*:\\s*(\\\"(?:\\\\.|[^\\\"\\\\])*\\\")", RegexOptions.CultureInvariant);
            if (!match.Success) return "";
            try { return serializer.Deserialize<string>(match.Groups[1].Value); }
            catch { return ""; }
        }

        private static object Get(IDictionary<string, object> dictionary, string key)
        {
            object value;
            return dictionary != null && dictionary.TryGetValue(key, out value) ? value : null;
        }

        private static string GetString(IDictionary<string, object> dictionary, string key)
        {
            object value = Get(dictionary, key);
            return value == null ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
        }

        private static long GetLong(IDictionary<string, object> dictionary, string key)
        {
            object value = Get(dictionary, key);
            if (value == null) return 0;
            try { return Convert.ToInt64(value, CultureInfo.InvariantCulture); }
            catch
            {
                long result;
                return Int64.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out result) ? result : 0;
            }
        }

        private static void SetMeta(SqliteDatabase db, string key, string value)
        {
            using (SqliteStatement statement = db.Prepare("INSERT OR REPLACE INTO meta(key,value) VALUES(?,?);"))
            {
                statement.Bind(1, key);
                statement.Bind(2, value ?? "");
                statement.Execute();
            }
        }

        private static void Report(IProgress<ImportProgress> progress, int percent, string status, long messages)
        {
            if (progress == null) return;
            progress.Report(new ImportProgress { Percent = percent, Status = status, Messages = messages });
        }

        private sealed class RootMetadata
        {
            public string Name;
            public string Type;
            public long Id;
        }
    }

}
