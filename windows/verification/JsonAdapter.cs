// Test host only: .NET 8 does not ship System.Web.Extensions.
// Production uses the genuine .NET Framework JavaScriptSerializer.
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace System.Web.Script.Serialization
{
    public sealed class JavaScriptSerializer
    {
        public int MaxJsonLength { get; set; }
        public int RecursionLimit { get; set; }
        public string Serialize(object value) { return JsonSerializer.Serialize(value); }
        public T Deserialize<T>(string value) { return JsonSerializer.Deserialize<T>(value); }
        public object DeserializeObject(string value)
        {
            using (JsonDocument document = JsonDocument.Parse(value)) return Convert(document.RootElement);
        }
        private static object Convert(JsonElement value)
        {
            switch (value.ValueKind)
            {
                case JsonValueKind.Object:
                    Dictionary<string, object> map = new Dictionary<string, object>();
                    foreach (JsonProperty property in value.EnumerateObject()) map[property.Name] = Convert(property.Value);
                    return map;
                case JsonValueKind.Array:
                    List<object> items = new List<object>();
                    foreach (JsonElement item in value.EnumerateArray()) items.Add(Convert(item));
                    return items.ToArray();
                case JsonValueKind.String: return value.GetString();
                case JsonValueKind.Number:
                    long integer;
                    return value.TryGetInt64(out integer) ? (object)integer : value.GetDouble();
                case JsonValueKind.True: return true;
                case JsonValueKind.False: return false;
                default: return null;
            }
        }
    }
}
