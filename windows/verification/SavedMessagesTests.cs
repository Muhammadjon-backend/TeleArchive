using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Xml.Serialization;
using TeleArchiveNative;

internal static class SavedMessagesTests
{
    private static int _passed;
    private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
    private static readonly TelegramImporter Importer = new TelegramImporter();
    private static string _root;

    public static int Main()
    {
        #if NET8_0_OR_GREATER
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        NativeLibrary.SetDllImportResolver(typeof(SqliteDatabase).Assembly, delegate(string name, System.Reflection.Assembly assembly, DllImportSearchPath? paths)
        {
            return name == "winsqlite3.dll" ? NativeLibrary.Load("libsqlite3.so.0") : IntPtr.Zero;
        });
        #endif
        _root = Path.Combine(Path.GetTempPath(), "telearchive-saved-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        try
        {
            SingleChat();
            AccountExport();
            MissingAndCancellation();
            GroupsAndSettings();
            Console.WriteLine("PASS: " + _passed + " saved-message import, index and persistence checks.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
        finally { Directory.Delete(_root, true); }
    }

    private static Dictionary<string, object> Message(long id, string text, string media = "", string file = "")
    {
        Dictionary<string, object> result = new Dictionary<string, object>
        {
            { "id", id }, { "type", "message" }, { "date", "2026-07-04T17:30:00" },
            { "date_unixtime", "1783182600" }, { "from", "Владелец" }, { "from_id", "user4500000000001" }, { "text", text }
        };
        if (media.Length > 0) { result["media_type"] = media; result["file"] = file; }
        return result;
    }

    private static Dictionary<string, object> Chat(string type, object[] messages)
    {
        // Deliberately put metadata after messages; property order is not significant in JSON.
        return new Dictionary<string, object> { { "messages", messages }, { "name", "Saved Messages" }, { "type", type }, { "id", 4500000000001L } };
    }

    private static string Write(string name, object value)
    {
        string path = Path.Combine(_root, name + ".json");
        File.WriteAllText(path, Json.Serialize(value), new UTF8Encoding(true));
        return path;
    }

    private static ArchiveMeta Import(string path, string database, bool savedOnly = false)
    {
        return Importer.ImportOrReuse(path, database, null, CancellationToken.None, savedOnly);
    }

    private static void Check(bool condition, string label)
    {
        if (!condition) throw new Exception("FAIL: " + label);
        _passed++;
        Console.WriteLine("PASS: " + label);
    }

    private static void SingleChat()
    {
        Dictionary<string, object> text = Message(101, "люблю избранное { } [ ] , \\\" messages saved_messages");
        text["saved_from"] = "Исходный канал";
        text["text"] = new object[] { "люблю ", new Dictionary<string, object> { { "type", "text_link" }, { "text", "ссылку" }, { "href", "https://telegram.org" } } };
        Dictionary<string, object> photo = Message(102, "");
        photo["photo"] = "photos/first.jpg"; photo["width"] = 600; photo["height"] = 900; photo["grouped_id"] = "album1";
        Dictionary<string, object> photo2 = Message(103, ""); photo2["photo"] = "photos/second.jpg"; photo2["grouped_id"] = "album1";
        Dictionary<string, object> voice = Message(104, "голос", "voice_message", "voice_messages/voice.ogg");
        voice["reply_to_message_id"] = 102;
        Dictionary<string, object> round = Message(105, "кружок", "video_message", "round_video_messages/round.mp4");
        Dictionary<string, object> music = Message(106, "музыка", "audio_file", "files/music.mp3");
        string path = Write("single", Chat("saved_messages", new object[] { text, photo, photo2, voice, round, music }));
        string db = Path.Combine(_root, "single.db");
        Directory.CreateDirectory(Path.Combine(_root, "photos")); File.WriteAllBytes(Path.Combine(_root, "photos/first.jpg"), new byte[] { 1 });
        Directory.CreateDirectory(Path.Combine(_root, "voice_messages")); File.WriteAllBytes(Path.Combine(_root, "voice_messages/voice.ogg"), new byte[] { 1 });
        ArchiveMeta meta = Import(path, db, true);
        Check(meta.Name == "Избранное" && meta.Type == "saved_messages", "standalone Saved Messages recognized by type");
        Check(meta.ChatId == 4500000000001L, "52-bit chat id retained");
        Check(meta.MessageCount == 6, "all saved text/media indexed");
        ArchiveRepository repo = new ArchiveRepository(db, path, "");
        List<MessageItem> items = repo.Latest(20);
        Check(items.All(item => item.Outgoing), "saved messages render as sent by owner");
        Check(items[0].ForwardedFrom == "Исходный канал", "saved_from preserved as source when forward label absent");
        Check(items[0].Links.Count == 1 && items[0].Links[0].Url.TrimEnd('/') == "https://telegram.org", "saved hyperlinks retained");
        Check(items[1].AbsoluteMediaPath == Path.GetFullPath(Path.Combine(_root, "photos/first.jpg")), "standalone media root retained");
        Check(items[3].AbsoluteMediaPath == Path.GetFullPath(Path.Combine(_root, "voice_messages/voice.ogg")), "saved voice points to local file");
        Check(items[3].ReplyMediaType == "photo", "reply preview metadata retained");
        Check(items[1].AlbumItems != null && items[1].AlbumItems.Count == 2, "saved album retains grouping");
        Check(repo.CountMedia("voice") == 1 && repo.CountMedia("round") == 1 && repo.CountMedia("audio") == 1, "saved media categories stay separate");
        Check(repo.PlaybackAround(3, 20).Select(item => item.MediaType).SequenceEqual(new[] { "voice_message", "video_message", "audio_file" }), "saved playback uses common mixed queue");
        Check(repo.Search("люблю", 20).Count == 1, "saved messages searchable");
        DateTime modified = File.GetLastWriteTimeUtc(db);
        Check(Import(path, db, true).MessageCount == 6 && File.GetLastWriteTimeUtc(db) == modified, "repeat import reuses existing saved index");
        object[] changed = new object[] { text, photo, photo2, voice, round, music, Message(107, "новое") };
        Write("single", Chat("saved_messages", changed));
        Check(Import(path, db, true).MessageCount == 7 && new ArchiveRepository(db, path, "").Latest(20).Count == 7, "updated export refreshes saved index without duplicates");
    }

    private static void AccountExport()
    {
        Dictionary<string, object> decoy = Message(900, "Не избранное");
        decoy["type"] = "saved_messages";
        Dictionary<string, object> forwarded = Message(101, "люблю из общего экспорта");
        forwarded["forwarded_from"] = "Автор"; forwarded["saved_from"] = "Группа";
        Dictionary<string, object> photo = Message(102, ""); photo["photo"] = "chats/chat_02/photos/a.jpg";
        Dictionary<string, object> account = new Dictionary<string, object>
        {
            { "personal_information", new Dictionary<string, object> { { "user_id", 99L }, { "name", "Account metadata must not become chat name" } } },
            { "left_chats", new Dictionary<string, object> { { "list", new object[] { Chat("saved_messages", new object[] { Message(333, "wrong") }) } } } },
            { "chats", new Dictionary<string, object> { { "about", "All chats" }, { "list", new object[] {
                Chat("personal_chat", new object[] { decoy }), Chat("saved_messages", new object[] { forwarded, photo }),
                Chat("personal_chat", new object[] { Message(101, "same id in another chat") })
            } } } }
        };
        string path = Write("account", account);
        string db = Path.Combine(_root, "account.db");
        Directory.CreateDirectory(Path.Combine(_root, "chats/chat_02/photos")); File.WriteAllBytes(Path.Combine(_root, "chats/chat_02/photos/a.jpg"), new byte[] { 1 });
        ArchiveMeta meta = Import(path, db, true);
        List<MessageItem> items = new ArchiveRepository(db, path, "").Latest(10);
        Check(meta.MessageCount == 2 && items[0].Text.Contains("общего"), "account export imports only active Saved Messages chat");
        Check(meta.ChatId == 4500000000001L && meta.Name == "Избранное", "nested metadata independent of account properties");
        Check(items[0].ForwardedFrom == "Автор", "original forwarding author preserved alongside saved_from");
        Check(items[1].AbsoluteMediaPath == Path.GetFullPath(Path.Combine(_root, "chats/chat_02/photos/a.jpg")), "account-export nested media root retained");
        Check(Import(path, Path.Combine(_root, "auto.db")).Type == "saved_messages", "normal Add JSON detects account Saved Messages automatically");
        string empty = Write("empty", Chat("saved_messages", new object[0]));
        Check(Import(empty, Path.Combine(_root, "empty.db"), true).MessageCount == 0, "empty saved chat supported");
        string escaped = Write("escaped", Chat("saved_messages", new object[] { Message(1, "\"name\": \"decoy\", \\\\ «тест» 😀") }));
        Check(Import(escaped, Path.Combine(_root, "escaped.db"), true).MessageCount == 1, "escaped strings and emoji do not confuse traversal");
    }

    private static void MissingAndCancellation()
    {
        string ordinary = Write("ordinary", Chat("personal_chat", new object[] { Message(1, "Saved Messages is just a label") }));
        string db = Path.Combine(_root, "ordinary.db");
        Check(Import(ordinary, db).Type == "personal_chat", "normal conversation remains a normal conversation");
        try { Import(ordinary, db, true); throw new Exception("wrong chat accepted"); }
        catch (InvalidDataException error) { Check(error.Message.Contains("Избранное"), "saved-only import rejects cached ordinary chat with explanation"); }
        try { Import(ordinary, Path.Combine(_root, "rejected.db"), true); throw new Exception("wrong chat accepted"); }
        catch (InvalidDataException) { Check(!File.Exists(Path.Combine(_root, "rejected.db")) && !File.Exists(Path.Combine(_root, "rejected.db.building")), "rejected new chat leaves no saved database or partial file"); }
        string noSaved = Write("nosaved", new Dictionary<string, object> { { "chats", new Dictionary<string, object> { { "list", new object[] { Chat("personal_chat", new object[0]) } } } } });
        try { Import(noSaved, Path.Combine(_root, "nosaved.db"), true); throw new Exception("missing saved chat accepted"); }
        catch (InvalidDataException) { Check(true, "account export without saved_messages rejected"); }
        string broken = Path.Combine(_root, "broken.json"); File.WriteAllText(broken, "{\"messages\":[{\"id\":1");
        try { Import(broken, Path.Combine(_root, "broken.db")); throw new Exception("truncated JSON accepted"); }
        catch (InvalidDataException) { Check(!File.Exists(Path.Combine(_root, "broken.db.building")), "truncated export fails and cleans temporary database"); }
        CancellationTokenSource cancelled = new CancellationTokenSource(); cancelled.Cancel();
        try { Importer.ImportOrReuse(ordinary, Path.Combine(_root, "cancel.db"), null, cancelled.Token, true); throw new Exception("cancel ignored"); }
        catch (OperationCanceledException) { Check(!File.Exists(Path.Combine(_root, "cancel.db")), "cancelled scan leaves no replacement database"); }
        Check(new ArchiveRepository(db, ordinary, "").Meta.MessageCount == 1, "saved-only rejection preserves existing ordinary index");
    }

    private static void GroupsAndSettings()
    {
        AppSettings settings = new AppSettings();
        ArchiveEntry normal = new ArchiveEntry { JsonPath = "normal.json", ChatType = "personal_chat", LastSequence = 7 };
        ArchiveEntry saved = new ArchiveEntry { JsonPath = "saved.json", ChatType = "saved_messages", LastSequence = 9 };
        ArchiveEntry other = new ArchiveEntry { JsonPath = "other.json", ChatType = "personal_chat" };
        settings.Archives.Add(normal); settings.Archives.Add(saved); settings.Archives.Add(other);
        settings.ActiveArchive = 1; settings.SavedMessagesTabActive = true; settings.LastChatJsonPath = normal.JsonPath; settings.LastSavedMessagesJsonPath = saved.JsonPath;
        Check(ArchiveGroups.Entries(settings.Archives, false).SequenceEqual(new[] { normal, other }), "chat tab excludes Saved Messages");
        Check(ArchiveGroups.Entries(settings.Archives, true).SequenceEqual(new[] { saved }), "saved tab contains only Saved Messages");
        Check(ArchiveGroups.PreferredIndex(settings, false) == 0 && ArchiveGroups.PreferredIndex(settings, true) == 1, "group selection refers to master list rather than filtered row number");
        string settingsPath = Path.Combine(_root, "settings.xml");
        XmlSerializer xml = new XmlSerializer(typeof(AppSettings));
        using (FileStream stream = File.Create(settingsPath)) xml.Serialize(stream, settings);
        AppSettings loaded;
        using (FileStream stream = File.OpenRead(settingsPath)) loaded = (AppSettings)xml.Deserialize(stream);
        Check(loaded.SavedMessagesTabActive && loaded.ActiveArchive == 1 && loaded.Archives[1].IsSavedMessages, "saved tab and archive type survive restart");
        Check(loaded.Archives[1].LastSequence == 9 && ArchiveGroups.PreferredIndex(loaded, false) == 0, "saved and normal reading positions/preferences survive restart");
        string oldXml = File.ReadAllText(settingsPath);
        foreach (string field in new[] { "SavedMessagesTabActive", "LastChatJsonPath", "LastSavedMessagesJsonPath", "ChatType" })
            oldXml = System.Text.RegularExpressions.Regex.Replace(oldXml, "<" + field + ">.*?</" + field + ">", "", System.Text.RegularExpressions.RegexOptions.Singleline);
        using (StringReader reader = new StringReader(oldXml)) loaded = (AppSettings)xml.Deserialize(reader);
        Check(loaded.Archives.Count == 3 && loaded.ActiveArchive == 1 && loaded.Archives[1].LastSequence == 9, "old settings load with all connected archives and positions intact");
        settings.Archives.Remove(saved);
        Check(ArchiveGroups.PreferredIndex(settings, true) == -1 && settings.Archives.Contains(normal), "removing saved archive keeps ordinary chats and yields empty saved tab");
        ArchiveEntry old = new ArchiveEntry { JsonPath = Path.Combine(_root, "single.json"), DatabasePath = Path.Combine(_root, "single.db") };
        ArchiveGroups.RestoreTypes(new[] { old });
        Check(old.IsSavedMessages, "older connected Saved Messages is migrated from cached metadata");
        ArchiveEntry renamed = new ArchiveEntry { ChatName = "Избранное", ChatType = "personal_chat" };
        Check(!renamed.IsSavedMessages, "renaming a normal chat cannot classify it as Telegram Saved Messages");
    }
}
