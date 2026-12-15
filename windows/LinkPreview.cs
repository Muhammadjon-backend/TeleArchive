using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace TeleArchiveNative
{
    internal sealed class LinkPreviewData
    {
        public string Domain { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string ImagePath { get; set; }
    }

    internal static class LinkPreviewService
    {
        private static readonly Dictionary<string, LinkPreviewData> Memory = new Dictionary<string, LinkPreviewData>(StringComparer.Ordinal);
        private static readonly object Sync = new object();
        private static readonly SemaphoreSlim NetworkSlots = new SemaphoreSlim(3, 3);

        public static async Task<LinkPreviewData> GetAsync(string url)
        {
            lock (Sync)
            {
                LinkPreviewData cached;
                if (Memory.TryGetValue(url, out cached)) return cached;
            }
            await NetworkSlots.WaitAsync();
            try { return await Task.Run(delegate { return Load(url); }); }
            finally { NetworkSlots.Release(); }
        }

        private static LinkPreviewData Load(string url)
        {
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)) return null;
            string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), SettingsStore.ProfileName, "previews");
            Directory.CreateDirectory(root);
            string key = Hash(url);
            string metaPath = Path.Combine(root, key + ".meta");
            LinkPreviewData cached = ReadCache(metaPath);
            if (cached != null)
            {
                Remember(url, cached);
                return cached;
            }

            LinkPreviewData result = new LinkPreviewData { Domain = FriendlyDomain(uri), Title = FriendlyDomain(uri), Description = url };
            try
            {
                string html = DownloadText(uri, 0);
                if (!String.IsNullOrWhiteSpace(html))
                {
                    result.Title = FirstMeta(html, "og:title", "twitter:title");
                    if (String.IsNullOrWhiteSpace(result.Title)) result.Title = TagText(html, "title");
                    result.Description = FirstMeta(html, "og:description", "twitter:description", "description");
                    string imageUrl = FirstMeta(html, "og:image", "twitter:image");
                    if (String.IsNullOrWhiteSpace(result.Title)) result.Title = result.Domain;
                    if (String.IsNullOrWhiteSpace(result.Description)) result.Description = url;
                    result.Title = Clean(result.Title, 180);
                    result.Description = Clean(result.Description, 360);
                    Uri imageUri;
                    if (!String.IsNullOrWhiteSpace(imageUrl) && Uri.TryCreate(uri, Decode(imageUrl), out imageUri) && IsPublicHttp(imageUri))
                    {
                        string imagePath = Path.Combine(root, key + ".image");
                        if (DownloadFile(imageUri, imagePath, 3 * 1024 * 1024, 0)) result.ImagePath = imagePath;
                    }
                }
                WriteCache(metaPath, result);
            }
            catch { }
            Remember(url, result);
            return result;
        }

        private static string DownloadText(Uri uri, int redirects)
        {
            if (redirects > 3 || !IsPublicHttp(uri)) return "";
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(uri);
            request.AllowAutoRedirect = false;
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            request.Timeout = 6500;
            request.ReadWriteTimeout = 6500;
            request.UserAgent = "TeleArchiveNative/" + Program.Version;
            request.Accept = "text/html,application/xhtml+xml";
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            {
                int status = (int)response.StatusCode;
                if (status >= 300 && status < 400)
                {
                    string location = response.Headers["Location"];
                    Uri next;
                    return !String.IsNullOrWhiteSpace(location) && Uri.TryCreate(uri, location, out next) ? DownloadText(next, redirects + 1) : "";
                }
                if (status < 200 || status >= 300) return "";
                string contentType = response.ContentType ?? "";
                if (contentType.IndexOf("html", StringComparison.OrdinalIgnoreCase) < 0) return "";
                Encoding encoding = Encoding.UTF8;
                if (!String.IsNullOrWhiteSpace(response.CharacterSet))
                {
                    try { encoding = Encoding.GetEncoding(response.CharacterSet); } catch { }
                }
                using (Stream stream = response.GetResponseStream())
                using (MemoryStream memory = new MemoryStream())
                {
                    byte[] buffer = new byte[8192];
                    int total = 0;
                    int read;
                    while ((read = stream.Read(buffer, 0, Math.Min(buffer.Length, 786432 - total))) > 0)
                    {
                        memory.Write(buffer, 0, read);
                        total += read;
                        if (total >= 786432) break;
                    }
                    return encoding.GetString(memory.ToArray());
                }
            }
        }

        private static bool DownloadFile(Uri uri, string path, int maximum, int redirects)
        {
            if (redirects > 3 || !IsPublicHttp(uri)) return false;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(uri);
            request.AllowAutoRedirect = false;
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            request.Timeout = 6500;
            request.ReadWriteTimeout = 6500;
            request.UserAgent = "TeleArchiveNative/" + Program.Version;
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            {
                int status = (int)response.StatusCode;
                if (status >= 300 && status < 400)
                {
                    string location = response.Headers["Location"];
                    Uri next;
                    return !String.IsNullOrWhiteSpace(location) && Uri.TryCreate(uri, location, out next) && DownloadFile(next, path, maximum, redirects + 1);
                }
                if ((response.ContentType ?? "").IndexOf("image", StringComparison.OrdinalIgnoreCase) < 0 || response.ContentLength > maximum) return false;
                using (Stream input = response.GetResponseStream())
                using (FileStream output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read))
                {
                    byte[] buffer = new byte[8192];
                    int total = 0;
                    int read;
                    while ((read = input.Read(buffer, 0, Math.Min(buffer.Length, maximum - total))) > 0)
                    {
                        output.Write(buffer, 0, read);
                        total += read;
                        if (total >= maximum) break;
                    }
                    bool valid = total > 0 && total < maximum;
                    if (!valid) try { File.Delete(path); } catch { }
                    return valid;
                }
            }
        }

        private static bool IsPublicHttp(Uri uri)
        {
            if (uri == null || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) || uri.IsLoopback) return false;
            IPAddress[] addresses;
            try { addresses = Dns.GetHostAddresses(uri.DnsSafeHost); }
            catch { return false; }
            if (addresses.Length == 0) return false;
            foreach (IPAddress address in addresses)
            {
                if (IPAddress.IsLoopback(address)) return false;
                byte[] bytes = address.GetAddressBytes();
                if (address.AddressFamily == AddressFamily.InterNetwork)
                {
                    if (bytes[0] == 10 || bytes[0] == 127 || bytes[0] == 0 ||
                        (bytes[0] == 169 && bytes[1] == 254) ||
                        (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) ||
                        (bytes[0] == 192 && bytes[1] == 168)) return false;
                }
                else if (address.AddressFamily == AddressFamily.InterNetworkV6)
                {
                    if (address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6Multicast) return false;
                    if ((bytes[0] & 0xFE) == 0xFC) return false;
                }
            }
            return true;
        }

        private static string FirstMeta(string html, params string[] names)
        {
            foreach (Match tag in Regex.Matches(html, "<meta\\b[^>]*>", RegexOptions.IgnoreCase))
            {
                Dictionary<string, string> attributes = Attributes(tag.Value);
                string key;
                if (!attributes.TryGetValue("property", out key) && !attributes.TryGetValue("name", out key)) continue;
                foreach (string name in names)
                {
                    string content;
                    if (String.Equals(key, name, StringComparison.OrdinalIgnoreCase) && attributes.TryGetValue("content", out content)) return Decode(content);
                }
            }
            return "";
        }

        private static Dictionary<string, string> Attributes(string tag)
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match match in Regex.Matches(tag, "([a-zA-Z_:][-a-zA-Z0-9_:.]*)\\s*=\\s*(?:\"([^\"]*)\"|'([^']*)'|([^\\s>]+))"))
            {
                string value = match.Groups[2].Success ? match.Groups[2].Value : (match.Groups[3].Success ? match.Groups[3].Value : match.Groups[4].Value);
                result[match.Groups[1].Value] = value;
            }
            return result;
        }

        private static string TagText(string html, string tag)
        {
            Match match = Regex.Match(html, "<" + tag + "[^>]*>(.*?)</" + tag + ">", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            return match.Success ? Decode(Regex.Replace(match.Groups[1].Value, "<[^>]+>", " ")) : "";
        }

        private static string Decode(string value)
        {
            return WebUtility.HtmlDecode(value ?? "").Trim();
        }

        private static string Clean(string value, int maximum)
        {
            string clean = Regex.Replace(Decode(value), "\\s+", " ").Trim();
            return clean.Length <= maximum ? clean : clean.Substring(0, maximum).Trim() + "…";
        }

        private static string FriendlyDomain(Uri uri)
        {
            string host = uri == null ? "Ссылка" : uri.DnsSafeHost;
            return host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? host.Substring(4) : host;
        }

        private static string Hash(string value)
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder result = new StringBuilder();
                foreach (byte item in bytes) result.Append(item.ToString("x2"));
                return result.ToString();
            }
        }

        private static void Remember(string url, LinkPreviewData data)
        {
            lock (Sync) Memory[url] = data;
        }

        private static LinkPreviewData ReadCache(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string[] lines = File.ReadAllLines(path);
                if (lines.Length < 4) return null;
                return new LinkPreviewData
                {
                    Domain = From64(lines[0]), Title = From64(lines[1]), Description = From64(lines[2]),
                    ImagePath = File.Exists(From64(lines[3])) ? From64(lines[3]) : ""
                };
            }
            catch { return null; }
        }

        private static void WriteCache(string path, LinkPreviewData data)
        {
            try { File.WriteAllLines(path, new[] { To64(data.Domain), To64(data.Title), To64(data.Description), To64(data.ImagePath) }); }
            catch { }
        }

        private static string To64(string value) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? "")); }
        private static string From64(string value) { return Encoding.UTF8.GetString(Convert.FromBase64String(value ?? "")); }
    }

    internal sealed class LinkPreviewCard : Border
    {
        private readonly TextBlock _domain;
        private readonly TextBlock _title;
        private readonly TextBlock _description;
        private readonly Border _imageHost;
        private readonly string _url;

        public LinkPreviewCard(LinkItem item, Action<string> open)
        {
            _url = item.Url;
            Background = Ui.Brush("#26374656");
            BorderBrush = Ui.Accent;
            BorderThickness = new Thickness(3, 0, 0, 0);
            CornerRadius = new CornerRadius(5);
            Padding = new Thickness(10, 8, 8, 8);
            Margin = new Thickness(0, 6, 0, 0);
            MaxWidth = 560;
            Cursor = Cursors.Hand;
            ToolTip = _url;

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel copy = new StackPanel();
            Uri uri;
            string host = Uri.TryCreate(_url, UriKind.Absolute, out uri) ? uri.DnsSafeHost : "Ссылка";
            _domain = Ui.TextBlock(host, 10.5, Ui.Accent);
            _title = Ui.TextBlock(String.IsNullOrWhiteSpace(item.Label) ? host : item.Label, 13, Ui.Text);
            _title.FontWeight = FontWeights.SemiBold;
            _title.MaxHeight = 40;
            _description = Ui.TextBlock(_url, 11, Ui.Muted);
            _description.MaxHeight = 48;
            _description.TextTrimming = TextTrimming.CharacterEllipsis;
            copy.Children.Add(_domain);
            copy.Children.Add(_title);
            copy.Children.Add(_description);
            grid.Children.Add(copy);
            _imageHost = new Border { Width = 0, Height = 68, Margin = new Thickness(10, 0, 0, 0), CornerRadius = new CornerRadius(6), ClipToBounds = true };
            Grid.SetColumn(_imageHost, 1);
            grid.Children.Add(_imageHost);
            Child = grid;
            MouseLeftButtonUp += delegate { if (open != null) open(_url); };
            LoadPreview();
        }

        private async void LoadPreview()
        {
            LinkPreviewData data = await LinkPreviewService.GetAsync(_url);
            if (data == null) return;
            _domain.Text = data.Domain;
            _title.Text = data.Title;
            _description.Text = data.Description;
            if (!String.IsNullOrWhiteSpace(data.ImagePath) && File.Exists(data.ImagePath))
            {
                _imageHost.Width = 92;
                AsyncImage image = new AsyncImage { PreserveAspect = false };
                image.Load(data.ImagePath, 240);
                _imageHost.Child = image;
            }
        }
    }
}
