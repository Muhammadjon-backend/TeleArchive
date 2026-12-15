using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace TeleArchiveNative
{
    // Traverse an account export without buffering other chats or message arrays.
    // The metadata pass also permits name/type/id to appear AFTER messages.
    internal sealed class TelegramMessageStream : IDisposable
    {
        private readonly FileStream _file;
        private readonly StreamReader _reader;
        private readonly JavaScriptSerializer _serializer = new JavaScriptSerializer();
        private CancellationToken _token;
        private int _readCount;
        private bool _messagesEnded;
        private string _rootPrefix = "";

        private sealed class ChatHeader
        {
            internal string Name = "";
            internal string Type = "";
            internal long Id;
            internal bool HasMessages;
            internal int ListIndex = -1;
        }

        internal TelegramMessageStream(string path)
        {
            _file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, FileOptions.SequentialScan);
            _reader = new StreamReader(_file, Encoding.UTF8, true, 1024 * 1024);
            _serializer.MaxJsonLength = Int32.MaxValue;
        }

        internal string RootPrefix { get { return _rootPrefix; } }
        internal int Percent { get { return _file.Length <= 0 ? 0 : (int)Math.Min(100, (_file.Position * 100L) / _file.Length); } }

        internal void OpenMessagesArray(CancellationToken token)
        {
            _token = token;
            token.ThrowIfCancellationRequested();
            ChatHeader saved = null;
            ChatHeader root = ScanChat(true, ref saved);
            ChatHeader selected = root.HasMessages ? root : saved;
            if (selected == null)
                throw new InvalidDataException("В JSON не найден отдельный чат или «Избранное». Для общего экспорта включите «Избранное»; для другой переписки выберите её отдельный result.json.");

            _rootPrefix = _serializer.Serialize(new Dictionary<string, object>
            {
                { "name", selected.Name }, { "type", selected.Type }, { "id", selected.Id }
            });
            _reader.DiscardBufferedData();
            _file.Position = 0;
            // StreamReader only consumes the UTF-8 BOM during its first read.
            if (_reader.Peek() == '\uFEFF') Read();
            if (root.HasMessages) LocateMessages();
            else LocateAccountChat(selected.ListIndex);
            _messagesEnded = false;
        }

        private ChatHeader ScanChat(bool accountRoot, ref ChatHeader saved)
        {
            Expect('{');
            ChatHeader chat = new ChatHeader();
            if (Take('}')) return chat;
            do
            {
                string property = ReadProperty();
                if (property == "name") chat.Name = ReadStringValue();
                else if (property == "type") chat.Type = ReadStringValue();
                else if (property == "id")
                {
                    string number = ReadValue(true);
                    if (number.StartsWith("\"", StringComparison.Ordinal)) number = _serializer.Deserialize<string>(number);
                    Int64.TryParse(number, NumberStyles.Integer, CultureInfo.InvariantCulture, out chat.Id);
                }
                else if (property == "messages")
                {
                    if (Peek() != '[') throw BadJson("Поле messages не является массивом.");
                    chat.HasMessages = true;
                    ReadValue(false);
                }
                else if (accountRoot && property == "chats") ScanChats(ref saved);
                else ReadValue(false);
            } while (NextProperty());
            return chat;
        }

        private void ScanChats(ref ChatHeader saved)
        {
            Expect('{');
            if (Take('}')) return;
            do
            {
                string property = ReadProperty();
                if (property != "list") { ReadValue(false); continue; }
                Expect('[');
                if (Take(']')) continue;
                int index = 0;
                do
                {
                    ChatHeader unused = null;
                    ChatHeader chat = ScanChat(false, ref unused);
                    if (saved == null && chat.HasMessages && String.Equals(chat.Type, "saved_messages", StringComparison.OrdinalIgnoreCase))
                    {
                        chat.ListIndex = index;
                        saved = chat;
                    }
                    index++;
                } while (NextArrayItem());
            } while (NextProperty());
        }

        private void LocateAccountChat(int index)
        {
            Expect('{');
            if (Take('}')) throw BadJson("Пустой экспорт.");
            do
            {
                if (ReadProperty() != "chats") { ReadValue(false); continue; }
                Expect('{');
                if (Take('}')) break;
                do
                {
                    if (ReadProperty() != "list") { ReadValue(false); continue; }
                    Expect('[');
                    for (int current = 0; current < index; current++) { ReadValue(false); Expect(','); }
                    LocateMessages();
                    return;
                } while (NextProperty());
                break;
            } while (NextProperty());
            throw BadJson("Не удалось открыть «Избранное» в общем экспорте.");
        }

        private void LocateMessages()
        {
            Expect('{');
            if (Take('}')) throw BadJson("Пустой чат.");
            do
            {
                if (ReadProperty() == "messages") { Expect('['); return; }
                ReadValue(false);
            } while (NextProperty());
            throw BadJson("В чате не найден массив messages.");
        }

        internal bool ReadNextMessage(out string json)
        {
            json = null;
            if (_messagesEnded) return false;
            _token.ThrowIfCancellationRequested();
            if (Take(']')) { _messagesEnded = true; return false; }
            if (Peek() != '{') throw BadJson("Сообщение не является объектом.");
            json = ReadValue(true);
            if (Take(']')) _messagesEnded = true;
            else Expect(',');
            return true;
        }

        private string ReadProperty()
        {
            string value = ReadStringValue();
            Expect(':');
            return value;
        }

        private string ReadStringValue()
        {
            string value = ReadValue(true);
            if (value == "null") return "";
            if (!value.StartsWith("\"", StringComparison.Ordinal)) throw BadJson("Ожидалась строка JSON.");
            return _serializer.Deserialize<string>(value) ?? "";
        }

        private string ReadValue(bool collect)
        {
            int first = Peek();
            if (first < 0) throw BadJson("Неожиданный конец JSON.");
            StringBuilder value = collect ? new StringBuilder(256) : null;
            int depth = 0;
            bool quoted = false;
            bool escaped = false;
            bool compound = first == '{' || first == '[';
            bool stringValue = first == '"';
            do
            {
                int raw = Read();
                if (raw < 0) throw BadJson("Неожиданный конец значения JSON.");
                char character = (char)raw;
                if (value != null) value.Append(character);
                if (quoted)
                {
                    if (escaped) escaped = false;
                    else if (character == '\\') escaped = true;
                    else if (character == '"') quoted = false;
                }
                else if (character == '"') quoted = true;
                else if (character == '{' || character == '[') depth++;
                else if (character == '}' || character == ']') depth--;
                if (compound && !quoted && depth == 0) break;
                if (stringValue && !quoted) break;
                if (!compound && !stringValue)
                {
                    int next = _reader.Peek();
                    if (next < 0 || next == ',' || next == ']' || next == '}' || Char.IsWhiteSpace((char)next)) break;
                }
            } while (true);
            return value == null ? "" : value.ToString();
        }

        private int Read()
        {
            if ((++_readCount & 4095) == 0) _token.ThrowIfCancellationRequested();
            return _reader.Read();
        }

        private int Peek()
        {
            int next;
            while ((next = _reader.Peek()) >= 0 && Char.IsWhiteSpace((char)next)) Read();
            return next;
        }

        private void Expect(char character)
        {
            if (!Take(character)) throw BadJson("Нарушена структура JSON; ожидался символ «" + character + "».");
        }

        private bool Take(char character)
        {
            if (Peek() != character) return false;
            Read();
            return true;
        }

        private bool NextProperty()
        {
            if (Take('}')) return false;
            Expect(',');
            return true;
        }

        private bool NextArrayItem()
        {
            if (Take(']')) return false;
            Expect(',');
            return true;
        }

        private static InvalidDataException BadJson(string message) { return new InvalidDataException(message); }
        public void Dispose() { _reader.Dispose(); _file.Dispose(); }
    }
}
