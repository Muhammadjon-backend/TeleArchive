using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LinqExpression = System.Linq.Expressions.Expression;

namespace TeleArchiveNative
{
    internal static partial class Ui
    {
        public const string MenuGlyph = "\uE700";
        public const string BackGlyph = "\uE72B";
        public const string SearchGlyph = "\uE721";
        public const string CalendarGlyph = "\uE787";
        public const string CloseGlyph = "\uE711";
        public const string PlayGlyph = "\uE768";
        public const string PauseGlyph = "\uE769";
        public const string PreviousGlyph = "\uE892";
        public const string NextGlyph = "\uE893";
        public const string VolumeGlyph = "\uE767";
        public const string MuteGlyph = "\uE74F";
        public const string UpGlyph = "\uE70E";
        public const string DownGlyph = "\uE70D";
        public const string FullscreenGlyph = "\uE740";
        public const string ExitFullscreenGlyph = "\uE73F";
        public const string PictureInPictureGlyph = "\uE7F4";
        public const string SettingsGlyph = "\uE713";
        public const string PinGlyph = "\uE718";
        public const string ListGlyph = "\uE8FD";
        public const string EditGlyph = "\uE70F";
        public static readonly FontFamily IconFont = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        public static readonly SolidColorBrush Window = LiveBrush("#101820");
        public static readonly SolidColorBrush Chat = LiveBrush("#0E1621");
        public static readonly SolidColorBrush Surface = LiveBrush("#17212B");
        public static readonly SolidColorBrush Surface2 = LiveBrush("#202B36");
        public static readonly SolidColorBrush SurfaceHover = LiveBrush("#253746");
        public static readonly SolidColorBrush Line = LiveBrush("#273846");
        public static readonly SolidColorBrush Text = LiveBrush("#F1F4F6");
        public static readonly SolidColorBrush Muted = LiveBrush("#A5B5C2");
        public static readonly SolidColorBrush Accent = LiveBrush("#4EA4E6");
        public static readonly SolidColorBrush AccentStrong = LiveBrush("#3390EC");
        public static readonly SolidColorBrush Incoming = LiveBrush("#223340");
        public static readonly SolidColorBrush Outgoing = LiveBrush("#2D5372");
        public static readonly SolidColorBrush Highlight = LiveBrush("#487E9E");

        public static bool IsLight { get; private set; }

        public static void ApplyTheme(bool light)
        {
            IsLight = light;
            Set(Window, light ? "#F1F3F5" : "#101820");
            Set(Chat, light ? "#DCE8D6" : "#11212D");
            Set(Service, light ? "#546E61" : "#344E60");
            Set(ReplyFill, light ? "#172B8975" : "#245C9AB8");
            Set(Selection, light ? "#D7EAF6" : "#29485F");
            Set(OutgoingTime, light ? "#447740" : "#BADBF5");
            Set(Surface, light ? "#FFFFFF" : "#17212B");
            Set(Surface2, light ? "#F0F3F5" : "#202B36");
            Set(SurfaceHover, light ? "#DCE5ED" : "#253746");
            Set(Line, light ? "#DFE5E9" : "#273846");
            Set(Text, light ? "#182533" : "#F1F4F6");
            Set(Muted, light ? "#526978" : "#A5B5C2");
            Set(Accent, light ? "#146DA2" : "#77C3F3");
            Set(AccentStrong, light ? "#226E9D" : "#296D9C");
            Set(Incoming, light ? "#FFFFFF" : "#223340");
            Set(Outgoing, light ? "#E0F5D2" : "#2D5372");
            Set(Highlight, light ? "#A9D8F2" : "#487E9E");
        }

        private static SolidColorBrush LiveBrush(string value)
        {
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));
        }

        private static void Set(SolidColorBrush brush, string value)
        {
            brush.Color = (Color)ColorConverter.ConvertFromString(value);
        }

        public static SolidColorBrush Brush(string value)
        {
            SolidColorBrush brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));
            brush.Freeze();
            return brush;
        }

        public static SolidColorBrush Copy(SolidColorBrush source)
        {
            return new SolidColorBrush(source == null ? Colors.Transparent : source.Color);
        }

        public static TextBlock TextBlock(string text, double size, Brush color)
        {
            TextBlock block = new TextBlock
            {
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = size,
                Foreground = color,
                TextWrapping = TextWrapping.Wrap
            };
            EmojiText.Set(block, text ?? "", size);
            return block;
        }

        public static Button IconButton(string text, string tooltip)
        {
            Button button = new Button
            {
                Content = text,
                ToolTip = tooltip,
                Width = 40,
                Height = 40,
                Margin = new Thickness(2),
                Foreground = Text,
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                FontSize = 18,
                FontFamily = IconFont,
                Padding = new Thickness(0),
                Cursor = Cursors.Hand
            };
            button.Template = ToolTemplate;
            System.Windows.Automation.AutomationProperties.SetName(button, tooltip);
            return button;
        }

        public static ControlTemplate FlatButtonTemplate()
        {
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(content);
            return new ControlTemplate(typeof(Button)) { VisualTree = border };
        }

        public static void BindPointerScrub(Slider slider, Action begin, Action commit, double inset = 8)
        {
            Action<MouseEventArgs> move = delegate(MouseEventArgs e)
            {
                double ratio = Math.Max(0, Math.Min(1, (e.GetPosition(slider).X - inset) / Math.Max(1, slider.ActualWidth - inset * 2)));
                slider.Value = slider.Minimum + ratio * (slider.Maximum - slider.Minimum);
            };
            slider.PreviewMouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                begin(); slider.CaptureMouse(); move(e); e.Handled = true;
            };
            slider.PreviewMouseMove += delegate(object sender, MouseEventArgs e)
            {
                if (slider.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed) { move(e); e.Handled = true; }
            };
            slider.PreviewMouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs e)
            {
                if (!slider.IsMouseCaptured) return;
                move(e); commit(); slider.ReleaseMouseCapture(); e.Handled = true;
            };
            slider.LostMouseCapture += delegate { commit(); };
        }

        public static Button PlayerButton(string text, string tooltip)
        {
            Button button = IconButton(text, tooltip);
            if (text == PlayGlyph || text == PauseGlyph || text == PreviousGlyph || text == NextGlyph) button.Content = TransportIcon(text);
            button.Width = 38;
            button.Height = 38;
            button.Margin = new Thickness(2);
            button.Padding = new Thickness(0);
            button.FontFamily = IconFont;
            button.FontSize = 16;
            button.FontWeight = FontWeights.SemiBold;
            button.Foreground = Accent;
            button.Background = SurfaceHover;
            button.BorderBrush = Line;
            button.BorderThickness = new Thickness(1);
            return button;
        }

        public static FrameworkElement SidePanelIcon()
        {
            Grid icon = new Grid { Width = 19, Height = 17 };
            Border outline = new Border
            {
                Width = 18, Height = 16, CornerRadius = new CornerRadius(2),
                BorderThickness = new Thickness(1.5), BorderBrush = Accent,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Border divider = new Border
            {
                Width = 1.5, Height = 13, Background = Accent,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            };
            icon.Children.Add(outline);
            icon.Children.Add(divider);
            return icon;
        }

        public static Image AssetImage(string fileName, double size)
        {
            Image image = new Image
            {
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                SnapsToDevicePixels = true
            };
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icons", fileName ?? "");
                if (!File.Exists(path)) return image;
                BitmapImage source = new BitmapImage();
                source.BeginInit();
                source.CacheOption = BitmapCacheOption.OnLoad;
                source.UriSource = new Uri(path, UriKind.Absolute);
                source.EndInit();
                source.Freeze();
                image.Source = source;
            }
            catch { }
            return image;
        }

        public static FrameworkElement AssetIcon(string fileName, double size)
        {
            Image source = AssetImage(fileName, size);
            if (source.Source == null) return source;
            return new Border
            {
                Width = size,
                Height = size,
                Background = Accent,
                OpacityMask = new ImageBrush(source.Source) { Stretch = Stretch.Uniform }
            };
        }

        public static string Initials(string name)
        {
            string value = String.IsNullOrWhiteSpace(name) ? "T" : name.Trim();
            string[] parts = value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "T";
            string first = StringInfo.GetNextTextElement(parts[0], 0);
            string last = parts.Length > 1 ? StringInfo.GetNextTextElement(parts[parts.Length - 1], 0) : "";
            return (first + last).ToUpperInvariant();
        }

        public static double ChatWheelPixels(int delta)
        {
            if (delta == 0) return 0;
            double impulse = Math.Min(4.0, Math.Abs(delta) / 120.0);
            return Math.Sign(delta) * 26.25 * impulse;
        }

        public static double MediaWheelPixels(int delta)
        {
            return ChatWheelPixels(delta);
        }

        public static double ListWheelPixels(int delta)
        {
            if (delta == 0) return 0;
            double fraction = Math.Min(1.0, Math.Abs(delta) / 120.0);
            return Math.Sign(delta) * 18.0 * fraction;
        }
    }

    public sealed class ThemeSwitchControl : Border
    {
        private readonly System.Windows.Shapes.Ellipse _knob;
        private bool _light;
        private bool _dragging;
        private bool _moved;
        private Point _pressed;

        public event Action<bool> ThemeChanged;

        public ThemeSwitchControl(bool light)
        {
            Width = 42;
            Height = 22;
            CornerRadius = new CornerRadius(11);
            Background = Ui.SurfaceHover;
            BorderBrush = Ui.Line;
            BorderThickness = new Thickness(1);
            Cursor = Cursors.Hand;
            ToolTip = "Переключить светлую или тёмную тему";
            Grid track = new Grid();
            _knob = new System.Windows.Shapes.Ellipse { Width = 16, Height = 16, Fill = Ui.AccentStrong, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
            track.Children.Add(_knob);
            Child = track;
            SetLight(light, false);

            PreviewMouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs eventArgs)
            {
                _dragging = true;
                _moved = false;
                _pressed = eventArgs.GetPosition(this);
                CaptureMouse();
                eventArgs.Handled = true;
            };
            PreviewMouseMove += delegate(object sender, MouseEventArgs eventArgs)
            {
                if (!_dragging || eventArgs.LeftButton != MouseButtonState.Pressed) return;
                Point current = eventArgs.GetPosition(this);
                if (Math.Abs(current.X - _pressed.X) > 3) _moved = true;
                PreviewPosition(current.X >= ActualWidth / 2.0);
                eventArgs.Handled = true;
            };
            PreviewMouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs eventArgs)
            {
                if (!_dragging) return;
                Point current = eventArgs.GetPosition(this);
                bool target = _moved ? current.X >= ActualWidth / 2.0 : !_light;
                _dragging = false;
                ReleaseMouseCapture();
                SetLight(target, true);
                eventArgs.Handled = true;
            };
            LostMouseCapture += delegate { _dragging = false; };
        }

        public bool IsLight
        {
            get { return _light; }
            set { SetLight(value, false); }
        }

        private void SetLight(bool light, bool notify)
        {
            bool changed = _light != light;
            _light = light;
            PreviewPosition(light);
            if (notify && changed)
            {
                Action<bool> handler = ThemeChanged;
                if (handler != null) handler(light);
            }
        }

        private void PreviewPosition(bool light)
        {
            _knob.Margin = light ? new Thickness(22, 0, 3, 0) : new Thickness(3, 0, 22, 0);
        }
    }

    internal static class EmojiText
    {
        private const int CellSize = 48;
        private const int AtlasColumns = 64;
        private const int MaximumSequenceLength = 16;
        private static readonly Dictionary<string, int> EmojiPages = new Dictionary<string, int>(StringComparer.Ordinal);
        private static readonly Dictionary<int, BitmapSource> Crops = new Dictionary<int, BitmapSource>();
        private static readonly object Sync = new object();
        private static BitmapSource _atlas;
        private static bool _initialized;

        public static void Set(TextBlock block, string value, double baseSize)
        {
            block.Inlines.Clear();
            Append(block, value, baseSize);
        }

        public static void Append(TextBlock block, string value, double baseSize)
        {
            string text = value ?? "";
            if (text.Length == 0) return;
            EnsureInitialized();
            if (_atlas == null || EmojiPages.Count == 0)
            {
                block.Inlines.Add(new Run(text));
                return;
            }

            List<UnicodeScalar> scalars = ReadScalars(text);
            StringBuilder plain = new StringBuilder();
            int position = 0;
            while (position < scalars.Count)
            {
                int page;
                int length;
                if (MayStartEmoji(scalars[position].Value) && FindEmoji(scalars, position, out page, out length))
                {
                    FlushPlain(block, plain);
                    AddEmoji(block, page, baseSize);
                    position += length;
                }
                else
                {
                    plain.Append(scalars[position].Text);
                    position++;
                }
            }
            FlushPlain(block, plain);
        }

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            lock (Sync)
            {
                if (_initialized) return;
                _initialized = true;
                try
                {
                    string root = AppDomain.CurrentDomain.BaseDirectory;
                    string mapPath = Path.Combine(root, "emoji", "emoji.map");
                    string atlasPath = Path.Combine(root, "emoji", "emoji-atlas.png");
                    if (!File.Exists(mapPath) || !File.Exists(atlasPath)) return;
                    foreach (string line in File.ReadAllLines(mapPath))
                    {
                        int separator = line.IndexOf('=');
                        int page;
                        if (separator <= 0 || !Int32.TryParse(line.Substring(separator + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out page)) continue;
                        EmojiPages[line.Substring(0, separator)] = page;
                    }
                    BitmapImage bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
                    bitmap.UriSource = new Uri(atlasPath, UriKind.Absolute);
                    bitmap.EndInit();
                    bitmap.Freeze();
                    _atlas = bitmap;
                }
                catch
                {
                    EmojiPages.Clear();
                    _atlas = null;
                }
            }
        }

        private static List<UnicodeScalar> ReadScalars(string value)
        {
            List<UnicodeScalar> result = new List<UnicodeScalar>();
            for (int index = 0; index < value.Length; index++)
            {
                if (Char.IsHighSurrogate(value[index]) && index + 1 < value.Length && Char.IsLowSurrogate(value[index + 1]))
                {
                    result.Add(new UnicodeScalar(Char.ConvertToUtf32(value[index], value[index + 1]), value.Substring(index, 2)));
                    index++;
                }
                else result.Add(new UnicodeScalar(value[index], value[index].ToString()));
            }
            return result;
        }

        private static bool FindEmoji(List<UnicodeScalar> scalars, int start, out int page, out int matchedLength)
        {
            int maximum = Math.Min(MaximumSequenceLength, scalars.Count - start);
            for (int length = maximum; length >= 1; length--)
            {
                StringBuilder key = new StringBuilder();
                StringBuilder withoutVariation = new StringBuilder();
                for (int offset = 0; offset < length; offset++)
                {
                    if (offset > 0) key.Append('-');
                    key.Append(scalars[start + offset].Value.ToString("x", CultureInfo.InvariantCulture));
                    if (scalars[start + offset].Value != 0xFE0F)
                    {
                        if (withoutVariation.Length > 0) withoutVariation.Append('-');
                        withoutVariation.Append(scalars[start + offset].Value.ToString("x", CultureInfo.InvariantCulture));
                    }
                }
                if (EmojiPages.TryGetValue(key.ToString(), out page))
                {
                    matchedLength = length;
                    return true;
                }
                if (withoutVariation.Length != key.Length && EmojiPages.TryGetValue(withoutVariation.ToString(), out page))
                {
                    matchedLength = length;
                    return true;
                }
            }
            page = -1;
            matchedLength = 0;
            return false;
        }

        private static void FlushPlain(TextBlock block, StringBuilder plain)
        {
            if (plain.Length == 0) return;
            block.Inlines.Add(new Run(plain.ToString()));
            plain.Clear();
        }

        private static void AddEmoji(TextBlock block, int page, double baseSize)
        {
            BitmapSource crop;
            if (!Crops.TryGetValue(page, out crop))
            {
                int x = (page % AtlasColumns) * CellSize;
                int y = (page / AtlasColumns) * CellSize;
                if (_atlas == null || x + CellSize > _atlas.PixelWidth || y + CellSize > _atlas.PixelHeight) return;
                CroppedBitmap bitmap = new CroppedBitmap(_atlas, new Int32Rect(x, y, CellSize, CellSize));
                bitmap.Freeze();
                crop = bitmap;
                Crops[page] = crop;
            }
            double size = Math.Max(14, baseSize * 1.24);
            Image image = new Image
            {
                Source = crop,
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                Margin = new Thickness(0, 0, 0, -2),
                SnapsToDevicePixels = true
            };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            InlineUIContainer inline = new InlineUIContainer(image);
            inline.BaselineAlignment = BaselineAlignment.Center;
            block.Inlines.Add(inline);
        }

        private static bool MayStartEmoji(int code)
        {
            return code == 0x23 || code == 0x2A || (code >= 0x30 && code <= 0x39) ||
                   code == 0xA9 || code == 0xAE || (code >= 0x2000 && code <= 0x3299) ||
                   (code >= 0x1F000 && code <= 0x1FAFF);
        }

        private sealed class UnicodeScalar
        {
            public int Value;
            public string Text;

            public UnicodeScalar(int value, string text)
            {
                Value = value;
                Text = text;
            }
        }
    }

    internal static class RichText
    {
        public static void Set(TextBlock block, MessageItem message, Action<string> open)
        {
            block.Inlines.Clear();
            string value = message == null ? "" : (message.Text ?? "");
            List<LinkItem> links = message == null || message.Links == null
                ? new List<LinkItem>()
                : new List<LinkItem>(message.Links);
            links.Sort(delegate(LinkItem left, LinkItem right) { return left.Start.CompareTo(right.Start); });

            int position = 0;
            foreach (LinkItem link in links)
            {
                if (link == null || link.Start < position || link.Start < 0 || link.Start >= value.Length || link.Length <= 0) continue;
                int length = Math.Min(link.Length, value.Length - link.Start);
                if (link.Start > position) EmojiText.Append(block, value.Substring(position, link.Start - position), block.FontSize);
                Hyperlink hyperlink = new Hyperlink(new Run(value.Substring(link.Start, length)))
                {
                    Foreground = Ui.Accent,
                    TextDecorations = null,
                    Cursor = Cursors.Hand,
                    ToolTip = link.Url
                };
                string target = link.Url;
                hyperlink.Click += delegate { if (open != null && !String.IsNullOrWhiteSpace(target)) open(target); };
                block.Inlines.Add(hyperlink);
                position = link.Start + length;
            }
            if (position < value.Length) EmojiText.Append(block, value.Substring(position), block.FontSize);
        }
    }

    public sealed class PayloadRoutedEventArgs : RoutedEventArgs
    {
        public object Payload { get; private set; }

        public PayloadRoutedEventArgs(RoutedEvent routedEvent, object payload) : base(routedEvent)
        {
            Payload = payload;
        }
    }

    internal static class PreviewBitmaps
    {
        private const long Budget = 32L * 1024 * 1024;
        private static readonly object Gate = new object();
        private static readonly Dictionary<string, LinkedListNode<Entry>> Index =
            new Dictionary<string, LinkedListNode<Entry>>(StringComparer.OrdinalIgnoreCase);
        private static readonly LinkedList<Entry> Recency = new LinkedList<Entry>();
        private static readonly SemaphoreSlim Decoders = new SemaphoreSlim(3);
        private static long _bytes;

        private sealed class Entry
        {
            public string Key;
            public BitmapImage Image;
            public long Bytes;
        }

        public static BitmapImage Read(string path, int edge)
        {
            if (String.IsNullOrEmpty(path)) return null;
            try
            {
                var file = new FileInfo(path);
                if (!file.Exists) return null;
                string key = file.FullName + "|" + file.Length + "|" + file.LastWriteTimeUtc.Ticks + "|" + edge;
                BitmapImage hit = Find(key);
                if (hit != null) return hit;
                Decoders.Wait();
                try
                {
                    hit = Find(key);
                    if (hit != null) return hit;
                    using (var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    {
                        var frame = BitmapFrame.Create(source, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
                        int width = frame.PixelWidth, height = frame.PixelHeight;
                        source.Position = 0;
                        BitmapImage image = new BitmapImage();
                        image.BeginInit();
                        image.CacheOption = BitmapCacheOption.OnLoad;
                        image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                        if (width >= height) image.DecodePixelWidth = Math.Min(edge, width);
                        else image.DecodePixelHeight = Math.Min(edge, height);
                        image.StreamSource = source;
                        image.EndInit();
                        image.Freeze();
                        var entry = new Entry { Key = key, Image = image, Bytes = 4L * image.PixelWidth * image.PixelHeight };
                        lock (Gate)
                        {
                            if (!Index.ContainsKey(key))
                            {
                                Index.Add(key, Recency.AddFirst(entry));
                                _bytes += entry.Bytes;
                                while (_bytes > Budget)
                                {
                                    var oldest = Recency.Last.Value;
                                    _bytes -= oldest.Bytes;
                                    Index.Remove(oldest.Key);
                                    Recency.RemoveLast();
                                }
                            }
                        }
                        return image;
                    }
                }
                finally { Decoders.Release(); }
            }
            catch (Exception) { return null; }
        }

        private static BitmapImage Find(string key)
        {
            lock (Gate)
            {
                LinkedListNode<Entry> node;
                if (!Index.TryGetValue(key, out node)) return null;
                Recency.Remove(node);
                Recency.AddFirst(node);
                return node.Value.Image;
            }
        }
    }

    public sealed class AsyncImage : Border
    {
        private readonly Image _image;
        private readonly TextBlock _placeholder;
        private int _version;

        public AsyncImage()
        {
            Background = Ui.Surface2;
            CornerRadius = new CornerRadius(8);
            ClipToBounds = true;
            Grid grid = new Grid();
            grid.SizeChanged += delegate {
                grid.Clip = new RectangleGeometry(new Rect(0,0,grid.ActualWidth,grid.ActualHeight), CornerRadius.TopLeft, CornerRadius.TopLeft);
            };
            _placeholder = new TextBlock { Text = "\uEB9F", FontFamily = Ui.IconFont, FontSize = 22, Foreground = Ui.Muted };
            _placeholder.HorizontalAlignment = HorizontalAlignment.Center;
            _placeholder.VerticalAlignment = VerticalAlignment.Center;
            _image = new Image { Stretch = Stretch.UniformToFill };
            grid.Children.Add(_placeholder);
            grid.Children.Add(_image);
            Child = grid;
        }

        public bool PreserveAspect
        {
            get { return _image.Stretch == Stretch.Uniform; }
            set { _image.Stretch = value ? Stretch.Uniform : Stretch.UniformToFill; }
        }

        public async void Load(string path, int decodeWidth, string fallback = null)
        {
            int request = ++_version;
            _image.Source = null;
            _placeholder.Visibility = Visibility.Visible;
            if (String.IsNullOrWhiteSpace(path) && String.IsNullOrWhiteSpace(fallback)) return;
            var bitmap = await Task.Run(delegate {
                return PreviewBitmaps.Read(path, decodeWidth) ??
                    (String.Equals(path, fallback, StringComparison.OrdinalIgnoreCase) ? null : PreviewBitmaps.Read(fallback, decodeWidth));
            });
            if (request != _version || bitmap == null) return;
            _image.Source = bitmap;
            _placeholder.Visibility = Visibility.Collapsed;
        }
    }

    public sealed class InlineVideoControl : Border
    {
        private readonly MediaElement _media;
        private readonly Button _toggle;
        private readonly AsyncImage _poster;
        private readonly Grid _surface;
        private readonly bool _autoplay;
        private readonly bool _roundMessage;
        private readonly string _path;
        private readonly long _sequence;
        private readonly Action<MediaOpenRequest> _openViewer;
        private readonly Action<bool> _playbackChanged;
        private bool _playing;

        public InlineVideoControl(string path, string posterPath, bool autoplay, bool roundMessage, int mediaWidth, int mediaHeight, long sequence, Action<MediaOpenRequest> openViewer, Action<bool> playbackChanged = null)
        {
            _autoplay = autoplay;
            _roundMessage = roundMessage;
            _path = path;
            _sequence = sequence;
            _openViewer = openViewer;
            _playbackChanged = playbackChanged;
            CornerRadius = new CornerRadius(roundMessage ? 110 : 9);
            ClipToBounds = roundMessage;
            Background = Brushes.Black;
            Width = roundMessage ? 220 : 430;
            MaxWidth = 520;
            Height = roundMessage ? 220 : VideoHeight(mediaWidth, mediaHeight, 430);
            if (!roundMessage && mediaWidth > 0 && mediaHeight > 0 && Height >= 420)
                Width = Math.Max(180, 420.0 * mediaWidth / mediaHeight);
            Margin = new Thickness(0, 3, 0, 5);

            Grid grid = new Grid();
            _surface = grid;
            if (roundMessage)
            {
                grid.Cursor = Cursors.Hand;
                grid.MouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs eventArgs)
                {
                    eventArgs.Handled = true;
                    Toggle();
                };
                SizeChanged += delegate { UpdateRoundShape(); };
                UpdateRoundShape();
            }
            _poster = new AsyncImage { PreserveAspect = true };
            _poster.Load(posterPath, 520);
            grid.Children.Add(_poster);

            _media = new MediaElement
            {
                LoadedBehavior = MediaState.Manual,
                UnloadedBehavior = MediaState.Manual,
                Stretch = Stretch.Uniform,
                ScrubbingEnabled = true,
                IsMuted = autoplay || (roundMessage && playbackChanged != null),
                Visibility = Visibility.Hidden
            };
            _media.MediaEnded += MediaEnded;
            _media.MediaFailed += delegate { _playing = false; _toggle.Content = Ui.TransportIcon(Ui.PlayGlyph); };
            grid.Children.Add(_media);

            _toggle = Ui.PlayerButton(Ui.PlayGlyph, "Пауза / воспроизведение");
            _toggle.Width = 52;
            _toggle.Height = 52;
            _toggle.HorizontalAlignment = HorizontalAlignment.Center;
            _toggle.VerticalAlignment = VerticalAlignment.Center;
            _toggle.Foreground = Brushes.White;
            _toggle.Background = Ui.Brush("#AA17212B");
            _toggle.FontSize = 19;
            _toggle.Click += delegate { Toggle(); };
            if (!roundMessage && !autoplay) grid.Children.Add(_toggle);
            if (!roundMessage && !autoplay)
            {
                Button fullscreen = Ui.IconButton(Ui.FullscreenGlyph, "Открыть на весь экран");
                fullscreen.Width = 38;
                fullscreen.Height = 38;
                fullscreen.HorizontalAlignment = HorizontalAlignment.Right;
                fullscreen.VerticalAlignment = VerticalAlignment.Top;
                fullscreen.Margin = new Thickness(7);
                fullscreen.Background = Ui.Brush("#AA17212B");
                fullscreen.Click += delegate(object sender, RoutedEventArgs eventArgs)
                {
                    eventArgs.Handled = true;
                    OpenViewer();
                };
                grid.Children.Add(fullscreen);
            }
            Child = grid;

            Loaded += delegate
            {
                if (_autoplay && EnsureSource())
                {
                    _media.Visibility = Visibility.Visible;
                    _poster.Visibility = Visibility.Collapsed;
                    _toggle.Visibility = Visibility.Collapsed;
                    _media.Play();
                    _playing = true;
                }
            };
            Unloaded += delegate
            {
                try { _media.Stop(); _media.Source = null; } catch { }
                _playing = false;
            };
        }

        private bool EnsureSource()
        {
            if (_media.Source != null) return true;
            if (String.IsNullOrWhiteSpace(_path) || !File.Exists(_path)) return false;
            try { _media.Source = new Uri(_path, UriKind.Absolute); return true; }
            catch { return false; }
        }

        private void Toggle()
        {
            if (!EnsureSource()) return;
            if (_playing)
            {
                _media.Pause();
                _playing = false;
                _toggle.Content = Ui.TransportIcon(Ui.PlayGlyph);
                _toggle.Visibility = Visibility.Visible;
                if (_roundMessage) SetRoundSize(220);
                if (_playbackChanged != null) _playbackChanged(false);
            }
            else
            {
                _media.Visibility = Visibility.Visible;
                _poster.Visibility = Visibility.Collapsed;
                _media.Play();
                _playing = true;
                _toggle.Content = Ui.TransportIcon(Ui.PauseGlyph);
                if (_roundMessage) SetRoundSize(270);
                if (_playbackChanged != null) _playbackChanged(true);
            }
        }

        public void PauseFromPlayer()
        {
            if (!_playing) return;
            try { _media.Pause(); } catch { }
            _playing = false;
            _toggle.Content = Ui.TransportIcon(Ui.PlayGlyph);
            _toggle.Visibility = Visibility.Visible;
            if (_roundMessage) SetRoundSize(220);
        }

        public void ResumeFromPlayer()
        {
            if (_playing || !IsLoaded || !EnsureSource()) return;
            try
            {
                _media.Visibility = Visibility.Visible;
                _poster.Visibility = Visibility.Collapsed;
                _media.Play();
                _playing = true;
                _toggle.Content = Ui.TransportIcon(Ui.PauseGlyph);
                if (_roundMessage) SetRoundSize(270);
            }
            catch { }
        }

        public void StopFromPlayer()
        {
            try { _media.Stop(); } catch { }
            _playing = false;
            _toggle.Content = Ui.TransportIcon(Ui.PlayGlyph);
            _toggle.Visibility = Visibility.Visible;
            _poster.Visibility = Visibility.Visible;
            _media.Visibility = Visibility.Hidden;
            if (_roundMessage) SetRoundSize(220);
        }

        public void SetRateFromPlayer(double value)
        {
            try { _media.SpeedRatio = value; } catch { }
        }

        public void SeekFromPlayer(TimeSpan position)
        {
            if (!IsLoaded || !EnsureSource()) return;
            try { _media.Position = position < TimeSpan.Zero ? TimeSpan.Zero : position; }
            catch { }
        }

        public void SyncFromPlayer(TimeSpan position, bool playing, double rate)
        {
            if (!IsLoaded || !EnsureSource()) return;
            try
            {
                _media.SpeedRatio = rate;
                if (Math.Abs((_media.Position - position).TotalSeconds) > 0.35)
                    _media.Position = position < TimeSpan.Zero ? TimeSpan.Zero : position;
                _media.Visibility = Visibility.Visible;
                _poster.Visibility = Visibility.Collapsed;
                if (playing)
                {
                    if (!_playing) _media.Play();
                    _playing = true;
                    _toggle.Content = Ui.TransportIcon(Ui.PauseGlyph);
                    if (_roundMessage) SetRoundSize(270);
                }
                else
                {
                    if (_playing) _media.Pause();
                    _playing = false;
                    _toggle.Content = Ui.TransportIcon(Ui.PlayGlyph);
                    if (_roundMessage) SetRoundSize(220);
                }
                _toggle.Visibility = Visibility.Visible;
            }
            catch { }
        }

        private void SetRoundSize(double size)
        {
            if (!_roundMessage) return;
            Width = size;
            Height = size;
            UpdateRoundShape();
        }

        private void UpdateRoundShape()
        {
            if (!_roundMessage || _surface == null) return;
            double width = Double.IsNaN(Width) || Width <= 0 ? ActualWidth : Width;
            double height = Double.IsNaN(Height) || Height <= 0 ? ActualHeight : Height;
            if (width <= 0 || height <= 0) return;
            double diameter = Math.Min(width, height);
            CornerRadius = new CornerRadius(diameter / 2.0);
            _surface.Clip = new EllipseGeometry(new Point(width / 2.0, height / 2.0), diameter / 2.0, diameter / 2.0);
        }

        private void OpenViewer()
        {
            if (_openViewer == null || String.IsNullOrWhiteSpace(_path)) return;
            TimeSpan position = TimeSpan.Zero;
            try { position = _media.Position; } catch { }
            bool wasPlaying = _playing;
            try { _media.Pause(); } catch { }
            _playing = false;
            _toggle.Content = Ui.TransportIcon(Ui.PlayGlyph);
            _toggle.Visibility = Visibility.Visible;
            _openViewer(new MediaOpenRequest
            {
                Sequence = _sequence,
                Path = _path,
                MediaType = _autoplay ? "animation" : "video_file",
                StartPosition = position,
                StartFullscreen = true,
                WasPlaying = wasPlaying,
                PlaybackReturned = delegate(TimeSpan returnedPosition, bool continuePlaying)
                {
                    if (!IsLoaded || !EnsureSource()) return;
                    try
                    {
                        _media.Position = returnedPosition;
                        if (continuePlaying)
                        {
                            _media.Visibility = Visibility.Visible;
                            _poster.Visibility = Visibility.Collapsed;
                            _media.Play();
                            _playing = true;
                            _toggle.Content = Ui.TransportIcon(Ui.PauseGlyph);
                        }
                    }
                    catch { }
                }
            });
        }

        private static double VideoHeight(int width, int height, double displayWidth)
        {
            if (width <= 0 || height <= 0) return 280;
            return Math.Max(150, Math.Min(420, displayWidth * height / width));
        }

        private void MediaEnded(object sender, RoutedEventArgs eventArgs)
        {
            if (_autoplay)
            {
                _media.Position = TimeSpan.Zero;
                _media.Play();
                return;
            }
            _playing = false;
            _toggle.Content = Ui.TransportIcon(Ui.PlayGlyph);
            _toggle.Visibility = Visibility.Visible;
            if (_roundMessage) SetRoundSize(220);
            if (_playbackChanged != null) _playbackChanged(false);
        }
    }

    internal sealed class ModernAudioPlayer
    {
        private readonly Type _playerType;
        private readonly Type _sessionType;
        private readonly Type _sourceType;
        private readonly Type _storageFileType;
        private readonly object _player;
        private readonly object _session;
        private readonly List<EventBinding> _bindings = new List<EventBinding>();
        private object _source;
        private string _lastError = "";

        public event Action Opened;
        public event Action Ended;
        public event Action Failed;

        public ModernAudioPlayer()
        {
            try
            {
                _playerType = Type.GetType("Windows.Media.Playback.MediaPlayer, Windows, ContentType=WindowsRuntime", false);
                _sourceType = Type.GetType("Windows.Media.Core.MediaSource, Windows, ContentType=WindowsRuntime", false);
                _storageFileType = Type.GetType("Windows.Storage.StorageFile, Windows, ContentType=WindowsRuntime", false);
                if (_playerType == null || _sourceType == null) return;
                _player = Activator.CreateInstance(_playerType);
                if (_player == null) return;
                PropertyInfo autoplay = _playerType.GetProperty("AutoPlay");
                if (autoplay != null) autoplay.SetValue(_player, false, null);
                PropertyInfo volume = _playerType.GetProperty("Volume");
                if (volume != null) volume.SetValue(_player, 1.0, null);
                PropertyInfo playbackSession = _playerType.GetProperty("PlaybackSession");
                _sessionType = playbackSession == null ? null : playbackSession.PropertyType;
                _session = playbackSession == null ? null : playbackSession.GetValue(_player, null);
                Bind("MediaOpened", delegate { Action handler = Opened; if (handler != null) handler(); });
                Bind("MediaEnded", delegate { Action handler = Ended; if (handler != null) handler(); });
                Bind("MediaFailed", delegate { Action handler = Failed; if (handler != null) handler(); });
            }
            catch { _player = null; _session = null; }
        }

        public bool Available { get { return _player != null && _session != null; } }
        public string LastError { get { return _lastError; } }

        public bool CanSeek
        {
            get
            {
                if (_session == null) return false;
                try
                {
                    PropertyInfo property = SessionProperty("CanSeek");
                    object value = property == null ? null : property.GetValue(_session, null);
                    return value != null && Convert.ToBoolean(value, CultureInfo.InvariantCulture);
                }
                catch { return false; }
            }
        }

        public bool Open(string path)
        {
            if (!Available || String.IsNullOrWhiteSpace(path) || !File.Exists(path)) return false;
            try
            {
                CloseSource();
                _lastError = "";
                object storageFile = GetStorageFile(path);
                MethodInfo create = null;
                foreach (MethodInfo method in _sourceType.GetMethods(BindingFlags.Public | BindingFlags.Static))
                {
                    if (method.Name == "CreateFromStorageFile" && method.GetParameters().Length == 1) { create = method; break; }
                }
                if (create != null && storageFile != null) _source = create.Invoke(null, new[] { storageFile });
                if (_source == null)
                {
                    create = null;
                    foreach (MethodInfo method in _sourceType.GetMethods(BindingFlags.Public | BindingFlags.Static))
                    {
                        if (method.Name == "CreateFromUri" && method.GetParameters().Length == 1) { create = method; break; }
                    }
                    if (create != null) _source = create.Invoke(null, new object[] { new Uri(Path.GetFullPath(path), UriKind.Absolute) });
                }
                PropertyInfo sourceProperty = _playerType.GetProperty("Source");
                if (_source == null || sourceProperty == null) return false;
                sourceProperty.SetValue(_player, _source, null);
                return true;
            }
            catch (Exception error) { _lastError = ErrorText(error); CloseSource(); return false; }
        }

        public void Play() { InvokePlayer("Play"); }
        public void Pause() { InvokePlayer("Pause"); }

        public TimeSpan Position
        {
            get { return SessionTime("Position"); }
            set
            {
                Seek(value);
            }
        }

        public bool Seek(TimeSpan value)
        {
            if (_session == null) return false;
            if (value < TimeSpan.Zero) value = TimeSpan.Zero;
            _lastError = "";
            try
            {
                PropertyInfo property = SessionProperty("Position");
                if (property != null && property.CanWrite)
                {
                    property.SetValue(_session, value, null);
                    return true;
                }
                PropertyInfo legacy = _playerType.GetProperty("Position");
                if (legacy != null && legacy.CanWrite)
                {
                    legacy.SetValue(_player, value, null);
                    return true;
                }
            }
            catch (Exception error) { _lastError = ErrorText(error); }
            return false;
        }

        public TimeSpan Duration { get { return SessionTime("NaturalDuration"); } }

        public bool IsPlaying
        {
            get
            {
                if (_session == null) return false;
                try
                {
                    PropertyInfo property = SessionProperty("PlaybackState");
                    object value = property == null ? null : property.GetValue(_session, null);
                    return value != null && String.Equals(value.ToString(), "Playing", StringComparison.OrdinalIgnoreCase);
                }
                catch { return false; }
            }
        }

        public double Volume
        {
            get
            {
                if (_player == null) return 1.0;
                try
                {
                    PropertyInfo property = _playerType.GetProperty("Volume");
                    object value = property == null ? null : property.GetValue(_player, null);
                    return value == null ? 1.0 : Convert.ToDouble(value, CultureInfo.InvariantCulture);
                }
                catch { return 1.0; }
            }
            set
            {
                if (_player == null) return;
                try
                {
                    PropertyInfo property = _playerType.GetProperty("Volume");
                    if (property != null) property.SetValue(_player, Math.Max(0.0, Math.Min(1.0, value)), null);
                }
                catch { }
            }
        }

        public double PlaybackRate
        {
            get { return SessionDouble("PlaybackRate", 1.0); }
            set
            {
                if (_session == null) return;
                try
                {
                    PropertyInfo property = SessionProperty("PlaybackRate");
                    if (property != null && property.CanWrite) property.SetValue(_session, value, null);
                }
                catch { }
            }
        }

        public void CloseSource()
        {
            if (_player == null) return;
            try { Pause(); } catch { }
            try
            {
                PropertyInfo sourceProperty = _playerType.GetProperty("Source");
                if (sourceProperty != null) sourceProperty.SetValue(_player, null, null);
            }
            catch { }
            IDisposable disposable = _source as IDisposable;
            if (disposable != null) { try { disposable.Dispose(); } catch { } }
            _source = null;
        }

        public void Dispose()
        {
            CloseSource();
            foreach (EventBinding binding in _bindings)
            {
                try { binding.Event.RemoveEventHandler(_player, binding.Handler); } catch { }
            }
            _bindings.Clear();
            IDisposable disposable = _player as IDisposable;
            if (disposable != null) { try { disposable.Dispose(); } catch { } }
        }

        private void InvokePlayer(string methodName)
        {
            if (_player == null) return;
            try
            {
                MethodInfo method = _playerType.GetMethod(methodName, Type.EmptyTypes);
                if (method != null) method.Invoke(_player, null);
            }
            catch { }
        }

        private object GetStorageFile(string path)
        {
            if (_storageFileType == null) return null;
            try
            {
                MethodInfo start = _storageFileType.GetMethod("GetFileFromPathAsync", BindingFlags.Public | BindingFlags.Static);
                if (start == null) return null;
                object operation = start.Invoke(null, new object[] { Path.GetFullPath(path) });
                if (operation == null) return null;
                Type operationType = start.ReturnType;
                PropertyInfo status = operationType.GetProperty("Status");
                MethodInfo getResults = operationType.GetMethod("GetResults");
                if (status == null || getResults == null) return null;
                for (int attempt = 0; attempt < 500; attempt++)
                {
                    object state = status.GetValue(operation, null);
                    string name = state == null ? "" : state.ToString();
                    if (String.Equals(name, "Completed", StringComparison.OrdinalIgnoreCase)) return getResults.Invoke(operation, null);
                    if (String.Equals(name, "Error", StringComparison.OrdinalIgnoreCase) || String.Equals(name, "Canceled", StringComparison.OrdinalIgnoreCase)) return null;
                    Thread.Sleep(10);
                }
            }
            catch { }
            return null;
        }

        private TimeSpan SessionTime(string propertyName)
        {
            if (_session == null) return TimeSpan.Zero;
            try
            {
                PropertyInfo property = SessionProperty(propertyName);
                object value = property == null ? null : property.GetValue(_session, null);
                return value is TimeSpan ? (TimeSpan)value : TimeSpan.Zero;
            }
            catch { return TimeSpan.Zero; }
        }

        private double SessionDouble(string propertyName, double fallback)
        {
            if (_session == null) return fallback;
            try
            {
                PropertyInfo property = SessionProperty(propertyName);
                object value = property == null ? null : property.GetValue(_session, null);
                return value == null ? fallback : Convert.ToDouble(value, CultureInfo.InvariantCulture);
            }
            catch { return fallback; }
        }

        private PropertyInfo SessionProperty(string name)
        {
            PropertyInfo property = _sessionType == null ? null : _sessionType.GetProperty(name);
            if (property == null && _session != null) property = _session.GetType().GetProperty(name);
            return property;
        }

        private static string ErrorText(Exception error)
        {
            if (error == null) return "";
            Exception current = error;
            while (current.InnerException != null) current = current.InnerException;
            return current.GetType().Name + ": " + current.Message;
        }

        private void Bind(string eventName, Action callback)
        {
            try
            {
                EventInfo eventInfo = _playerType.GetEvent(eventName);
                if (eventInfo == null || eventInfo.EventHandlerType == null) return;
                MethodInfo invoke = eventInfo.EventHandlerType.GetMethod("Invoke");
                if (invoke == null) return;
                ParameterInfo[] infos = invoke.GetParameters();
                ParameterExpression[] parameters = new ParameterExpression[infos.Length];
                for (int index = 0; index < infos.Length; index++) parameters[index] = LinqExpression.Parameter(infos[index].ParameterType, "p" + index.ToString(CultureInfo.InvariantCulture));
                MethodInfo actionInvoke = typeof(Action).GetMethod("Invoke");
                Delegate handler = LinqExpression.Lambda(eventInfo.EventHandlerType,
                    LinqExpression.Call(LinqExpression.Constant(callback), actionInvoke), parameters).Compile();
                eventInfo.AddEventHandler(_player, handler);
                _bindings.Add(new EventBinding { Event = eventInfo, Handler = handler });
            }
            catch { }
        }

        private sealed class EventBinding
        {
            public EventInfo Event;
            public Delegate Handler;
        }
    }

    internal static class SeekableAudioCache
    {
        private static readonly SemaphoreSlim Gate = new SemaphoreSlim(1);

        public static Task<string> PrepareAsync(string path)
        {
            if (!NeedsSeekableCopy(path)) return Task.FromResult(path);
            return Task.Factory.StartNew(delegate
            {
                Gate.Wait();
                try { return Prepare(path); }
                finally { Gate.Release(); }
            }, CancellationToken.None, TaskCreationOptions.None, TaskScheduler.Default);
        }

        private static bool NeedsSeekableCopy(string path)
        {
            if (String.IsNullOrWhiteSpace(path) || !File.Exists(path)) return false;
            string extension = Path.GetExtension(path).ToLowerInvariant();
            return extension == ".ogg" || extension == ".oga" || extension == ".opus";
        }

        private static string Prepare(string path)
        {
            string source = Path.GetFullPath(path);
            string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), SettingsStore.ProfileName, "audio-cache");
            string output = "";
            string temporary = "";
            try
            {
                Directory.CreateDirectory(directory);
                FileInfo info = new FileInfo(source);
                string identity = source.ToUpperInvariant() + "|" + info.Length.ToString(CultureInfo.InvariantCulture) + "|" + info.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture);
                byte[] digest;
                using (SHA256 sha = SHA256.Create()) digest = sha.ComputeHash(Encoding.UTF8.GetBytes(identity));
                StringBuilder name = new StringBuilder();
                for (int index = 0; index < 16; index++) name.Append(digest[index].ToString("x2", CultureInfo.InvariantCulture));
                output = Path.Combine(directory, name + ".wav");
                if (File.Exists(output) && new FileInfo(output).Length > 44) return output;
                temporary = output + ".tmp-" + Guid.NewGuid().ToString("N") + ".wav";
                File.WriteAllBytes(temporary, new byte[0]);

                Type transcoderType = Type.GetType("Windows.Media.Transcoding.MediaTranscoder, Windows, ContentType=WindowsRuntime", false);
                Type profileType = Type.GetType("Windows.Media.MediaProperties.MediaEncodingProfile, Windows, ContentType=WindowsRuntime", false);
                Type qualityType = Type.GetType("Windows.Media.MediaProperties.AudioEncodingQuality, Windows, ContentType=WindowsRuntime", false);
                Type storageFileType = Type.GetType("Windows.Storage.StorageFile, Windows, ContentType=WindowsRuntime", false);
                if (transcoderType == null || profileType == null || qualityType == null || storageFileType == null) return source;

                object inputFile = GetStorageFile(storageFileType, source);
                object outputFile = GetStorageFile(storageFileType, temporary);
                if (inputFile == null || outputFile == null) return source;
                MethodInfo createWav = profileType.GetMethod("CreateWav", BindingFlags.Public | BindingFlags.Static);
                if (createWav == null) return source;
                object quality = Enum.Parse(qualityType, "Low");
                object profile = createWav.Invoke(null, new[] { quality });
                object transcoder = Activator.CreateInstance(transcoderType);
                MethodInfo prepare = transcoderType.GetMethod("PrepareFileTranscodeAsync");
                if (profile == null || transcoder == null || prepare == null) return source;
                object prepared = WaitOperation(prepare.Invoke(transcoder, new[] { inputFile, outputFile, profile }), 30000);
                if (prepared == null) return source;
                PropertyInfo canTranscode = prepared.GetType().GetProperty("CanTranscode");
                if (canTranscode == null || !Convert.ToBoolean(canTranscode.GetValue(prepared, null), CultureInfo.InvariantCulture)) return source;
                MethodInfo transcode = prepared.GetType().GetMethod("TranscodeAsync");
                if (transcode == null || WaitOperation(transcode.Invoke(prepared, null), 90000) == null) return source;
                for (int attempt = 0; attempt < 40 && (!File.Exists(temporary) || new FileInfo(temporary).Length <= 44); attempt++) Thread.Sleep(25);
                if (!File.Exists(temporary) || new FileInfo(temporary).Length <= 44) return source;
                if (File.Exists(output)) File.Delete(output);
                File.Move(temporary, output);
                PlaybackDiagnostics.Write("seekable audio cache ready: " + Path.GetFileName(source) + " -> " + Path.GetFileName(output));
                return output;
            }
            catch (Exception error)
            {
                PlaybackDiagnostics.Write("seekable audio cache failed: " + Path.GetFileName(source) + "; " + error.GetType().Name + ": " + error.Message);
                return source;
            }
            finally
            {
                try { if (!String.IsNullOrWhiteSpace(temporary) && File.Exists(temporary)) File.Delete(temporary); } catch { }
            }
        }

        private static object GetStorageFile(Type storageFileType, string path)
        {
            try
            {
                MethodInfo method = storageFileType.GetMethod("GetFileFromPathAsync", BindingFlags.Public | BindingFlags.Static);
                return method == null ? null : WaitOperation(method.Invoke(null, new object[] { Path.GetFullPath(path) }), 15000);
            }
            catch { return null; }
        }

        private static object WaitOperation(object operation, int timeoutMilliseconds)
        {
            if (operation == null) return null;
            try
            {
                Type type = operation.GetType();
                PropertyInfo status = type.GetProperty("Status");
                MethodInfo results = type.GetMethod("GetResults");
                if (status == null || results == null) return null;
                int waited = 0;
                while (waited < timeoutMilliseconds)
                {
                    object current = status.GetValue(operation, null);
                    string name = current == null ? "" : current.ToString();
                    if (String.Equals(name, "Completed", StringComparison.OrdinalIgnoreCase)) return results.Invoke(operation, null) ?? operation;
                    if (String.Equals(name, "Error", StringComparison.OrdinalIgnoreCase) || String.Equals(name, "Canceled", StringComparison.OrdinalIgnoreCase)) return null;
                    Thread.Sleep(15);
                    waited += 15;
                }
            }
            catch { }
            return null;
        }
    }

    internal static class PlaybackDiagnostics
    {
        private static readonly object Gate = new object();

        public static string LogPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), SettingsStore.ProfileName, "playback.log"); }
        }

        public static void Write(string message)
        {
            try
            {
                lock (Gate)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
                    File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) + "  " + (message ?? "") + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch { }
        }
    }

    public sealed class InlineAudioControl : Border
    {
        private readonly MediaElement _media;
        private ModernAudioPlayer _modern;
        private bool _useModern;
        private readonly Button _button;
        private readonly TextBlock _status;
        private readonly Slider _progress;
        private readonly DispatcherTimer _timer;
        private readonly string _path;
        private readonly Action _playbackRequested;
        private bool _playing;
        private bool _opened;
        private bool _opening;
        private bool _playWhenOpened;
        private bool _dragging;

        public InlineAudioControl(string path, string label, Action playbackRequested = null)
        {
            _path = path;
            _playbackRequested = playbackRequested;
            CornerRadius = new CornerRadius(8);
            Background = Ui.SurfaceHover;
            Padding = new Thickness(8);
            Margin = new Thickness(0, 3, 0, 5);
            MaxWidth = 440;
            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(50) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _button = Ui.PlayerButton(Ui.PlayGlyph, "Воспроизвести");
            _button.Width = 42;
            _button.Height = 42;
            row.Children.Add(_button);
            TextBlock title = Ui.TextBlock(String.IsNullOrWhiteSpace(label) ? "Голосовое сообщение" : label, 13, Ui.Text);
            title.VerticalAlignment = VerticalAlignment.Center;
            title.MaxWidth = 280;
            title.TextTrimming = TextTrimming.CharacterEllipsis;
            StackPanel copy = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            copy.Children.Add(title);
            _status = Ui.TextBlock("Нажмите для воспроизведения", 10, Ui.Muted);
            copy.Children.Add(_status);
            _progress = new Slider { Minimum = 0, Maximum = 1, Value = 0, Height = 14, Margin = new Thickness(0, 3, 4, 0), IsMoveToPointEnabled = true };
            _progress.PreviewMouseDown += delegate { _dragging = true; };
            _progress.PreviewMouseUp += delegate { Seek(); _dragging = false; };
            copy.Children.Add(_progress);
            Grid.SetColumn(copy, 1);
            row.Children.Add(copy);
            _media = new MediaElement
            {
                LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual,
                Volume = 1.0, Width = 1, Height = 1, Opacity = 0, IsHitTestVisible = false,
                Stretch = Stretch.None, ScrubbingEnabled = true
            };
            row.Children.Add(_media);
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _timer.Tick += delegate { UpdateProgress(); };
            _media.MediaEnded += delegate { _playing = false; _button.Content = Ui.TransportIcon(Ui.PlayGlyph); _media.Position = TimeSpan.Zero; _timer.Stop(); UpdateProgress(); };
            _media.MediaOpened += delegate { MediaOpened(); };
            _media.MediaFailed += delegate { MediaFailed(); };
            _button.Click += delegate
            {
                if (_playbackRequested != null)
                {
                    _playbackRequested();
                    return;
                }
                if (!_opened)
                {
                    _playWhenOpened = true;
                    EnsureOpen();
                    return;
                }
                if (_playing) { PauseAudio(); _button.Content = Ui.TransportIcon(Ui.PlayGlyph); _timer.Stop(); }
                else { PlayAudio(); _button.Content = Ui.TransportIcon(Ui.PauseGlyph); _timer.Start(); }
                _playing = !_playing;
            };
            Unloaded += delegate
            {
                _timer.Stop();
                if (_modern != null)
                {
                    _modern.Dispose();
                    _modern = null;
                    _useModern = false;
                }
                try { _media.Stop(); _media.Source = null; } catch { }
                _opened = false;
                _playing = false;
                _button.Content = Ui.TransportIcon(Ui.PlayGlyph);
            };
            Child = row;
        }

        private void EnsureOpen()
        {
            if (_opened || _opening || String.IsNullOrWhiteSpace(_path) || !File.Exists(_path)) return;
            try
            {
                EnsureEngine();
                _opening = true;
                _button.Content = "…";
                _status.Text = "Открываем…";
                if (_useModern)
                {
                    if (!_modern.Open(_path)) throw new InvalidOperationException();
                    _modern.Play();
                    _opened = true;
                    _opening = false;
                    _playWhenOpened = false;
                }
                else
                {
                    _media.Source = new Uri(_path, UriKind.Absolute);
                    _media.Play();
                }
                _playing = true;
                _button.Content = Ui.TransportIcon(Ui.PauseGlyph);
                _timer.Start();
            }
            catch
            {
                _opening = false;
                _opened = false;
                _button.Content = Ui.TransportIcon(Ui.PlayGlyph);
                _status.Text = "Не удалось открыть аудиофайл";
            }
        }

        private void EnsureEngine()
        {
            if (_modern != null) return;
            _modern = new ModernAudioPlayer();
            _useModern = _modern.Available;
            _modern.Opened += delegate { Dispatcher.BeginInvoke(new Action(MediaOpened)); };
            _modern.Ended += delegate { Dispatcher.BeginInvoke(new Action(MediaEnded)); };
            _modern.Failed += delegate { Dispatcher.BeginInvoke(new Action(MediaFailed)); };
        }

        private void Seek()
        {
            if (!_opened) return;
            try
            {
                if (_useModern) _modern.Position = TimeSpan.FromSeconds(_progress.Value);
                else _media.Position = TimeSpan.FromSeconds(_progress.Value);
                UpdateProgress();
            }
            catch { }
        }

        private void UpdateProgress()
        {
            if (!_opened && !_opening) return;
            TimeSpan position = _useModern ? _modern.Position : _media.Position;
            TimeSpan duration = _useModern ? _modern.Duration : (_media.NaturalDuration.HasTimeSpan ? _media.NaturalDuration.TimeSpan : TimeSpan.Zero);
            if (duration > TimeSpan.Zero) _progress.Maximum = Math.Max(1, duration.TotalSeconds);
            if (!_dragging) _progress.Value = Math.Max(0, Math.Min(_progress.Maximum, position.TotalSeconds));
            _status.Text = FormatDuration(position) + " / " + (duration > TimeSpan.Zero ? FormatDuration(duration) : "--:--");
            if (_useModern && _playing && !_modern.IsPlaying && position > TimeSpan.Zero && duration > TimeSpan.Zero && position >= duration - TimeSpan.FromMilliseconds(300)) MediaEnded();
        }

        private void MediaOpened()
        {
            _opened = true;
            _opening = false;
            TimeSpan duration = _useModern ? _modern.Duration : (_media.NaturalDuration.HasTimeSpan ? _media.NaturalDuration.TimeSpan : TimeSpan.Zero);
            if (duration > TimeSpan.Zero) _progress.Maximum = Math.Max(1, duration.TotalSeconds);
            _status.Text = duration > TimeSpan.Zero ? "0:00 / " + FormatDuration(duration) : "Готово";
            if (_playWhenOpened)
            {
                _playWhenOpened = false;
                PlayAudio();
                _playing = true;
                _button.Content = Ui.TransportIcon(Ui.PauseGlyph);
                _timer.Start();
            }
            else _button.Content = Ui.TransportIcon(Ui.PlayGlyph);
        }

        private void MediaEnded()
        {
            _playing = false;
            _button.Content = Ui.TransportIcon(Ui.PlayGlyph);
            if (_useModern) _modern.Position = TimeSpan.Zero; else _media.Position = TimeSpan.Zero;
            _timer.Stop();
            UpdateProgress();
        }

        private void MediaFailed()
        {
            _opened = false;
            _opening = false;
            _playing = false;
            _playWhenOpened = false;
            _timer.Stop();
            _button.Content = Ui.TransportIcon(Ui.PlayGlyph);
            _status.Text = "Windows не смог декодировать этот аудиофайл";
        }

        private void PlayAudio() { if (_useModern) _modern.Play(); else _media.Play(); }
        private void PauseAudio() { if (_useModern) _modern.Pause(); else _media.Pause(); }

        private static string FormatDuration(TimeSpan value)
        {
            return value.TotalHours >= 1 ? value.ToString(@"h\:mm\:ss") : value.ToString(@"m\:ss");
        }
    }

    public sealed class VoiceMessageControl : Border
    {
        private readonly Button _button;
        private readonly VoiceWaveformControl _waveform;
        private readonly TextBlock _status;
        private readonly TextBlock _date;
        private readonly Action<bool> _playbackChanged;
        private readonly Action<TimeSpan> _seekRequested;
        private double _durationSeconds;
        private bool _playing;
        public double LastSeekFraction { get; private set; }

        public VoiceMessageControl(string path, int durationSeconds, Action<bool> playbackChanged, Action<TimeSpan> seekRequested)
            : this(path, durationSeconds, playbackChanged, seekRequested, "", DateTime.MinValue, true)
        {
        }

        public VoiceMessageControl(string path, int durationSeconds, Action<bool> playbackChanged, Action<TimeSpan> seekRequested, string title, DateTime sentAt)
            : this(path, durationSeconds, playbackChanged, seekRequested, title, sentAt, false)
        {
        }

        public VoiceMessageControl(string path, int durationSeconds, Action<bool> playbackChanged, Action<TimeSpan> seekRequested, string title, DateTime sentAt, bool compact)
        {
            _durationSeconds = Math.Max(1, durationSeconds);
            _playbackChanged = playbackChanged;
            _seekRequested = seekRequested;
            CornerRadius = new CornerRadius(compact ? 0 : 8);
            Background = compact ? Brushes.Transparent : Ui.SurfaceHover;
            Padding = compact ? new Thickness(0) : new Thickness(8);
            Margin = compact ? new Thickness(0, 1, 0, 1) : new Thickness(0, 3, 0, 5);
            Width = compact ? 390 : 365;
            MaxWidth = 440;

            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(compact ? 46 : 50) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _button = Ui.PlayerButton(Ui.PlayGlyph, "Воспроизвести голосовое сообщение");
            _button.Template = Ui.CircleButtonTemplate();
            _button.Background = Ui.Accent; _button.BorderThickness = new Thickness(0); _button.Foreground = Brushes.White;
            _button.Width = compact ? 40 : 42;
            _button.Height = compact ? 40 : 42;
            _button.Click += delegate { if (_playbackChanged != null) _playbackChanged(!_playing); };
            row.Children.Add(_button);

            StackPanel content = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            if (!String.IsNullOrWhiteSpace(title))
            {
                TextBlock heading = Ui.TextBlock(title, 12, Ui.Text);
                heading.FontWeight = FontWeights.SemiBold;
                heading.TextTrimming = TextTrimming.CharacterEllipsis;
                heading.TextWrapping = TextWrapping.NoWrap;
                content.Children.Add(heading);
            }
            _waveform = new VoiceWaveformControl { Height = compact ? 30 : 32, Duration = TimeSpan.FromSeconds(_durationSeconds), Margin = new Thickness(0, 1, 4, 0) };
            _waveform.SeekRequested = delegate(double ratio)
            {
                LastSeekFraction = ratio;
                TimeSpan position = PlaybackGeometry.AtFraction(TimeSpan.FromTicks((long)(_durationSeconds * TimeSpan.TicksPerSecond)), ratio);
                SetProgress(position, true);
                if (_seekRequested != null) _seekRequested(position);
            };
            _waveform.Load(path);
            content.Children.Add(_waveform);
            _status = Ui.TextBlock(String.IsNullOrWhiteSpace(title) ? "0:00 / " + FormatDuration(TimeSpan.FromSeconds(_durationSeconds)) : "Нажмите для воспроизведения", 10, Ui.Muted);
            content.Children.Add(_status);
            _date = Ui.TextBlock(sentAt == DateTime.MinValue ? "" : sentAt.ToString("d MMMM yyyy, HH:mm", CultureInfo.GetCultureInfo("ru-RU")), 10, Ui.Muted);
            if (sentAt != DateTime.MinValue) content.Children.Add(_date);
            Grid.SetColumn(content, 1);
            row.Children.Add(content);
            Child = row;
        }

        public void PauseFromPlayer()
        {
            _playing = false;
            _button.Content = Ui.TransportIcon(Ui.PlayGlyph);
            _button.ToolTip = "Продолжить голосовое сообщение";
        }

        public void ResumeFromPlayer()
        {
            _playing = true;
            _button.Content = Ui.TransportIcon(Ui.PauseGlyph);
            _button.ToolTip = "Пауза";
        }

        public void StopFromPlayer()
        {
            _playing = false;
            _button.Content = Ui.TransportIcon(Ui.PlayGlyph);
            _button.ToolTip = "Воспроизвести голосовое сообщение";
            SetProgress(TimeSpan.Zero, false);
        }

        public void SyncFromPlayer(TimeSpan position, bool playing, double rate)
        {
            _playing = playing;
            _button.Content = Ui.TransportIcon(playing ? Ui.PauseGlyph : Ui.PlayGlyph);
            _button.ToolTip = playing ? "Пауза" : "Продолжить голосовое сообщение";
            SetProgress(position, playing);
        }

        public void UpdateProgress(TimeSpan position, bool playing)
        {
            _playing = playing;
            _button.Content = Ui.TransportIcon(playing ? Ui.PauseGlyph : Ui.PlayGlyph);
            SetProgress(position, playing);
        }

        public void SetDuration(TimeSpan duration)
        {
            if (duration > TimeSpan.Zero) { _durationSeconds = duration.TotalSeconds; _waveform.Duration = duration; }
        }

        private void SetProgress(TimeSpan position, bool playing)
        {
            double seconds = Math.Max(0, Math.Min(_durationSeconds, position.TotalSeconds));
            if (!_waveform.IsSeeking) _waveform.Progress = seconds / _durationSeconds;
            _status.Text = FormatDuration(TimeSpan.FromSeconds(seconds)) + " / " + FormatDuration(TimeSpan.FromSeconds(_durationSeconds));
        }

        private static string FormatDuration(TimeSpan value)
        {
            return value.TotalHours >= 1 ? value.ToString(@"h\:mm\:ss") : value.ToString(@"m\:ss");
        }
    }

    public sealed class VoiceWaveformControl : FrameworkElement
    {
        private double[] _levels = WaveformData.Placeholder(64);
        private double _progress;
        private int _version;
        public Action<double> SeekRequested { get; set; }
        public bool IsSeeking { get; private set; }
        public TimeSpan Duration { get; set; }
        private double _startX, _startProgress;

        public VoiceWaveformControl()
        {
            MinWidth = 180;
            Cursor = Cursors.Hand;
            SnapsToDevicePixels = true;
            Focusable = true;
            PreviewMouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs eventArgs)
            {
                Focus();
                _startX = eventArgs.GetPosition(this).X;
                _startProgress = _progress;
                IsSeeking = true;
                CaptureMouse();
                SeekAt(eventArgs.GetPosition(this).X, false);
                eventArgs.Handled = true;
            };
            PreviewMouseMove += delegate(object sender, MouseEventArgs eventArgs)
            {
                if (IsMouseCaptured && eventArgs.LeftButton == MouseButtonState.Pressed)
                {
                    SeekAt(eventArgs.GetPosition(this).X, false);
                    eventArgs.Handled = true;
                }
            };
            PreviewMouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs eventArgs)
            {
                IsSeeking = false;
                SeekAt(eventArgs.GetPosition(this).X, true);
                ReleaseMouseCapture();
                eventArgs.Handled = true;
            };
            LostMouseCapture += delegate { IsSeeking = false; };
            PreviewKeyDown += delegate(object sender, KeyEventArgs e)
            {
                if ((e.Key != Key.Left && e.Key != Key.Right) || Duration <= TimeSpan.Zero) return;
                // Ctrl+arrows adjusts by one millisecond; normal arrows by one second.
                double seconds = (Keyboard.Modifiers & ModifierKeys.Control) != 0 ? 0.001 : 1;
                Progress += (e.Key == Key.Left ? -seconds : seconds) / Duration.TotalSeconds;
                if (SeekRequested != null) SeekRequested(Progress);
                e.Handled = true;
            };
        }

        public double Progress
        {
            get { return _progress; }
            set { _progress = Math.Max(0, Math.Min(1, value)); InvalidateVisual(); }
        }

        public void Load(string path)
        {
            int request = ++_version;
            WaveformData.LoadAsync(path, 64).ContinueWith(delegate(Task<double[]> task)
            {
                if (request != _version || task.IsFaulted || task.Result == null) return;
                _levels = task.Result;
                InvalidateVisual();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            // A FrameworkElement otherwise only hits painted waveform bars.
            // The transparent rectangle makes gaps and both edges clickable too.
            drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
            if (_levels == null || _levels.Length == 0 || ActualWidth <= 0 || ActualHeight <= 0) return;
            double gap = 2.0;
            double barWidth = Math.Max(1.5, (ActualWidth - gap * (_levels.Length - 1)) / _levels.Length);
            double completed = ActualWidth * _progress;
            for (int index = 0; index < _levels.Length; index++)
            {
                double x = index * (barWidth + gap);
                double height = Math.Max(3, Math.Min(ActualHeight, 3 + _levels[index] * (ActualHeight - 3)));
                double y = (ActualHeight - height) / 2.0;
                Brush brush = x + barWidth / 2.0 <= completed ? Ui.Accent : Ui.Muted;
                drawingContext.DrawRoundedRectangle(brush, null, new Rect(x, y, barWidth, height), barWidth / 2.0, barWidth / 2.0);
            }
        }

        private void SeekAt(double x, bool commit)
        {
            double ratio = PlaybackGeometry.Linear(x, ActualWidth);
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
                ratio = PlaybackGeometry.Unit(_startProgress + (x - _startX) / Math.Max(1, ActualWidth) * 0.05);
            Progress = ratio;
            if (commit && SeekRequested != null) SeekRequested(ratio);
        }
    }

    internal static class WaveformData
    {
        private static readonly object CacheGate = new object();
        private static readonly Dictionary<string, double[]> Cache = new Dictionary<string, double[]>(StringComparer.OrdinalIgnoreCase);
        private static readonly SemaphoreSlim DecodeGate = new SemaphoreSlim(2);

        public static Task<double[]> LoadAsync(string path, int bars)
        {
            string key = (path ?? "") + "|" + bars.ToString(CultureInfo.InvariantCulture);
            lock (CacheGate)
            {
                double[] cached;
                if (Cache.TryGetValue(key, out cached))
                {
                    double[] copy = (double[])cached.Clone();
                    return Task.Factory.StartNew(delegate { return copy; });
                }
            }
            return Task.Factory.StartNew(delegate
            {
                DecodeGate.Wait();
                try
                {
                    double[] result = Read(path, bars);
                    lock (CacheGate) Cache[key] = result;
                    return (double[])result.Clone();
                }
                finally { DecodeGate.Release(); }
            });
        }

        public static double[] Placeholder(int bars)
        {
            double[] values = new double[bars];
            for (int index = 0; index < bars; index++) values[index] = 0.24 + 0.12 * Math.Abs(Math.Sin(index * 0.73));
            return values;
        }

        private static double[] Read(string path, int bars)
        {
            if (String.IsNullOrWhiteSpace(path) || !File.Exists(path)) return Placeholder(bars);
            try
            {
                string decoded = PcmAudioCache.PrepareAsync(path).GetAwaiter().GetResult();
                byte[] bytes = File.ReadAllBytes(decoded);
                List<double> source = ReadWave(bytes);
                return Normalize(source, bars);
            }
            catch { return Placeholder(bars); }
        }

        private static List<double> ReadDecodedWave(string path)
        {
            List<double> empty = new List<double>();
            string output = Path.Combine(Path.GetTempPath(), "TeleArchive-wave-" + Guid.NewGuid().ToString("N") + ".wav");
            try
            {
                Type transcoderType = Type.GetType("Windows.Media.Transcoding.MediaTranscoder, Windows, ContentType=WindowsRuntime", false);
                Type profileType = Type.GetType("Windows.Media.MediaProperties.MediaEncodingProfile, Windows, ContentType=WindowsRuntime", false);
                Type qualityType = Type.GetType("Windows.Media.MediaProperties.AudioEncodingQuality, Windows, ContentType=WindowsRuntime", false);
                Type storageFileType = Type.GetType("Windows.Storage.StorageFile, Windows, ContentType=WindowsRuntime", false);
                if (transcoderType == null || profileType == null || qualityType == null || storageFileType == null) return empty;

                File.WriteAllBytes(output, new byte[0]);
                object inputFile = GetStorageFile(storageFileType, path);
                object outputFile = GetStorageFile(storageFileType, output);
                if (inputFile == null || outputFile == null) return empty;
                MethodInfo createWav = profileType.GetMethod("CreateWav", BindingFlags.Public | BindingFlags.Static);
                if (createWav == null) return empty;
                object quality = Enum.Parse(qualityType, "Low");
                object profile = createWav.Invoke(null, new[] { quality });
                object transcoder = Activator.CreateInstance(transcoderType);
                MethodInfo prepare = transcoderType.GetMethod("PrepareFileTranscodeAsync");
                if (profile == null || transcoder == null || prepare == null) return empty;
                object prepared = WaitOperation(prepare.Invoke(transcoder, new[] { inputFile, outputFile, profile }), 30000);
                if (prepared == null) return empty;
                PropertyInfo canTranscode = prepared.GetType().GetProperty("CanTranscode");
                if (canTranscode == null || !Convert.ToBoolean(canTranscode.GetValue(prepared, null), CultureInfo.InvariantCulture)) return empty;
                MethodInfo transcode = prepared.GetType().GetMethod("TranscodeAsync");
                if (transcode == null || WaitOperation(transcode.Invoke(prepared, null), 90000) == null) return empty;
                for (int attempt = 0; attempt < 20 && (!File.Exists(output) || new FileInfo(output).Length < 44); attempt++) Thread.Sleep(25);
                return File.Exists(output) ? ReadWave(File.ReadAllBytes(output)) : empty;
            }
            catch { return empty; }
            finally
            {
                try { if (File.Exists(output)) File.Delete(output); } catch { }
            }
        }

        private static object GetStorageFile(Type storageFileType, string path)
        {
            try
            {
                MethodInfo method = storageFileType.GetMethod("GetFileFromPathAsync", BindingFlags.Public | BindingFlags.Static);
                return method == null ? null : WaitOperation(method.Invoke(null, new object[] { Path.GetFullPath(path) }), 15000);
            }
            catch { return null; }
        }

        private static object WaitOperation(object operation, int timeoutMilliseconds)
        {
            if (operation == null) return null;
            try
            {
                Type type = operation.GetType();
                PropertyInfo status = type.GetProperty("Status");
                MethodInfo results = type.GetMethod("GetResults");
                if (status == null || results == null) return null;
                int waited = 0;
                while (waited < timeoutMilliseconds)
                {
                    object current = status.GetValue(operation, null);
                    string name = current == null ? "" : current.ToString();
                    if (String.Equals(name, "Completed", StringComparison.OrdinalIgnoreCase)) return results.Invoke(operation, null) ?? operation;
                    if (String.Equals(name, "Error", StringComparison.OrdinalIgnoreCase) || String.Equals(name, "Canceled", StringComparison.OrdinalIgnoreCase)) return null;
                    Thread.Sleep(15);
                    waited += 15;
                }
            }
            catch { }
            return null;
        }

        private static List<double> ReadWave(byte[] bytes)
        {
            List<double> values = new List<double>();
            if (bytes.Length < 44 || bytes[0] != (byte)'R' || bytes[1] != (byte)'I' || bytes[2] != (byte)'F' || bytes[3] != (byte)'F') return values;
            int format = FindAscii(bytes, "fmt ", 12);
            int data = FindAscii(bytes, "data", 12);
            if (format < 0 || data < 0 || format + 20 >= bytes.Length || data + 8 >= bytes.Length) return values;
            int channels = ReadUInt16LE(bytes, format + 10);
            int bits = ReadUInt16LE(bytes, format + 22);
            int length = (int)Math.Min(ReadUInt32LE(bytes, data + 4), (uint)Math.Max(0, bytes.Length - data - 8));
            if (channels <= 0 || bits != 16 || length <= 0) return values;
            int step = Math.Max(2, channels * 2);
            for (int offset = data + 8; offset + 1 < data + 8 + length; offset += step)
            {
                short sample = (short)(bytes[offset] | (bytes[offset + 1] << 8));
                values.Add(Math.Abs(sample / 32768.0));
            }
            return values;
        }

        private static List<double> ReadOggPackets(byte[] bytes)
        {
            List<double> values = new List<double>();
            int position = 0;
            int packetLength = 0;
            int packetIndex = 0;
            while (position + 27 < bytes.Length)
            {
                int page = FindAscii(bytes, "OggS", position);
                if (page < 0 || page + 27 >= bytes.Length) break;
                int segments = bytes[page + 26];
                int table = page + 27;
                if (table + segments > bytes.Length) break;
                int bodyLength = 0;
                for (int index = 0; index < segments; index++) bodyLength += bytes[table + index];
                if (table + segments + bodyLength > bytes.Length) break;
                for (int index = 0; index < segments; index++)
                {
                    int lace = bytes[table + index];
                    packetLength += lace;
                    if (lace < 255)
                    {
                        if (packetIndex >= 2 && packetLength > 0) values.Add(packetLength);
                        packetIndex++;
                        packetLength = 0;
                    }
                }
                position = table + segments + bodyLength;
            }
            return values;
        }

        private static List<double> ReadMp4SampleSizes(byte[] bytes)
        {
            List<double> values = new List<double>();
            int atom = FindAscii(bytes, "stsz", 0);
            if (atom < 4 || atom + 16 > bytes.Length) return values;
            int sampleSize = (int)ReadUInt32BE(bytes, atom + 8);
            int count = (int)Math.Min(200000u, ReadUInt32BE(bytes, atom + 12));
            if (sampleSize > 0 || count <= 0 || atom + 16 + count * 4L > bytes.Length) return values;
            for (int index = 0; index < count; index++) values.Add(ReadUInt32BE(bytes, atom + 16 + index * 4));
            return values;
        }

        private static List<double> ReadCompressedEnergy(byte[] bytes, int samples)
        {
            List<double> values = new List<double>();
            if (bytes.Length == 0) return values;
            for (int sample = 0; sample < samples; sample++)
            {
                int start = (int)((long)bytes.Length * sample / samples);
                int end = (int)((long)bytes.Length * (sample + 1) / samples);
                double energy = 0;
                int count = 0;
                for (int index = Math.Max(start + 1, 1); index < end; index += 3)
                {
                    energy += Math.Abs(bytes[index] - bytes[index - 1]);
                    count++;
                }
                values.Add(count == 0 ? 0 : energy / count);
            }
            return values;
        }

        private static double[] Normalize(List<double> source, int bars)
        {
            if (source == null || source.Count == 0) return Placeholder(bars);
            double[] result = new double[bars];
            for (int bar = 0; bar < bars; bar++)
            {
                int start = (int)((long)source.Count * bar / bars);
                int end = Math.Max(start + 1, (int)((long)source.Count * (bar + 1) / bars));
                end = Math.Min(end, source.Count);
                double squares = 0;
                int count = 0;
                for (int index = start; index < end; index++)
                {
                    double sample = source[index];
                    squares += sample * sample;
                    count++;
                }
                result[bar] = count == 0 ? 0 : Math.Sqrt(squares / count);
            }
            double[] sorted = (double[])result.Clone();
            Array.Sort(sorted);
            double floor = sorted[Math.Max(0, Math.Min(sorted.Length - 1, (int)(sorted.Length * 0.08)))];
            double ceiling = sorted[Math.Max(0, Math.Min(sorted.Length - 1, (int)(sorted.Length * 0.92)))];
            double range = ceiling - floor;
            if (ceiling <= 0) return Placeholder(bars);
            if (range < ceiling * 0.025) { floor = 0; range = ceiling; }
            for (int index = 0; index < result.Length; index++)
            {
                double normalized = Math.Max(0, Math.Min(1, (result[index] - floor) / range));
                result[index] = 0.08 + 0.92 * Math.Pow(normalized, 0.72);
            }
            return result;
        }

        private static int FindAscii(byte[] bytes, string text, int start)
        {
            for (int index = Math.Max(0, start); index + text.Length <= bytes.Length; index++)
            {
                bool match = true;
                for (int offset = 0; offset < text.Length; offset++)
                    if (bytes[index + offset] != (byte)text[offset]) { match = false; break; }
                if (match) return index;
            }
            return -1;
        }

        private static int ReadUInt16LE(byte[] bytes, int offset)
        {
            return offset + 1 < bytes.Length ? bytes[offset] | (bytes[offset + 1] << 8) : 0;
        }

        private static uint ReadUInt32LE(byte[] bytes, int offset)
        {
            if (offset + 3 >= bytes.Length) return 0;
            return (uint)(bytes[offset] | (bytes[offset + 1] << 8) | (bytes[offset + 2] << 16) | (bytes[offset + 3] << 24));
        }

        private static uint ReadUInt32BE(byte[] bytes, int offset)
        {
            if (offset + 3 >= bytes.Length) return 0;
            return ((uint)bytes[offset] << 24) | ((uint)bytes[offset + 1] << 16) | ((uint)bytes[offset + 2] << 8) | bytes[offset + 3];
        }
    }

    public sealed class MessageBubbleControl : ContentControl
    {
        public static readonly RoutedEvent JumpRequestedEvent = EventManager.RegisterRoutedEvent(
            "JumpRequested", RoutingStrategy.Bubble, typeof(EventHandler<PayloadRoutedEventArgs>), typeof(MessageBubbleControl));
        public static readonly RoutedEvent OpenRequestedEvent = EventManager.RegisterRoutedEvent(
            "OpenRequested", RoutingStrategy.Bubble, typeof(EventHandler<PayloadRoutedEventArgs>), typeof(MessageBubbleControl));
        public static readonly RoutedEvent PlaybackRequestedEvent = EventManager.RegisterRoutedEvent(
            "PlaybackRequested", RoutingStrategy.Bubble, typeof(EventHandler<PayloadRoutedEventArgs>), typeof(MessageBubbleControl));
        public static readonly RoutedEvent MediaSaveRequestedEvent = EventManager.RegisterRoutedEvent(
            "MediaSaveRequested", RoutingStrategy.Bubble, typeof(EventHandler<PayloadRoutedEventArgs>), typeof(MessageBubbleControl));

        private MessageItem _boundMessage;
        private Border _bubble;
        public MessageBubbleControl()
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch;
            DataContextChanged += delegate
            {
                if (_boundMessage != null) PropertyChangedEventManager.RemoveHandler(_boundMessage, PresentationChanged, "");
                _boundMessage = DataContext as MessageItem;
                if (_boundMessage != null) PropertyChangedEventManager.AddHandler(_boundMessage, PresentationChanged, "");
                Build(_boundMessage);
            };
        }

        private void PresentationChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Presentation") Build(_boundMessage);
            else if (e.PropertyName == "Highlighted" && _bubble != null && _boundMessage != null)
                _bubble.Background = _boundMessage.Highlighted ? Ui.Highlight :
                    (_boundMessage.MediaType == "video_message" ? Brushes.Transparent : (_boundMessage.Outgoing ? Ui.Outgoing : Ui.Incoming));
        }

        private void Build(MessageItem message)
        {
            _bubble = null;
            if (message == null) { Content = null; return; }
            if (message.IsAlbumContinuation)
            {
                Visibility = Visibility.Collapsed;
                Height = 0;
                Content = null;
                return;
            }
            Visibility = Visibility.Visible;
            Height = Double.NaN;
            StackPanel root = new StackPanel { MaxWidth = 960, Margin = new Thickness(16, 0, 16, 0) };
            if (!String.IsNullOrWhiteSpace(message.DayHeader)) root.Children.Add(DayPill(message.DayHeader));

            if (message.IsService)
            {
                Border service = new Border
                {
                    Background = Ui.Service, CornerRadius = new CornerRadius(14),
                    Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(0, 5, 0, 5),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Child = Ui.TextBlock(message.ServiceText, 11, Brushes.White)
                };
                root.Children.Add(service);
                Content = root;
                return;
            }

            bool roundMessageBubble = String.Equals(message.MediaType, "video_message", StringComparison.OrdinalIgnoreCase);
            Border bubble = new Border
            {
                Background = roundMessageBubble ? Brushes.Transparent : (message.Highlighted ? Ui.Highlight : (message.Outgoing ? Ui.Outgoing : Ui.Incoming)),
                CornerRadius = roundMessageBubble ? new CornerRadius(0) : new CornerRadius(
                    !message.Outgoing && message.JoinedAbove ? 4 : 13, message.Outgoing && message.JoinedAbove ? 4 : 13,
                    message.Outgoing ? 4 : 13, message.Outgoing ? 13 : 4),
                Padding = roundMessageBubble ? new Thickness(0) : new Thickness(11, 6, 10, 6),
                Margin = new Thickness(message.Outgoing ? 26 : 0, message.JoinedAbove ? 1 : 5, message.Outgoing ? 0 : 26, message.JoinedBelow ? 1 : 3),
                HorizontalAlignment = message.Outgoing ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                MaxWidth = 610
            };
            StackPanel content = new StackPanel();
            _bubble = bubble;

            if (!message.PersonalDialog && !message.JoinedAbove && !message.Outgoing && !String.IsNullOrWhiteSpace(message.DisplaySender))
            {
                TextBlock sender = Ui.TextBlock(message.DisplaySender, 12, Ui.Accent);
                sender.FontWeight = FontWeights.SemiBold;
                sender.Margin = new Thickness(0, 0, 0, 2);
                content.Children.Add(sender);
            }

            if (!String.IsNullOrWhiteSpace(message.ForwardedFrom))
            {
                Button forwarded = LinkButton("Переслано от " + message.ForwardedFrom + " ↗");
                string link = ForwardedLink(message.ForwardedFrom, message.ForwardedFromId);
                forwarded.Click += delegate { RaiseEvent(new PayloadRoutedEventArgs(OpenRequestedEvent, link)); };
                content.Children.Add(forwarded);
            }

            if (message.ReplyTo > 0)
            {
                Border replyBorder = new Border
                {
                    BorderBrush = Ui.Accent, BorderThickness = new Thickness(3, 0, 0, 0),
                    Background = Ui.ReplyFill, CornerRadius = new CornerRadius(3,6,6,3), Padding = new Thickness(8, 5, 8, 5),
                    Margin = new Thickness(0, 1, 0, 4), Cursor = Cursors.Hand
                };
                Grid replyLayout = new Grid();
                string replyType = (message.ReplyMediaType ?? "").ToLowerInvariant();
                string replyPreviewPath = message.ReplyAbsoluteThumbnailPath;
                if (String.IsNullOrWhiteSpace(replyPreviewPath) && (replyType == "photo" || replyType == "sticker"))
                    replyPreviewPath = message.ReplyAbsoluteMediaPath;
                bool hasReplyPreview = !String.IsNullOrWhiteSpace(replyPreviewPath) && File.Exists(replyPreviewPath) &&
                    (replyType == "photo" || replyType == "sticker" || replyType == "video_file" ||
                     replyType == "video_message" || replyType == "animation");
                if (hasReplyPreview)
                {
                    replyLayout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
                    replyLayout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    AsyncImage thumbnail = new AsyncImage { Width = 34, Height = 34, PreserveAspect = true, Margin = new Thickness(0, 0, 6, 0) };
                    thumbnail.Load(replyPreviewPath, 120);
                    replyLayout.Children.Add(thumbnail);
                }
                StackPanel reply = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                TextBlock replyName = Ui.TextBlock(String.IsNullOrWhiteSpace(message.ReplySender) ? "Сообщение" : message.ReplySender, 11, Ui.Accent);
                replyName.FontWeight = FontWeights.SemiBold;
                reply.Children.Add(replyName);
                TextBlock replyText = Ui.TextBlock(String.IsNullOrWhiteSpace(message.ReplyText) ? MessageItem.MediaLabel(message.ReplyMediaType) : message.ReplyText, 11, Ui.Text);
                replyText.MaxWidth = 430;
                replyText.MaxHeight = 34;
                replyText.TextTrimming = TextTrimming.CharacterEllipsis;
                reply.Children.Add(replyText);
                if (hasReplyPreview) Grid.SetColumn(reply, 1);
                replyLayout.Children.Add(reply);
                replyBorder.Child = replyLayout;
                replyBorder.MouseLeftButtonUp += delegate { RaiseEvent(new PayloadRoutedEventArgs(JumpRequestedEvent, message.ReplyTo)); };
                content.Children.Add(replyBorder);
            }

            FrameworkElement media = BuildMedia(message);
            if (media != null)
            {
                AttachMediaMenu(media, message);
                bool picture = message.AlbumItems != null || message.MediaType == "photo" || message.MediaType == "video_file";
                if (picture)
                {
                    media = new Viewbox { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly,
                        HorizontalAlignment = HorizontalAlignment.Left, Child = media };
                }
                content.Children.Add(media);
            }

            bool inlineMeta = false;
            if (!String.IsNullOrWhiteSpace(message.Text))
            {
                TextBlock text = new TextBlock
                {
                    FontFamily = new FontFamily("Segoe UI"), FontSize = 15, Foreground = Ui.Text,
                    LineHeight = 21, TextWrapping = TextWrapping.Wrap
                };
                RichText.Set(text, message, delegate(string target) { RaiseEvent(new PayloadRoutedEventArgs(OpenRequestedEvent, target)); });
                inlineMeta = media == null && (message.Links == null || message.Links.Count == 0) && String.IsNullOrWhiteSpace(message.Reactions);
                if (inlineMeta)
                {
                    Run time = new Run("  " + message.TimeText + (message.Outgoing ? "  ✓✓" : ""))
                    {
                        FontFamily = new FontFamily("Segoe UI"), FontSize = 11,
                        Foreground = message.Outgoing ? Ui.OutgoingTime : Ui.Muted
                    };
                    text.Inlines.Add(time);
                }
                text.MaxWidth = 580;
                content.Children.Add(text);
            }

            if (message.Links != null)
            {
                HashSet<string> previews = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (LinkItem link in message.Links)
                {
                    if (link == null || String.IsNullOrWhiteSpace(link.Url) || !previews.Add(link.Url)) continue;
                    Uri uri;
                    if (!Uri.TryCreate(link.Url, UriKind.Absolute, out uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)) continue;
                    content.Children.Add(new LinkPreviewCard(link, delegate(string target) { RaiseEvent(new PayloadRoutedEventArgs(OpenRequestedEvent, target)); }));
                }
            }

            if (!String.IsNullOrWhiteSpace(message.Reactions))
            {
                Border reactions = new Border
                {
                    Background = Ui.Brush("#303390EC"), CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(7, 2, 7, 2), Margin = new Thickness(0, 5, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Child = Ui.TextBlock(message.Reactions, 11, Ui.Text)
                };
                content.Children.Add(reactions);
            }

            if (!inlineMeta)
            {
                TextBlock meta = Ui.TextBlock(message.TimeText + (message.Outgoing ? "  ✓✓" : ""), 11, message.Outgoing ? Ui.OutgoingTime : Ui.Muted);
                meta.HorizontalAlignment = HorizontalAlignment.Right;
                meta.Margin = new Thickness(10, 2, 0, 0);
                content.Children.Add(meta);
            }
            bubble.Child = content;
            root.Children.Add(bubble);
            Content = root;
        }

        private FrameworkElement BuildMedia(MessageItem message)
        {
            if (message.AlbumItems != null && message.AlbumItems.Count > 1) return BuildAlbum(message.AlbumItems);
            string type = (message.MediaType ?? "").ToLowerInvariant();
            if (type == "photo" || type == "sticker" || (message.MimeType ?? "").StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                Button open = new Button { Template = Ui.TileTemplate, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0), Cursor = Cursors.Hand, HorizontalContentAlignment = HorizontalAlignment.Left };
                AsyncImage image = new AsyncImage
                {
                    Width = type == "sticker" ? 190 : PhotoWidth(message.MediaWidth, message.MediaHeight),
                    Height = type == "sticker" ? 190 : PhotoHeight(message.MediaWidth, message.MediaHeight),
                    MinWidth = type == "sticker" ? 190 : 0,
                    MaxWidth = type == "sticker" ? 190 : 500,
                    MaxHeight = type == "sticker" ? 190 : 560,
                    PreserveAspect = true,
                    HorizontalAlignment = HorizontalAlignment.Left
                };
                image.Load(message.AbsoluteMediaPath, type == "sticker" ? 380 : 900);
                open.Content = image;
                string path = message.AbsoluteMediaPath;
                open.Click += delegate
                {
                    if (!String.IsNullOrWhiteSpace(path)) RaiseEvent(new PayloadRoutedEventArgs(OpenRequestedEvent, new MediaOpenRequest
                    {
                        Sequence = message.Sequence, Path = path,
                        MediaType = String.IsNullOrWhiteSpace(type) ? "photo" : type,
                        StartFullscreen = false
                    }));
                };
                return open;
            }
            if (type == "animation") return new InlineVideoControl(message.AbsoluteMediaPath, message.AbsoluteThumbnailPath, true, false, message.MediaWidth, message.MediaHeight, message.Sequence,
                delegate(MediaOpenRequest request) { RaiseEvent(new PayloadRoutedEventArgs(OpenRequestedEvent, request)); });
            if (type == "video_message")
            {
                RoundVideoControl round = new RoundVideoControl(message.AbsoluteThumbnailPath, 240);
                Action<bool, bool, bool, double?> send = delegate(bool play, bool attach, bool detach, double? fraction)
                {
                    RaiseEvent(new PayloadRoutedEventArgs(PlaybackRequestedEvent, new PlaybackActionRequest
                    {
                        Message = message, Play = play, AttachOnly = attach, DetachOnly = detach, VisualKey = round,
                        SeekRequested = fraction.HasValue, SeekFraction = fraction,
                        PauseVisual = round.PauseFromPlayer, ResumeVisual = round.ResumeFromPlayer, StopVisual = round.StopFromPlayer,
                        UpdateDurationVisual = round.SetDuration, SetVideoSourceVisual = round.SetVideoSource,
                        SyncVisual = round.SyncFromPlayer,
                        UpdateProgressVisual = delegate(TimeSpan position, bool playing) { round.SyncFromPlayer(position, playing, 1); }
                    }));
                };
                round.PlaybackChanged = delegate(bool play) { send(play, false, false, null); };
                round.SeekRequested = delegate(double fraction) { send(true, false, false, fraction); };
                round.SetDuration(TimeSpan.FromSeconds(message.Duration));
                round.Loaded += delegate { send(false, true, false, null); };
                round.Unloaded += delegate { send(false, false, true, null); };
                return round;
            }
            if (type == "video_file" || (message.MimeType ?? "").StartsWith("video/", StringComparison.OrdinalIgnoreCase))
            {
                Button open = new Button
                {
                    Template = Ui.TileTemplate, Background = Brushes.Black, BorderBrush = Brushes.Transparent, BorderThickness = new Thickness(0),
                    Padding = new Thickness(0), Cursor = Cursors.Hand, HorizontalContentAlignment = HorizontalAlignment.Left
                };
                double width = PhotoWidth(message.MediaWidth, message.MediaHeight);
                double height = PhotoHeight(message.MediaWidth, message.MediaHeight);
                Grid preview = new Grid
                {
                    Width = Double.IsNaN(width) ? 430 : width,
                    Height = Double.IsNaN(height) ? 260 : height,
                    MaxWidth = 500, MaxHeight = 560
                };
                AsyncImage poster = new AsyncImage { PreserveAspect = true };
                string previewPath = !String.IsNullOrWhiteSpace(message.AbsoluteThumbnailPath)
                    ? message.AbsoluteThumbnailPath : message.AbsoluteMediaPath;
                poster.Load(previewPath, 900);
                preview.Children.Add(poster);
                open.Content = preview;
                open.Click += delegate
                {
                    RaiseEvent(new PayloadRoutedEventArgs(OpenRequestedEvent, new MediaOpenRequest
                    {
                        Sequence = message.Sequence, Path = message.AbsoluteMediaPath, MediaType = "video_file",
                        StartFullscreen = false, WasPlaying = true
                    }));
                };
                return open;
            }
            if (type == "voice_message")
            {
                VoiceMessageControl voice = null;
                Action<bool, bool, bool, bool, TimeSpan> sendPlayback = null;
                voice = new VoiceMessageControl(message.AbsoluteMediaPath, message.Duration,
                    delegate(bool play) { sendPlayback(play, false, false, false, TimeSpan.Zero); },
                    delegate(TimeSpan position) { sendPlayback(true, false, false, true, position); });
                sendPlayback = delegate(bool play, bool attachOnly, bool detachOnly, bool seekRequested, TimeSpan seekPosition)
                {
                    RaiseEvent(new PayloadRoutedEventArgs(PlaybackRequestedEvent, new PlaybackActionRequest
                    {
                        Message = message, Play = play, AttachOnly = attachOnly, DetachOnly = detachOnly, VisualKey = voice,
                        SeekRequested = seekRequested, SeekPosition = seekPosition, SeekFraction = seekRequested ? (double?)voice.LastSeekFraction : null,
                        PauseVisual = delegate { voice.PauseFromPlayer(); },
                        ResumeVisual = delegate { voice.ResumeFromPlayer(); },
                        StopVisual = delegate { voice.StopFromPlayer(); },
                        SyncVisual = delegate(TimeSpan position, bool playing, double rate) { voice.SyncFromPlayer(position, playing, rate); },
                        UpdateProgressVisual = delegate(TimeSpan position, bool playing) { voice.UpdateProgress(position, playing); },
                        UpdateDurationVisual = delegate(TimeSpan duration) { voice.SetDuration(duration); }
                    }));
                };
                voice.Loaded += delegate { sendPlayback(false, true, false, false, TimeSpan.Zero); };
                voice.Unloaded += delegate { sendPlayback(false, false, true, false, TimeSpan.Zero); };
                return voice;
            }
            if (type == "audio_file" || (message.MimeType ?? "").StartsWith("audio/", StringComparison.OrdinalIgnoreCase))
            {
                VoiceMessageControl audio = null;
                Action<bool, bool, bool, bool, TimeSpan> sendPlayback = null;
                string title = String.IsNullOrWhiteSpace(message.FileName) ? "Аудиофайл" : message.FileName;
                audio = new VoiceMessageControl(message.AbsoluteMediaPath, message.Duration,
                    delegate(bool play) { sendPlayback(play, false, false, false, TimeSpan.Zero); },
                    delegate(TimeSpan position) { sendPlayback(true, false, false, true, position); },
                    title, message.Date, true);
                sendPlayback = delegate(bool play, bool attachOnly, bool detachOnly, bool seekRequested, TimeSpan seekPosition)
                {
                    RaiseEvent(new PayloadRoutedEventArgs(PlaybackRequestedEvent, new PlaybackActionRequest
                    {
                        Message = message, Play = play, AttachOnly = attachOnly, DetachOnly = detachOnly, VisualKey = audio,
                        SeekRequested = seekRequested, SeekPosition = seekPosition, SeekFraction = seekRequested ? (double?)audio.LastSeekFraction : null,
                        PauseVisual = delegate { audio.PauseFromPlayer(); },
                        ResumeVisual = delegate { audio.ResumeFromPlayer(); },
                        StopVisual = delegate { audio.StopFromPlayer(); },
                        SyncVisual = delegate(TimeSpan position, bool playing, double rate) { audio.SyncFromPlayer(position, playing, rate); },
                        UpdateProgressVisual = delegate(TimeSpan position, bool playing) { audio.UpdateProgress(position, playing); },
                        UpdateDurationVisual = delegate(TimeSpan duration) { audio.SetDuration(duration); }
                    }));
                };
                audio.Loaded += delegate { sendPlayback(false, true, false, false, TimeSpan.Zero); };
                audio.Unloaded += delegate { sendPlayback(false, false, true, false, TimeSpan.Zero); };
                return audio;
            }
            if (!String.IsNullOrWhiteSpace(message.MediaPath))
            {
                Button file = LinkButton("▣  " + (String.IsNullOrWhiteSpace(message.FileName) ? Path.GetFileName(message.MediaPath) : message.FileName));
                string path = message.AbsoluteMediaPath;
                file.Click += delegate { if (!String.IsNullOrWhiteSpace(path)) RaiseEvent(new PayloadRoutedEventArgs(OpenRequestedEvent, path)); };
                return file;
            }
            return null;
        }

        private void AttachMediaMenu(FrameworkElement target, MessageItem message)
        {
            if (target == null || message == null || String.IsNullOrWhiteSpace(message.AbsoluteMediaPath)) return;
            ContextMenu menu = target.ContextMenu ?? new ContextMenu { Background = Ui.Surface2, Foreground = Ui.Text };
            if (menu.Items.Count > 0) menu.Items.Add(new Separator());
            MenuItem save = new MenuItem { Header = "Сохранить в TeleArchive Downloads" };
            save.Click += delegate { RaiseEvent(new PayloadRoutedEventArgs(MediaSaveRequestedEvent, message)); };
            menu.Items.Add(save);
            MenuItem jump = new MenuItem { Header = "Перейти к сообщению" };
            jump.Click += delegate { RaiseEvent(new PayloadRoutedEventArgs(JumpRequestedEvent, message.TelegramId)); };
            menu.Items.Add(jump);
            target.ContextMenu = menu;
        }

        private FrameworkElement BuildAlbum(IList<MessageItem> items)
        {
            int columns = items.Count == 2 || items.Count == 4 ? 2 : 3;
            double width = columns == 2 ? 245 : 162;
            WrapPanel panel = new WrapPanel { Width = 500, HorizontalAlignment = HorizontalAlignment.Left };
            foreach (MessageItem item in items)
            {
                double height = columns == 2 ? 184 : 152;
                Button open = new Button
                {
                    Width = width, Height = height, Margin = new Thickness(1), Padding = new Thickness(0), Template = Ui.TileTemplate,
                    BorderThickness = new Thickness(0), Background = Brushes.Black, Cursor = Cursors.Hand
                };
                Grid visual = new Grid();
                AsyncImage image = new AsyncImage { Width = width, Height = height, CornerRadius = new CornerRadius(3) };
                string preview = !String.IsNullOrWhiteSpace(item.AbsoluteThumbnailPath) ? item.AbsoluteThumbnailPath : item.AbsoluteMediaPath;
                image.Load(preview, 490, item.MediaType == "photo" ? item.AbsoluteMediaPath : null);
                visual.Children.Add(image);
                open.Content = visual;
                string path = item.AbsoluteMediaPath;
                string mediaType = item.MediaType;
                long sequence = item.Sequence;
                open.Click += delegate
                {
                    if (!String.IsNullOrWhiteSpace(path)) RaiseEvent(new PayloadRoutedEventArgs(OpenRequestedEvent, new MediaOpenRequest
                    {
                        Sequence = sequence, Path = path, MediaType = mediaType, StartFullscreen = false
                    }));
                };
                ContextMenu menu = new ContextMenu { Background = Ui.Surface2, Foreground = Ui.Text };
                MenuItem save = new MenuItem { Header = "Сохранить в TeleArchive Downloads" };
                MessageItem captured = item;
                save.Click += delegate { RaiseEvent(new PayloadRoutedEventArgs(MediaSaveRequestedEvent, captured)); };
                menu.Items.Add(save);
                MenuItem jump = new MenuItem { Header = "Перейти к сообщению" };
                jump.Click += delegate { RaiseEvent(new PayloadRoutedEventArgs(JumpRequestedEvent, captured.TelegramId)); };
                menu.Items.Add(jump);
                open.ContextMenu = menu;
                panel.Children.Add(open);
            }
            return panel;
        }

        private static double PhotoWidth(int width, int height)
        {
            if (width <= 0 || height <= 0) return Double.NaN;
            double scale = Math.Min(500.0 / width, 560.0 / height);
            scale = Math.Min(2.0, scale);
            return width * scale;
        }

        private static double PhotoHeight(int width, int height)
        {
            if (width <= 0 || height <= 0) return Double.NaN;
            double scale = Math.Min(500.0 / width, 560.0 / height);
            scale = Math.Min(2.0, scale);
            return height * scale;
        }

        private static Border DayPill(string text)
        {
            return new Border
            {
                Background = Ui.Service, CornerRadius = new CornerRadius(14), Padding = new Thickness(11, 4, 11, 4),
                Margin = new Thickness(0, 6, 0, 5), HorizontalAlignment = HorizontalAlignment.Center,
                Child = Ui.TextBlock(text, 12, Brushes.White)
            };
        }

        private static Button LinkButton(string text)
        {
            return new Button
            {
                Content = text, Foreground = Ui.Accent, Background = Brushes.Transparent, BorderBrush = Brushes.Transparent,
                Padding = new Thickness(0, 1, 0, 4), HorizontalContentAlignment = HorizontalAlignment.Left,
                FontFamily = new FontFamily("Segoe UI"), FontSize = 12, Cursor = Cursors.Hand
            };
        }

        private static string ForwardedLink(string name, string id)
        {
            Match username = Regex.Match(name ?? "", @"(?:^|\s)@([A-Za-z0-9_]{5,32})(?:\s|$)", RegexOptions.CultureInvariant);
            if (username.Success) return "https://t.me/" + username.Groups[1].Value;
            MatchHelper channel = MatchHelper.Try(id, "channel");
            if (channel.Matched) return "https://t.me/c/" + channel.Number + "/1";
            MatchHelper user = MatchHelper.Try(id, "user");
            if (user.Matched) return "tg://user?id=" + user.Number;
            return "https://t.me/";
        }

        private sealed class MatchHelper
        {
            public bool Matched;
            public string Number;

            public static MatchHelper Try(string value, string prefix)
            {
                MatchHelper result = new MatchHelper();
                if (!String.IsNullOrWhiteSpace(value) && value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    long number;
                    string raw = value.Substring(prefix.Length);
                    if (Int64.TryParse(raw, out number)) { result.Matched = true; result.Number = raw; }
                }
                return result;
            }
        }
    }

    public sealed class SearchResultControl : ContentControl
    {
        public static readonly RoutedEvent SearchJumpRequestedEvent = EventManager.RegisterRoutedEvent(
            "SearchJumpRequested", RoutingStrategy.Bubble, typeof(EventHandler<PayloadRoutedEventArgs>), typeof(SearchResultControl));

        public SearchResultControl()
        {
            DataContextChanged += delegate { Build(DataContext as SearchResultItem); };
            Cursor = Cursors.Hand;
            MouseLeftButtonUp += delegate
            {
                SearchResultItem item = DataContext as SearchResultItem;
                if (item != null) RaiseEvent(new PayloadRoutedEventArgs(SearchJumpRequestedEvent, item.Sequence));
            };
        }

        private void Build(SearchResultItem item)
        {
            if (item == null) { Content = null; return; }
            HorizontalContentAlignment = HorizontalAlignment.Stretch;
            Grid grid = new Grid { Margin = new Thickness(10, 8, 12, 8) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.Children.Add(Ui.Avatar(item.DisplaySender, 40, false));
            StackPanel copy = new StackPanel { Margin = new Thickness(10,0,0,0) };
            DockPanel top = new DockPanel();
            TextBlock date = Ui.TextBlock(item.Date == DateTime.MinValue ? "" : item.Date.ToString("d MMM yy", CultureInfo.GetCultureInfo("ru-RU")), 11, Ui.Muted);
            DockPanel.SetDock(date,Dock.Right); date.Margin = new Thickness(4,2,0,0); top.Children.Add(date);
            TextBlock sender = Ui.TextBlock(item.DisplaySender, 14, Ui.Text); sender.FontWeight = FontWeights.SemiBold;
            sender.TextWrapping = TextWrapping.NoWrap; sender.TextTrimming = TextTrimming.CharacterEllipsis; top.Children.Add(sender);
            copy.Children.Add(top);
            TextBlock text = Ui.TextBlock(String.IsNullOrWhiteSpace(item.Text) ? MessageItem.MediaLabel(item.MediaType) : item.Text, 13, Ui.Muted);
            text.Margin = new Thickness(0,2,0,0); text.MaxHeight = 36; text.TextTrimming = TextTrimming.CharacterEllipsis;
            copy.Children.Add(text);
            Grid.SetColumn(copy, 1); grid.Children.Add(copy);
            Content = grid;
        }
    }

    public sealed class ArchiveRowControl : ContentControl
    {
        public static readonly RoutedEvent RemoveRequestedEvent = EventManager.RegisterRoutedEvent(
            "RemoveRequested", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ArchiveRowControl));

        public ArchiveRowControl()
        {
            DataContextChanged += delegate { Build(DataContext as ArchiveEntry); };
        }

        private void Build(ArchiveEntry item)
        {
            if (item == null) { Content = null; return; }
            HorizontalContentAlignment = HorizontalAlignment.Stretch;
            Grid grid = new Grid { Height = 64, Margin = new Thickness(11, 0, 12, 0), Cursor = Cursors.Hand };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.Children.Add(Ui.Avatar(item.EffectiveName, 46, item.IsSavedMessages));
            Grid copy = new Grid { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            copy.ColumnDefinitions.Add(new ColumnDefinition());
            copy.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            copy.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            copy.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            TextBlock name = Ui.TextBlock(item.EffectiveName, 15, Ui.Text);
            name.FontWeight = FontWeights.SemiBold; name.TextTrimming = TextTrimming.CharacterEllipsis;
            name.TextWrapping = TextWrapping.NoWrap; copy.Children.Add(name);
            DateTime date = item.PreviewDate;
            if (date != DateTime.MinValue)
            {
                string format = date.Date == DateTime.Today ? "HH:mm" : (date.Year == DateTime.Today.Year ? "d MMM" : "dd.MM.yy");
                TextBlock stamp = Ui.TextBlock(date.ToString(format, CultureInfo.GetCultureInfo("ru-RU")), 11, Ui.Muted);
                stamp.Margin = new Thickness(5,2,0,0); Grid.SetColumn(stamp,1); copy.Children.Add(stamp);
            }
            bool connected = item.Connected;
            TextBlock detail = Ui.TextBlock(connected ? (item.LastPreview ?? Ui.MessageCountText(item.MessageCount)) : "Файл недоступен", 13, Ui.Muted);
            detail.TextTrimming = TextTrimming.CharacterEllipsis; detail.TextWrapping = TextWrapping.NoWrap;
            detail.Margin = new Thickness(0,3,0,0); Grid.SetRow(detail,1); Grid.SetColumnSpan(detail,2); copy.Children.Add(detail);
            Grid.SetColumn(copy,1); grid.Children.Add(copy);

            ContextMenu menu = new ContextMenu { Background = Ui.Surface, Foreground = Ui.Text };
            MenuItem removeItem = new MenuItem { Header = "Убрать из TeleArchive" };
            removeItem.Click += delegate
            {
                RaiseEvent(new RoutedEventArgs(RemoveRequestedEvent, this));
            };
            menu.Items.Add(removeItem);
            ContextMenu = menu;
            Content = grid;
        }
    }

    public sealed class PinnedMessagesWindow : Window
    {
        private readonly Action<long> _jump;

        public PinnedMessagesWindow(IList<SearchResultItem> messages, Action<long> jump)
        {
            Icon = ApplicationIcon.Image;
            _jump = jump;
            Title = "Закреплённые сообщения — TeleArchive Native";
            Width = 560;
            Height = 680;
            MinWidth = 420;
            MinHeight = 420;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = Ui.Window;
            Foreground = Ui.Text;

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(58) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid header = new Grid { Background = Ui.Surface, Margin = new Thickness(0) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(50) });
            StackPanel heading = new StackPanel { Margin = new Thickness(16, 8, 8, 6), VerticalAlignment = VerticalAlignment.Center };
            TextBlock title = Ui.TextBlock("Закреплённые сообщения", 15, Ui.Text); title.FontWeight = FontWeights.SemiBold;
            heading.Children.Add(title);
            heading.Children.Add(Ui.TextBlock(messages.Count.ToString(CultureInfo.InvariantCulture) + " в архиве", 10, Ui.Muted));
            header.Children.Add(heading);
            Button close = Ui.IconButton(Ui.CloseGlyph, "Закрыть"); close.Click += delegate { Close(); }; Grid.SetColumn(close, 1); header.Children.Add(close);
            root.Children.Add(header);

            StackPanel list = new StackPanel { Margin = new Thickness(8) };
            foreach (SearchResultItem item in messages)
            {
                SearchResultItem captured = item;
                Button button = new Button
                {
                    Margin = new Thickness(0, 0, 0, 6), Padding = new Thickness(12, 10, 12, 10),
                    Background = Ui.Surface, BorderBrush = Ui.Line, Foreground = Ui.Text,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch, Cursor = Cursors.Hand
                };
                Grid row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                Border accent = new Border { Background = Ui.AccentStrong, CornerRadius = new CornerRadius(2) };
                row.Children.Add(accent);
                StackPanel copy = new StackPanel { Margin = new Thickness(10, 0, 0, 0) };
                TextBlock sender = Ui.TextBlock(captured.DisplaySender, 11, Ui.Accent); sender.FontWeight = FontWeights.SemiBold;
                copy.Children.Add(sender);
                string text = String.IsNullOrWhiteSpace(captured.Text)
                    ? (String.IsNullOrWhiteSpace(captured.MediaType) ? "Сообщение" : captured.MediaType)
                    : captured.Text;
                TextBlock preview = Ui.TextBlock(text, 13, Ui.Text); preview.MaxHeight = 58; preview.TextTrimming = TextTrimming.CharacterEllipsis;
                copy.Children.Add(preview);
                copy.Children.Add(Ui.TextBlock(captured.Date == DateTime.MinValue ? "" : captured.Date.ToString("d MMMM yyyy, HH:mm", CultureInfo.GetCultureInfo("ru-RU")), 10, Ui.Muted));
                Grid.SetColumn(copy, 1); row.Children.Add(copy);
                button.Content = row;
                button.Click += delegate
                {
                    Close();
                    if (_jump != null) _jump(captured.Sequence);
                };
                list.Children.Add(button);
            }
            ScrollViewer scroller = new ScrollViewer
            {
                Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Background = Ui.Window, PanningMode = PanningMode.VerticalOnly
            };
            scroller.PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs eventArgs)
            {
                double maximum = Math.Max(0, scroller.ExtentHeight - scroller.ViewportHeight);
                scroller.ScrollToVerticalOffset(Math.Max(0, Math.Min(maximum, scroller.VerticalOffset - Ui.ListWheelPixels(eventArgs.Delta))));
                eventArgs.Handled = true;
            };
            Grid.SetRow(scroller, 1); root.Children.Add(scroller);
            Content = root;
            KeyDown += delegate(object sender, KeyEventArgs eventArgs) { if (eventArgs.Key == Key.Escape) Close(); };
        }
    }

    public sealed class GifPreviewControl : Grid
    {
        private static readonly SemaphoreSlim MotionWork = new SemaphoreSlim(2);
        private static readonly List<WeakReference> Views = new List<WeakReference>();
        private static DispatcherTimer _visibilityTimer;
        private readonly string _path;
        private readonly bool _animate;
        private readonly AsyncImage _poster;
        private readonly MediaElement _motion;
        private string _proxy;
        private CancellationTokenSource _pending;
        private bool _active, _opening;
        private int _version;

        public GifPreviewControl(string mediaPath, string thumbnailPath, bool animate = false)
        {
            _path = mediaPath; _animate = animate;
            ClipToBounds = true; Background = Brushes.Black;
            _poster = new AsyncImage();
            string preview = !String.IsNullOrWhiteSpace(thumbnailPath) && File.Exists(thumbnailPath) ? thumbnailPath : "";
            string extension = System.IO.Path.GetExtension(mediaPath ?? "").ToLowerInvariant();
            if (preview.Length == 0 && (extension == ".gif" || extension == ".jpg" || extension == ".png" || extension == ".webp")) preview = mediaPath;
            _poster.Load(preview, 260); Children.Add(_poster);
            _motion = new MediaElement { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual,
                IsMuted = true, Volume = 0, Stretch = Stretch.UniformToFill, IsHitTestVisible = false, Visibility = Visibility.Hidden };
            Children.Add(_motion);
            _motion.MediaOpened += delegate
            {
                if (!_active) return;
                _opening = false; _motion.Volume = 0; _motion.IsMuted = true;
                _poster.Visibility = Visibility.Hidden; _motion.Visibility = Visibility.Visible; _motion.Play();
            };
            _motion.MediaEnded += delegate
            {
                if (!_active || _motion.Source == null) return;
                _motion.Position = TimeSpan.Zero; _motion.Play();
            };
            _motion.MediaFailed += delegate(object sender, ExceptionRoutedEventArgs e)
            {
                _opening = false; _poster.Visibility = Visibility.Visible;
                PlaybackDiagnostics.Write("GIF preview: " + e.ErrorException);
            };
            Loaded += delegate
            {
                Views.Add(new WeakReference(this)); EnsureTimer();
                if (!_animate && preview.Length == 0) LoadStill();
                UpdateVisibility();
            };
            Unloaded += delegate { SetActive(false); _version++; };
        }

        private async void LoadStill()
        {
            int version = _version;
            if (String.IsNullOrWhiteSpace(_path) || !File.Exists(_path)) return;
            string path = await Task.Run(delegate { return CalendarPreviewCache.VideoThumbnail(_path); });
            if (version == _version && IsLoaded && !String.IsNullOrWhiteSpace(path)) _poster.Load(path, 260);
        }
        private static void EnsureTimer()
        {
            if (_visibilityTimer == null)
            {
                _visibilityTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(180) };
                _visibilityTimer.Tick += delegate
                {
                    for (int index = Views.Count - 1; index >= 0; index--)
                    {
                        GifPreviewControl view = Views[index].Target as GifPreviewControl;
                        if (view == null || !view.IsLoaded) { Views.RemoveAt(index); continue; }
                        view.UpdateVisibility();
                    }
                    if (Views.Count == 0) _visibilityTimer.Stop();
                };
            }
            _visibilityTimer.Start();
        }
        private void UpdateVisibility()
        {
            bool visible = _animate && IsVisible && ActualHeight > 0 && ActualWidth > 0;
            Window window = Window.GetWindow(this);
            if (window == null || !window.IsActive || window.WindowState == WindowState.Minimized) visible = false;
            if (visible)
            {
                DependencyObject parent = VisualTreeHelper.GetParent(this);
                while (parent != null)
                {
                    ScrollViewer scroller = parent as ScrollViewer;
                    if (scroller != null)
                    {
                        try
                        {
                            Rect bounds = TransformToAncestor(scroller).TransformBounds(new Rect(RenderSize));
                            visible = bounds.IntersectsWith(new Rect(0, 0, Math.Max(1, scroller.ActualWidth), Math.Max(1, scroller.ActualHeight)));
                        }
                        catch { visible = false; }
                        break;
                    }
                    parent = VisualTreeHelper.GetParent(parent);
                }
            }
            SetActive(visible);
        }
        private void SetActive(bool active)
        {
            if (_active == active) return;
            _active = active;
            if (!active)
            {
                if (_pending != null) { _pending.Cancel(); _pending = null; }
                _opening = false;
                try { _motion.Stop(); _motion.Close(); _motion.Source = null; } catch { }
                _motion.Visibility = Visibility.Hidden; _poster.Visibility = Visibility.Visible;
                return;
            }
            StartMotion();
        }
        private async void StartMotion()
        {
            if (_opening || !_active || String.IsNullOrWhiteSpace(_path) || !File.Exists(_path)) return;
            _opening = true;
            CancellationTokenSource pending = new CancellationTokenSource(); _pending = pending;
            bool acquired = false;
            try
            {
                // Cancel queued work when a tile leaves the viewport. Already-started
                // conversions finish into persistent cache, at most two at a time.
                await MotionWork.WaitAsync(pending.Token); acquired = true;
                if (!_active || pending.IsCancellationRequested) return;
                if (String.IsNullOrWhiteSpace(_proxy)) _proxy = await VideoProxyCache.PrepareAsync(_path, false);
                if (!_active || pending.IsCancellationRequested || !IsLoaded) return;
                _motion.Volume = 0; _motion.IsMuted = true;
                _motion.Source = new Uri(_proxy, UriKind.Absolute); _motion.Play();
            }
            catch (OperationCanceledException) { }
            catch (Exception error) { PlaybackDiagnostics.Write("GIF proxy: " + error); }
            finally
            {
                if (acquired) MotionWork.Release();
                if (ReferenceEquals(pending, _pending)) { _pending = null; _opening = false; }
                pending.Dispose();
            }
        }
    }

    internal static class ShellThumbnail
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct NativeSize
        {
            public int Width;
            public int Height;
        }

        [ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItemImageFactory
        {
            [PreserveSig]
            int GetImage(NativeSize size, uint flags, out IntPtr bitmap);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int SHCreateItemFromParsingName(string path, IntPtr bindContext, ref Guid interfaceId,
            [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory factory);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr handle);

        public static BitmapSource Load(string path, int size)
        {
            IShellItemImageFactory factory = null;
            IntPtr handle = IntPtr.Zero;
            try
            {
                Guid interfaceId = new Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B");
                int created = SHCreateItemFromParsingName(path, IntPtr.Zero, ref interfaceId, out factory);
                if (created != 0 || factory == null) return null;
                NativeSize requested = new NativeSize { Width = size, Height = size };
                const uint thumbnailOnly = 0x00000008;
                const uint scaleUp = 0x00000100;
                int result = factory.GetImage(requested, thumbnailOnly | scaleUp, out handle);
                if (result != 0 || handle == IntPtr.Zero) return null;
                BitmapSource bitmap = Imaging.CreateBitmapSourceFromHBitmap(handle, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                bitmap.Freeze();
                return bitmap;
            }
            catch { return null; }
            finally
            {
                if (handle != IntPtr.Zero) DeleteObject(handle);
                if (factory != null && Marshal.IsComObject(factory)) Marshal.ReleaseComObject(factory);
            }
        }
    }

    public sealed class MediaRowControl : ContentControl
    {
        public static readonly RoutedEvent MediaJumpRequestedEvent = EventManager.RegisterRoutedEvent(
            "MediaJumpRequested", RoutingStrategy.Bubble, typeof(EventHandler<PayloadRoutedEventArgs>), typeof(MediaRowControl));
        public static readonly RoutedEvent MediaOpenRequestedEvent = EventManager.RegisterRoutedEvent(
            "MediaOpenRequested", RoutingStrategy.Bubble, typeof(EventHandler<PayloadRoutedEventArgs>), typeof(MediaRowControl));
        public static readonly RoutedEvent MediaCopyRequestedEvent = EventManager.RegisterRoutedEvent(
            "MediaCopyRequested", RoutingStrategy.Bubble, typeof(EventHandler<PayloadRoutedEventArgs>), typeof(MediaRowControl));
        public static readonly RoutedEvent MediaSaveRequestedEvent = EventManager.RegisterRoutedEvent(
            "MediaSaveRequested", RoutingStrategy.Bubble, typeof(EventHandler<PayloadRoutedEventArgs>), typeof(MediaRowControl));

        public MediaRowControl()
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch;
            DataContextChanged += delegate { Build(DataContext as MediaRow); };
        }

        private void Build(MediaRow row)
        {
            if (row == null) { Content = null; return; }
            if (row.Items.Count == 1)
            {
                MediaItem audioItem = row.Items[0];
                string audioType = (audioItem.MediaType ?? "").ToLowerInvariant();
                if (audioType == "voice_message" || audioType == "audio_file")
                {
                    MessageItem playbackMessage = MessageFor(audioItem);
                    Border host = new Border { Margin = new Thickness(8, 3, 8, 3) };
                    VoiceMessageControl voice = null;
                    Action<bool, bool, bool, bool, TimeSpan> sendPlayback = null;
                    string title = String.IsNullOrWhiteSpace(audioItem.FileName)
                        ? (audioType == "voice_message" ? "Голосовое сообщение" : "Аудиофайл")
                        : audioItem.FileName;
                    voice = new VoiceMessageControl(audioItem.AbsoluteMediaPath, audioItem.Duration,
                        delegate(bool play) { sendPlayback(play, false, false, false, TimeSpan.Zero); },
                        delegate(TimeSpan position) { sendPlayback(true, false, false, true, position); },
                        title, audioItem.Date);
                    sendPlayback = delegate(bool play, bool attachOnly, bool detachOnly, bool seekRequested, TimeSpan seekPosition)
                    {
                        RaiseEvent(new PayloadRoutedEventArgs(MessageBubbleControl.PlaybackRequestedEvent, new PlaybackActionRequest
                        {
                            Message = playbackMessage, Play = play, AttachOnly = attachOnly, DetachOnly = detachOnly, VisualKey = voice,
                            SeekRequested = seekRequested, SeekPosition = seekPosition, SeekFraction = seekRequested ? (double?)voice.LastSeekFraction : null,
                            PauseVisual = delegate { voice.PauseFromPlayer(); },
                            ResumeVisual = delegate { voice.ResumeFromPlayer(); },
                            StopVisual = delegate { voice.StopFromPlayer(); },
                            SyncVisual = delegate(TimeSpan position, bool playing, double rate) { voice.SyncFromPlayer(position, playing, rate); },
                            UpdateProgressVisual = delegate(TimeSpan position, bool playing) { voice.UpdateProgress(position, playing); },
                            UpdateDurationVisual = delegate(TimeSpan duration) { voice.SetDuration(duration); }
                        }));
                    };
                    voice.Loaded += delegate { sendPlayback(false, true, false, false, TimeSpan.Zero); };
                    voice.Unloaded += delegate { sendPlayback(false, false, true, false, TimeSpan.Zero); };
                    host.Child = voice;
                    ContextMenu audioMenu = new ContextMenu { Background = Ui.Surface2, Foreground = Ui.Text };
                    MenuItem audioJump = new MenuItem { Header = "Перейти к сообщению" };
                    audioJump.Click += delegate { RaiseEvent(new PayloadRoutedEventArgs(MediaJumpRequestedEvent, audioItem.Sequence)); };
                    audioMenu.Items.Add(audioJump);
                    MenuItem audioSave = new MenuItem { Header = "Сохранить в TeleArchive Downloads" };
                    audioSave.Click += delegate { RaiseEvent(new PayloadRoutedEventArgs(MediaSaveRequestedEvent, audioItem)); };
                    audioMenu.Items.Add(audioSave);
                    host.ContextMenu = audioMenu;
                    Content = host;
                    return;
                }
            }
            int columns = Math.Max(2, Math.Min(8, row.Columns));
            UniformGrid grid = new UniformGrid { Columns = columns, Rows = 1 };
            foreach (MediaItem item in row.Items)
            {
                Button tile = new Button { Margin = new Thickness(1), Padding = new Thickness(0), BorderThickness = new Thickness(0),
                    Background = Ui.Surface2, Cursor = Cursors.Hand, Template = Ui.TileTemplate, ClipToBounds = true,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
                tile.SetBinding(FrameworkElement.HeightProperty, new Binding("ActualWidth") { Source = tile });
                Grid visual = new Grid();
                string itemType = (item.MediaType ?? "").ToLowerInvariant();
                if (itemType == "animation" || itemType == "video_file" || itemType == "video_message")
                {
                    visual.Children.Add(new GifPreviewControl(item.AbsoluteMediaPath, item.AbsoluteThumbnailPath, itemType == "animation"));
                }
                else
                {
                    string path = !String.IsNullOrWhiteSpace(item.AbsoluteThumbnailPath) ? item.AbsoluteThumbnailPath :
                        ((itemType == "photo" || itemType == "sticker") ? item.AbsoluteMediaPath : "");
                    if (!String.IsNullOrWhiteSpace(path))
                    {
                        AsyncImage image = new AsyncImage { CornerRadius = new CornerRadius(2) }; image.Load(path, 260, itemType == "photo" || itemType == "sticker" ? item.AbsoluteMediaPath : null); visual.Children.Add(image);
                    }
                    else
                    {
                        TextBlock label = Ui.TextBlock(itemType == "voice_message" || itemType == "audio_file" ? "♫" : "Медиа", 13, Ui.Muted);
                        label.HorizontalAlignment = HorizontalAlignment.Center; label.VerticalAlignment = VerticalAlignment.Center;
                        visual.Children.Add(label);
                    }
                }
                tile.Content = visual;
                MediaItem captured = item;
                tile.Click += delegate
                {
                    string type = (captured.MediaType ?? "").ToLowerInvariant();
                    bool opens = type == "photo" || type == "sticker" || type == "video_file" || type == "video_message" || type == "animation" || type == "voice_message" || type == "audio_file";
                    RaiseEvent(new PayloadRoutedEventArgs(opens ? MediaOpenRequestedEvent : MediaJumpRequestedEvent, opens ? (object)captured : captured.Sequence));
                };

                ContextMenu menu = new ContextMenu { Background = Ui.Surface2, Foreground = Ui.Text };
                if (captured.MediaType == "photo" || captured.MediaType == "sticker")
                {
                    MenuItem copy = new MenuItem { Header = "Копировать изображение" };
                    copy.Click += delegate { RaiseEvent(new PayloadRoutedEventArgs(MediaCopyRequestedEvent, captured)); };
                    menu.Items.Add(copy);
                }
                MenuItem jump = new MenuItem { Header = "Перейти к сообщению" };
                jump.Click += delegate { RaiseEvent(new PayloadRoutedEventArgs(MediaJumpRequestedEvent, captured.Sequence)); };
                menu.Items.Add(jump);
                MenuItem save = new MenuItem { Header = "Сохранить в TeleArchive Downloads" };
                save.Click += delegate { RaiseEvent(new PayloadRoutedEventArgs(MediaSaveRequestedEvent, captured)); };
                menu.Items.Add(save);
                tile.ContextMenu = menu;
                grid.Children.Add(tile);
            }
            while (grid.Children.Count < columns) grid.Children.Add(new Border { Background = Brushes.Transparent });
            Content = grid;
        }

        private static MessageItem MessageFor(MediaItem item)
        {
            return new MessageItem
            {
                Sequence = item.Sequence,
                TelegramId = item.TelegramId,
                DateText = item.DateText,
                FromName = item.FromName,
                Outgoing = item.Outgoing,
                MediaPath = item.MediaPath,
                AbsoluteMediaPath = item.AbsoluteMediaPath,
                ThumbnailPath = item.ThumbnailPath,
                AbsoluteThumbnailPath = item.AbsoluteThumbnailPath,
                FileName = item.FileName,
                MimeType = item.MimeType,
                MediaType = item.MediaType,
                Duration = item.Duration,
                MediaWidth = item.MediaWidth,
                MediaHeight = item.MediaHeight
            };
        }
    }

    public sealed class MediaViewerWindow : Window
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo { public int Size; public NativeRect Monitor, Work; public uint Flags; }
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);
        private readonly List<MediaItem> _items;
        private readonly Image _image;
        private readonly Image _backdrop;
        private readonly Grid _viewerRoot;
        private readonly Border _backdropShade;
        private readonly ScrollViewer _imageScroller;
        private readonly ScaleTransform _imageScale;
        private readonly MediaElement _video;
        private readonly Border _videoIsland;
        private readonly Slider _timeline;
        private readonly Slider _volume;
        private readonly Button _play;
        private readonly Button _volumeButton;
        private readonly Button _older;
        private readonly Button _newer;
        private readonly Button _fullscreenButton;
        private readonly Button _compactButton;
        private readonly Button _settingsButton;
        private readonly TextBlock _counter;
        private readonly TextBlock _elapsed;
        private readonly TextBlock _remaining;
        private readonly TextBlock _quality;
        private readonly DispatcherTimer _timer;
        private readonly DispatcherTimer _chromeTimer;
        private readonly Grid _chrome;
        private readonly ContextMenu _contextMenu;
        private readonly MenuItem _copyMenu;
        private readonly MenuItem _saveMenu;
        private readonly MenuItem _jumpMenu;
        private readonly Action<TimeSpan, bool> _playbackReturned;
        private readonly Action<long> _jumpToMessage;
        private readonly Action<MediaItem> _saveMedia;
        private readonly TextBlock _details;
        private readonly string _originPath;
        private readonly TimeSpan _originPosition;
        private int _index;
        private int _imageVersion;
        private bool _imageZoomed;
        private bool _playing;
        private bool _dragging;
        private bool _playWhenOpened;
        private bool _fullscreen;
        private bool _compact;
        private double _videoRate = 1.0;
        private TimeSpan _pendingPosition;
        private Rect _restoreBounds;
        private Rect _compactRestoreBounds;
        private WindowState _restoreState;
        private bool _restoreTopmost;

        public MediaViewerWindow(IList<MediaItem> items, int startIndex, bool startFullscreen, TimeSpan startPosition, bool startPlaying,
            Action<TimeSpan, bool> playbackReturned, Action<long> jumpToMessage, Action<MediaItem> saveMedia)
        {
            Icon = ApplicationIcon.Image;
            _items = items == null ? new List<MediaItem>() : new List<MediaItem>(items);
            _index = Math.Max(0, Math.Min(_items.Count - 1, startIndex));
            _playbackReturned = playbackReturned;
            _jumpToMessage = jumpToMessage;
            _saveMedia = saveMedia;
            _originPath = Current == null ? "" : Current.AbsoluteMediaPath;
            _originPosition = startPosition;

            Title = "Медиа — TeleArchive Native";
            Width = 1040;
            Height = 730;
            MinWidth = 320;
            MinHeight = 240;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Background = Ui.Brush("#F00B1016");
            Foreground = Brushes.White;

            Grid root = new Grid { Background = Ui.Brush("#FF0B1016") };
            _viewerRoot = root;
            _backdrop = new Image
            {
                Stretch = Stretch.UniformToFill,
                Opacity = 0.20,
                Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 7 }
            };
            root.Children.Add(_backdrop);
            _backdropShade = new Border { Background = Ui.Brush("#B20B1016") };
            root.Children.Add(_backdropShade);
            _imageScale = new ScaleTransform(1, 1);
            _image = new Image { Stretch = Stretch.Uniform, LayoutTransform = _imageScale, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _imageScroller = new ScrollViewer
            {
                Content = _image, Margin = new Thickness(70, 22, 70, 118), Background = Brushes.Transparent,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
                VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
                PanningMode = PanningMode.Both
            };
            _imageScroller.PreviewMouseWheel += ImageMouseWheel;
            _imageScroller.SizeChanged += delegate
            {
                BitmapSource bitmap = _image.Source as BitmapSource;
                if (bitmap != null && !_imageZoomed) FitImage(bitmap);
            };
            root.Children.Add(_imageScroller);

            _video = new MediaElement
            {
                LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual,
                Stretch = Stretch.Uniform, ScrubbingEnabled = true, Visibility = Visibility.Collapsed,
                Margin = new Thickness(70, 20, 70, 122)
            };
            _video.MediaOpened += VideoOpened;
            _video.MouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs e)
            {
                if (!IsControllableVideo(Current)) return;
                ToggleVideo();
                ShowChrome();
                e.Handled = true;
            };
            _video.MediaEnded += delegate
            {
                if (IsAnimation(Current))
                {
                    try { _video.Position = TimeSpan.Zero; _video.Play(); } catch { }
                    _playing = true;
                    return;
                }
                _playing = false; _play.Content = Ui.TransportIcon(Ui.PlayGlyph); _video.Position = TimeSpan.Zero; _timer.Stop(); UpdateTimeline();
            };
            _video.MediaFailed += delegate { _playing = false; _play.Content = "!"; _timer.Stop(); };
            root.Children.Add(_video);

            _chrome = new Grid();
            root.Children.Add(_chrome);

            _older = NavigationButton(Ui.PreviousGlyph, "Более старый файл");
            _older.HorizontalAlignment = HorizontalAlignment.Left;
            _older.Click += delegate { Navigate(1); };
            _chrome.Children.Add(_older);
            _newer = NavigationButton(Ui.NextGlyph, "Более новый файл");
            _newer.HorizontalAlignment = HorizontalAlignment.Right;
            _newer.Click += delegate { Navigate(-1); };
            _chrome.Children.Add(_newer);

            Grid islandLayout = new Grid();
            islandLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(52) });
            islandLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(34) });
            Grid primary = new Grid { Margin = new Thickness(10, 4, 10, 0) };
            primary.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            primary.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            primary.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel volumeGroup = new StackPanel
            {
                Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            _volumeButton = IslandButton(Ui.VolumeGlyph, "Включить или выключить звук");
            _volumeButton.Click += delegate
            {
                _volume.Value = _volume.Value > 0 ? 0 : 0.8;
            };
            volumeGroup.Children.Add(_volumeButton);
            _volume = new Slider
            {
                Minimum = 0, Maximum = 1, Value = 0.8, Width = 94, Height = 24,
                Margin = new Thickness(3, 0, 0, 0), IsMoveToPointEnabled = true,
                VerticalAlignment = VerticalAlignment.Center
            };
            _volume.ValueChanged += delegate
            {
                _video.Volume = _volume.Value;
                _volumeButton.Content = _volume.Value <= 0.001 ? Ui.MuteGlyph : Ui.VolumeGlyph;
            };
            volumeGroup.Children.Add(_volume);
            Grid.SetColumn(volumeGroup, 0); primary.Children.Add(volumeGroup);

            _play = IslandButton(Ui.PlayGlyph, "Пауза / воспроизведение");
            _play.Width = 50; _play.Height = 46; _play.FontSize = 22;
            _play.HorizontalAlignment = HorizontalAlignment.Center;
            _play.Click += delegate { ToggleVideo(); };
            Grid.SetColumn(_play, 1); primary.Children.Add(_play);

            StackPanel actions = new StackPanel
            {
                Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            _fullscreenButton = IslandButton(Ui.FullscreenGlyph, "Полноэкранный режим");
            _fullscreenButton.Click += delegate { ToggleFullscreen(); };
            actions.Children.Add(_fullscreenButton);
            _compactButton = IslandButton(Ui.PictureInPictureGlyph, "Компактный режим");
            _compactButton.Click += delegate { ToggleCompactMode(); };
            actions.Children.Add(_compactButton);
            _settingsButton = IslandButton(Ui.SettingsGlyph, "Скорость воспроизведения");
            _settingsButton.ContextMenu = BuildVideoSettingsMenu();
            _settingsButton.ContextMenu.PlacementTarget = _settingsButton;
            _settingsButton.Click += delegate { if (_settingsButton.ContextMenu != null) _settingsButton.ContextMenu.IsOpen = true; };
            actions.Children.Add(_settingsButton);
            _quality = Ui.TextBlock("SD", 10, Brushes.White);
            _quality.FontWeight = FontWeights.Bold;
            _quality.HorizontalAlignment = HorizontalAlignment.Center;
            _quality.VerticalAlignment = VerticalAlignment.Center;
            _quality.Margin = new Thickness(4, 0, 2, 0);
            actions.Children.Add(_quality);
            Grid.SetColumn(actions, 2); primary.Children.Add(actions);
            Grid.SetRow(primary, 0); islandLayout.Children.Add(primary);

            Grid progress = new Grid { Margin = new Thickness(15, 0, 15, 7) };
            progress.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
            progress.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            progress.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(52) });
            _elapsed = Ui.TextBlock("00:00", 11, Brushes.White);
            _elapsed.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(_elapsed, 0); progress.Children.Add(_elapsed);
            _timeline = new Slider
            {
                Minimum = 0, Maximum = 1, Value = 0, Height = 24,
                Margin = new Thickness(7, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Stretch, IsMoveToPointEnabled = true
            };
            Ui.BindPointerScrub(_timeline, delegate { _dragging = true; }, delegate
            {
                if (!_dragging) return;
                SeekTimeline(); _dragging = false;
            });
            Grid.SetColumn(_timeline, 1); progress.Children.Add(_timeline);
            _remaining = Ui.TextBlock("−00:00", 11, Brushes.White);
            _remaining.HorizontalAlignment = HorizontalAlignment.Right;
            _remaining.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(_remaining, 2); progress.Children.Add(_remaining);
            Grid.SetRow(progress, 1); islandLayout.Children.Add(progress);

            _videoIsland = new Border
            {
                MaxWidth = 610, Height = 92, CornerRadius = new CornerRadius(16),
                Background = Ui.Brush("#E9080A0D"), BorderBrush = Ui.Brush("#402D333A"),
                BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(12, 0, 12, 18),
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    BlurRadius = 18, ShadowDepth = 2, Opacity = 0.48, Color = Colors.Black
                },
                Child = islandLayout
            };
            _chrome.Children.Add(_videoIsland);

            _counter = Ui.TextBlock("", 14, Brushes.White);
            _counter.FontWeight = FontWeights.SemiBold;
            _counter.HorizontalAlignment = HorizontalAlignment.Left;
            _counter.Margin = new Thickness(24, 20, 80, 0);
            _counter.VerticalAlignment = VerticalAlignment.Top;
            var captionShade = new Border { Height = 86, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false,
                Background = new LinearGradientBrush(Color.FromArgb(145, 7, 13, 18), Colors.Transparent, 90) };
            _chrome.Children.Add(captionShade);
            _chrome.Children.Add(_counter);

            _details = Ui.TextBlock("", 12, Brushes.White);
            _details.HorizontalAlignment = HorizontalAlignment.Left;
            _details.Margin = new Thickness(24, 38, 80, 0);
            _details.VerticalAlignment = VerticalAlignment.Top;
            _details.MaxWidth = 560; _details.TextTrimming = TextTrimming.CharacterEllipsis;
            _chrome.Children.Add(_details);

            Button close = Ui.IconButton(Ui.CloseGlyph, "Закрыть");
            close.Foreground = Brushes.White;
            close.FontSize = 22; close.Width = 48; close.Height = 48;
            close.HorizontalAlignment = HorizontalAlignment.Right; close.VerticalAlignment = VerticalAlignment.Top;
            close.Margin = new Thickness(12); close.Background = Ui.Brush("#AA17212B");
            close.Click += delegate { Close(); };
            _chrome.Children.Add(close);

            _contextMenu = new ContextMenu { Background = Ui.Surface2, Foreground = Ui.Text };
            _copyMenu = new MenuItem { Header = "Копировать" };
            _copyMenu.Click += delegate { CopyCurrent(); };
            _contextMenu.Items.Add(_copyMenu);
            _saveMenu = new MenuItem { Header = "Сохранить в TeleArchive Downloads" };
            _saveMenu.Click += delegate { if (_saveMedia != null && Current != null) _saveMedia(Current); };
            _contextMenu.Items.Add(_saveMenu);
            _jumpMenu = new MenuItem { Header = "Перейти к сообщению" };
            _jumpMenu.Click += delegate { JumpToCurrent(); };
            _contextMenu.Items.Add(_jumpMenu);
            _contextMenu.Opened += delegate { _chromeTimer.Stop(); ShowChrome(); };
            _contextMenu.Closed += delegate { ScheduleChromeHide(); };
            root.ContextMenu = _contextMenu;
            root.MouseMove += delegate { ShowChrome(); };

            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _timer.Tick += delegate { UpdateTimeline(); };
            _chromeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            _chromeTimer.Tick += delegate { _chromeTimer.Stop(); HideChrome(); };
            Content = root;
            Loaded += delegate
            {
                MatchOwnerWindow();
                CaptureOwnerBackdrop();
                ShowCurrent(startPosition, startPlaying || !IsVideo(Current));
                if (startFullscreen) ToggleFullscreen();
                ShowChrome();
            };
            Closed += delegate { _chromeTimer.Stop(); FinishPlayback(); };
            Activated += delegate { if (_fullscreen) Topmost = true; };
            Deactivated += delegate { if (_fullscreen) Topmost = false; };
            PreviewKeyDown += ViewerKeyDown;
        }

        private void MatchOwnerWindow()
        {
            Window owner = Owner;
            if (owner == null) return;
            WindowStartupLocation = WindowStartupLocation.Manual;
            if (owner.WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Maximized;
                return;
            }
            WindowState = WindowState.Normal;
            Left = owner.Left;
            Top = owner.Top;
            Width = Math.Max(MinWidth, owner.ActualWidth > 0 ? owner.ActualWidth : owner.Width);
            Height = Math.Max(MinHeight, owner.ActualHeight > 0 ? owner.ActualHeight : owner.Height);
        }

        private MediaItem Current { get { return _index >= 0 && _index < _items.Count ? _items[_index] : null; } }

        private static Button NavigationButton(string text, string tooltip)
        {
            Button button = Ui.IconButton("", tooltip);
            button.Content = Ui.MediaChevron(text == Ui.PreviousGlyph);
            button.Width = 44; button.Height = 60;
            button.VerticalAlignment = VerticalAlignment.Center;
            button.Margin = new Thickness(24);
            button.Background = Brushes.Transparent; button.BorderThickness = new Thickness(0);
            return button;
        }

        private static Button IslandButton(string text, string tooltip)
        {
            Button button = Ui.IconButton(text, tooltip);
            button.Width = 40; button.Height = 40; button.FontSize = 18;
            button.Margin = new Thickness(2); button.Foreground = Brushes.White;
            button.Background = Brushes.Transparent; button.BorderBrush = Brushes.Transparent;
            return button;
        }

        private ContextMenu BuildVideoSettingsMenu()
        {
            ContextMenu menu = new ContextMenu
            {
                Background = Ui.Brush("#F017212B"), Foreground = Brushes.White,
                Placement = PlacementMode.Top
            };
            double[] speeds = { 0.5, 1.0, 1.5, 2.0 };
            Style itemStyle = new Style(typeof(MenuItem));
            itemStyle.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.White));
            itemStyle.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
            Trigger highlighted = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
            highlighted.Setters.Add(new Setter(Control.BackgroundProperty, Ui.Brush("#FF253746")));
            highlighted.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.White));
            itemStyle.Triggers.Add(highlighted);
            foreach (double speed in speeds)
            {
                double captured = speed;
                MenuItem item = new MenuItem
                {
                    Header = speed.ToString("0.0", CultureInfo.GetCultureInfo("ru-RU")) + "×",
                    Foreground = Brushes.White, Background = Brushes.Transparent, Tag = speed, Style = itemStyle
                };
                item.Click += delegate { SetVideoRate(captured); };
                menu.Items.Add(item);
            }
            menu.Opened += delegate
            {
                if (_chromeTimer != null) _chromeTimer.Stop();
                ShowChrome();
                foreach (object value in menu.Items)
                {
                    MenuItem item = value as MenuItem;
                    if (item == null) continue;
                    double speed = Convert.ToDouble(item.Tag, CultureInfo.InvariantCulture);
                    item.IsChecked = Math.Abs(speed - _videoRate) < 0.01;
                }
            };
            menu.Closed += delegate { ScheduleChromeHide(); };
            return menu;
        }

        private void SetVideoRate(double speed)
        {
            _videoRate = Math.Max(0.5, Math.Min(2.0, speed));
            try { _video.SpeedRatio = _videoRate; } catch { }
            if (_settingsButton != null) _settingsButton.ToolTip = "Скорость: " + _videoRate.ToString("0.0", CultureInfo.GetCultureInfo("ru-RU")) + "×";
        }

        private void CaptureOwnerBackdrop()
        {
            Window owner = Owner;
            if (owner == null || _backdrop == null) return;
            try
            {
                int width = Math.Max(1, (int)Math.Ceiling(owner.ActualWidth));
                int height = Math.Max(1, (int)Math.Ceiling(owner.ActualHeight));
                RenderTargetBitmap bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(owner);
                bitmap.Freeze();
                _backdrop.Source = bitmap;
            }
            catch { _backdrop.Source = null; }
        }

        private static bool IsVideo(MediaItem item)
        {
            if (item == null) return false;
            string type = (item.MediaType ?? "").ToLowerInvariant();
            if (type == "video_file" || type == "video_message" || type == "animation") return true;
            string extension = Path.GetExtension(item.AbsoluteMediaPath ?? "").ToLowerInvariant();
            return extension == ".mp4" || extension == ".m4v" || extension == ".mov" || extension == ".wmv" || extension == ".avi" || extension == ".mkv" || extension == ".webm";
        }

        private static bool IsAnimation(MediaItem item)
        {
            return item != null && String.Equals(item.MediaType, "animation", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsControllableVideo(MediaItem item)
        {
            return IsVideo(item) && !IsAnimation(item);
        }

        private void ShowCurrent(TimeSpan position, bool play)
        {
            _imageVersion++;
            _imageZoomed = false;
            _imageScale.ScaleX = _imageScale.ScaleY = 1;
            _timer.Stop();
            try { _video.Stop(); _video.Source = null; } catch { }
            _playing = false;
            _play.Content = Ui.TransportIcon(Ui.PlayGlyph);
            _timeline.Value = 0;
            _elapsed.Text = "00:00";
            _remaining.Text = "−00:00";
            MediaItem item = Current;
            if (item == null) { Close(); return; }
            if (IsVideo(item))
            {
                bool animation = IsAnimation(item);
                _imageScroller.Visibility = Visibility.Collapsed;
                _video.Visibility = Visibility.Visible;
                _video.IsMuted = animation;
                _video.Volume = _volume.Value;
                _video.SpeedRatio = _videoRate;
                _videoIsland.Visibility = animation ? Visibility.Collapsed : Visibility.Visible;
                _video.Margin = _fullscreen ? new Thickness(0) : (_compact ? new Thickness(18, 14, 18, 112) :
                    (animation ? new Thickness(70, 20, 70, 70) : new Thickness(70, 20, 70, 122)));
                _pendingPosition = animation ? TimeSpan.Zero : position;
                _playWhenOpened = animation || play;
                if (!String.IsNullOrWhiteSpace(item.AbsoluteMediaPath) && File.Exists(item.AbsoluteMediaPath))
                    _video.Source = new Uri(item.AbsoluteMediaPath, UriKind.Absolute);
            }
            else
            {
                _video.Visibility = Visibility.Collapsed;
                _videoIsland.Visibility = Visibility.Collapsed;
                _imageScroller.Visibility = Visibility.Visible;
                _imageScroller.Margin = new Thickness(70, 22, 70, 70);
                LoadImage(item.AbsoluteMediaPath);
            }
            UpdateNavigation();
        }

        private async void LoadImage(string path)
        {
            int version = _imageVersion;
            _image.Source = null;
            BitmapImage bitmap = await Task.Run(delegate
            {
                try
                {
                    BitmapImage source = new BitmapImage();
                    source.BeginInit(); source.CacheOption = BitmapCacheOption.OnLoad;
                    source.UriSource = new Uri(path, UriKind.Absolute); source.EndInit(); source.Freeze();
                    return source;
                }
                catch { return null; }
            });
            if (version != _imageVersion || bitmap == null) return;
            _image.Width = bitmap.PixelWidth;
            _image.Height = bitmap.PixelHeight;
            _image.Source = bitmap;
            _imageScroller.UpdateLayout();
            FitImage(bitmap);
            _imageScroller.ScrollToHorizontalOffset(0);
            _imageScroller.ScrollToVerticalOffset(0);
        }

        private void FitImage(BitmapSource bitmap)
        {
            double width = Math.Max(1, (_imageScroller.ActualWidth > 0 ? _imageScroller.ActualWidth : ActualWidth - 140) - 24);
            double height = Math.Max(1, (_imageScroller.ActualHeight > 0 ? _imageScroller.ActualHeight : ActualHeight - 92) - 24);
            double fit = PlaybackGeometry.Fit(width, height, bitmap.PixelWidth, bitmap.PixelHeight);
            _imageScale.ScaleX = fit; _imageScale.ScaleY = fit;
        }

        private void VideoOpened(object sender, RoutedEventArgs eventArgs)
        {
            if (IsAnimation(Current))
            {
                try { _video.Position = TimeSpan.Zero; _video.Play(); } catch { }
                _playing = true;
                _playWhenOpened = false;
                _timer.Stop();
                return;
            }
            if (_video.NaturalDuration.HasTimeSpan) _timeline.Maximum = Math.Max(1, _video.NaturalDuration.TimeSpan.TotalSeconds);
            _quality.Text = _video.NaturalVideoWidth >= 1280 || _video.NaturalVideoHeight >= 720 ? "HD" : "SD";
            try { _video.SpeedRatio = _videoRate; } catch { }
            try { _video.Position = _pendingPosition; } catch { }
            if (_playWhenOpened)
            {
                _video.Play(); _playing = true; _play.Content = Ui.TransportIcon(Ui.PauseGlyph); _timer.Start();
            }
            _playWhenOpened = false;
            UpdateTimeline();
        }

        private void ToggleVideo()
        {
            if (!IsControllableVideo(Current) || _video.Source == null) return;
            if (_playing) { _video.Pause(); _playing = false; _play.Content = Ui.TransportIcon(Ui.PlayGlyph); _timer.Stop(); }
            else { _video.Play(); _playing = true; _play.Content = Ui.TransportIcon(Ui.PauseGlyph); _timer.Start(); }
        }

        private void SeekBy(double seconds)
        {
            if (!IsControllableVideo(Current) || _video.Source == null) return;
            double maximum = _video.NaturalDuration.HasTimeSpan ? _video.NaturalDuration.TimeSpan.TotalSeconds : Math.Max(_timeline.Maximum, 0);
            double target = Math.Max(0, Math.Min(maximum, _video.Position.TotalSeconds + seconds));
            try { _video.Position = TimeSpan.FromSeconds(target); UpdateTimeline(); } catch { }
        }

        private void SeekTimeline()
        {
            if (!IsControllableVideo(Current) || _video.Source == null) return;
            try { _video.Position = TimeSpan.FromSeconds(_timeline.Value); UpdateTimeline(); } catch { }
        }

        private void UpdateTimeline()
        {
            if (!IsControllableVideo(Current)) return;
            double position = Math.Max(0, Math.Min(_timeline.Maximum, _video.Position.TotalSeconds));
            if (!_dragging) _timeline.Value = position;
            _elapsed.Text = FormatMediaTime(position);
            _remaining.Text = "−" + FormatMediaTime(Math.Max(0, _timeline.Maximum - position));
        }

        private static string FormatMediaTime(double seconds)
        {
            TimeSpan value = TimeSpan.FromSeconds(Math.Max(0, seconds));
            return value.TotalHours >= 1
                ? ((int)value.TotalHours).ToString("00", CultureInfo.InvariantCulture) + ":" + value.Minutes.ToString("00", CultureInfo.InvariantCulture) + ":" + value.Seconds.ToString("00", CultureInfo.InvariantCulture)
                : value.Minutes.ToString("00", CultureInfo.InvariantCulture) + ":" + value.Seconds.ToString("00", CultureInfo.InvariantCulture);
        }

        private void Navigate(int direction)
        {
            int next = _index + direction;
            if (next < 0 || next >= _items.Count) return;
            _index = next;
            ShowCurrent(TimeSpan.Zero, IsVideo(Current));
        }

        private void UpdateNavigation()
        {
            bool hideNavigation = (_fullscreen && IsControllableVideo(Current)) || _compact;
            _older.Visibility = hideNavigation ? Visibility.Collapsed : Visibility.Visible;
            _newer.Visibility = hideNavigation ? Visibility.Collapsed : Visibility.Visible;
            _older.IsEnabled = _index < _items.Count - 1;
            _newer.IsEnabled = _index > 0;
            _counter.Text = _items.Count <= 1 ? "" : (_index + 1).ToString(CultureInfo.InvariantCulture) + " / " + _items.Count.ToString(CultureInfo.InvariantCulture);
            MediaItem current = Current;
            bool currentIsImage = current != null && !IsVideo(current);
            _copyMenu.Header = currentIsImage ? "Копировать изображение" : "Копировать файл";
            _copyMenu.IsEnabled = current != null && !String.IsNullOrWhiteSpace(current.AbsoluteMediaPath) && File.Exists(current.AbsoluteMediaPath);
            _jumpMenu.IsEnabled = current != null && current.Sequence >= 0 && _jumpToMessage != null;
            _saveMenu.IsEnabled = current != null && _saveMedia != null && !String.IsNullOrWhiteSpace(current.AbsoluteMediaPath) && File.Exists(current.AbsoluteMediaPath);
            string sender = current == null ? "" : (current.Outgoing ? "Вы" : current.FromName);
            string date = current == null || current.Date == DateTime.MinValue ? "" : current.Date.ToString("d MMMM yyyy, HH:mm", CultureInfo.GetCultureInfo("ru-RU"));
            _details.Text = String.IsNullOrWhiteSpace(sender) ? date : sender + (String.IsNullOrWhiteSpace(date) ? "" : " · " + date);
        }

        private void ToggleFullscreen()
        {
            if (!_fullscreen)
            {
                if (_compact) ToggleCompactMode();
                _restoreState = WindowState;
                _restoreTopmost = Topmost;
                _restoreBounds = new Rect(Left, Top, ActualWidth, ActualHeight);
                IntPtr handle = new WindowInteropHelper(this).Handle;
                MonitorInfo monitor = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
                bool foundMonitor = GetMonitorInfo(MonitorFromWindow(handle, 2), ref monitor);
                WindowState = WindowState.Normal;
                WindowStyle = WindowStyle.None;
                ResizeMode = ResizeMode.NoResize;
                _fullscreen = true;
                Topmost = true;
                _backdrop.Visibility = Visibility.Collapsed;
                _backdropShade.Visibility = Visibility.Collapsed;
                _viewerRoot.Background = Brushes.Black;
                _video.Margin = new Thickness(0);
                _counter.Visibility = Visibility.Collapsed;
                _details.Visibility = Visibility.Collapsed;
                if (foundMonitor)
                {
                    // rcMonitor, not rcWork: cover the taskbar too. Physical pixels
                    // are converted for WPF, then applied to the HWND exactly.
                    HwndSource source = HwndSource.FromHwnd(handle);
                    Matrix matrix = source.CompositionTarget.TransformFromDevice;
                    Point topLeft = matrix.Transform(new Point(monitor.Monitor.Left, monitor.Monitor.Top));
                    Vector size = matrix.Transform(new Vector(monitor.Monitor.Right - monitor.Monitor.Left, monitor.Monitor.Bottom - monitor.Monitor.Top));
                    Left = topLeft.X; Top = topLeft.Y; Width = size.X; Height = size.Y;
                    SetWindowPos(handle, new IntPtr(-1), monitor.Monitor.Left, monitor.Monitor.Top,
                        monitor.Monitor.Right - monitor.Monitor.Left, monitor.Monitor.Bottom - monitor.Monitor.Top, 0x0060);
                }
                else WindowState = WindowState.Maximized;
                _fullscreenButton.Content = Ui.ExitFullscreenGlyph;
                _fullscreenButton.ToolTip = "Выйти из полноэкранного режима";
            }
            else
            {
                WindowState = WindowState.Normal;
                WindowStyle = WindowStyle.None;
                ResizeMode = ResizeMode.NoResize;
                if (!_restoreBounds.IsEmpty)
                {
                    Left = _restoreBounds.Left; Top = _restoreBounds.Top;
                    Width = _restoreBounds.Width; Height = _restoreBounds.Height;
                }
                _fullscreen = false;
                Topmost = _restoreTopmost;
                WindowState = _restoreState;
                _backdrop.Visibility = Visibility.Visible;
                _backdropShade.Visibility = Visibility.Visible;
                _viewerRoot.Background = Ui.Brush("#FF0B1016");
                _video.Margin = new Thickness(70, 20, 70, 122);
                _counter.Visibility = Visibility.Visible;
                _details.Visibility = Visibility.Visible;
                _fullscreenButton.Content = Ui.FullscreenGlyph;
                _fullscreenButton.ToolTip = "Полноэкранный режим";
            }
            UpdateNavigation();
            BitmapSource bitmap = _image.Source as BitmapSource;
            if (bitmap != null) Dispatcher.BeginInvoke(new Action(delegate { FitImage(bitmap); }), DispatcherPriority.Loaded);
        }

        private void ToggleCompactMode()
        {
            if (!_compact)
            {
                if (_fullscreen) ToggleFullscreen();
                _compactRestoreBounds = new Rect(Left, Top, ActualWidth > 0 ? ActualWidth : Width, ActualHeight > 0 ? ActualHeight : Height);
                WindowState = WindowState.Normal;
                Width = 520; Height = 360;
                Rect area = SystemParameters.WorkArea;
                Left = Math.Max(area.Left, area.Right - Width - 18);
                Top = Math.Max(area.Top, area.Bottom - Height - 18);
                Topmost = true;
                _compact = true;
                _videoIsland.Width = 480;
                _video.Margin = new Thickness(18, 14, 18, 112);
                _compactButton.ToolTip = "Вернуться в окно чата";
            }
            else
            {
                Topmost = false;
                WindowState = WindowState.Normal;
                if (!_compactRestoreBounds.IsEmpty)
                {
                    Left = _compactRestoreBounds.Left; Top = _compactRestoreBounds.Top;
                    Width = _compactRestoreBounds.Width; Height = _compactRestoreBounds.Height;
                }
                _compact = false;
                _videoIsland.Width = 610;
                _video.Margin = new Thickness(70, 20, 70, 122);
                _compactButton.ToolTip = "Компактный режим";
            }
            UpdateNavigation();
        }

        private void ViewerKeyDown(object sender, KeyEventArgs eventArgs)
        {
            if (eventArgs.Key == Key.Escape)
            {
                if (_fullscreen) ToggleFullscreen(); else Close();
                eventArgs.Handled = true;
            }
            else if (eventArgs.Key == Key.Space && IsControllableVideo(Current))
            {
                ToggleVideo(); eventArgs.Handled = true;
            }
            else if (eventArgs.Key == Key.Left)
            {
                if (_fullscreen && IsControllableVideo(Current)) SeekBy(-5); else Navigate(1);
                eventArgs.Handled = true;
            }
            else if (eventArgs.Key == Key.Right)
            {
                if (_fullscreen && IsControllableVideo(Current)) SeekBy(5); else Navigate(-1);
                eventArgs.Handled = true;
            }
        }

        private void ImageMouseWheel(object sender, MouseWheelEventArgs eventArgs)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
            {
                _imageZoomed = true;
                double factor = eventArgs.Delta > 0 ? 1.08 : 1.0 / 1.08;
                double value = Math.Max(0.08, Math.Min(8, _imageScale.ScaleX * factor));
                _imageScale.ScaleX = value; _imageScale.ScaleY = value;
            }
            else
            {
                double movement = Ui.MediaWheelPixels(eventArgs.Delta);
                double maximum = Math.Max(0, _imageScroller.ExtentHeight - _imageScroller.ViewportHeight);
                _imageScroller.ScrollToVerticalOffset(Math.Max(0, Math.Min(maximum, _imageScroller.VerticalOffset - movement)));
            }
            eventArgs.Handled = true;
        }

        private void ShowChrome()
        {
            if (_chrome == null) return;
            _chrome.BeginAnimation(UIElement.OpacityProperty, null);
            _chrome.Opacity = 1;
            _chrome.IsHitTestVisible = true;
            Cursor = Cursors.Arrow;
            ScheduleChromeHide();
        }

        private void ScheduleChromeHide()
        {
            if (_chromeTimer == null || (_contextMenu != null && _contextMenu.IsOpen)) return;
            _chromeTimer.Stop();
            _chromeTimer.Start();
        }

        private void HideChrome()
        {
            if (_contextMenu != null && _contextMenu.IsOpen) return;
            _chrome.IsHitTestVisible = false;
            _chrome.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(0, TimeSpan.FromMilliseconds(180)) { FillBehavior = FillBehavior.HoldEnd });
            Cursor = Cursors.None;
        }

        private void CopyCurrent()
        {
            MediaItem item = Current;
            if (item == null || String.IsNullOrWhiteSpace(item.AbsoluteMediaPath) || !File.Exists(item.AbsoluteMediaPath)) return;
            try
            {
                if (!IsVideo(item))
                {
                    BitmapImage bitmap = new BitmapImage();
                    bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.UriSource = new Uri(item.AbsoluteMediaPath, UriKind.Absolute); bitmap.EndInit();
                    Clipboard.SetImage(bitmap);
                }
                else
                {
                    DataObject data = new DataObject();
                    data.SetData(DataFormats.FileDrop, new[] { item.AbsoluteMediaPath });
                    Clipboard.SetDataObject(data, true);
                }
            }
            catch { }
        }

        private void JumpToCurrent()
        {
            MediaItem item = Current;
            if (item == null || item.Sequence < 0 || _jumpToMessage == null) return;
            long sequence = item.Sequence;
            Close();
            Dispatcher.BeginInvoke(new Action(delegate { _jumpToMessage(sequence); }), DispatcherPriority.Background);
        }

        private void FinishPlayback()
        {
            _timer.Stop();
            TimeSpan position = _originPosition;
            bool continuePlaying = false;
            if (Current != null && String.Equals(Current.AbsoluteMediaPath, _originPath, StringComparison.OrdinalIgnoreCase) && IsVideo(Current))
            {
                try { position = _video.Position; continuePlaying = _playing; } catch { }
            }
            try { _video.Stop(); _video.Source = null; } catch { }
            if (_playbackReturned != null) _playbackReturned(position, continuePlaying);
        }
    }

    public sealed class ImageViewerWindow : Window
    {
        private readonly Image _image;
        private readonly ScrollViewer _scroller;
        private readonly ScaleTransform _scale;

        public ImageViewerWindow(string path)
        {
            Icon = ApplicationIcon.Image;
            Title = "Медиа — TeleArchive Native";
            WindowStyle = WindowStyle.None;
            WindowState = WindowState.Maximized;
            Background = Ui.Brush("#F2080C10");
            Topmost = false;
            Grid root = new Grid();
            _scale = new ScaleTransform(1, 1);
            _image = new Image { Stretch = Stretch.None, LayoutTransform = _scale };
            _scroller = new ScrollViewer
            {
                Content = _image, Margin = new Thickness(32), HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, PanningMode = PanningMode.Both,
                Background = System.Windows.Media.Brushes.Transparent
            };
            _scroller.PreviewMouseWheel += ViewerMouseWheel;
            root.Children.Add(_scroller);
            Button close = Ui.IconButton(Ui.CloseGlyph, "Закрыть"); close.FontSize = 24; close.Width = 52; close.Height = 52;
            close.HorizontalAlignment = HorizontalAlignment.Right; close.VerticalAlignment = VerticalAlignment.Top; close.Margin = new Thickness(16);
            close.Click += delegate { Close(); }; root.Children.Add(close);
            KeyDown += delegate(object sender, KeyEventArgs eventArgs) { if (eventArgs.Key == Key.Escape) Close(); };
            Content = root;
            Loaded += delegate { LoadImage(path); };
        }

        private async void LoadImage(string path)
        {
            BitmapImage bitmap = await Task.Run(delegate
            {
                try
                {
                    BitmapImage source = new BitmapImage();
                    source.BeginInit();
                    source.CacheOption = BitmapCacheOption.OnLoad;
                    source.UriSource = new Uri(path, UriKind.Absolute);
                    source.EndInit();
                    source.Freeze();
                    return source;
                }
                catch { return null; }
            });
            if (bitmap == null) return;
            _image.Source = bitmap;
            double widthScale = Math.Max(0.05, (ActualWidth - 90) / bitmap.PixelWidth);
            double heightScale = Math.Max(0.05, (ActualHeight - 90) / bitmap.PixelHeight);
            double fit = Math.Min(1.0, Math.Min(widthScale, heightScale));
            _scale.ScaleX = fit;
            _scale.ScaleY = fit;
        }

        private void ViewerMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
            {
                double factor = e.Delta > 0 ? 1.08 : 1.0 / 1.08;
                double value = Math.Max(0.08, Math.Min(8, _scale.ScaleX * factor));
                _scale.ScaleX = value;
                _scale.ScaleY = value;
            }
            else
            {
                double movement = Ui.MediaWheelPixels(e.Delta);
                double maximum = Math.Max(0, _scroller.ExtentHeight - _scroller.ViewportHeight);
                _scroller.ScrollToVerticalOffset(Math.Max(0, Math.Min(maximum, _scroller.VerticalOffset - movement)));
            }
            e.Handled = true;
        }
    }

    public sealed class VideoViewerWindow : Window
    {
        private readonly MediaElement _media;
        private readonly Button _toggle;
        private readonly string _path;
        private bool _playing;

        public VideoViewerWindow(string path)
        {
            Icon = ApplicationIcon.Image;
            _path = path;
            Title = "Видео — TeleArchive Native";
            WindowStyle = WindowStyle.None;
            WindowState = WindowState.Maximized;
            Background = System.Windows.Media.Brushes.Black;
            Grid root = new Grid();
            _media = new MediaElement
            {
                LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual,
                Stretch = Stretch.Uniform, ScrubbingEnabled = true, Source = new Uri(path, UriKind.Absolute)
            };
            _media.MediaOpened += delegate { _media.Play(); _playing = true; _toggle.Content = Ui.TransportIcon(Ui.PauseGlyph); };
            _media.MediaEnded += delegate { _media.Position = TimeSpan.Zero; _playing = false; _toggle.Content = Ui.TransportIcon(Ui.PlayGlyph); };
            _media.MediaFailed += delegate { OpenExternal(); };
            root.Children.Add(_media);

            _toggle = Ui.PlayerButton(Ui.PlayGlyph, "Пауза / воспроизведение");
            _toggle.Width = 58; _toggle.Height = 58; _toggle.FontSize = 22;
            _toggle.Background = Ui.Brush("#AA17212B");
            _toggle.HorizontalAlignment = HorizontalAlignment.Center;
            _toggle.VerticalAlignment = VerticalAlignment.Bottom;
            _toggle.Margin = new Thickness(0, 0, 0, 24);
            _toggle.Click += delegate { Toggle(); };
            root.Children.Add(_toggle);

            Button close = Ui.IconButton(Ui.CloseGlyph, "Закрыть");
            close.FontSize = 30; close.Width = 52; close.Height = 52;
            close.HorizontalAlignment = HorizontalAlignment.Right; close.VerticalAlignment = VerticalAlignment.Top; close.Margin = new Thickness(16);
            close.Background = Ui.Brush("#AA17212B");
            close.Click += delegate { Close(); };
            root.Children.Add(close);
            Content = root;
            Loaded += delegate { _media.Play(); };
            Closed += delegate { try { _media.Stop(); } catch { } };
            KeyDown += delegate(object sender, KeyEventArgs eventArgs)
            {
                if (eventArgs.Key == Key.Escape) Close();
                else if (eventArgs.Key == Key.Space) { Toggle(); eventArgs.Handled = true; }
            };
        }

        private void Toggle()
        {
            if (_playing) { _media.Pause(); _playing = false; _toggle.Content = Ui.TransportIcon(Ui.PlayGlyph); }
            else { _media.Play(); _playing = true; _toggle.Content = Ui.TransportIcon(Ui.PauseGlyph); }
        }

        private void OpenExternal()
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = _path, UseShellExecute = true });
                Close();
            }
            catch { _toggle.Content = "!"; }
        }
    }
}
