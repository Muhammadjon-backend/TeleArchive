using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace TeleArchiveNative
{
    public sealed class MainWindow : Window
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int valueSize);

        private readonly SettingsStore _store;
        private readonly AppSettings _settings;
        private readonly TelegramImporter _importer;
        private readonly ObservableCollection<MessageItem> _messages;
        private readonly ObservableCollection<SearchResultItem> _searchResults;
        private readonly ObservableCollection<MediaRow> _mediaRows;
        private readonly List<MediaItem> _mediaItems;
        private readonly List<SearchResultItem> _pinnedMessages;
        private readonly DispatcherTimer _searchTimer;
        private readonly DispatcherTimer _positionTimer;
        private readonly DispatcherTimer _scrollDateTimer;
        private readonly DispatcherTimer _mediaDateTimer;
        private readonly DispatcherTimer _playbackTimer;

        private Grid _root;
        private ColumnDefinition _sidebarColumn;
        private ColumnDefinition _mediaColumn;
        private Border _sidebarPanel;
        private ListBox _archiveList;
        private Button _chatsTabButton;
        private Button _savedMessagesTabButton;
        private Button _archiveAddButton;
        private TextBlock _welcomeTitle;
        private TextBlock _welcomeDescription;
        private Button _welcomeImportButton;
        private bool _savedMessagesTab;
        private bool _importingArchives;
        private ListBox _searchList;
        private ListBox _chatList;
        private ListBox _mediaList;
        private ScrollViewer _chatScroller;
        private ScrollViewer _mediaScroller;
        private ScrollViewer _searchScroller;
        private ScrollViewer _archiveScroller;
        private TextBox _searchBox;
        private Border _searchSummary;
        private TextBlock _searchTotal;
        private TextBlock _searchSenders;
        private TextBlock _headerName;
        private TextBlock _headerStatus;
        private StackPanel _headerMenuBrand;
        private Button _headerBackButton;
        private Border _welcome;
        private Border _loading;
        private TextBlock _loadingText;
        private ProgressBar _loadingProgress;
        private Border _mediaPanel;
        private Border _profilePanel;
        private StackPanel _profileCategories;
        private TextBlock _profileName;
        private TextBlock _profileStatus;
        private Button _profileButton;
        private Border _downloadToast;
        private TextBlock _downloadToastText;
        private DispatcherTimer _downloadToastTimer;
        private string _lastDownloadedFile;
        private TextBlock _mediaTitle;
        private Button _bottomButton;
        private Popup _datePopup;
        private Button _dateButton;
        private Border _calendarShell;
        private Grid _calendarDaysGrid;
        private TextBlock _calendarMonthTitle;
        private TextBlock _calendarStatus;
        private Button _calendarPreviousButton;
        private Button _calendarNextButton;
        private DateTime _calendarMonth;
        private DateTime _calendarFocusDate;
        private DateTime _calendarMinimumDate;
        private DateTime _calendarMaximumDate;
        private int _calendarGeneration;
        private ThemeSwitchControl _themeSwitch;
        private Button _renameButton;
        private Button _mediaButton;
        private Border _pinnedBar;
        private TextBlock _pinnedPreview;
        private TextBlock _pinnedCounter;
        private Button _pinnedListButton;
        private Border _scrollDatePill;
        private TextBlock _scrollDateText;
        private Border _mediaDatePill;
        private TextBlock _mediaDateText;
        private Border _playbackBar;
        private Button _playbackPrevious;
        private Button _playbackToggle;
        private Button _playbackNext;
        private TextBlock _playbackTitle;
        private TextBlock _playbackDetails;
        private TextBlock _playbackTime;
        private Slider _playbackSeek;
        private Slider _playbackVolume;
        private Button _playbackRateButton;
        private double _playbackRateValue = 1.0;
        private Button _mediaBackButton;
        private MediaElement _playbackMedia;
        private ModernAudioPlayer _modernPlayback;
        private PcmAudioPlayer _pcmPlayback;
        private RoundVideoSession _roundVideo;
        private RoundVideoControl _roundMiniVideo;
        private string _roundVideoPath;
        private int _playbackCompletedGeneration = -1;
        private int _playbackRequestGeneration;
        private Popup _playbackRatePopup;
        private Popup _playbackVolumePopup;
        private long _chatAnchorSequence = -1;
        private double _chatAnchorY;
        private bool _holdingChatAnchor;
        private bool _chatAnchorScheduled;
        private Border _roundMiniPlayer;
                private TranslateTransform _roundMiniTransform;
        private bool _roundMiniDragging;
        private bool _roundMiniMoved;
        private Point _roundMiniDragPoint;
        private Point _roundMiniPressPoint;

        private ArchiveRepository _repository;
        private ArchiveEntry _currentArchive;
        private int _archiveGeneration;
        private int _navigationGeneration;
        private int _searchGeneration;
        private bool _switchingArchive;
        private bool _loadingMessages;
        private bool _loadingSearch;
        private bool _searchExhausted;
        private long _searchBefore;
        private string _activeSearchQuery;
        private bool _loadingMedia;
        private bool _mediaReloadPending;
        private string _mediaFilter;
        private long _mediaBefore;
        private bool _mediaExhausted;
        private int _mediaColumns;
        private bool _searchMode;
        private ScaleTransform _interfaceScale;
        private readonly List<MediaItem> _playbackQueue = new List<MediaItem>();
        private MediaItem _playbackItem;
        private string _playbackSourcePath;
        private int _playbackIndex = -1;
        private int _playbackLoadGeneration;
        private bool _playbackOpened;
        private bool _playbackOpening;
        private bool _playbackPlaying;
        private bool _playbackModern;
        private bool _playbackSeeking;
        private bool _playbackTriedWpf;
        private bool _playbackTriedModern;
        private bool _playbackAdvancing;
        private readonly Dictionary<long, List<PlaybackActionRequest>> _playbackVisuals = new Dictionary<long, List<PlaybackActionRequest>>();
        private object _linkedVisualKey;
        private Action _linkedPauseVisual;
        private Action _linkedResumeVisual;
        private Action _linkedStopVisual;
        private Action<double> _linkedRateVisual;
        private Action<TimeSpan> _linkedSeekVisual;
        private Action<TimeSpan, bool> _linkedProgressVisual;
        private TimeSpan _playbackPendingSeek;
        private TimeSpan _playbackLastPosition;
        private bool _hasPlaybackPendingSeek;
        private bool _playbackPendingSeekResume;
        private int _playbackSeekGeneration;
        private bool _pinnedMode;
        private long _pinnedReturnSequence = -1;
        private readonly List<MessageItem> _messagesBeforePinned = new List<MessageItem>();
        private long _activePinnedSequence = -1;
        private readonly Dictionary<long, TimeSpan> _videoResumePositions = new Dictionary<long, TimeSpan>();

        private Border _wallpaper;
        private ContentControl _headerAvatar, _profileAvatar;
        private StackPanel _mediaTabs;
        private TextBlock _emptyMedia;
        private bool _sidebarRequested;

        public MainWindow() : this(new SettingsStore()) { }

        internal MainWindow(SettingsStore store)
        {
            Icon = ApplicationIcon.Image;
            _store = store;
            _settings = _store.Load();
            _savedMessagesTab = _settings.SavedMessagesTabActive;
            Ui.ApplyTheme(String.Equals(_settings.Theme, "Light", StringComparison.OrdinalIgnoreCase));
            ApplyControlPalette();
            if (_settings.InterfaceScale < 0.75 || _settings.InterfaceScale > 1.50) _settings.InterfaceScale = 1.0;
            _importer = new TelegramImporter();
            _messages = new ObservableCollection<MessageItem>();
            _searchResults = new ObservableCollection<SearchResultItem>();
            _mediaRows = new ObservableCollection<MediaRow>();
            _mediaItems = new List<MediaItem>();
            _pinnedMessages = new List<SearchResultItem>();
            _mediaColumns = Math.Max(2, Math.Min(8, _settings.MediaColumns));
            _settings.MediaColumns = _mediaColumns;
            _mediaFilter = "photo";
            _mediaBefore = -1;
            _searchBefore = -1;
            _activeSearchQuery = "";

            Title = "TeleArchive Native v" + Program.Version;
            Width = 1280;
            Height = 820;
            MinWidth = 800;
            MinHeight = 620;
            Background = Ui.Window;
            Foreground = Ui.Text;
            FontFamily = new FontFamily("Segoe UI");
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            BuildInterface();
            UpdateScaleTitle();
            _root.SizeChanged += delegate { LayoutColumns(); };

            _searchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
            _searchTimer.Tick += SearchTimerTick;
            _positionTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
            _positionTimer.Tick += delegate { _positionTimer.Stop(); CaptureVisiblePosition(); };
            _scrollDateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
            _scrollDateTimer.Tick += delegate { _scrollDateTimer.Stop(); if (_scrollDatePill != null) _scrollDatePill.Visibility = Visibility.Collapsed; };
            _mediaDateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(950) };
            _mediaDateTimer.Tick += delegate { _mediaDateTimer.Stop(); if (_mediaDatePill != null) _mediaDatePill.Visibility = Visibility.Collapsed; };
            _playbackTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
            _playbackTimer.Tick += delegate { UpdatePlaybackUi(); };

            Loaded += WindowLoaded;
            SourceInitialized += delegate { ApplyWindowChrome(); };
            Closing += delegate { CaptureVisiblePosition(); StopPlayback(true); SaveSettings(); };
            PreviewKeyDown += WindowPreviewKeyDown;
        }

        private void ApplyControlPalette()
        {
            Resources[SystemColors.WindowBrushKey] = Ui.Copy(Ui.Surface);
            Resources[SystemColors.ControlBrushKey] = Ui.Copy(Ui.Surface2);
            Resources[SystemColors.ControlLightBrushKey] = Ui.Copy(Ui.SurfaceHover);
            Resources[SystemColors.ControlDarkBrushKey] = Ui.Copy(Ui.Line);
            Resources[SystemColors.ControlTextBrushKey] = Ui.Copy(Ui.Text);
            Resources[SystemColors.HighlightBrushKey] = Ui.Copy(Ui.AccentStrong);
            Resources[SystemColors.HighlightTextBrushKey] = new SolidColorBrush(Colors.White);
        }

        private void ApplyWindowChrome()
        {
            try
            {
                IntPtr handle = new WindowInteropHelper(this).Handle;
                if (handle == IntPtr.Zero) return;
                int dark = Ui.IsLight ? 0 : 1;
                if (DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int)) != 0)
                    DwmSetWindowAttribute(handle, 19, ref dark, sizeof(int));
                int caption = ToColorRef(Ui.Surface.Color);
                int border = ToColorRef(Ui.Line.Color);
                int text = ToColorRef(Ui.Text.Color);
                DwmSetWindowAttribute(handle, 35, ref caption, sizeof(int));
                DwmSetWindowAttribute(handle, 34, ref border, sizeof(int));
                DwmSetWindowAttribute(handle, 36, ref text, sizeof(int));
            }
            catch { }
        }

        private static int ToColorRef(Color color)
        {
            return color.R | (color.G << 8) | (color.B << 16);
        }

        private void BuildInterface()
        {
            _root = new Grid();
            _sidebarColumn = new ColumnDefinition { Width = new GridLength(0) };
            _root.ColumnDefinitions.Add(_sidebarColumn);
            _root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _mediaColumn = new ColumnDefinition { Width = new GridLength(0) };
            _root.ColumnDefinitions.Add(_mediaColumn);
            _interfaceScale = new ScaleTransform(_settings.InterfaceScale, _settings.InterfaceScale);
            _root.LayoutTransform = _interfaceScale;
            _sidebarPanel = (Border)BuildSidebar();
            _sidebarPanel.Visibility = Visibility.Collapsed;
            _root.Children.Add(_sidebarPanel);

            FrameworkElement main = BuildChatPanel();
            Grid.SetColumn(main, 1);
            _root.Children.Add(main);

            _mediaPanel = BuildMediaPanel();
            Grid.SetColumn(_mediaPanel, 2);
            _root.Children.Add(_mediaPanel);

            _profilePanel = BuildProfilePanel();
            Grid.SetColumn(_profilePanel, 2);
            _root.Children.Add(_profilePanel);

            _downloadToast = BuildDownloadToast();
            Grid.SetColumnSpan(_downloadToast, 3);
            _root.Children.Add(_downloadToast);
            Panel.SetZIndex(_sidebarPanel, 1);
            Panel.SetZIndex(_mediaPanel, 2);
            Panel.SetZIndex(_profilePanel, 2);
            Panel.SetZIndex(_downloadToast, 3);
            Content = _root;
        }

        private FrameworkElement BuildSidebar()
        {
            Border sidebar = new Border { Background = Ui.Surface, BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 1, 0) };
            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(58) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(41) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(60) });

            Grid top = new Grid { Margin = new Thickness(6, 0, 12, 0) };
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
            top.ColumnDefinitions.Add(new ColumnDefinition());
            Button menu = Ui.IconButton(Ui.MenuGlyph, "Свернуть список чатов");
            menu.Click += delegate { ToggleArchiveMenu(); };
            top.Children.Add(menu);
            grid.Children.Add(top);

            Grid tabs = new Grid { Margin = new Thickness(10, 2, 10, 2) };
            tabs.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            tabs.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _chatsTabButton = Ui.SectionTab("Чаты");
            _chatsTabButton.Click += delegate { ShowArchiveGroup(false); };
            tabs.Children.Add(_chatsTabButton);
            _savedMessagesTabButton = Ui.SectionTab("Избранное");
            _savedMessagesTabButton.Click += delegate { ShowArchiveGroup(true); };
            Grid.SetColumn(_savedMessagesTabButton, 1); tabs.Children.Add(_savedMessagesTabButton);
            Grid.SetRow(tabs, 1); grid.Children.Add(tabs);

            Border searchBorder = new Border { Background = Ui.Surface2, CornerRadius = new CornerRadius(19), Margin = new Thickness(10, 6, 10, 6), Padding = new Thickness(13, 0, 10, 0) };
            Grid searchGrid = new Grid();
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            TextBlock searchIcon = new TextBlock { Text = Ui.SearchGlyph, FontFamily = Ui.IconFont, FontSize = 17, Foreground = Ui.Muted, VerticalAlignment = VerticalAlignment.Center };
            searchGrid.Children.Add(searchIcon);
            _searchBox = new TextBox
            {
                Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Ui.Text,
                CaretBrush = Ui.Text, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center,
                IsEnabled = false, ToolTip = "Поиск по сообщениям"
            };
            _searchBox.TextChanged += SearchTextChanged;
            Grid.SetColumn(_searchBox, 1); searchGrid.Children.Add(_searchBox);
            searchBorder.Child = searchGrid;
            TextBlock hint = Ui.TextBlock("Поиск по сообщениям", 13, Ui.Muted);
            hint.VerticalAlignment = VerticalAlignment.Center;
            hint.IsHitTestVisible = false;
            hint.TextWrapping = TextWrapping.NoWrap;
            Grid.SetColumn(hint, 1); searchGrid.Children.Add(hint);
            _searchBox.TextChanged += delegate { hint.Visibility = _searchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
            searchBorder.Height = 36;
            searchBorder.Margin = new Thickness(3, 0, 0, 0);
            Grid.SetColumn(searchBorder, 1); top.Children.Add(searchBorder);

            StackPanel counts = new StackPanel();
            _searchTotal = Ui.TextBlock("", 12, Ui.Muted);
            _searchSenders = Ui.TextBlock("", 11, Ui.Muted);
            _searchSenders.Margin = new Thickness(0, 3, 0, 0);
            counts.Children.Add(_searchTotal); counts.Children.Add(_searchSenders);
            _searchSummary = new Border { Padding = new Thickness(14, 6, 14, 8), Background = Ui.Surface2, Visibility = Visibility.Collapsed, Child = counts };
            Grid.SetRow(_searchSummary, 2); grid.Children.Add(_searchSummary);

            Grid lists = new Grid();
            _archiveList = CreateListBox(true);
            _archiveList.ItemTemplate = TemplateFor(typeof(ArchiveRowControl));
            _archiveList.AddHandler(ArchiveRowControl.RemoveRequestedEvent, new RoutedEventHandler(ArchiveRemoveRequested));
            _archiveList.PreviewMouseLeftButtonUp += ArchivePreviewMouseLeftButtonUp;
            _archiveList.PreviewMouseWheel += ControlledMouseWheel;
            _archiveList.PreviewKeyDown += async delegate(object sender, KeyEventArgs e) {
                if (e.Key != Key.Enter || _importingArchives) return;
                var selected = _archiveList.SelectedItem as ArchiveEntry;
                if (selected == null) return;
                e.Handled = true;
                if (selected == _currentArchive) ExitSearchMode();
                else await OpenArchiveAsync(_settings.Archives.IndexOf(selected));
            };
            lists.Children.Add(_archiveList);
            _searchList = CreateListBox(true);
            _searchList.ItemsSource = _searchResults;
            _searchList.ItemTemplate = TemplateFor(typeof(SearchResultControl));
            _searchList.Visibility = Visibility.Collapsed;
            _searchList.AddHandler(SearchResultControl.SearchJumpRequestedEvent, new EventHandler<PayloadRoutedEventArgs>(SearchJumpRequested));
            _searchList.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(SearchScrolled), true);
            _searchList.PreviewMouseLeftButtonUp += SearchPreviewMouseLeftButtonUp;
            _searchList.PreviewMouseWheel += ControlledMouseWheel;
            _searchList.PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
                var selected = _searchList.SelectedItem as SearchResultItem;
                if (e.Key == Key.Enter && selected != null) { e.Handled = true; JumpToSequence(selected.Sequence); }
            };
            lists.Children.Add(_searchList);
            Grid.SetRow(lists, 3); grid.Children.Add(lists);

            _archiveAddButton = new Button
            {
                Content = "＋  Добавить result.json", Margin = new Thickness(10, 8, 10, 10),
                Background = Ui.AccentStrong, Foreground = Brushes.White, BorderBrush = Brushes.Transparent,
                FontSize = 13, FontWeight = FontWeights.SemiBold, Cursor = Cursors.Hand
            };
            _archiveAddButton.Template = Ui.ActionTemplate;
            _archiveAddButton.Margin = new Thickness(14, 10, 14, 10);
            _archiveAddButton.Click += delegate { AddArchives(_savedMessagesTab); };
            Grid.SetRow(_archiveAddButton, 4); grid.Children.Add(_archiveAddButton);
            sidebar.Child = grid;
            return sidebar;
        }

        private FrameworkElement BuildChatPanel()
        {
            Grid panel = new Grid { Background = Ui.Window };
            panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(54) });
            panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            _playbackBar = BuildPlaybackBar();
            Grid.SetRow(_playbackBar, 0); panel.Children.Add(_playbackBar);
            FrameworkElement chatHeader = BuildHeader();
            Grid.SetRow(chatHeader, 1); panel.Children.Add(chatHeader);

            _pinnedBar = BuildPinnedBar();
            Grid.SetRow(_pinnedBar, 2);
            panel.Children.Add(_pinnedBar);

            Grid chatArea = new Grid { Background = Ui.Chat };
            _chatList = CreateListBox();
            _wallpaper = new Border { Background = Ui.ChatWallpaper(Ui.IsLight), IsHitTestVisible = false };
            chatArea.Children.Add(_wallpaper);
            _chatList.Background = Brushes.Transparent;
            _chatList.ItemsSource = _messages;
            _chatList.ItemTemplate = TemplateFor(typeof(MessageBubbleControl));
            _chatList.SetValue(VirtualizingPanel.IsVirtualizingProperty, true);
            _chatList.SetValue(VirtualizingPanel.VirtualizationModeProperty, VirtualizationMode.Recycling);
            _chatList.SetValue(VirtualizingPanel.ScrollUnitProperty, ScrollUnit.Pixel);
            FrameworkElementFactory stack = new FrameworkElementFactory(typeof(VirtualizingStackPanel));
            _chatList.ItemsPanel = new ItemsPanelTemplate(stack);
            _chatList.AddHandler(MessageBubbleControl.JumpRequestedEvent, new EventHandler<PayloadRoutedEventArgs>(MessageJumpRequested));
            _chatList.AddHandler(MessageBubbleControl.OpenRequestedEvent, new EventHandler<PayloadRoutedEventArgs>(OpenRequested));
            _chatList.AddHandler(MessageBubbleControl.PlaybackRequestedEvent, new EventHandler<PayloadRoutedEventArgs>(PlaybackRequested));
            _chatList.AddHandler(MessageBubbleControl.MediaSaveRequestedEvent, new EventHandler<PayloadRoutedEventArgs>(MediaSaveRequested));
            _chatList.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(ChatScrolled), true);
            _chatList.PreviewMouseLeftButtonUp += ChatPreviewMouseLeftButtonUp;
            _chatList.PreviewMouseWheel += ControlledMouseWheel;
            _chatList.LayoutUpdated += ChatLayoutUpdated;
            _chatList.PreviewMouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (FindVisualAncestor<ScrollBar>(e.OriginalSource as DependencyObject) != null) ReleaseChatAnchor();
            };
            _chatList.PreviewTouchDown += delegate { ReleaseChatAnchor(); };
            _chatList.Visibility = Visibility.Collapsed;
            chatArea.Children.Add(_chatList);

            _welcome = BuildWelcome();
            chatArea.Children.Add(_welcome);
            _loading = BuildLoading();
            _loading.Visibility = Visibility.Collapsed;
            chatArea.Children.Add(_loading);

            _bottomButton = Ui.IconButton(Ui.DownGlyph, "К последним сообщениям");
            _bottomButton.Width = 46; _bottomButton.Height = 46;
            _bottomButton.HorizontalAlignment = HorizontalAlignment.Right;
            _bottomButton.VerticalAlignment = VerticalAlignment.Bottom;
            _bottomButton.Margin = new Thickness(18);
            _bottomButton.Background = Ui.Surface;
            _bottomButton.Visibility = Visibility.Collapsed;
            _bottomButton.Click += delegate { LoadLatest(); };
            chatArea.Children.Add(_bottomButton);

            _scrollDatePill = new Border
            {
                Background = Ui.Service, CornerRadius = new CornerRadius(15),
                Padding = new Thickness(12, 5, 12, 5), Margin = new Thickness(0, 12, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top,
                Visibility = Visibility.Collapsed, IsHitTestVisible = true, Cursor = Cursors.Hand,
                ToolTip = "Открыть календарь"
            };
            _scrollDateText = Ui.TextBlock("", 11, Brushes.White);
            _scrollDatePill.Child = _scrollDateText;
            _scrollDatePill.MouseLeftButtonUp += delegate { OpenDatePopup(); };
            chatArea.Children.Add(_scrollDatePill);

            _roundMiniPlayer = BuildRoundMiniPlayer();
            chatArea.Children.Add(_roundMiniPlayer);
            chatArea.SizeChanged += delegate { ClampRoundMiniPlayer(); };

            Grid.SetRow(chatArea, 3); panel.Children.Add(chatArea);
            return panel;
        }

        private Border BuildRoundMiniPlayer()
        {
            const double size = 224;
            Border host = new Border
            {
                Width = size, Height = size, CornerRadius = new CornerRadius(size / 2),
                Background = Brushes.Black, BorderBrush = Ui.Accent, BorderThickness = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(14, 14, 14, 72), Visibility = Visibility.Collapsed,
                ClipToBounds = true, Cursor = Cursors.SizeAll,
                ToolTip = "Перетащите кружок или нажмите для паузы"
            };
            _roundMiniVideo = new RoundVideoControl("", size - 4);
            _roundMiniVideo.PlaybackChanged = delegate { TogglePlayback(); };
            _roundMiniVideo.SeekRequested = delegate(double fraction)
            {
                if (_pcmPlayback != null) SeekPlayback(PlaybackGeometry.AtFraction(_pcmPlayback.Duration, fraction), null);
            };
            host.Child = _roundMiniVideo;

            _roundMiniTransform = new TranslateTransform();
            host.RenderTransform = _roundMiniTransform;
            host.PreviewMouseLeftButtonDown += RoundMiniMouseDown;
            host.PreviewMouseMove += RoundMiniMouseMove;
            host.PreviewMouseLeftButtonUp += RoundMiniMouseUp;
            host.LostMouseCapture += delegate { _roundMiniDragging = false; };

            ContextMenu menu = new ContextMenu { Background = Ui.Surface2, Foreground = Ui.Text };
            MenuItem jump = new MenuItem { Header = "Перейти к сообщению" };
            jump.Click += delegate { JumpToPlaybackMessage(); };
            menu.Items.Add(jump);
            host.ContextMenu = menu;
            return host;
        }

        private void RoundMiniMouseDown(object sender, MouseButtonEventArgs eventArgs)
        {
            if (eventArgs.ChangedButton != MouseButton.Left || _roundMiniPlayer == null || _roundMiniTransform == null) return;
            if (_roundMiniVideo != null && _roundMiniVideo.PointerOnRing(eventArgs.GetPosition(_roundMiniVideo))) return;
            FrameworkElement parent = _roundMiniPlayer.Parent as FrameworkElement;
            if (parent == null) return;
            _roundMiniDragging = true;
            _roundMiniMoved = false;
            _roundMiniDragPoint = eventArgs.GetPosition(parent);
            _roundMiniPressPoint = _roundMiniDragPoint;
            _roundMiniPlayer.CaptureMouse();
            eventArgs.Handled = true;
        }

        private void RoundMiniMouseMove(object sender, MouseEventArgs eventArgs)
        {
            if (!_roundMiniDragging || _roundMiniPlayer == null || _roundMiniTransform == null) return;
            FrameworkElement parent = _roundMiniPlayer.Parent as FrameworkElement;
            if (parent == null) return;
            Point current = eventArgs.GetPosition(parent);
            double deltaX = current.X - _roundMiniDragPoint.X;
            double deltaY = current.Y - _roundMiniDragPoint.Y;
            if (Math.Abs(current.X - _roundMiniPressPoint.X) > 3 || Math.Abs(current.Y - _roundMiniPressPoint.Y) > 3) _roundMiniMoved = true;
            _roundMiniTransform.X += deltaX;
            _roundMiniTransform.Y += deltaY;
            ClampRoundMiniPlayer();
            _roundMiniDragPoint = current;
            eventArgs.Handled = true;
        }

        private void RoundMiniMouseUp(object sender, MouseButtonEventArgs eventArgs)
        {
            if (!_roundMiniDragging || eventArgs.ChangedButton != MouseButton.Left) return;
            bool wasClick = !_roundMiniMoved;
            _roundMiniDragging = false;
            if (_roundMiniPlayer != null) _roundMiniPlayer.ReleaseMouseCapture();
            if (wasClick) TogglePlayback();
            eventArgs.Handled = true;
        }

        private void ClampRoundMiniPlayer()
        {
            if (_roundMiniPlayer == null || _roundMiniTransform == null) return;
            FrameworkElement parent = _roundMiniPlayer.Parent as FrameworkElement;
            if (parent == null || parent.ActualWidth <= 0 || parent.ActualHeight <= 0) return;
            double width = _roundMiniPlayer.ActualWidth > 0 ? _roundMiniPlayer.ActualWidth : _roundMiniPlayer.Width;
            double height = _roundMiniPlayer.ActualHeight > 0 ? _roundMiniPlayer.ActualHeight : _roundMiniPlayer.Height;
            double baseLeft = parent.ActualWidth - width - _roundMiniPlayer.Margin.Right;
            double baseTop = parent.ActualHeight - height - _roundMiniPlayer.Margin.Bottom;
            double left = Math.Max(8, Math.Min(Math.Max(8, parent.ActualWidth - width - 8), baseLeft + _roundMiniTransform.X));
            double top = Math.Max(8, Math.Min(Math.Max(8, parent.ActualHeight - height - 8), baseTop + _roundMiniTransform.Y));
            _roundMiniTransform.X = left - baseLeft;
            _roundMiniTransform.Y = top - baseTop;
        }

        private Border BuildPlaybackBar()
        {
            Border bar = new Border { Height = 38, Background = Ui.Surface, Visibility = Visibility.Collapsed };
            Grid root = new Grid();
            Grid row = new Grid { Height = 34, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(10, 0, 10, 0) };
            foreach (double width in new[] { 28.0, 28, 28 }) row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            foreach (double width in new[] { 54.0, 34, 36, 30 }) row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width) });
            _playbackPrevious = Ui.TransportButton(Ui.PreviousGlyph, "Предыдущее голосовое, кружок или музыка");
            _playbackPrevious.Click += delegate { MovePlayback(-1); }; row.Children.Add(_playbackPrevious);
            _playbackToggle = Ui.TransportButton(Ui.PlayGlyph, "Пауза / продолжить");
            _playbackToggle.Click += delegate { TogglePlayback(); }; Grid.SetColumn(_playbackToggle, 1); row.Children.Add(_playbackToggle);
            _playbackNext = Ui.TransportButton(Ui.NextGlyph, "Следующее голосовое, кружок или музыка");
            _playbackNext.Click += delegate { MovePlayback(1); }; Grid.SetColumn(_playbackNext, 2); row.Children.Add(_playbackNext);
            StackPanel description = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 10, 0) };
            _playbackTitle = Ui.TextBlock("", 13, Ui.Text);
            _playbackTitle.TextWrapping = TextWrapping.NoWrap;
            _playbackDetails = Ui.TextBlock("", 13, Ui.Text); _playbackDetails.TextWrapping = TextWrapping.NoWrap;
            _playbackDetails.TextTrimming = TextTrimming.CharacterEllipsis; _playbackDetails.Margin = new Thickness(5, 0, 0, 0);
            description.ClipToBounds = true; _playbackTitle.MaxWidth = 180;
            description.SizeChanged += delegate { _playbackDetails.MaxWidth = Math.Max(1, description.ActualWidth - _playbackTitle.ActualWidth - 5); };
            description.Children.Add(_playbackTitle); description.Children.Add(_playbackDetails);
            Grid.SetColumn(description, 3); row.Children.Add(description);
            _playbackTime = Ui.TextBlock("00:00", 12, Ui.Muted);
            _playbackTime.VerticalAlignment = VerticalAlignment.Center; _playbackTime.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(_playbackTime, 4); row.Children.Add(_playbackTime);
            Button volume = Ui.TransportButton(Ui.VolumeGlyph, "Громкость");
            volume.Content = Ui.TransportIcon(Ui.VolumeGlyph);
            _playbackVolume = new Slider { Minimum = 0, Maximum = 1, Value = 1, Width = 130, Height = 26, IsMoveToPointEnabled = true };
            Ui.StyleSlimSlider(_playbackVolume);
            _playbackVolume.ValueChanged += delegate { ApplyPlaybackVolume(); };
            _playbackVolumePopup = new Popup { PlacementTarget = volume, Placement = PlacementMode.Bottom, StaysOpen = false, AllowsTransparency = true };
            _playbackVolumePopup.Child = new Border { Background = Ui.Surface2, Padding = new Thickness(12, 6, 12, 6), CornerRadius = new CornerRadius(6), Child = _playbackVolume };
            volume.Click += delegate { _playbackVolumePopup.IsOpen = !_playbackVolumePopup.IsOpen; };
            Grid.SetColumn(volume, 5); row.Children.Add(volume);
            _playbackRateButton = Ui.TransportButton("1×", "Скорость воспроизведения");
            _playbackRateButton.FontFamily = new FontFamily("Segoe UI"); _playbackRateButton.FontSize = 13;
            _playbackRateButton.Click += delegate { OpenPlaybackRateMenu(); };
            Grid.SetColumn(_playbackRateButton, 6); row.Children.Add(_playbackRateButton);
            Button close = Ui.TransportButton(Ui.CloseGlyph, "Закрыть проигрыватель"); close.Foreground = Ui.Muted;
            close.Click += delegate { StopPlayback(true); }; Grid.SetColumn(close, 7); row.Children.Add(close);
            root.Children.Add(row);
            _playbackSeek = new TimelineSlider { Minimum = 0, Maximum = 1, Value = 0, Height = 10,
                SmallChange = 0.001, LargeChange = 5, VerticalAlignment = VerticalAlignment.Bottom, ToolTip = "Перемотка" };
            Ui.BindPointerScrub(_playbackSeek, delegate { _playbackSeeking = true; }, CommitPlaybackSeek, 0);
            _playbackSeek.ValueChanged += delegate
            {
                if (_playbackSeeking) _playbackTime.Text = FormatPlaybackTime(TimeSpan.FromSeconds(_playbackSeek.Value));
            };
            root.Children.Add(_playbackSeek); bar.Child = root;
            // Legacy decoder is never connected to the visual tree or the queue.
            _playbackMedia = new MediaElement { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual, IsMuted = true };
            ContextMenu menu = new ContextMenu { Background = Ui.Surface2, Foreground = Ui.Text };
            MenuItem jump = new MenuItem { Header = "Перейти к сообщению" }; jump.Click += delegate { JumpToPlaybackMessage(); };
            menu.Items.Add(jump); bar.ContextMenu = menu;
            return bar;
        }

        private FrameworkElement BuildHeader()
        {
            Border header = new Border { Background = Ui.Surface, BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 0, 1) };
            Grid grid = new Grid { Margin = new Thickness(10, 0, 8, 0) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _headerMenuBrand = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            Button menu = Ui.IconButton(Ui.MenuGlyph, "Открыть или закрыть меню чатов");
            menu.Click += delegate { ToggleArchiveMenu(); };
            _headerMenuBrand.Children.Add(menu);
            grid.Children.Add(_headerMenuBrand);

            _headerBackButton = Ui.IconButton(Ui.BackGlyph, "Назад в чат");
            _headerBackButton.HorizontalAlignment = HorizontalAlignment.Left;
            _headerBackButton.VerticalAlignment = VerticalAlignment.Center;
            _headerBackButton.Visibility = Visibility.Collapsed;
            _headerBackButton.Click += delegate { ExitPinnedMessages(); };
            grid.Children.Add(_headerBackButton);

            StackPanel identity = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(10, 0, 6, 0)
            };

            _headerName = Ui.TextBlock("Архив чатов", 16, Ui.Text);
            _headerName.FontWeight = FontWeights.SemiBold;
            _headerName.HorizontalAlignment = HorizontalAlignment.Left;
            _headerName.TextTrimming = TextTrimming.CharacterEllipsis;
            _headerName.TextWrapping = TextWrapping.NoWrap;
            identity.Children.Add(_headerName);
            _headerStatus = Ui.TextBlock("", 12, Ui.Muted);
            identity.Children.Add(_headerStatus);
            Grid contact = new Grid { Cursor = Cursors.Hand, Background = Brushes.Transparent };
            contact.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            contact.ColumnDefinitions.Add(new ColumnDefinition());
            _headerAvatar = new ContentControl { Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            contact.Children.Add(_headerAvatar);
            Grid.SetColumn(identity, 1); contact.Children.Add(identity);
            contact.MouseLeftButtonUp += delegate { if (!_pinnedMode) ToggleProfilePanel(); };
            Grid.SetColumn(contact, 1); grid.Children.Add(contact);

            StackPanel tools = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            _dateButton = Ui.IconButton(Ui.CalendarGlyph, "Перейти к дате");
            _dateButton.IsEnabled = false;
            _dateButton.Click += delegate { OpenDatePopup(); };
            tools.Children.Add(_dateButton);
            Button search = Ui.IconButton(Ui.SearchGlyph, "Поиск по сообщениям"); search.Click += delegate { EnterSearchMode(); }; tools.Children.Add(search);
            _profileButton = Ui.IconButton("", "Данные чата");
            _profileButton.Content = Ui.SidePanelIcon();
            _profileButton.IsEnabled = false; _profileButton.Foreground = Ui.Accent;
            _profileButton.Click += delegate { ToggleProfilePanel(); };
            tools.Children.Add(_profileButton);
            Grid.SetColumn(tools, 2); grid.Children.Add(tools);
            header.Child = grid;
            BuildDatePopup();
            return header;
        }

        private void BuildDatePopup()
        {
            Grid layout = new Grid { Width = 360, Height = 382 };
            System.Windows.Documents.TextElement.SetFontFamily(layout, new FontFamily("Segoe UI"));
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(46) });
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(26) });
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(44) });

            Grid header = new Grid { Margin = new Thickness(16, 6, 10, 0) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
            _calendarMonthTitle = Ui.TextBlock("", 17, Ui.Text);
            _calendarMonthTitle.FontWeight = FontWeights.Bold;
            _calendarMonthTitle.VerticalAlignment = VerticalAlignment.Center;
            header.Children.Add(_calendarMonthTitle);
            _calendarPreviousButton = Ui.IconButton(Ui.UpGlyph, "Предыдущий месяц");
            _calendarPreviousButton.Width = 42; _calendarPreviousButton.Height = 42;
            _calendarPreviousButton.FontSize = 22;
            _calendarPreviousButton.Click += delegate { ChangeCalendarMonth(-1); };
            Grid.SetColumn(_calendarPreviousButton, 1); header.Children.Add(_calendarPreviousButton);
            _calendarNextButton = Ui.IconButton(Ui.DownGlyph, "Следующий месяц");
            _calendarNextButton.Width = 42; _calendarNextButton.Height = 42;
            _calendarNextButton.FontSize = 22;
            _calendarNextButton.Click += delegate { ChangeCalendarMonth(1); };
            Grid.SetColumn(_calendarNextButton, 2); header.Children.Add(_calendarNextButton);
            Grid.SetRow(header, 0); layout.Children.Add(header);

            Grid weekdays = new Grid { Margin = new Thickness(12, 0, 12, 0) };
            for (int column = 0; column < 7; column++) weekdays.ColumnDefinitions.Add(new ColumnDefinition());
            string[] names = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" };
            for (int column = 0; column < names.Length; column++)
            {
                TextBlock dayName = Ui.TextBlock(names[column], 12, Ui.Muted);
                dayName.HorizontalAlignment = HorizontalAlignment.Center;
                dayName.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(dayName, column); weekdays.Children.Add(dayName);
            }
            Grid.SetRow(weekdays, 1); layout.Children.Add(weekdays);

            _calendarDaysGrid = new Grid { Margin = new Thickness(12, 0, 12, 2) };
            for (int column = 0; column < 7; column++) _calendarDaysGrid.ColumnDefinitions.Add(new ColumnDefinition());
            for (int row = 0; row < 6; row++) _calendarDaysGrid.RowDefinitions.Add(new RowDefinition());
            Grid.SetRow(_calendarDaysGrid, 2); layout.Children.Add(_calendarDaysGrid);

            Grid footer = new Grid { Margin = new Thickness(14, 2, 14, 7) };
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _calendarStatus = Ui.TextBlock("", 10, Ui.Muted);
            _calendarStatus.VerticalAlignment = VerticalAlignment.Center;
            footer.Children.Add(_calendarStatus);
            Button close = new Button
            {
                Content = "Close", Foreground = Ui.Accent, Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent, FontSize = 14, FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(16, 8, 16, 8), Cursor = Cursors.Hand,
                FontFamily = new FontFamily("Segoe UI"), Template = Ui.FlatButtonTemplate()
            };
            close.Click += delegate { if (_datePopup != null) _datePopup.IsOpen = false; };
            Grid.SetColumn(close, 1); footer.Children.Add(close);
            Grid.SetRow(footer, 3); layout.Children.Add(footer);

            _calendarShell = new Border
            {
                Background = Ui.Surface,
                BorderBrush = Ui.Line,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    BlurRadius = 24,
                    ShadowDepth = 4,
                    Opacity = 0.42,
                    Color = Colors.Black
                },
                Child = layout
            };
            _datePopup = new Popup
            {
                PlacementTarget = this,
                Placement = PlacementMode.Center,
                StaysOpen = false,
                AllowsTransparency = true,
                Child = _calendarShell
            };
        }

        private Border BuildPinnedBar()
        {
            Border bar = new Border
            {
                Height = 49, Background = Ui.Surface, BorderBrush = Ui.Line,
                BorderThickness = new Thickness(0, 0, 0, 1), Cursor = Cursors.Hand,
                Visibility = Visibility.Collapsed
            };
            Grid grid = new Grid { Margin = new Thickness(14, 5, 12, 5) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Border accent = new Border { Background = Ui.AccentStrong, CornerRadius = new CornerRadius(2), Margin = new Thickness(0, 1, 0, 1) };
            grid.Children.Add(accent);
            StackPanel copy = new StackPanel { Margin = new Thickness(10, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
            TextBlock title = Ui.TextBlock("Закреплённое сообщение", 12, Ui.Accent); title.FontWeight = FontWeights.SemiBold;
            copy.Children.Add(title);
            _pinnedPreview = Ui.TextBlock("", 13, Ui.Text); _pinnedPreview.TextTrimming = TextTrimming.CharacterEllipsis; _pinnedPreview.TextWrapping = TextWrapping.NoWrap;
            copy.Children.Add(_pinnedPreview);
            Grid.SetColumn(copy, 1); grid.Children.Add(copy);
            StackPanel actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _pinnedCounter = Ui.TextBlock("", 11, Ui.Muted); _pinnedCounter.VerticalAlignment = VerticalAlignment.Center;
            _pinnedCounter.Margin = new Thickness(0, 0, 5, 0);
            actions.Children.Add(_pinnedCounter);
            _pinnedListButton = Ui.IconButton(Ui.ListGlyph, "Все закреплённые сообщения");
            _pinnedListButton.Width = 54; _pinnedListButton.Height = 38; _pinnedListButton.FontSize = 15;
            _pinnedListButton.Click += delegate(object sender, RoutedEventArgs eventArgs) { eventArgs.Handled = true; OpenPinnedMessages(); };
            actions.Children.Add(_pinnedListButton);
            Grid.SetColumn(actions, 2); grid.Children.Add(actions);
            bar.Child = grid;
            bar.MouseLeftButtonUp += delegate
            {
                if (_activePinnedSequence >= 0) JumpToSequence(_activePinnedSequence);
            };
            return bar;
        }

        private Border BuildWelcome()
        {
            Border border = new Border { Background = Brushes.Transparent, Padding = new Thickness(22) };
            StackPanel stack = new StackPanel { MaxWidth = 380, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            Image logo = new Image { Source = ApplicationIcon.Image, Width = 68, Height = 68, Stretch = Stretch.Uniform };
            stack.Children.Add(logo);
            _welcomeTitle = Ui.TextBlock("Откройте экспорт Telegram", 24, Ui.Text); _welcomeTitle.FontWeight = FontWeights.SemiBold; _welcomeTitle.HorizontalAlignment = HorizontalAlignment.Center; _welcomeTitle.Margin = new Thickness(0, 22, 0, 8); stack.Children.Add(_welcomeTitle);
            _welcomeDescription = Ui.TextBlock("", 14, Ui.Muted); _welcomeDescription.TextAlignment = TextAlignment.Center; _welcomeDescription.TextWrapping = TextWrapping.Wrap; stack.Children.Add(_welcomeDescription);
            _welcomeImportButton = new Button { Content = "Выбрать result.json", Padding = new Thickness(24, 0, 24, 0), HorizontalAlignment = HorizontalAlignment.Center, Template = Ui.ActionTemplate, Height = 40, Margin = new Thickness(0, 22, 0, 0), Background = Ui.AccentStrong, Foreground = Brushes.White, BorderBrush = Brushes.Transparent, Cursor = Cursors.Hand, FontWeight = FontWeights.SemiBold };
            _welcomeImportButton.Click += delegate { AddArchives(_savedMessagesTab); }; stack.Children.Add(_welcomeImportButton);
            UpdateArchiveGroupChrome();
            border.Child = new Border { Child = stack, CornerRadius = new CornerRadius(18), Padding = new Thickness(28),
                Background = Ui.Surface, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            return border;
        }

        private Border BuildLoading()
        {
            Border border = new Border { Background = Ui.Chat };
            StackPanel stack = new StackPanel { MaxWidth = 360, Margin = new Thickness(18), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            TextBlock title = Ui.TextBlock("Подготавливаем архив", 22, Ui.Text); title.FontWeight = FontWeights.SemiBold; title.HorizontalAlignment = HorizontalAlignment.Center;
            stack.Children.Add(title);
            _loadingText = Ui.TextBlock("Читаем result.json…", 13, Ui.Muted); _loadingText.HorizontalAlignment = HorizontalAlignment.Center; _loadingText.Margin = new Thickness(0, 10, 0, 14); stack.Children.Add(_loadingText);
            _loadingProgress = new ProgressBar { Minimum = 0, Maximum = 100, Height = 7, Foreground = Ui.AccentStrong, Background = Ui.Surface2, BorderThickness = new Thickness(0) };
            stack.Children.Add(_loadingProgress);
            border.Child = stack;
            return border;
        }

        private Border BuildProfilePanel()
        {
            Border panel = new Border
            {
                Background = Ui.Surface, BorderBrush = Ui.Line, BorderThickness = new Thickness(1, 0, 0, 0),
                Visibility = Visibility.Collapsed
            };
            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(58) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid header = new Grid { Margin = new Thickness(14, 0, 8, 0) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
            TextBlock title = Ui.TextBlock("Информация о чате", 16, Ui.Text); title.FontWeight = FontWeights.SemiBold; title.VerticalAlignment = VerticalAlignment.Center;
            header.Children.Add(title);
            Button close = Ui.IconButton(Ui.CloseGlyph, "Закрыть"); close.Click += delegate { CloseProfilePanel(); };
            Grid.SetColumn(close, 1); header.Children.Add(close); grid.Children.Add(header);

            StackPanel identity = new StackPanel { Margin = new Thickness(18, 14, 18, 14), HorizontalAlignment = HorizontalAlignment.Center };
            _profileAvatar = new ContentControl { HorizontalAlignment = HorizontalAlignment.Center };
            identity.Children.Add(_profileAvatar);
            _profileName = Ui.TextBlock("TeleArchive", 18, Ui.Text); _profileName.FontWeight = FontWeights.SemiBold; _profileName.HorizontalAlignment = HorizontalAlignment.Center; _profileName.Margin = new Thickness(0, 9, 0, 2);
            identity.Children.Add(_profileName);
            _profileStatus = Ui.TextBlock("Локальный архив", 11, Ui.Muted); _profileStatus.HorizontalAlignment = HorizontalAlignment.Center;
            identity.Children.Add(_profileStatus);
            Grid.SetRow(identity, 1); grid.Children.Add(identity);

            StackPanel offline = new StackPanel { Margin = new Thickness(12, 0, 12, 10) };
            Grid actions = new Grid();
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _renameButton = new Button { Height = 36, Margin = new Thickness(2), Background = Ui.Surface2, Foreground = Ui.Text, BorderBrush = Ui.Line, IsEnabled = false, Cursor = Cursors.Hand };
            StackPanel renameContent = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            renameContent.Children.Add(new TextBlock { Text = Ui.EditGlyph, FontFamily = Ui.IconFont, FontSize = 15, Foreground = Ui.Accent, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center });
            renameContent.Children.Add(Ui.TextBlock("Переименовать", 12, Ui.Text));
            _renameButton.Template = Ui.ActionTemplate;
            _renameButton.Content = renameContent;
            _renameButton.Click += RenameArchive; actions.Children.Add(_renameButton);
            _mediaButton = new Button { Height = 36, Margin = new Thickness(2), Background = Ui.Surface2, Foreground = Ui.Text, BorderBrush = Ui.Line, IsEnabled = false, Cursor = Cursors.Hand };
            StackPanel mediaContent = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            FrameworkElement mediaIcon = Ui.AssetIcon("media_photo@2x.png", 17); mediaIcon.Margin = new Thickness(0, 0, 8, 0); mediaIcon.VerticalAlignment = VerticalAlignment.Center;
            mediaContent.Children.Add(mediaIcon);
            mediaContent.Children.Add(Ui.TextBlock("Все медиа", 12, Ui.Text));
            _mediaButton.Template = Ui.ActionTemplate;
            _mediaButton.Content = mediaContent;
            _mediaButton.Click += delegate { OpenMedia("photo"); }; Grid.SetColumn(_mediaButton, 1); actions.Children.Add(_mediaButton);
            offline.Children.Add(actions);

            Grid dateTheme = new Grid { Margin = new Thickness(2, 7, 2, 0) };
            dateTheme.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dateTheme.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBlock themeLabel = Ui.TextBlock("Оформление", 12, Ui.Muted);
            themeLabel.VerticalAlignment = VerticalAlignment.Center;
            dateTheme.Children.Add(themeLabel);
            StackPanel theme = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 2, 0) };
            theme.Children.Add(new TextBlock { Text = "☾", FontFamily = new FontFamily("Segoe UI Symbol"), FontSize = 16, Foreground = Ui.Muted, Margin = new Thickness(0, 0, 13, 0), VerticalAlignment = VerticalAlignment.Center });
            _themeSwitch = new ThemeSwitchControl(Ui.IsLight); _themeSwitch.ThemeChanged += ThemeChanged; theme.Children.Add(_themeSwitch);
            theme.Children.Add(new TextBlock { Text = "☀", FontFamily = new FontFamily("Segoe UI Symbol"), FontSize = 15, Foreground = Ui.Muted, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
            Grid.SetColumn(theme, 1); dateTheme.Children.Add(theme); offline.Children.Add(dateTheme);
            Grid.SetRow(offline, 2); grid.Children.Add(offline);

            ScrollViewer scroller = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            StyleListScrollBars(scroller);
            _profileCategories = new StackPanel { Margin = new Thickness(8, 4, 8, 14) };
            scroller.Content = _profileCategories; Grid.SetRow(scroller, 3); grid.Children.Add(scroller);
            panel.Child = grid;
            return panel;
        }

        private Border BuildDownloadToast()
        {
            Border toast = new Border
            {
                Background = Ui.Brush("#F22B3E4D"), BorderBrush = Ui.Accent, BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(0, 0, 18, 18),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
                Visibility = Visibility.Collapsed, Cursor = Cursors.Hand, MaxWidth = 430
            };
            _downloadToastText = Ui.TextBlock("Файл сохранён", 12, Brushes.White);
            _downloadToastText.TextWrapping = TextWrapping.Wrap; toast.Child = _downloadToastText;
            toast.MouseLeftButtonUp += delegate { OpenDownloadedFileFolder(); };
            _downloadToastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            _downloadToastTimer.Tick += delegate { _downloadToastTimer.Stop(); toast.Visibility = Visibility.Collapsed; };
            return toast;
        }

        private Button ProfileCategory(string iconFile, string title, string filter, int count)
        {
            Button button = new Button
            {
                Height = 44, Margin = new Thickness(0, 1, 0, 1), Padding = new Thickness(12, 0, 12, 0),
                Background = Brushes.Transparent, BorderBrush = Brushes.Transparent, Foreground = Ui.Text,
                HorizontalContentAlignment = HorizontalAlignment.Stretch, Cursor = Cursors.Hand, Tag = filter
            };
            Grid row = new Grid(); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            FrameworkElement glyph = Ui.AssetIcon(iconFile, 21); glyph.VerticalAlignment = VerticalAlignment.Center; glyph.HorizontalAlignment = HorizontalAlignment.Left; row.Children.Add(glyph);
            TextBlock label = Ui.TextBlock(title, 13, Ui.Text); label.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(label, 1); row.Children.Add(label);
            TextBlock value = Ui.TextBlock(count.ToString("N0", CultureInfo.GetCultureInfo("ru-RU")), 12, Ui.Muted); value.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(value, 2); row.Children.Add(value);
            button.Template = Ui.ActionTemplate;
            button.Content = row;
            button.Click += delegate { OpenMedia(Convert.ToString(button.Tag, CultureInfo.InvariantCulture)); };
            return button;
        }

        private Border BuildMediaPanel()
        {
            Border panel = new Border { Background = Ui.Surface, BorderBrush = Ui.Line, BorderThickness = new Thickness(1, 0, 0, 0), Visibility = Visibility.Collapsed };
            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(58) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(45) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Grid header = new Grid { Margin = new Thickness(6, 0, 8, 0) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
            _mediaBackButton = Ui.IconButton(Ui.BackGlyph, "Назад к данным чата");
            _mediaBackButton.Click += delegate { BackFromMedia(); };
            header.Children.Add(_mediaBackButton);
            _mediaTitle = Ui.TextBlock("Медиа чата", 15, Ui.Text); _mediaTitle.FontWeight = FontWeights.SemiBold; _mediaTitle.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(_mediaTitle, 1); header.Children.Add(_mediaTitle);
            Button close = Ui.IconButton(Ui.CloseGlyph, "Закрыть"); close.Click += delegate { CloseMedia(); CloseProfilePanel(); }; Grid.SetColumn(close, 2); header.Children.Add(close);
            grid.Children.Add(header);

            _mediaTabs = new StackPanel { Orientation = Orientation.Horizontal };
            string[] labels = { "Фото", "Видео", "Кружки", "GIF", "Голосовые", "Музыка", "Файлы", "Стикеры" };
            string[] filters = { "photo", "video", "round", "animation", "voice", "audio", "file", "sticker" };
            for (int i = 0; i < filters.Length; i++) _mediaTabs.Children.Add(MediaTab(labels[i], filters[i]));
            var tabs = new ScrollViewer { Content = _mediaTabs, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, PanningMode = PanningMode.HorizontalOnly };
            StyleListScrollBars(tabs);
            tabs.PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e)
            {
                tabs.ScrollToHorizontalOffset(tabs.HorizontalOffset - e.Delta / 2.0);
                e.Handled = true;
            };
            Grid.SetRow(tabs, 1); grid.Children.Add(tabs);

            _mediaList = CreateListBox();
            _mediaList.ItemsSource = _mediaRows;
            _mediaList.ItemTemplate = TemplateFor(typeof(MediaRowControl));
            _mediaList.SetValue(VirtualizingPanel.IsVirtualizingProperty, true);
            _mediaList.SetValue(VirtualizingPanel.VirtualizationModeProperty, VirtualizationMode.Recycling);
            _mediaList.SetValue(VirtualizingPanel.ScrollUnitProperty, ScrollUnit.Pixel);
            _mediaList.AddHandler(MediaRowControl.MediaJumpRequestedEvent, new EventHandler<PayloadRoutedEventArgs>(MediaJumpRequested));
            _mediaList.AddHandler(MediaRowControl.MediaOpenRequestedEvent, new EventHandler<PayloadRoutedEventArgs>(MediaOpenRequested));
            _mediaList.AddHandler(MediaRowControl.MediaCopyRequestedEvent, new EventHandler<PayloadRoutedEventArgs>(MediaCopyRequested));
            _mediaList.AddHandler(MediaRowControl.MediaSaveRequestedEvent, new EventHandler<PayloadRoutedEventArgs>(MediaSaveRequested));
            _mediaList.AddHandler(MessageBubbleControl.PlaybackRequestedEvent, new EventHandler<PayloadRoutedEventArgs>(PlaybackRequested));
            _mediaList.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(MediaScrolled), true);
            _mediaList.PreviewMouseWheel += ControlledMouseWheel;
            Grid mediaArea = new Grid();
            mediaArea.Children.Add(_mediaList);
            _emptyMedia = Ui.TextBlock("В этом разделе пока пусто", 14, Ui.Muted);
            _emptyMedia.HorizontalAlignment = HorizontalAlignment.Center;
            _emptyMedia.VerticalAlignment = VerticalAlignment.Center;
            _emptyMedia.Visibility = Visibility.Collapsed;
            mediaArea.Children.Add(_emptyMedia);
            _mediaDatePill = new Border
            {
                Background = Ui.Service, CornerRadius = new CornerRadius(15),
                Padding = new Thickness(12, 5, 12, 5), Margin = new Thickness(0, 10, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top,
                Visibility = Visibility.Collapsed, IsHitTestVisible = false
            };
            _mediaDateText = Ui.TextBlock("", 11, Brushes.White);
            _mediaDatePill.Child = _mediaDateText;
            mediaArea.Children.Add(_mediaDatePill);
            Grid.SetRow(mediaArea, 2); grid.Children.Add(mediaArea);
            panel.Child = grid;
            return panel;
        }

        private Button MediaTab(string text, string filter)
        {
            Button button = Ui.SectionTab(text);
            button.Tag = filter;
            button.Click += delegate { OpenMedia(filter); };
            return button;
        }

        private static ListBox CreateListBox(bool selectable = false)
        {
            ListBox list = new ListBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Ui.Text,
                HorizontalContentAlignment = HorizontalAlignment.Stretch
            };
            ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
            ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Auto);
            list.ItemContainerStyle = Ui.ListRowStyle(selectable);
            StyleListScrollBars(list);
            return list;
        }

        private static void StyleListScrollBars(Control host)
        {
            Action apply = delegate
            {
                if (!host.IsVisible) return;
                host.ApplyTemplate();
                ScrollViewer viewer = host as ScrollViewer ?? FindVisualChild<ScrollViewer>(host);
                if (viewer == null) return;
                viewer.ApplyTemplate();
                foreach (bool vertical in new[] { true, false })
                {
                    string part = vertical ? "PART_VerticalScrollBar" : "PART_HorizontalScrollBar";
                    ScrollBar bar = viewer.Template.FindName(part, viewer) as ScrollBar;
                    if (bar == null) continue;
                    bar.Template = vertical ? Ui.VerticalRail : Ui.HorizontalRail;
                    if (vertical) { bar.MinWidth = 0; bar.Width = 7; }
                    else { bar.MinHeight = 0; bar.Height = 6; }
                }
            };
            host.Loaded += delegate { apply(); };
            host.IsVisibleChanged += delegate { if (host.IsVisible) host.Dispatcher.BeginInvoke(apply, DispatcherPriority.Loaded); };
        }

        private static DataTemplate TemplateFor(Type type)
        {
            return new DataTemplate { VisualTree = new FrameworkElementFactory(type) };
        }

        private async void WindowLoaded(object sender, RoutedEventArgs e)
        {
            var archives = _settings.Archives.ToList();
            await Task.Run(delegate {
                ArchiveGroups.RestoreTypes(archives);
                foreach (ArchiveEntry archive in archives) ArchiveRepository.ReadListPreview(archive);
            });
            RefreshArchiveList();
            if (_settings.ActiveArchive >= 0 && _settings.ActiveArchive < _settings.Archives.Count)
                await OpenArchiveAsync(_settings.ActiveArchive);
            else if (_savedMessagesTab) ShowArchiveGroup(true);
            else LayoutColumns();
        }

        private void EnterSearchMode()
        {
            OpenArchiveMenu(true);
        }

        private void ToggleArchiveMenu()
        {
            bool visible = _sidebarPanel.Visibility == Visibility.Visible;
            _settings.ChatListCollapsed = visible;
            if (visible) ExitSearchMode();
            else OpenArchiveMenu(false);
            SaveSettings();
        }

        private void LayoutColumns()
        {
            if (_root == null || _root.ActualWidth <= 0) return;
            double width = _root.ActualWidth;
            bool media = _mediaPanel.Visibility == Visibility.Visible;
            bool right = media || _profilePanel.Visibility == Visibility.Visible;
            double rightWidth = Math.Min(width, media ? 416 : 350);
            bool overlayRight = right && width - rightWidth < 490;
            bool side = _sidebarRequested || (!_settings.ChatListCollapsed && width >= (right ? rightWidth + 750 : 825));
            double sideWidth = Math.Max(250, Math.Min(334, Math.Round(width * .255)));
            bool overlaySide = side && width - sideWidth - (right && !overlayRight ? rightWidth : 0) < 390;
            _sidebarPanel.Visibility = side ? Visibility.Visible : Visibility.Collapsed;
            _sidebarColumn.Width = new GridLength(side && !overlaySide ? sideWidth : 0);
            Grid.SetColumnSpan(_sidebarPanel, overlaySide ? 2 : 1);
            _sidebarPanel.HorizontalAlignment = HorizontalAlignment.Left;
            _sidebarPanel.Width = sideWidth;
            _mediaColumn.Width = new GridLength(right && !overlayRight ? rightWidth : 0);
            foreach (Border panel in new[] { _profilePanel, _mediaPanel })
            {
                Grid.SetColumn(panel, overlayRight ? 0 : 2);
                Grid.SetColumnSpan(panel, overlayRight ? 3 : 1);
                panel.Width = rightWidth;
                panel.HorizontalAlignment = HorizontalAlignment.Right;
            }
            _headerMenuBrand.Visibility = side || _pinnedMode ? Visibility.Collapsed : Visibility.Visible;
        }

        private void OpenArchiveMenu(bool focusSearch)
        {
            _searchMode = focusSearch;
            _sidebarRequested = true;
            if (_root.ActualWidth < 1000) { CloseMedia(); CloseProfilePanel(); }
            LayoutColumns();
            _archiveList.Visibility = String.IsNullOrWhiteSpace(_searchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            _searchList.Visibility = String.IsNullOrWhiteSpace(_searchBox.Text) ? Visibility.Collapsed : Visibility.Visible;
            if (!focusSearch) return;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                _searchBox.Focus();
                _searchBox.SelectAll();
            }), DispatcherPriority.Input);
        }

        private void ExitSearchMode()
        {
            _searchMode = false;
            _searchTimer.Stop();
            if (_searchBox.Text.Length > 0) _searchBox.Clear();
            _searchList.Visibility = Visibility.Collapsed;
            _archiveList.Visibility = Visibility.Visible;
            _sidebarRequested = false;
            LayoutColumns();
            _chatList.Focus();
        }

        private void UpdateArchiveGroupChrome()
        {
            if (_chatsTabButton != null) Ui.SelectTab(_chatsTabButton, !_savedMessagesTab);
            if (_savedMessagesTabButton != null) Ui.SelectTab(_savedMessagesTabButton, _savedMessagesTab);
            if (_archiveAddButton != null) _archiveAddButton.Content = _savedMessagesTab ? "Добавить избранное" : "Добавить архив";
            if (_welcomeTitle != null) _welcomeTitle.Text = _savedMessagesTab ? "Избранное" : "Открыть архив";
            if (_welcomeDescription != null) _welcomeDescription.Text = _savedMessagesTab
                ? "Выберите экспорт «Избранного» или общий экспорт аккаунта Telegram."
                : "Выберите файл result.json из экспорта Telegram, чтобы читать переписку и смотреть медиа.";
            if (_welcomeImportButton != null) _welcomeImportButton.Content = _savedMessagesTab ? "Импортировать избранное" : "Выбрать result.json";
        }

        private async void ShowArchiveGroup(bool saved)
        {
            if (_importingArchives) return;
            _savedMessagesTab = saved;
            _settings.SavedMessagesTabActive = saved;
            RefreshArchiveList();
            int index = ArchiveGroups.PreferredIndex(_settings, saved);
            if (index >= 0)
            {
                if (_repository == null || _currentArchive != _settings.Archives[index]) await OpenArchiveAsync(index);
                OpenArchiveMenu(false);
                SaveSettings();
                return;
            }
            _positionTimer.Stop();
            CaptureVisiblePosition();
            LeavePinnedModeForNavigation();
            StopPlayback(true);
            _archiveGeneration++;
            _searchGeneration++;
            _repository = null;
            _currentArchive = null;
            _settings.ActiveArchive = -1;
            ResetArchiveView();
            if (saved) EmojiText.Set(_headerName, "Избранное", 14);
            OpenArchiveMenu(false);
            SaveSettings();
        }

        private void RefreshArchiveList()
        {
            _switchingArchive = true;
            _archiveList.ItemsSource = null;
            _archiveList.ItemsSource = ArchiveGroups.Entries(_settings.Archives, _savedMessagesTab);
            if (_settings.ActiveArchive >= 0 && _settings.ActiveArchive < _settings.Archives.Count)
                _archiveList.SelectedItem = _settings.Archives[_settings.ActiveArchive];
            UpdateArchiveGroupChrome();
            _switchingArchive = false;
        }

        private void AddArchives() { AddArchives(false); }

        private async void AddArchives(bool savedMessagesOnly)
        {
            if (_importingArchives) return;
            OpenFileDialog dialog = new OpenFileDialog
            {
                Title = savedMessagesOnly ? "Выберите JSON «Избранного» или общего экспорта Telegram" : "Выберите один или несколько result.json",
                Filter = "Экспорт Telegram (result.json)|result.json|JSON-файлы (*.json)|*.json",
                Multiselect = true, CheckFileExists = true
            };
            if (dialog.ShowDialog(this) != true) return;
            _importingArchives = true;
            _archiveList.IsEnabled = false;
            _archiveAddButton.IsEnabled = false;
            _welcomeImportButton.IsEnabled = false;
            int firstNew = -1;
            List<string> errors = new List<string>();
            _loading.Visibility = Visibility.Visible;
            _loadingText.Text = "Проверяем экспорт…";
            _loadingProgress.Value = 1;
            try
            {
                foreach (string path in dialog.FileNames)
                {
                    string full = Path.GetFullPath(path);
                    try
                    {
                        string databasePath = _store.DatabasePathFor(full);
                        Progress<ImportProgress> progress = new Progress<ImportProgress>(delegate(ImportProgress value)
                        {
                            _loadingProgress.Value = value.Percent;
                            _loadingText.Text = value.Status;
                        });
                        ArchiveMeta meta = await Task.Run(delegate
                        {
                            return _importer.ImportOrReuse(full, databasePath, progress, CancellationToken.None, savedMessagesOnly);
                        });
                        int existing = _settings.Archives.FindIndex(delegate(ArchiveEntry item)
                        {
                            return String.Equals(item.JsonPath, full, StringComparison.OrdinalIgnoreCase);
                        });
                        ArchiveEntry entry = existing >= 0 ? _settings.Archives[existing] : new ArchiveEntry
                        {
                            JsonPath = full, DatabasePath = databasePath, DisplayName = "", LastSequence = -1
                        };
                        entry.ChatName = meta.Name;
                        entry.ChatType = meta.Type;
                        entry.MessageCount = meta.MessageCount;
                        await Task.Run(delegate { ArchiveRepository.ReadListPreview(entry); });
                        if (existing < 0) { _settings.Archives.Add(entry); existing = _settings.Archives.Count - 1; }
                        if (firstNew < 0) firstNew = existing;
                    }
                    catch (Exception error) { errors.Add(Path.GetFileName(Path.GetDirectoryName(full)) + ": " + error.Message); }
                }
            }
            finally
            {
                _importingArchives = false;
                _archiveList.IsEnabled = true;
                _archiveAddButton.IsEnabled = true;
                _welcomeImportButton.IsEnabled = true;
                _loading.Visibility = Visibility.Collapsed;
            }
            SaveSettings();
            RefreshArchiveList();
            if (firstNew >= 0) await OpenArchiveAsync(firstNew);
            if (errors.Count > 0) MessageBox.Show(this, String.Join("\n\n", errors), "Импорт Telegram", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private async void ArchivePreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_switchingArchive || _importingArchives) return;
            DependencyObject source = e.OriginalSource as DependencyObject;
            ListBoxItem container = source == null ? null : ItemsControl.ContainerFromElement(_archiveList, source) as ListBoxItem;
            ArchiveEntry entry = container == null ? null : container.DataContext as ArchiveEntry;
            int index = entry == null ? -1 : _settings.Archives.IndexOf(entry);
            if (index < 0) return;

            e.Handled = true;
            _archiveList.SelectedItem = entry;
            if (index == _settings.ActiveArchive && _repository != null)
            {
                ExitSearchMode();
                return;
            }

            await OpenArchiveAsync(index);
        }

        private async void ArchiveRemoveRequested(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (_importingArchives) return;
            FrameworkElement source = e.OriginalSource as FrameworkElement;
            ArchiveEntry entry = source == null ? null : source.DataContext as ArchiveEntry;
            if (entry == null)
            {
                ArchiveRowControl row = e.Source as ArchiveRowControl;
                entry = row == null ? null : row.DataContext as ArchiveEntry;
            }
            int index = entry == null ? -1 : _settings.Archives.IndexOf(entry);
            if (index < 0) return;

            MessageBoxResult answer = MessageBox.Show(this,
                "Убрать чат «" + entry.EffectiveName + "» из TeleArchive?\n\nИсходный result.json, медиа и локальная база удалены не будут.",
                "Убрать чат", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes) return;

            ArchiveEntry activeEntry = _settings.ActiveArchive >= 0 && _settings.ActiveArchive < _settings.Archives.Count
                ? _settings.Archives[_settings.ActiveArchive] : null;
            bool removingActive = ReferenceEquals(entry, activeEntry) || ReferenceEquals(entry, _currentArchive);
            if (removingActive)
            {
                CaptureVisiblePosition();
                LeavePinnedModeForNavigation();
                StopPlayback(true);
                _archiveGeneration++;
                _searchGeneration++;
                _repository = null;
                _currentArchive = null;
            }

            _settings.Archives.RemoveAt(index);
            int nextIndex = -1;
            if (_settings.Archives.Count > 0)
            {
                if (removingActive) nextIndex = ArchiveGroups.PreferredIndex(_settings, _savedMessagesTab);
                else if (activeEntry != null) nextIndex = _settings.Archives.IndexOf(activeEntry);
            }
            _settings.ActiveArchive = removingActive ? -1 : nextIndex;
            SaveSettings();
            RefreshArchiveList();

            if (removingActive)
            {
                ResetArchiveView();
                if (nextIndex >= 0) await OpenArchiveAsync(nextIndex);
                else ShowArchiveGroup(_savedMessagesTab);
            }
        }

        private void ResetArchiveView()
        {
            _messages.Clear();
            _searchResults.Clear();
            _mediaRows.Clear();
            _mediaItems.Clear();
            _pinnedMessages.Clear();
            _activePinnedSequence = -1;
            _loading.Visibility = Visibility.Collapsed;
            _chatList.Visibility = Visibility.Collapsed;
            _welcome.Visibility = Visibility.Visible;
            if (_pinnedBar != null) _pinnedBar.Visibility = Visibility.Collapsed;
            if (_headerName != null) EmojiText.Set(_headerName, "Архив чатов", 16);
            _headerAvatar.Content = null;
            if (_headerStatus != null) _headerStatus.Text = "";
            if (_searchBox != null) { _searchBox.Clear(); _searchBox.IsEnabled = false; }
            if (_dateButton != null) _dateButton.IsEnabled = false;
            if (_datePopup != null) _datePopup.IsOpen = false;
            if (_renameButton != null) _renameButton.IsEnabled = false;
            if (_mediaButton != null) _mediaButton.IsEnabled = false;
            if (_profileButton != null) _profileButton.IsEnabled = false;
            CloseProfilePanel();
            CloseMedia();
        }

        private async Task OpenArchiveAsync(int index)
        {
            if (_importingArchives) return;
            if (index < 0 || index >= _settings.Archives.Count) return;
            _positionTimer.Stop();
            CaptureVisiblePosition();
            LeavePinnedModeForNavigation();
            StopPlayback(true);
            SaveSettings();
            ArchiveEntry entry = _settings.Archives[index];
            if (!entry.Connected)
            {
                MessageBox.Show(this, "Файл result.json был перемещён или удалён.", "TeleArchive Native", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int generation = ++_archiveGeneration;
            _searchGeneration++;
            _loadingSearch = false;
            _searchExhausted = false;
            _searchBefore = -1;
            _activeSearchQuery = "";
            _searchResults.Clear();
            _searchBox.Text = "";
            _loading.Visibility = Visibility.Visible;
            _welcome.Visibility = Visibility.Collapsed;
            _chatList.Visibility = Visibility.Collapsed;
            _loadingProgress.Value = 1;
            _loadingText.Text = "Проверяем локальный индекс…";
            _pinnedMessages.Clear();
            if (_pinnedBar != null) _pinnedBar.Visibility = Visibility.Collapsed;
            CloseProfilePanel();
            CloseMedia();

            try
            {
                Progress<ImportProgress> progress = new Progress<ImportProgress>(delegate(ImportProgress value)
                {
                    if (generation != _archiveGeneration) return;
                    _loadingProgress.Value = value.Percent;
                    _loadingText.Text = value.Status;
                });
                ArchiveMeta meta = await Task.Run(delegate { return _importer.ImportOrReuse(entry.JsonPath, entry.DatabasePath, progress, CancellationToken.None); });
                if (generation != _archiveGeneration) return;

                entry.ChatName = meta.Name;
                entry.ChatType = meta.Type;
                _savedMessagesTab = entry.IsSavedMessages;
                _settings.SavedMessagesTabActive = _savedMessagesTab;
                if (_savedMessagesTab) _settings.LastSavedMessagesJsonPath = entry.JsonPath;
                else _settings.LastChatJsonPath = entry.JsonPath;
                entry.MessageCount = meta.MessageCount;
                _currentArchive = entry;
                _repository = new ArchiveRepository(entry.DatabasePath, entry.JsonPath, entry.DisplayName);
                _settings.ActiveArchive = index;

                long focus = entry.LastSequence >= 0 && entry.LastSequence <= meta.LastSequence ? entry.LastSequence : meta.LastSequence;
                ArchiveRepository repository = _repository;
                Task<List<MessageItem>> pageTask = Task.Run(delegate { return focus >= 0 ? repository.Window(focus, 70, 70) : new List<MessageItem>(); });
                Task<List<SearchResultItem>> pinnedTask = Task.Run(delegate { ArchiveRepository.ReadListPreview(entry); return repository.PinnedMessages(); });
                await Task.WhenAll(pageTask, pinnedTask);
                if (generation != _archiveGeneration) return;
                ReplaceMessages(pageTask.Result);
                SetPinnedMessages(pinnedTask.Result);
                UpdateHeader();
                _loading.Visibility = Visibility.Collapsed;
                _chatList.Visibility = Visibility.Visible;
                _searchBox.IsEnabled = true;
                _dateButton.IsEnabled = true;
                _renameButton.IsEnabled = true;
                _mediaButton.IsEnabled = true;
                _profileButton.IsEnabled = true;
                RefreshArchiveList();
                SaveSettings();
                ExitSearchMode();
                await ScrollToSequenceAsync(focus, false);
            }
            catch (Exception error)
            {
                if (generation != _archiveGeneration) return;
                _loading.Visibility = Visibility.Collapsed;
                _welcome.Visibility = Visibility.Visible;
                MessageBox.Show(this, error.Message, "Не удалось открыть архив", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateHeader()
        {
            if (_repository == null) return;
            EmojiText.Set(_headerName, _repository.EffectiveName, 16);
            _headerAvatar.Content = Ui.Avatar(_repository.EffectiveName, 38, _currentArchive.IsSavedMessages);
            _profileAvatar.Content = Ui.Avatar(_repository.EffectiveName, 76, _currentArchive.IsSavedMessages);
            _headerStatus.Text = Ui.MessageCountText(_repository.Meta.MessageCount);
            if (_profileName != null) EmojiText.Set(_profileName, _repository.EffectiveName, 18);
            if (_profileStatus != null) _profileStatus.Text = Ui.MessageCountText(_repository.Meta.MessageCount);
            ConfigureDateCalendar();
        }

        private void ConfigureDateCalendar()
        {
            if (_repository == null) return;
            DateTime first = ParseArchiveDate(_repository.Meta.FirstDate);
            DateTime last = ParseArchiveDate(_repository.Meta.LastDate);
            _calendarMinimumDate = first == DateTime.MinValue ? DateTime.MinValue : first.Date;
            _calendarMaximumDate = last == DateTime.MinValue ? DateTime.MaxValue : last.Date;
            if (last != DateTime.MinValue) _calendarMonth = new DateTime(last.Year, last.Month, 1);
            if (_dateButton != null) _dateButton.IsEnabled = true;
        }

        private void OpenDatePopup()
        {
            if (_repository == null || _datePopup == null || _calendarDaysGrid == null) return;
            MessageItem visible = HitVisibleMessage(Math.Max(24, _chatList == null ? 24 : _chatList.ActualHeight * 0.45));
            DateTime date = visible == null ? DateTime.MinValue : visible.Date;
            if (date == DateTime.MinValue) date = ParseArchiveDate(_repository.Meta.LastDate);
            if (date == DateTime.MinValue) date = DateTime.Today;
            _calendarFocusDate = date.Date;
            _calendarMonth = new DateTime(date.Year, date.Month, 1);
            RenderCalendarMonth();
            _datePopup.IsOpen = true;
        }

        private void ChangeCalendarMonth(int offset)
        {
            if (_calendarMonth == DateTime.MinValue) return;
            DateTime candidate = _calendarMonth.AddMonths(offset);
            DateTime minimumMonth = _calendarMinimumDate == DateTime.MinValue
                ? DateTime.MinValue : new DateTime(_calendarMinimumDate.Year, _calendarMinimumDate.Month, 1);
            DateTime maximumMonth = _calendarMaximumDate == DateTime.MaxValue
                ? DateTime.MaxValue : new DateTime(_calendarMaximumDate.Year, _calendarMaximumDate.Month, 1);
            if (candidate < minimumMonth || candidate > maximumMonth) return;
            _calendarMonth = candidate;
            RenderCalendarMonth();
        }

        private async void RenderCalendarMonth()
        {
            if (_repository == null || _calendarDaysGrid == null || _calendarMonthTitle == null) return;
            DateTime month = _calendarMonth == DateTime.MinValue ? DateTime.Today : _calendarMonth;
            month = new DateTime(month.Year, month.Month, 1);
            _calendarMonth = month;
            string title = month.ToString("MMMM yyyy", CultureInfo.GetCultureInfo("ru-RU"));
            if (title.Length > 0) title = Char.ToUpper(title[0], CultureInfo.GetCultureInfo("ru-RU")) + title.Substring(1);
            _calendarMonthTitle.Text = title;

            DateTime firstVisible = month.AddDays(-(((int)month.DayOfWeek + 6) % 7));
            DateTime lastVisible = firstVisible.AddDays(41);
            _calendarDaysGrid.Children.Clear();
            for (int index = 0; index < 42; index++)
            {
                DateTime date = firstVisible.AddDays(index);
                FrameworkElement cell = BuildCalendarDay(date, null);
                Grid.SetColumn(cell, index % 7); Grid.SetRow(cell, index / 7);
                _calendarDaysGrid.Children.Add(cell);
            }

            DateTime minimumMonth = _calendarMinimumDate == DateTime.MinValue
                ? DateTime.MinValue : new DateTime(_calendarMinimumDate.Year, _calendarMinimumDate.Month, 1);
            DateTime maximumMonth = _calendarMaximumDate == DateTime.MaxValue
                ? DateTime.MaxValue : new DateTime(_calendarMaximumDate.Year, _calendarMaximumDate.Month, 1);
            if (_calendarPreviousButton != null) _calendarPreviousButton.IsEnabled = month > minimumMonth;
            if (_calendarNextButton != null) _calendarNextButton.IsEnabled = month < maximumMonth;

            int generation = ++_calendarGeneration;
            int archiveGeneration = _archiveGeneration;
            ArchiveRepository repository = _repository;
            _calendarStatus.Text = "Загрузка…";
            try
            {
                    List<CalendarDayItem> days = await Task.Run(delegate { return repository.CalendarDays(firstVisible, lastVisible); });
                    if (generation != _calendarGeneration || archiveGeneration != _archiveGeneration || repository != _repository) return;
                    Dictionary<DateTime, CalendarDayItem> byDate = new Dictionary<DateTime, CalendarDayItem>();
                    foreach (CalendarDayItem item in days) byDate[item.Date.Date] = item;
                    _calendarDaysGrid.Children.Clear();
                    for (int index = 0; index < 42; index++)
                    {
                        DateTime date = firstVisible.AddDays(index);
                        CalendarDayItem info;
                        byDate.TryGetValue(date.Date, out info);
                        FrameworkElement cell = BuildCalendarDay(date, info);
                        Grid.SetColumn(cell, index % 7); Grid.SetRow(cell, index / 7);
                        _calendarDaysGrid.Children.Add(cell);
                    }
                    _calendarStatus.Text = "";
            }
            catch (Exception error)
            {
                if (generation != _calendarGeneration) return;
                _calendarStatus.Text = "Превью недоступны";
                PlaybackDiagnostics.Write("calendar: " + error.Message);
            }
        }

        private FrameworkElement BuildCalendarDay(DateTime date, CalendarDayItem item)
        {
            bool currentMonth = date.Month == _calendarMonth.Month && date.Year == _calendarMonth.Year;
            bool focused = date.Date == _calendarFocusDate.Date;
            Button button = new Button
            {
                Width = 44, Height = 42, Margin = new Thickness(1), Padding = new Thickness(0),
                BorderThickness = new Thickness(0), BorderBrush = Brushes.Transparent,
                Background = Brushes.Transparent, Cursor = Cursors.Hand,
                IsEnabled = date.Date >= _calendarMinimumDate && date.Date <= _calendarMaximumDate,
                Opacity = currentMonth ? 1.0 : 0.55,
                Tag = date.Date, Template = Ui.FlatButtonTemplate(), FontFamily = new FontFamily("Segoe UI")
            };
            button.Click += CalendarDayClick;
            Grid content = new Grid { Width = 34, Height = 34, Clip = new EllipseGeometry(new Point(17, 17), 17, 17) };
            bool hasPreview = item != null && !String.IsNullOrWhiteSpace(item.PreviewPath) && File.Exists(item.PreviewPath);
            if (hasPreview)
            {
                AsyncImage preview = new AsyncImage { Width = 34, Height = 34, CornerRadius = new CornerRadius(17) };
                if (!item.VideoPreview) preview.Load(item.PreviewPath, 96);
                else
                {
                    int generation = _calendarGeneration;
                    Task.Run(delegate { return CalendarPreviewCache.VideoThumbnail(item.PreviewPath); }).ContinueWith(delegate(Task<string> result)
                    {
                        if (result.IsFaulted || result.IsCanceled || String.IsNullOrWhiteSpace(result.Result)) return;
                        Dispatcher.BeginInvoke(new Action(delegate { if (generation == _calendarGeneration) preview.Load(result.Result, 96); }));
                    });
                }
                content.Children.Add(preview);
                content.Children.Add(new Border { Background = Ui.Brush("#66000000") });
            }
            else if (focused)
            {
                content.Children.Add(new Border { Background = Ui.AccentStrong });
            }
            else content.Children.Add(new Border { Background = Ui.Surface2 });
            TextBlock number = Ui.TextBlock(date.Day.ToString(CultureInfo.InvariantCulture), 14,
                hasPreview || focused ? Brushes.White : (item == null ? Ui.Muted : Ui.Text));
            number.FontWeight = hasPreview || focused ? FontWeights.SemiBold : FontWeights.Normal;
            number.HorizontalAlignment = HorizontalAlignment.Center;
            number.VerticalAlignment = VerticalAlignment.Center;
            content.Children.Add(number);
            button.Content = content;
            if (item != null) button.ToolTip = "Перейти к первому сообщению за " + date.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("ru-RU"));
            return button;
        }

        private async void CalendarDayClick(object sender, RoutedEventArgs eventArgs)
        {
            Button button = sender as Button;
            if (button == null || !(button.Tag is DateTime) || _repository == null) return;
            DateTime day = (DateTime)button.Tag;
            ArchiveRepository repository = _repository;
            int generation = _archiveGeneration;
            try
            {
                long sequence = await Task.Run(delegate { return repository.SequenceForDate(day); });
                if (generation != _archiveGeneration || repository != _repository) return;
                if (sequence < 0) { _calendarStatus.Text = "За этот день нет сообщений"; return; }
                if (_datePopup != null) _datePopup.IsOpen = false;
                await JumpToSequenceAsync(sequence, false);
            }
            catch (Exception error) { PlaybackDiagnostics.Write("calendar jump: " + error.Message); _calendarStatus.Text = "Не удалось перейти к дате"; }
        }

        private static DateTime ParseArchiveDate(string text)
        {
            return TelegramDate.Parse(text);
        }

        private void ReplaceMessages(IEnumerable<MessageItem> items)
        {
            _messages.Clear();
            foreach (MessageItem item in items) _messages.Add(item);
            NormalizeCurrentMessages(false);
        }

        private void NormalizeCurrentMessages(bool refresh)
        {
            Dictionary<MessageItem, string> previous = new Dictionary<MessageItem, string>();
            foreach (MessageItem item in _messages) previous[item] = PresentationKey(item);
            ArchiveRepository.NormalizeMessages(_messages.ToList());
            if (refresh) foreach (MessageItem item in _messages)
                if (previous[item] != PresentationKey(item)) item.NotifyPresentationChanged();
        }

        private static string PresentationKey(MessageItem item)
        {
            return item.DayHeader + "|" + item.DisplaySender + "|" + item.JoinedAbove + "|" + item.JoinedBelow + "|" + item.IsAlbumContinuation + "|" +
                (item.AlbumItems == null ? 0 : item.AlbumItems.Count).ToString(CultureInfo.InvariantCulture);
        }

        private void SetPinnedMessages(IEnumerable<SearchResultItem> items)
        {
            _pinnedMessages.Clear();
            if (items != null) _pinnedMessages.AddRange(items);
            if (_pinnedBar == null) return;
            if (_pinnedMessages.Count == 0)
            {
                _activePinnedSequence = -1;
                _pinnedBar.Visibility = Visibility.Collapsed;
                return;
            }
            long anchor = _currentArchive == null ? _pinnedMessages[0].Sequence : _currentArchive.LastSequence;
            UpdatePinnedForSequence(anchor);
            _pinnedBar.Visibility = _pinnedMode ? Visibility.Collapsed : Visibility.Visible;
        }

        private void UpdatePinnedForSequence(long sequence)
        {
            if (_pinnedMessages.Count == 0 || _pinnedPreview == null) return;
            SearchResultItem closest = _pinnedMessages[0];
            long best = Math.Abs(closest.Sequence - sequence);
            for (int index = 1; index < _pinnedMessages.Count; index++)
            {
                long distance = Math.Abs(_pinnedMessages[index].Sequence - sequence);
                if (distance >= best) continue;
                closest = _pinnedMessages[index]; best = distance;
            }
            _activePinnedSequence = closest.Sequence;
            string preview = String.IsNullOrWhiteSpace(closest.Text)
                ? (String.IsNullOrWhiteSpace(closest.MediaType) ? "Сообщение" : MediaLabel(closest.MediaType))
                : closest.Text.Replace('\r', ' ').Replace('\n', ' ');
            EmojiText.Set(_pinnedPreview, preview, 11);
            int position = _pinnedMessages.IndexOf(closest) + 1;
            _pinnedCounter.Text = position.ToString(CultureInfo.InvariantCulture) + " / " + _pinnedMessages.Count.ToString(CultureInfo.InvariantCulture) + "  ›";
        }

        private static string MediaLabel(string type)
        {
            switch ((type ?? "").ToLowerInvariant())
            {
                case "photo": return "Фотография";
                case "video_file": return "Видео";
                case "video_message": return "Видеосообщение";
                case "voice_message": return "Голосовое сообщение";
                case "audio_file": return "Аудиофайл";
                case "sticker": return "Стикер";
                default: return "Медиафайл";
            }
        }

        private async void OpenPinnedMessages()
        {
            if (_repository == null || _pinnedMessages.Count == 0 || _pinnedMode) return;
            if (_pinnedListButton != null) _pinnedListButton.IsEnabled = false;
            CaptureVisiblePosition();
            _pinnedReturnSequence = _currentArchive == null ? -1 : _currentArchive.LastSequence;
            _messagesBeforePinned.Clear();
            _messagesBeforePinned.AddRange(_messages);
            ArchiveRepository repository = _repository;
            int generation = _archiveGeneration;
            try
            {
                List<MessageItem> pinned = await Task.Run(delegate { return repository.PinnedMessageItems(); });
                if (generation != _archiveGeneration || repository != _repository) return;
                if (pinned.Count == 0) return;
                _pinnedMode = true;
                SetPinnedModeChrome(true, _pinnedMessages.Count);
                ReplaceMessages(pinned);
                _chatList.Visibility = Visibility.Visible;
                _welcome.Visibility = Visibility.Collapsed;
                await ScrollToSequenceAsync(pinned[pinned.Count - 1].Sequence, false);
            }
            catch (Exception error)
            {
                MessageBox.Show(this, error.Message, "Не удалось открыть закреплённые сообщения", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                if (_pinnedListButton != null) _pinnedListButton.IsEnabled = true;
            }
        }

        private async void ExitPinnedMessages()
        {
            if (!_pinnedMode) return;
            long sequence = _pinnedReturnSequence;
            _pinnedMode = false;
            SetPinnedModeChrome(false, 0);
            if (_messagesBeforePinned.Count > 0)
            {
                ReplaceMessages(_messagesBeforePinned);
                if (sequence >= 0) await ScrollToSequenceAsync(sequence, false);
            }
            _messagesBeforePinned.Clear();
        }

        private void LeavePinnedModeForNavigation()
        {
            if (!_pinnedMode) return;
            _pinnedMode = false;
            _messagesBeforePinned.Clear();
            SetPinnedModeChrome(false, 0);
        }

        private void SetPinnedModeChrome(bool pinned, int count)
        {
            LayoutColumns();
            _headerAvatar.Visibility = pinned ? Visibility.Collapsed : Visibility.Visible;
            if (_headerBackButton != null) _headerBackButton.Visibility = pinned ? Visibility.Visible : Visibility.Collapsed;
            if (_headerStatus != null) _headerStatus.Visibility = pinned ? Visibility.Collapsed : Visibility.Visible;
            if (_pinnedBar != null) _pinnedBar.Visibility = !pinned && _pinnedMessages.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (_bottomButton != null && pinned) _bottomButton.Visibility = Visibility.Collapsed;
            if (pinned)
            {
                _headerName.Text = count.ToString(CultureInfo.InvariantCulture) + " закреплённых сообщений";
            }
            else if (_repository != null)
            {
                UpdateHeader();
            }
        }

        private void UpdateScrollDate()
        {
            if (_chatScroller == null || _chatList == null || _messages.Count == 0 || _scrollDatePill == null) return;
            if (_chatScroller.VerticalOffset < 55)
            {
                _scrollDatePill.Visibility = Visibility.Collapsed;
                return;
            }
            MessageItem closest = HitVisibleMessage(12) ?? HitVisibleMessage(36) ?? HitVisibleMessage(72);
            if (closest == null || closest.Date == DateTime.MinValue) return;
            _scrollDateText.Text = closest.Date.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("ru-RU"));
            _scrollDatePill.Visibility = Visibility.Visible;
            _scrollDateTimer.Stop();
            _scrollDateTimer.Start();
        }

        private MessageItem HitVisibleMessage(double y)
        {
            if (_chatList == null || _chatList.ActualWidth <= 0 || _chatList.ActualHeight <= 0) return null;
            double[] positions = { 0.25, 0.50, 0.75 };
            foreach (double position in positions)
            {
                try
                {
                    DependencyObject hit = _chatList.InputHitTest(new Point(_chatList.ActualWidth * position, Math.Min(y, _chatList.ActualHeight - 1))) as DependencyObject;
                    ListBoxItem container = hit == null ? null : ItemsControl.ContainerFromElement(_chatList, hit) as ListBoxItem;
                    MessageItem item = container == null ? null : container.DataContext as MessageItem;
                    if (item != null && !item.IsAlbumContinuation) return item;
                }
                catch { }
            }
            return null;
        }

        private async void ChatScrolled(object sender, ScrollChangedEventArgs e)
        {
            ScrollViewer source = e.OriginalSource as ScrollViewer;
            if (source != null) _chatScroller = source;
            UpdateRoundMiniPlayerVisibility();
            if (_repository == null || _loadingMessages || _messages.Count == 0 || _chatScroller == null) return;
            if (_pinnedMode)
            {
                UpdateScrollDate();
                _bottomButton.Visibility = Visibility.Collapsed;
                return;
            }
            _positionTimer.Stop();
            _positionTimer.Start();
            UpdateScrollDate();
            MessageItem visibleAnchor = HitVisibleMessage(Math.Max(24, _chatList.ActualHeight * 0.45));
            if (visibleAnchor != null) UpdatePinnedForSequence(visibleAnchor.Sequence);
            double distanceBottom = _chatScroller.ExtentHeight - _chatScroller.ViewportHeight - _chatScroller.VerticalOffset;
            _bottomButton.Visibility = distanceBottom > 650 ? Visibility.Visible : Visibility.Collapsed;
            if (distanceBottom < 550)
            {
                _currentArchive.LastSequence = _messages[_messages.Count - 1].Sequence;
            }

            if (_holdingChatAnchor) return;
            if (_chatScroller.VerticalOffset < 1200 && _messages[0].Sequence > 0)
            {
                await LoadOlderPageAsync();
            }
            else if (distanceBottom < 450 && _messages[_messages.Count - 1].Sequence < _repository.Meta.LastSequence)
            {
                _loadingMessages = true;
                ArchiveRepository repository = _repository;
                int generation = _archiveGeneration;
                int navigation = _navigationGeneration;
                long last = _messages[_messages.Count - 1].Sequence;
                try
                {
                    List<MessageItem> newer = await Task.Run(delegate { return repository.After(last, 140); });
                    if (generation != _archiveGeneration || navigation != _navigationGeneration) return;
                    foreach (MessageItem item in newer) _messages.Add(item);
                    NormalizeCurrentMessages(true);
                }
                finally { if (generation == _archiveGeneration && navigation == _navigationGeneration) _loadingMessages = false; }
            }
        }

        private void ChatPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_pinnedMode) return;
            DependencyObject source = e.OriginalSource as DependencyObject;
            if (FindVisualAncestor<ScrollBar>(source) != null) return;
            ListBoxItem container = source == null ? null : ItemsControl.ContainerFromElement(_chatList, source) as ListBoxItem;
            MessageItem message = container == null ? null : container.DataContext as MessageItem;
            if (message == null) return;
            e.Handled = true;
            long sequence = message.Sequence;
            LeavePinnedModeForNavigation();
            JumpToSequence(sequence);
        }

        private async Task LoadOlderPageAsync()
        {
            if (_repository == null || _loadingMessages || _messages.Count == 0 || _messages[0].Sequence <= 0 || _chatScroller == null) return;
            _loadingMessages = true;
            ArchiveRepository repository = _repository;
            int generation = _archiveGeneration;
            int navigation = _navigationGeneration;
            long first = _messages[0].Sequence;
            double oldExtent = _chatScroller.ExtentHeight;
            try
            {
                List<MessageItem> older = await Task.Run(delegate { return repository.Before(first, 180); });
                if (generation != _archiveGeneration || navigation != _navigationGeneration || older.Count == 0) return;
                double offsetBeforeInsert = _chatScroller.VerticalOffset;
                for (int index = older.Count - 1; index >= 0; index--) _messages.Insert(0, older[index]);
                NormalizeCurrentMessages(true);
                _chatList.UpdateLayout();
                double addedHeight = Math.Max(0, _chatScroller.ExtentHeight - oldExtent);
                _chatScroller.ScrollToVerticalOffset(offsetBeforeInsert + addedHeight);
            }
            finally { if (generation == _archiveGeneration && navigation == _navigationGeneration) _loadingMessages = false; }
        }

        private void ControlledMouseWheel(object sender, MouseWheelEventArgs e)
        {
            ListBox list = sender as ListBox;
            if (list == null) return;
            if (list == _mediaList && (Keyboard.Modifiers & ModifierKeys.Control) != 0 && (_mediaFilter == "photo" || _mediaFilter == "video"))
            {
                SetMediaColumns(_mediaColumns + (e.Delta > 0 ? -1 : 1));
                e.Handled = true;
                return;
            }
            ScrollViewer scroller;
            if (list == _chatList) scroller = _chatScroller;
            else if (list == _searchList) scroller = _searchScroller;
            else if (list == _mediaList) scroller = _mediaScroller;
            else scroller = _archiveScroller;
            if (scroller == null)
            {
                scroller = FindVisualChild<ScrollViewer>(list);
                if (list == _chatList) _chatScroller = scroller;
                else if (list == _searchList) _searchScroller = scroller;
                else if (list == _mediaList) _mediaScroller = scroller;
                else _archiveScroller = scroller;
            }
            if (scroller == null) return;

            double movement;
            if (list == _chatList) { ReleaseChatAnchor(); movement = Ui.ChatWheelPixels(e.Delta); }
            else if (list == _mediaList) movement = Ui.MediaWheelPixels(e.Delta);
            else movement = Ui.ListWheelPixels(e.Delta);
            double maximum = Math.Max(0, scroller.ExtentHeight - scroller.ViewportHeight);
            double offset = Math.Max(0, Math.Min(maximum, scroller.VerticalOffset - movement));
            scroller.ScrollToVerticalOffset(offset);
            e.Handled = true;
        }

        private void LoadLatest()
        {
            if (_repository == null) return;
            JumpToSequence(_repository.Meta.LastSequence);
        }

        private void CaptureVisiblePosition()
        {
            if (_pinnedMode || _currentArchive == null || _chatList == null || _chatScroller == null || _messages.Count == 0) return;
            MessageItem centered = HitVisibleMessage(_chatList.ActualHeight / 2.0);
            if (centered != null)
            {
                _currentArchive.LastSequence = centered.Sequence;
                return;
            }
            double center = _chatScroller.ViewportHeight / 2.0;
            double bestDistance = Double.MaxValue;
            long bestSequence = _currentArchive.LastSequence;
            for (int index = 0; index < _messages.Count; index++)
            {
                ListBoxItem container = _chatList.ItemContainerGenerator.ContainerFromIndex(index) as ListBoxItem;
                if (container == null) continue;
                try
                {
                    Point point = container.TransformToAncestor(_chatScroller).Transform(new Point(0, 0));
                    double itemCenter = point.Y + container.ActualHeight / 2.0;
                    double distance = Math.Abs(itemCenter - center);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        bestSequence = _messages[index].Sequence;
                    }
                }
                catch { }
            }
            if (bestDistance < Double.MaxValue) _currentArchive.LastSequence = bestSequence;
        }

        private async void JumpToSequence(long sequence)
        {
            await JumpToSequenceAsync(sequence, true);
        }

        private async Task JumpToSequenceAsync(long sequence, bool center)
        {
            if (_repository == null || sequence < 0) return;
            LeavePinnedModeForNavigation();
            ReleaseChatAnchor();
            ArchiveRepository repository = _repository;
            int generation = _archiveGeneration;
            int navigation = ++_navigationGeneration;
            _loadingMessages = true;
            try
            {
                List<MessageItem> page = await Task.Run(delegate { return repository.Window(sequence, 75, 75); });
                if (generation != _archiveGeneration || navigation != _navigationGeneration) return;
                MessageItem target = page.FirstOrDefault(delegate(MessageItem item) { return item.Sequence == sequence; });
                if (target != null) target.Highlighted = true;
                ReplaceMessages(page);
                if (target != null && target.IsAlbumContinuation)
                {
                    target.Highlighted = false;
                    target = page.FirstOrDefault(delegate(MessageItem item) { return item.AlbumItems != null && item.AlbumItems.Any(delegate(MessageItem member) { return member.Sequence == sequence; }); }) ?? target;
                    target.Highlighted = true;
                }
                _chatList.Visibility = Visibility.Visible;
                await ScrollToSequenceAsync(sequence, center);
                if (_currentArchive != null) { _currentArchive.LastSequence = sequence; SaveSettings(); }
                if (target != null)
                {
                    DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.7) };
                    timer.Tick += delegate { timer.Stop(); target.Highlighted = false; };
                    timer.Start();
                }
            }
            catch (Exception error)
            {
                MessageBox.Show(this, error.Message, "Не удалось перейти к сообщению", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally { if (generation == _archiveGeneration && navigation == _navigationGeneration) _loadingMessages = false; }
        }

        private async Task ScrollToSequenceAsync(long sequence, bool center)
        {
            await Dispatcher.InvokeAsync(new Action(delegate
            {
                try
                {
                    MessageItem item = _messages.FirstOrDefault(delegate(MessageItem value) { return value.Sequence == sequence; });
                    if (item == null) return;
                    if (item.IsAlbumContinuation)
                        item = _messages.FirstOrDefault(delegate(MessageItem value) { return value.AlbumItems != null && value.AlbumItems.Any(delegate(MessageItem member) { return member.Sequence == sequence; }); }) ?? item;
                    _chatList.ScrollIntoView(item);
                    _chatList.UpdateLayout();
                    ListBoxItem container = _chatList.ItemContainerGenerator.ContainerFromItem(item) as ListBoxItem;
                    if (_chatScroller == null) _chatScroller = FindVisualChild<ScrollViewer>(_chatList);
                    if (container != null && _chatScroller != null)
                    {
                        Point point = container.TransformToAncestor(_chatScroller).Transform(new Point(0, 0));
                        double offset = _chatScroller.VerticalOffset + point.Y - (center ? Math.Max(0, (_chatScroller.ViewportHeight - container.ActualHeight) / 2) : 0);
                        _chatScroller.ScrollToVerticalOffset(Math.Max(0, offset));
                        _chatAnchorSequence = item.Sequence;
                        _chatAnchorY = center ? Math.Max(0, (_chatScroller.ViewportHeight - container.ActualHeight) / 2) : 0;
                        _holdingChatAnchor = true;
                    }
                }
                catch { }
            }), DispatcherPriority.Loaded).Task;
        }

        private void ReleaseChatAnchor() { _holdingChatAnchor = false; _chatAnchorSequence = -1; }

        private void ChatLayoutUpdated(object sender, EventArgs e)
        {
            if (!_holdingChatAnchor || _chatAnchorScheduled || _chatScroller == null) return;
            _chatAnchorScheduled = true;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                _chatAnchorScheduled = false;
                if (!_holdingChatAnchor || _chatScroller == null) return;
                MessageItem item = _messages.FirstOrDefault(delegate(MessageItem value) { return value.Sequence == _chatAnchorSequence; });
                ListBoxItem container = item == null ? null : _chatList.ItemContainerGenerator.ContainerFromItem(item) as ListBoxItem;
                if (container == null) return;
                try
                {
                    Point point = container.TransformToAncestor(_chatScroller).Transform(new Point(0, 0));
                    double delta = point.Y - _chatAnchorY;
                    double next = Math.Max(0, Math.Min(_chatScroller.ScrollableHeight, _chatScroller.VerticalOffset + delta));
                    if (Math.Abs(next - _chatScroller.VerticalOffset) > 0.75) _chatScroller.ScrollToVerticalOffset(next);
                }
                catch { }
            }), DispatcherPriority.Render);
        }

        private async void MessageJumpRequested(object sender, PayloadRoutedEventArgs e)
        {
            if (_repository == null) return;
            long telegramId = Convert.ToInt64(e.Payload, CultureInfo.InvariantCulture);
            ArchiveRepository repository = _repository;
            long sequence = await Task.Run(delegate { return repository.SequenceForTelegramId(telegramId); });
            if (sequence >= 0) JumpToSequence(sequence);
        }

        private void SearchTextChanged(object sender, TextChangedEventArgs e)
        {
            _searchTimer.Stop();
            _searchGeneration++;
            _loadingSearch = false;
            _searchExhausted = false;
            _searchBefore = -1;
            _activeSearchQuery = "";
            string query = _searchBox.Text.Trim();
            if (query.Length == 0)
            {
                _searchSummary.Visibility = Visibility.Collapsed;
                _searchResults.Clear();
                _searchList.Visibility = Visibility.Collapsed;
                _archiveList.Visibility = Visibility.Visible;
                return;
            }
            _archiveList.Visibility = Visibility.Collapsed;
            _searchList.Visibility = Visibility.Visible;
            _searchSummary.Visibility = Visibility.Visible;
            _searchTotal.Text = "Поиск…";
            _searchSenders.Text = "";
            _searchTimer.Start();
        }

        private async void SearchTimerTick(object sender, EventArgs e)
        {
            _searchTimer.Stop();
            await LoadSearchPageAsync(true);
        }

        private async Task LoadSearchPageAsync(bool reset)
        {
            if (_repository == null || _loadingSearch) return;
            string query = _searchBox.Text.Trim();
            if (query.Length == 0) return;
            if (reset)
            {
                _searchResults.Clear();
                _searchBefore = -1;
                _searchExhausted = false;
                _activeSearchQuery = query;
            }
            if (_searchExhausted || !String.Equals(query, _activeSearchQuery, StringComparison.Ordinal)) return;
            _loadingSearch = true;
            int searchGeneration = _searchGeneration;
            int archiveGeneration = _archiveGeneration;
            long before = _searchBefore;
            ArchiveRepository repository = _repository;
            try
            {
                List<SearchResultItem> results = await Task.Run(delegate { return repository.Search(query, 250, before); });
                if (searchGeneration != _searchGeneration || archiveGeneration != _archiveGeneration || !String.Equals(query, _searchBox.Text.Trim(), StringComparison.Ordinal)) return;
                foreach (SearchResultItem item in results) _searchResults.Add(item);
                if (results.Count > 0) _searchBefore = results[results.Count - 1].Sequence;
                _searchExhausted = results.Count < 250;
                if (reset)
                {
                    SearchStatistics statistics = await Task.Run(delegate { return repository.SearchCounts(query); });
                    if (searchGeneration != _searchGeneration || archiveGeneration != _archiveGeneration) return;
                    _searchTotal.Text = "Найдено сообщений: " + statistics.Total.ToString("N0", CultureInfo.GetCultureInfo("ru-RU"));
                    _searchSenders.Text = String.Join(" · ", statistics.Senders.Select(delegate(SenderSearchCount value)
                        { return value.Sender + ": " + value.Count.ToString("N0", CultureInfo.GetCultureInfo("ru-RU")); }).ToArray());
                }
            }
            catch (Exception error)
            {
                _searchExhausted = true;
                if (searchGeneration == _searchGeneration) _searchTotal.Text = "Не удалось выполнить поиск";
                PlaybackDiagnostics.Write("search: " + error.Message);
            }
            finally { if (searchGeneration == _searchGeneration) _loadingSearch = false; }
        }

        private async void SearchScrolled(object sender, ScrollChangedEventArgs e)
        {
            ScrollViewer source = e.OriginalSource as ScrollViewer;
            if (source != null) _searchScroller = source;
            if (_searchScroller == null || _loadingSearch || _searchExhausted) return;
            double distance = _searchScroller.ExtentHeight - _searchScroller.ViewportHeight - _searchScroller.VerticalOffset;
            if (distance < 600) await LoadSearchPageAsync(false);
        }

        private void SearchJumpRequested(object sender, PayloadRoutedEventArgs e)
        {
            JumpToSequence(Convert.ToInt64(e.Payload, CultureInfo.InvariantCulture));
        }

        private void SearchPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            DependencyObject source = e.OriginalSource as DependencyObject;
            ListBoxItem container = source == null ? null : ItemsControl.ContainerFromElement(_searchList, source) as ListBoxItem;
            SearchResultItem item = container == null ? null : container.DataContext as SearchResultItem;
            if (item == null) return;
            e.Handled = true;
            JumpToSequence(item.Sequence);
        }

        private void ThemeChanged(bool light)
        {
            Ui.ApplyTheme(light);
            ApplyControlPalette();
            ApplyCalendarPalette();
            ApplyWindowChrome();
            _settings.Theme = light ? "Light" : "Dark";
            Background = Ui.Window;
            Foreground = Ui.Text;
            if (_wallpaper != null) _wallpaper.Background = Ui.ChatWallpaper(light);
            SaveSettings();
        }

        private void ApplyCalendarPalette()
        {
            if (_calendarShell != null)
            {
                _calendarShell.Background = Ui.Surface;
                _calendarShell.BorderBrush = Ui.Line;
            }
            if (_datePopup != null && _datePopup.IsOpen) RenderCalendarMonth();
        }

        private async void RenameArchive(object sender, RoutedEventArgs e)
        {
            if (_repository == null || _currentArchive == null) return;
            string name = TextPrompt.Show(this, "Переименовать собеседника", "Имя изменится только в TeleArchive.", _repository.EffectiveName);
            if (String.IsNullOrWhiteSpace(name)) return;
            _currentArchive.DisplayName = name.Trim();
            _repository.SetDisplayName(_currentArchive.DisplayName);
            long focus = _messages.Count > 0 ? _messages[_messages.Count / 2].Sequence : _repository.Meta.LastSequence;
            UpdateHeader();
            ArchiveRepository repository = _repository;
            List<SearchResultItem> pinned = await Task.Run(delegate { return repository.PinnedMessages(); });
            if (repository == _repository) SetPinnedMessages(pinned);
            RefreshArchiveList();
            SaveSettings();
            JumpToSequence(focus);
            if (_searchBox.Text.Trim().Length > 0) { _searchGeneration++; _searchTimer.Start(); }
        }

        private void OpenMedia()
        {
            OpenMedia(_mediaFilter);
        }

        private void OpenMedia(string filter)
        {
            if (_repository == null) return;
            if (!String.IsNullOrWhiteSpace(filter)) _mediaFilter = filter;
            if (_profilePanel != null) _profilePanel.Visibility = Visibility.Collapsed;
            _mediaPanel.Visibility = Visibility.Visible;
            _sidebarRequested = false;
            LayoutColumns();
            foreach (Button tab in _mediaTabs.Children)
            {
                bool active = (string)tab.Tag == _mediaFilter;
                Ui.SelectTab(tab, active);
                if (active) tab.Dispatcher.BeginInvoke(new Action(delegate { tab.BringIntoView(); }), DispatcherPriority.Loaded);
            }
            LoadMedia(true);
        }

        private void CloseMedia()
        {
            if (_mediaPanel == null) return;
            _mediaPanel.Visibility = Visibility.Collapsed;
            LayoutColumns();
        }

        private void BackFromMedia()
        {
            if (_mediaPanel != null) _mediaPanel.Visibility = Visibility.Collapsed;
            if (_profilePanel != null && _repository != null)
            {
                _profilePanel.Visibility = Visibility.Visible;
                LayoutColumns();
            }
            else LayoutColumns();
        }

        private void ToggleProfilePanel()
        {
            if (_repository == null || _profilePanel == null) return;
            if (_profilePanel.Visibility == Visibility.Visible) CloseProfilePanel();
            else OpenProfilePanel();
        }

        private async void OpenProfilePanel()
        {
            if (_repository == null || _profilePanel == null) return;
            if (_mediaPanel != null) _mediaPanel.Visibility = Visibility.Collapsed;
            _profilePanel.Visibility = Visibility.Visible;
            _sidebarRequested = false;
            LayoutColumns();
            if (_profileName != null) EmojiText.Set(_profileName, _repository.EffectiveName, 18);
            if (_profileStatus != null) _profileStatus.Text = Ui.MessageCountText(_repository.Meta.MessageCount);
            ArchiveRepository repository = _repository;
            int generation = _archiveGeneration;
            string[] filters = { "photo", "video", "round", "animation", "voice", "audio", "file", "sticker" };
            int[] counts;
            try
            {
                counts = await Task.Run(delegate
                {
                    int[] values = new int[filters.Length];
                    for (int index = 0; index < filters.Length; index++) values[index] = repository.CountMedia(filters[index]);
                    return values;
                });
            }
            catch { counts = new int[filters.Length]; }
            if (generation != _archiveGeneration || repository != _repository || _profileCategories == null) return;
            _profileCategories.Children.Clear();
            string[] icons = { "media_photo@2x.png", "media_video@2x.png", "media_video@2x.png", "section_stories@2x.png", "media_voice@2x.png", "media_music@2x.png", "media_file@2x.png", "section_other@2x.png" };
            string[] titles = { "Фотографии", "Видео", "Видеосообщения", "GIF", "Голосовые сообщения", "Аудиофайлы", "Файлы", "Стикеры" };
            for (int index = 0; index < filters.Length; index++)
                _profileCategories.Children.Add(ProfileCategory(icons[index], titles[index], filters[index], counts[index]));
        }

        private void CloseProfilePanel()
        {
            if (_profilePanel != null) _profilePanel.Visibility = Visibility.Collapsed;
            LayoutColumns();
        }

        private async void LoadMedia(bool reset)
        {
            if (_repository == null) return;
            if (_loadingMedia)
            {
                if (reset) _mediaReloadPending = true;
                return;
            }
            if (reset)
            {
                UpdateMediaTitle();
                _emptyMedia.Visibility = Visibility.Collapsed;
                _mediaRows.Clear();
                _mediaItems.Clear();
                if (_mediaDatePill != null) _mediaDatePill.Visibility = Visibility.Collapsed;
                _mediaBefore = -1;
                _mediaExhausted = false;
            }
            if (_mediaExhausted) return;
            _loadingMedia = true;
            ArchiveRepository repository = _repository;
            int generation = _archiveGeneration;
            string filter = _mediaFilter;
            long before = _mediaBefore;
            try
            {
                List<MediaItem> items = await Task.Run(delegate { return repository.Media(filter, before, 180); });
                if (generation != _archiveGeneration || filter != _mediaFilter) return;
                if (items.Count == 0)
                {
                    _mediaExhausted = true;
                    if (_mediaItems.Count == 0) _emptyMedia.Visibility = Visibility.Visible;
                    return;
                }
                _mediaBefore = items[items.Count - 1].Sequence;
                _mediaExhausted = items.Count < 180;
                foreach (MediaItem item in items) _mediaItems.Add(item);
                AppendMediaRows(items);
                UpdateMediaTitle();
            }
            finally
            {
                _loadingMedia = false;
                if (_mediaReloadPending)
                {
                    _mediaReloadPending = false;
                    LoadMedia(true);
                }
            }
        }

        private void AppendMediaRows(IEnumerable<MediaItem> items)
        {
            int columns = _mediaFilter == "voice" || _mediaFilter == "audio" ? 1 : _mediaColumns;
            MediaRow row = null;
            foreach (MediaItem item in items)
            {
                if (row == null || row.Items.Count >= columns)
                {
                    row = new MediaRow { Columns = columns };
                    _mediaRows.Add(row);
                }
                row.Items.Add(item);
            }
        }

        private void RebuildMediaRows()
        {
            double offset = _mediaScroller == null ? 0 : _mediaScroller.VerticalOffset;
            _mediaRows.Clear();
            AppendMediaRows(_mediaItems);
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (_mediaScroller != null) _mediaScroller.ScrollToVerticalOffset(offset);
            }), DispatcherPriority.Loaded);
        }

        private void SetMediaColumns(int value)
        {
            int columns = Math.Max(2, Math.Min(8, value));
            if (columns == _mediaColumns) return;
            _mediaColumns = columns;
            _settings.MediaColumns = columns;
            RebuildMediaRows();
            UpdateMediaTitle();
            SaveSettings();
        }

        private void UpdateMediaTitle()
        {
            string name;
            switch (_mediaFilter)
            {
                case "photo": name = "Фото"; break;
                case "video": name = "Видео"; break;
                case "round": name = "Видеосообщения"; break;
                case "animation": name = "GIF-анимации"; break;
                case "voice": name = "Голосовые сообщения"; break;
                case "audio": name = "Музыка"; break;
                case "file": name = "Файлы"; break;
                case "sticker": name = "Стикеры"; break;
                default: name = "Медиа"; break;
            }
            string zoom = (_mediaFilter == "photo" || _mediaFilter == "video") ? " · " + _mediaColumns + " в ряд · щипок/CTRL+колесо" : "";
            _mediaTitle.Text = name;
            _mediaTitle.ToolTip = name + " · новые сверху" + zoom;
        }

        private void MediaScrolled(object sender, ScrollChangedEventArgs e)
        {
            ScrollViewer source = e.OriginalSource as ScrollViewer;
            if (source != null) _mediaScroller = source;
            if (_mediaScroller == null) return;
            if (Math.Abs(e.VerticalChange) > .1) UpdateMediaScrollDate();
            if (_loadingMedia || _mediaExhausted) return;
            double distance = _mediaScroller.ExtentHeight - _mediaScroller.ViewportHeight - _mediaScroller.VerticalOffset;
            if (distance < 500) LoadMedia(false);
        }

        private void UpdateMediaScrollDate()
        {
            if (_mediaList == null || _mediaDatePill == null || _mediaItems.Count == 0) return;
            MediaItem visible = null;
            double[] heights = { 12, 36, 72, 120 };
            double[] widths = { 0.18, 0.50, 0.82 };
            foreach (double y in heights)
            {
                foreach (double x in widths)
                {
                    try
                    {
                        DependencyObject hit = _mediaList.InputHitTest(new Point(_mediaList.ActualWidth * x, Math.Min(y, Math.Max(0, _mediaList.ActualHeight - 1)))) as DependencyObject;
                        ListBoxItem container = hit == null ? null : ItemsControl.ContainerFromElement(_mediaList, hit) as ListBoxItem;
                        MediaRow row = container == null ? null : container.DataContext as MediaRow;
                        if (row != null && row.Items.Count > 0) { visible = row.Items[0]; break; }
                    }
                    catch { }
                }
                if (visible != null) break;
            }
            if (visible == null || visible.Date == DateTime.MinValue) return;
            _mediaDateText.Text = visible.Date.ToString("d MMMM yyyy, HH:mm", CultureInfo.GetCultureInfo("ru-RU"));
            _mediaDatePill.Visibility = Visibility.Visible;
            _mediaDateTimer.Stop();
            _mediaDateTimer.Start();
        }

        private async void PlaybackRequested(object sender, PayloadRoutedEventArgs e)
        {
            PlaybackActionRequest request = e.Payload as PlaybackActionRequest;
            if (request == null || request.Message == null) return;
            if (request.DetachOnly)
            {
                UnregisterPlaybackVisual(request);
                return;
            }
            RegisterPlaybackVisual(request);
            if (request.AttachOnly)
            {
                if (_playbackItem != null && _playbackItem.Sequence == request.Message.Sequence)
                {
                    SetLinkedVisual(request);
                    SyncRegisteredPlaybackVisuals(request.Message.Sequence);
                    await Dispatcher.InvokeAsync(new Action(UpdateRoundMiniPlayerVisibility), DispatcherPriority.Loaded).Task;
                }
                return;
            }
            if (request.SeekRequested)
            {
                bool started = _playbackItem == null || _playbackItem.Sequence != request.Message.Sequence;
                if (started)
                {
                    MessageItem seekMessage = request.Message;
                    await StartPlaybackAsync(new MediaItem
                    {
                        Sequence = seekMessage.Sequence, TelegramId = seekMessage.TelegramId, DateText = seekMessage.DateText,
                        MediaPath = seekMessage.MediaPath, AbsoluteMediaPath = seekMessage.AbsoluteMediaPath,
                        ThumbnailPath = seekMessage.ThumbnailPath, AbsoluteThumbnailPath = seekMessage.AbsoluteThumbnailPath,
                        FileName = seekMessage.FileName, MimeType = seekMessage.MimeType, MediaType = seekMessage.MediaType,
                        Duration = seekMessage.Duration, MediaWidth = seekMessage.MediaWidth, MediaHeight = seekMessage.MediaHeight,
                        FromName = seekMessage.FromName, Outgoing = seekMessage.Outgoing
                    }, request.SeekFraction);
                }
                if (_playbackItem != null && _playbackItem.Sequence == request.Message.Sequence)
                {
                    SetLinkedVisual(request);
                    if (!started || !request.SeekFraction.HasValue) SeekPlayback(request.SeekFraction.HasValue && _pcmPlayback != null
                        ? PlaybackGeometry.AtFraction(_pcmPlayback.Duration, request.SeekFraction.Value) : request.SeekPosition, request.Play);
                    SyncLinkedVisual(request);
                }
                return;
            }
            if (!request.Play)
            {
                if (_playbackItem != null && _playbackItem.Sequence == request.Message.Sequence)
                {
                    SetLinkedVisual(request);
                    PausePlayback();
                }
                return;
            }
            if (_playbackItem != null && _playbackItem.Sequence == request.Message.Sequence)
            {
                SetLinkedVisual(request);
                ResumePlayback();
                return;
            }
            MessageItem message = request.Message;
            await StartPlaybackAsync(new MediaItem
            {
                Sequence = message.Sequence, TelegramId = message.TelegramId, DateText = message.DateText,
                MediaPath = message.MediaPath, AbsoluteMediaPath = message.AbsoluteMediaPath,
                ThumbnailPath = message.ThumbnailPath, AbsoluteThumbnailPath = message.AbsoluteThumbnailPath,
                FileName = message.FileName, MimeType = message.MimeType, MediaType = message.MediaType,
                Duration = message.Duration, MediaWidth = message.MediaWidth, MediaHeight = message.MediaHeight,
                FromName = message.FromName, Outgoing = message.Outgoing
            });
            if (_playbackItem != null && _playbackItem.Sequence == message.Sequence)
            {
                SetLinkedVisual(request);
                SyncLinkedVisual(request);
            }
        }

        private async Task StartPlaybackAsync(MediaItem requested, double? initialFraction = null)
        {
            if (requested == null || String.IsNullOrWhiteSpace(requested.AbsoluteMediaPath) || !File.Exists(requested.AbsoluteMediaPath))
            {
                MessageBox.Show(this, "Медиафайл не найден рядом с result.json.", "Не удалось воспроизвести", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            int playbackRequest = ++_playbackRequestGeneration;
            ArchiveRepository repository = _repository;
            int generation = _archiveGeneration;
            List<MediaItem> items = null;
            if (repository != null && requested.Sequence >= 0)
            {
                try { items = await Task.Run(delegate { return repository.PlaybackAround(requested.Sequence, 500); }); }
                catch { items = null; }
                if (generation != _archiveGeneration || playbackRequest != _playbackRequestGeneration) return;
            }
            if (items == null) items = new List<MediaItem>();
            int index = items.FindIndex(delegate(MediaItem item) { return item.Sequence == requested.Sequence; });
            if (index < 0)
            {
                items.Add(requested);
                items.Sort(delegate(MediaItem left, MediaItem right) { return left.Sequence.CompareTo(right.Sequence); });
                index = items.FindIndex(delegate(MediaItem item) { return item.Sequence == requested.Sequence; });
            }
            _playbackQueue.Clear();
            _playbackQueue.AddRange(items);
            _playbackIndex = Math.Max(0, index);
            if (_playbackItem == null || _playbackItem.Sequence != requested.Sequence) ClearLinkedVisual(true);
            await PrepareAndPlayPlaybackItemAsync(_playbackQueue[_playbackIndex], initialFraction);
        }

        private async Task PrepareAndPlayPlaybackItemAsync(MediaItem item, double? initialFraction = null)
        {
            if (item == null || String.IsNullOrWhiteSpace(item.AbsoluteMediaPath) || !File.Exists(item.AbsoluteMediaPath)) return;
            int generation = ++_playbackLoadGeneration;
            StopPlaybackEngine();
            _playbackItem = item;
            _playbackSourcePath = item.AbsoluteMediaPath;
            _playbackPlaying = false;
            _playbackOpening = true;
            _playbackOpened = false;
            _hasPlaybackPendingSeek = false;
            _playbackSeekGeneration++;
            _playbackBar.Visibility = Visibility.Visible;
            _playbackToggle.Content = Ui.TransportIcon(Ui.PlayGlyph);
            UpdatePlaybackDescription();
            _playbackDetails.Text = "Декодирование аудио…";
            UpdateRegisteredPlaybackProgress(item.Sequence, TimeSpan.Zero, false);
            try
            {
                Task<string> audio = PcmAudioCache.PrepareAsync(item.AbsoluteMediaPath);
                Task<string> video = String.Equals(item.MediaType, "video_message", StringComparison.OrdinalIgnoreCase)
                    ? PrepareRoundVideoAsync(item.AbsoluteMediaPath) : Task.FromResult<string>(null);
                string sourcePath = await audio;
                if (generation != _playbackLoadGeneration) return;
                _roundVideoPath = video.IsCompleted ? video.Result : item.AbsoluteMediaPath;
                PlayPlaybackItem(item, sourcePath, initialFraction);
                if (item.MediaType == "video_message" && String.Equals(_roundVideoPath, item.AbsoluteMediaPath, StringComparison.OrdinalIgnoreCase))
                    UpgradeRoundVideoAsync(video, item, generation);
                PrefetchNextPlayback();
            }
            catch (Exception error)
            {
                if (generation != _playbackLoadGeneration) return;
                PlaybackDiagnostics.Write("audio start: " + error);
                PlaybackUnavailable();
                _playbackDetails.Text = "Не удалось открыть аудио. Подробности: playback.log";
            }
        }

        private async Task<string> PrepareRoundVideoAsync(string path)
        {
            try { return await VideoProxyCache.PrepareAsync(path, true); }
            catch (Exception error) { PlaybackDiagnostics.Write("round proxy: " + error); return path; }
        }

        private async void UpgradeRoundVideoAsync(Task<string> preparation, MediaItem item, int generation)
        {
            RoundVideoSession candidate = null;
            try
            {
                string path = await preparation;
                if (generation != _playbackLoadGeneration || _playbackItem == null || _playbackItem.Sequence != item.Sequence
                    || String.Equals(path, item.AbsoluteMediaPath, StringComparison.OrdinalIgnoreCase)) return;
                candidate = new RoundVideoSession(path);
                TaskCompletionSource<bool> opened = new TaskCompletionSource<bool>();
                candidate.Opened += delegate { opened.TrySetResult(true); };
                candidate.Failed += delegate { opened.TrySetResult(false); };
                Task completed = await Task.WhenAny(opened.Task, Task.Delay(3000));
                if (completed != opened.Task || !opened.Task.Result || generation != _playbackLoadGeneration
                    || _playbackCompletedGeneration == generation || _playbackItem == null || _playbackItem.Sequence != item.Sequence || _pcmPlayback == null) return;
                RoundVideoSession previous = _roundVideo;
                candidate.SetState(_pcmPlayback.Position, _playbackPlaying, SelectedPlaybackRate(), true);
                _roundVideo = candidate; _roundVideoPath = path; candidate = null;
                SyncRegisteredPlaybackVisuals(item.Sequence); UpdateRoundMiniPlayerVisibility();
                if (previous != null) previous.Dispose();
            }
            catch (Exception error) { PlaybackDiagnostics.Write("round upgrade: " + error); }
            finally { if (candidate != null) candidate.Dispose(); }
        }

        private void PrefetchNextPlayback()
        {
            int index = FindPlayablePlaybackIndex(_playbackIndex + 1, 1);
            if (index < 0) return;
            MediaItem next = _playbackQueue[index];
            Task.Run(async delegate
            {
                try
                {
                    await PcmAudioCache.PrepareAsync(next.AbsoluteMediaPath);
                    if (next.MediaType == "video_message") await VideoProxyCache.PrepareAsync(next.AbsoluteMediaPath, true);
                }
                catch (Exception error) { PlaybackDiagnostics.Write("next media preparation: " + error.Message); }
            });
        }

        private void PlayPlaybackItem(MediaItem item, string sourcePath, double? initialFraction = null)
        {
            if (item == null || String.IsNullOrWhiteSpace(item.AbsoluteMediaPath) || !File.Exists(item.AbsoluteMediaPath)) return;
            if (String.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath)) sourcePath = item.AbsoluteMediaPath;
            StopPlaybackEngine();
            _playbackItem = item;
            _playbackSourcePath = sourcePath;
            _playbackTriedWpf = false;
            _playbackTriedModern = false;
            _playbackOpened = false;
            _playbackOpening = true;
            _playbackSeekGeneration++;
            _playbackLastPosition = TimeSpan.Zero;
            _playbackPlaying = true;
            _playbackBar.Visibility = Visibility.Visible;
            _playbackToggle.Content = Ui.TransportIcon(Ui.PauseGlyph);
            if (_roundMiniVideo != null) _roundMiniVideo.LoadPoster(item.AbsoluteThumbnailPath);
            UpdatePlaybackDescription();
            UpdatePlaybackNavigation();
            AttachRegisteredPlaybackVisual(item.Sequence);
            SyncRegisteredPlaybackVisuals(item.Sequence);
            UpdateRoundMiniPlayerVisibility();
            _playbackTimer.Start();

            int generation = _playbackLoadGeneration;
            PcmAudioPlayer player = new PcmAudioPlayer(sourcePath);
            _pcmPlayback = player;
            player.Completed += delegate(int revision)
            {
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (generation == _playbackLoadGeneration && ReferenceEquals(player, _pcmPlayback)
                        && revision == player.Revision && player.HasEnded) PlaybackEnded();
                }));
            };
            player.Failed += delegate(Exception error)
            {
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (generation != _playbackLoadGeneration || !ReferenceEquals(player, _pcmPlayback)) return;
                    PlaybackDiagnostics.Write("audio output: " + error); PlaybackUnavailable();
                }));
            };
            _playbackOpening = false; _playbackOpened = true;
            ApplyPlaybackVolume(); ApplyPlaybackRate();
            if (String.Equals(item.MediaType, "video_message", StringComparison.OrdinalIgnoreCase)) OpenRoundVideoSession();
            if (_hasPlaybackPendingSeek) ApplyPendingPlaybackSeek();
            else if (initialFraction.HasValue) SeekPlayback(PlaybackGeometry.AtFraction(player.Duration, initialFraction.Value), true);
            else player.Play();
            _playbackPlaying = player.IsPlaying;
            SyncRegisteredPlaybackVisuals(item.Sequence);
            UpdatePlaybackUi();
        }

        private void OpenRoundVideoSession()
        {
            if (_roundVideo != null || _playbackItem == null || _playbackItem.MediaType != "video_message") return;
            MediaItem item = _playbackItem;
            int generation = _playbackLoadGeneration;
            RoundVideoSession video = new RoundVideoSession(_roundVideoPath ?? item.AbsoluteMediaPath);
            _roundVideo = video;
            video.Opened += delegate
            {
                if (!ReferenceEquals(video, _roundVideo) || generation != _playbackLoadGeneration) return;
                SyncRoundVideo(true); SyncRegisteredPlaybackVisuals(item.Sequence); UpdateRoundMiniPlayerVisibility();
            };
            video.Failed += delegate(Exception error)
            {
                if (ReferenceEquals(video, _roundVideo)) PlaybackDiagnostics.Write("round frames: " + error);
            };
        }

        private async void VerifyPlaybackOpened(int generation)
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                await Task.Delay(2400);
                if (generation != _playbackLoadGeneration || _playbackItem == null || !_playbackOpening || _playbackOpened) return;
                PlaybackDiagnostics.Write("open timeout; engine=" + (_playbackModern ? "Windows.Media.Playback" : "WPF MediaElement")
                    + "; source=" + Path.GetFileName(_playbackSourcePath ?? ""));
                if (_playbackModern)
                {
                    PlaybackModernFailed();
                }
                else
                {
                    try { _playbackMedia.Stop(); _playbackMedia.Source = null; } catch { }
                    if (!StartModernPlayback()) PlaybackUnavailable();
                }
            }
        }

        private void StartWpfPlayback()
        {
            if (_playbackItem == null || _playbackTriedWpf) return;
            _playbackTriedWpf = true;
            _playbackModern = false;
            try
            {
                _playbackMedia.Source = new Uri(_playbackSourcePath, UriKind.Absolute);
                _playbackMedia.Volume = _playbackVolume.Value;
                _playbackMedia.SpeedRatio = SelectedPlaybackRate();
                _playbackMedia.Play();
            }
            catch
            {
                if (!StartModernPlayback()) PlaybackUnavailable();
            }
        }

        private bool StartModernPlayback()
        {
            if (_playbackItem == null || _playbackTriedModern) return false;
            _playbackTriedModern = true;
            try
            {
                if (_modernPlayback != null) { _modernPlayback.Dispose(); _modernPlayback = null; }
                _modernPlayback = new ModernAudioPlayer();
                if (!_modernPlayback.Available) { _modernPlayback.Dispose(); _modernPlayback = null; return false; }
                _modernPlayback.Opened += delegate
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        if (!_playbackModern || _modernPlayback == null) return;
                        _playbackOpening = false; _playbackOpened = true;
                        _playbackPlaying = _hasPlaybackPendingSeek ? _playbackPendingSeekResume : true;
                        ApplyPlaybackVolume(); ApplyPlaybackRate();
                        bool pendingSeek = _hasPlaybackPendingSeek;
                        ApplyPendingPlaybackSeek();
                        if (!pendingSeek) _modernPlayback.Play();
                        UpdatePlaybackUi();
                    }));
                };
                _modernPlayback.Ended += delegate { Dispatcher.BeginInvoke(new Action(PlaybackEnded)); };
                _modernPlayback.Failed += delegate { Dispatcher.BeginInvoke(new Action(PlaybackModernFailed)); };
                _playbackModern = true;
                if (!_modernPlayback.Open(_playbackSourcePath))
                {
                    _modernPlayback.Dispose(); _modernPlayback = null; _playbackModern = false; return false;
                }
                ApplyPlaybackVolume(); ApplyPlaybackRate();
                return true;
            }
            catch
            {
                if (_modernPlayback != null) { _modernPlayback.Dispose(); _modernPlayback = null; }
                _playbackModern = false;
                return false;
            }
        }

        private void PlaybackMediaOpened(object sender, RoutedEventArgs e) { }

        private void PlaybackMediaFailed(object sender, ExceptionRoutedEventArgs e) { }

        private void PlaybackModernFailed()
        {
            if (!_playbackModern || _playbackItem == null) return;
            if (_modernPlayback != null) { _modernPlayback.Dispose(); _modernPlayback = null; }
            _playbackModern = false;
            if (!_playbackTriedWpf) StartWpfPlayback(); else PlaybackUnavailable();
        }

        private void PlaybackUnavailable()
        {
            StopPlaybackEngine();
            _playbackOpening = false;
            _playbackOpened = false;
            _playbackPlaying = false;
            _playbackToggle.Content = Ui.TransportIcon(Ui.PlayGlyph);
            _playbackDetails.Text = "Windows не смог декодировать этот файл";
            _playbackTimer.Stop();
            if (_playbackItem != null) StopRegisteredPlaybackVisuals(_playbackItem.Sequence);
            UpdateRoundMiniPlayerVisibility();
        }

        private async void PlaybackEnded()
        {
            if (_playbackItem == null || _playbackAdvancing || _playbackCompletedGeneration == _playbackLoadGeneration) return;
            _playbackCompletedGeneration = _playbackLoadGeneration;
            _playbackAdvancing = true;
            _playbackPlaying = false;
            if (_roundVideo != null) { _roundVideo.Dispose(); _roundVideo = null; }
            if (_roundMiniVideo != null) _roundMiniVideo.StopFromPlayer();
            try
            {
                int nextIndex = FindPlayablePlaybackIndex(_playbackIndex + 1, 1);
                if (_playbackIndex >= 0 && nextIndex >= 0)
                {
                    ClearLinkedVisual(true);
                    _playbackIndex = nextIndex;
                    await PrepareAndPlayPlaybackItemAsync(_playbackQueue[_playbackIndex]);
                    return;
                }
                _playbackPlaying = false;
                _playbackToggle.Content = Ui.TransportIcon(Ui.PlayGlyph);
                _playbackTimer.Stop();
                try
                {
                    if (_pcmPlayback != null) _pcmPlayback.Seek(TimeSpan.Zero, false);
                    else if (_playbackModern && _modernPlayback != null) _modernPlayback.Position = TimeSpan.Zero;
                    else _playbackMedia.Position = TimeSpan.Zero;
                }
                catch { }
                UpdatePlaybackUi();
                ClearLinkedVisual(true);
            }
            finally { _playbackAdvancing = false; }
        }

        private void TogglePlayback()
        {
            if (_playbackItem == null) return;
            if (_playbackPlaying) PausePlayback(); else ResumePlayback();
        }

        private void PausePlayback()
        {
            if (_playbackItem == null) return;
            try
            {
                if (_pcmPlayback != null) { _pcmPlayback.Pause(); SyncRoundVideo(); }
                else if (_playbackModern && _modernPlayback != null) _modernPlayback.Pause();
                else _playbackMedia.Pause();
            }
            catch { }
            _playbackPlaying = false;
            SyncRoundVideo();
            _playbackToggle.Content = Ui.TransportIcon(Ui.PlayGlyph);
            PauseRegisteredPlaybackVisuals(_playbackItem.Sequence);
            UpdatePlaybackUi();
        }

        private void ResumePlayback()
        {
            if (_playbackItem == null || !_playbackOpened) return;
            _playbackCompletedGeneration = -1;
            try
            {
                if (_pcmPlayback != null)
                {
                    if (_pcmPlayback.HasEnded || _pcmPlayback.Position >= _pcmPlayback.Duration) _pcmPlayback.Seek(TimeSpan.Zero, false);
                    _pcmPlayback.Play();
                }
                else if (_playbackModern && _modernPlayback != null) _modernPlayback.Play();
                else _playbackMedia.Play();
            }
            catch { }
            _playbackPlaying = true;
            OpenRoundVideoSession();
            SyncRoundVideo();
            if (_playbackItem.MediaType == "video_message") SyncRegisteredPlaybackVisuals(_playbackItem.Sequence);
            _playbackToggle.Content = Ui.TransportIcon(Ui.PauseGlyph);
            _playbackTimer.Start();
            ResumeRegisteredPlaybackVisuals(_playbackItem.Sequence);
        }

        private async void MovePlayback(int direction)
        {
            _playbackRequestGeneration++;
            int index = FindPlayablePlaybackIndex(_playbackIndex + direction, direction);
            if (index < 0) return;
            ClearLinkedVisual(true);
            _playbackIndex = index;
            await PrepareAndPlayPlaybackItemAsync(_playbackQueue[index]);
        }

        private void StopPlayback(bool closeBar)
        {
            _playbackRequestGeneration++;
            _playbackTimer.Stop();
            if (_playbackRatePopup != null) _playbackRatePopup.IsOpen = false;
            if (_playbackVolumePopup != null) _playbackVolumePopup.IsOpen = false;
            _playbackSeekGeneration++;
            _playbackLoadGeneration++;
            ClearLinkedVisual(true);
            StopPlaybackEngine();
            _playbackQueue.Clear();
            _playbackItem = null;
            _playbackSourcePath = null;
            _playbackIndex = -1;
            _playbackOpened = false;
            _playbackOpening = false;
            _hasPlaybackPendingSeek = false;
            _playbackLastPosition = TimeSpan.Zero;
            _playbackPlaying = false;
            if (_playbackToggle != null) _playbackToggle.Content = Ui.TransportIcon(Ui.PlayGlyph);
            if (_roundMiniPlayer != null) _roundMiniPlayer.Visibility = Visibility.Collapsed;
            if (closeBar && _playbackBar != null) _playbackBar.Visibility = Visibility.Collapsed;
        }

        private void StopPlaybackEngine()
        {
            if (_roundVideo != null) { _roundVideo.Dispose(); _roundVideo = null; }
            if (_roundMiniVideo != null) _roundMiniVideo.StopFromPlayer();
            if (_pcmPlayback != null) { _pcmPlayback.Dispose(); _pcmPlayback = null; }
            try { if (_playbackMedia != null) { _playbackMedia.Stop(); _playbackMedia.Source = null; } } catch { }
            if (_modernPlayback != null)
            {
                try { _modernPlayback.Dispose(); } catch { }
                _modernPlayback = null;
            }
            _playbackModern = false;
        }

        private void UpdatePlaybackDescription()
        {
            if (_playbackItem == null) return;
            bool personal = _repository != null && _repository.Meta != null &&
                (_repository.Meta.Type ?? "").IndexOf("personal", StringComparison.OrdinalIgnoreCase) >= 0;
            string sender = _playbackItem.Outgoing ? "Вы" : (personal ? _repository.EffectiveName : _playbackItem.FromName);
            if (String.IsNullOrWhiteSpace(sender)) sender = String.IsNullOrWhiteSpace(_playbackItem.FromName) ? "Собеседник" : _playbackItem.FromName;
            _playbackTitle.Text = sender;
            string kind = MediaLabel(_playbackItem.MediaType);
            string date = _playbackItem.Date == DateTime.MinValue ? "" : _playbackItem.Date.ToString("d MMMM yyyy, HH:mm", CultureInfo.GetCultureInfo("ru-RU"));
            string file = (String.Equals(_playbackItem.MediaType, "audio_file", StringComparison.OrdinalIgnoreCase) && !String.IsNullOrWhiteSpace(_playbackItem.FileName)) ? _playbackItem.FileName + " · " : "";
            _playbackDetails.Text = file + date;
            _playbackTitle.ToolTip = sender + " · " + kind + " · " + date;
        }

        private void UpdatePlaybackNavigation()
        {
            if (_playbackPrevious != null) _playbackPrevious.IsEnabled = FindPlayablePlaybackIndex(_playbackIndex - 1, -1) >= 0;
            if (_playbackNext != null) _playbackNext.IsEnabled = FindPlayablePlaybackIndex(_playbackIndex + 1, 1) >= 0;
        }

        private int FindPlayablePlaybackIndex(int start, int direction)
        {
            if (direction == 0) return -1;
            for (int index = start; index >= 0 && index < _playbackQueue.Count; index += direction)
            {
                MediaItem item = _playbackQueue[index];
                if (item != null && !String.IsNullOrWhiteSpace(item.AbsoluteMediaPath) && File.Exists(item.AbsoluteMediaPath)) return index;
            }
            return -1;
        }

        private void UpdatePlaybackUi()
        {
            if (_playbackItem == null || _playbackTime == null) return;
            TimeSpan position = TimeSpan.Zero;
            TimeSpan duration = TimeSpan.Zero;
            try
            {
                if (_hasPlaybackPendingSeek)
                {
                    position = _playbackPendingSeek;
                    if (_pcmPlayback != null) duration = _pcmPlayback.Duration;
                    else if (_playbackModern && _modernPlayback != null) duration = _modernPlayback.Duration;
                    else if (_playbackMedia.NaturalDuration.HasTimeSpan) duration = _playbackMedia.NaturalDuration.TimeSpan;
                }
                else if (_pcmPlayback != null)
                {
                    position = _pcmPlayback.Position;
                    duration = _pcmPlayback.Duration;
                }
                else if (_playbackModern && _modernPlayback != null)
                {
                    position = _modernPlayback.Position;
                    duration = _modernPlayback.Duration;
                }
                else
                {
                    position = _playbackMedia.Position;
                    if (_playbackMedia.NaturalDuration.HasTimeSpan) duration = _playbackMedia.NaturalDuration.TimeSpan;
                }
            }
            catch { }
            if (duration <= TimeSpan.Zero && _playbackItem.Duration > 0) duration = TimeSpan.FromSeconds(_playbackItem.Duration);
            bool reachedModernEnd = duration > TimeSpan.Zero &&
                (position >= duration - TimeSpan.FromMilliseconds(350) || _playbackLastPosition >= duration - TimeSpan.FromMilliseconds(650));
            if (_playbackModern && _modernPlayback != null && _playbackOpened && !_playbackOpening && _playbackPlaying &&
                !_modernPlayback.IsPlaying && reachedModernEnd)
            {
                PlaybackEnded();
                return;
            }
            _playbackLastPosition = position;
            if (_playbackSeek != null)
            {
                double maximum = duration > TimeSpan.Zero ? duration.TotalSeconds : Math.Max(1, _playbackItem.Duration);
                _playbackSeek.Maximum = Math.Max(1, maximum);
                _playbackSeek.IsEnabled = duration > TimeSpan.Zero || _playbackItem.Duration > 0;
                if (!_playbackSeeking) _playbackSeek.Value = Math.Max(0, Math.Min(_playbackSeek.Maximum, position.TotalSeconds));
                else position = TimeSpan.FromSeconds(Math.Max(0, _playbackSeek.Value));
            }
            _playbackTime.Text = FormatPlaybackTime(position);
            _playbackToggle.Content = Ui.TransportIcon(_playbackPlaying ? Ui.PauseGlyph : Ui.PlayGlyph);
            SyncRoundVideo();
            UpdateRegisteredPlaybackProgress(_playbackItem.Sequence, position, _playbackPlaying);
            UpdateRoundMiniPlayerVisibility();
        }

        private void CommitPlaybackSeek()
        {
            if (!_playbackSeeking || _playbackSeek == null) return;
            _playbackSeeking = false;
            SeekPlayback(TimeSpan.FromSeconds(Math.Max(0, _playbackSeek.Value)), null);
        }

        private void SeekPlayback(TimeSpan position, bool? resumeAfter)
        {
            _playbackCompletedGeneration = -1;
            if (position < TimeSpan.Zero) position = TimeSpan.Zero;
            if (_pcmPlayback != null && position > _pcmPlayback.Duration) position = _pcmPlayback.Duration;
            else if (_pcmPlayback == null && _playbackItem != null && _playbackItem.Duration > 0 && position.TotalSeconds > _playbackItem.Duration)
                position = TimeSpan.FromSeconds(_playbackItem.Duration);
            _playbackPendingSeekResume = resumeAfter.HasValue ? resumeAfter.Value : _playbackPlaying;
            _playbackPlaying = _playbackPendingSeekResume;
            if (_playbackToggle != null) _playbackToggle.Content = Ui.TransportIcon(_playbackPlaying ? Ui.PauseGlyph : Ui.PlayGlyph);
            _playbackPendingSeek = position;
            _playbackLastPosition = position;
            _hasPlaybackPendingSeek = true;
            if (_playbackItem != null)
            {
                UpdateRegisteredPlaybackProgress(_playbackItem.Sequence, position, _playbackPlaying);
                SeekRegisteredPlaybackVisuals(_playbackItem.Sequence, position);
            }
            if (!_playbackOpened)
            {
                return;
            }
            BeginVerifiedPlaybackSeek(position, _playbackPendingSeekResume);
        }

        private async void BeginVerifiedPlaybackSeek(TimeSpan position, bool resumeAfter)
        {
            if (_playbackItem == null || !_playbackOpened) return;
            int generation = ++_playbackSeekGeneration;
            long sequence = _playbackItem.Sequence;
            if (_pcmPlayback != null)
            {
                try
                {
                    _pcmPlayback.Seek(position, resumeAfter);
                    _hasPlaybackPendingSeek = false;
                    _playbackPlaying = resumeAfter;
                    SyncRoundVideo(true);
                    SeekRegisteredPlaybackVisuals(sequence, position);
                    SyncRegisteredPlaybackVisuals(sequence);
                    UpdatePlaybackUi();
                    PlaybackDiagnostics.Write("PCM seek: " + position.TotalSeconds.ToString("0.000", CultureInfo.InvariantCulture));
                }
                catch (Exception error) { PlaybackDiagnostics.Write("PCM seek failed: " + error); PlaybackUnavailable(); }
                return;
            }
            try
            {
                if (!resumeAfter)
                {
                    if (_playbackModern && _modernPlayback != null) _modernPlayback.Pause();
                    else if (_playbackMedia != null) _playbackMedia.Pause();
                }
            }
            catch { }
            UpdatePlaybackUi();

            bool confirmed = false;
            bool accepted = false;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                if (generation != _playbackSeekGeneration || _playbackItem == null || _playbackItem.Sequence != sequence) return;
                try
                {
                    if (_playbackModern && _modernPlayback != null) accepted = _modernPlayback.Seek(position);
                    else if (_playbackMedia != null) { _playbackMedia.Position = position; accepted = true; }
                }
                catch { }
                await Task.Delay(attempt == 0 ? 90 : 120);
                if (generation != _playbackSeekGeneration || _playbackItem == null || _playbackItem.Sequence != sequence) return;
                TimeSpan actual = EnginePlaybackPosition();
                if (Math.Abs((actual - position).TotalMilliseconds) <= 850) { confirmed = true; break; }
            }

            if (generation != _playbackSeekGeneration || _playbackItem == null || _playbackItem.Sequence != sequence) return;
            _hasPlaybackPendingSeek = false;
            if (!confirmed)
            {
                TimeSpan actual = EnginePlaybackPosition();
                string engine = _playbackModern ? "Windows.Media.Playback" : "WPF MediaElement";
                string seekState = _playbackModern && _modernPlayback != null
                    ? "; canSeek=" + _modernPlayback.CanSeek.ToString(CultureInfo.InvariantCulture) + "; error=" + _modernPlayback.LastError
                    : "";
                PlaybackDiagnostics.Write("seek failed; engine=" + engine + "; accepted=" + accepted.ToString(CultureInfo.InvariantCulture)
                    + "; requested=" + position.TotalSeconds.ToString("0.000", CultureInfo.InvariantCulture)
                    + "; actual=" + actual.TotalSeconds.ToString("0.000", CultureInfo.InvariantCulture)
                    + "; source=" + Path.GetFileName(_playbackSourcePath ?? "") + seekState);
                _playbackPlaying = false;
                if (_playbackToggle != null) _playbackToggle.Content = Ui.TransportIcon(Ui.PlayGlyph);
                PauseRegisteredPlaybackVisuals(sequence);
                UpdateRegisteredPlaybackProgress(sequence, actual, false);
                UpdatePlaybackUi();
                return;
            }
            _playbackPlaying = resumeAfter;
            if (resumeAfter)
            {
                try
                {
                    if (_playbackModern && _modernPlayback != null) _modernPlayback.Play();
                    else if (_playbackMedia != null) _playbackMedia.Play();
                }
                catch { }
            }
            if (_playbackToggle != null) _playbackToggle.Content = resumeAfter ? Ui.PauseGlyph : Ui.PlayGlyph;
            UpdatePlaybackUi();
        }

        private void ApplyPendingPlaybackSeek()
        {
            if (!_hasPlaybackPendingSeek) return;
            TimeSpan position = _playbackPendingSeek;
            BeginVerifiedPlaybackSeek(position, _playbackPendingSeekResume);
        }

        private TimeSpan EnginePlaybackPosition()
        {
            try
            {
                if (_pcmPlayback != null) return _pcmPlayback.Position;
                if (_playbackModern && _modernPlayback != null) return _modernPlayback.Position;
                if (_playbackMedia != null) return _playbackMedia.Position;
            }
            catch { }
            return TimeSpan.Zero;
        }

        private void ApplyPlaybackVolume()
        {
            if (_playbackVolume == null) return;
            double value = _playbackVolume.Value;
            try
            {
                if (_pcmPlayback != null) { _pcmPlayback.Volume = value; _playbackMedia.Volume = 0; }
                else if (_playbackModern && _modernPlayback != null) _modernPlayback.Volume = value;
                else if (_playbackMedia != null) _playbackMedia.Volume = value;
            }
            catch { }
        }

        private void ApplyPlaybackRate()
        {
            double value = SelectedPlaybackRate();
            try
            {
                if (_pcmPlayback != null) _pcmPlayback.Rate = value;
                else if (_playbackModern && _modernPlayback != null) _modernPlayback.PlaybackRate = value;
                else if (_playbackMedia != null) _playbackMedia.SpeedRatio = value;
                if (_playbackItem != null) RateRegisteredPlaybackVisuals(_playbackItem.Sequence, value);
                SyncRoundVideo(true);
            }
            catch { }
        }

        private void OpenPlaybackRateMenu()
        {
            if (_playbackRateButton == null) return;
            if (_playbackRatePopup != null && _playbackRatePopup.IsOpen) { _playbackRatePopup.IsOpen = false; return; }
            Popup popup = new Popup { AllowsTransparency = true, StaysOpen = false, PlacementTarget = _playbackRateButton,
                Placement = PlacementMode.Relative, HorizontalOffset = _playbackRateButton.ActualWidth - 228,
                VerticalOffset = _playbackRateButton.ActualHeight + 4 };
            popup.Child = new PlaybackRateControl(_playbackRateValue, delegate(double rate)
            {
                _playbackRateValue = rate;
                string label = rate.ToString("0.#", CultureInfo.GetCultureInfo("ru-RU")) + "×";
                _playbackRateButton.Content = Ui.RateIcon(label);
                ApplyPlaybackRate();
            }, delegate { popup.IsOpen = false; });
            _playbackRatePopup = popup; popup.IsOpen = true;
        }

        private void AddPlaybackRateMenuItem(ContextMenu menu, string label, double value)
        {
            MenuItem item = new MenuItem
            {
                Header = (Math.Abs(_playbackRateValue - value) < 0.01 ? "✓  " : "    ") + label,
                Tag = value,
                Background = Ui.Surface2,
                Foreground = Ui.Text,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                Padding = new Thickness(12, 6, 18, 6)
            };
            item.Click += delegate
            {
                _playbackRateValue = Convert.ToDouble(item.Tag, CultureInfo.InvariantCulture);
                _playbackRateButton.Content = label;
                ApplyPlaybackRate();
            };
            menu.Items.Add(item);
        }

        private void RegisterPlaybackVisual(PlaybackActionRequest request)
        {
            if (request == null || request.Message == null || request.VisualKey == null) return;
            List<PlaybackActionRequest> visuals;
            if (!_playbackVisuals.TryGetValue(request.Message.Sequence, out visuals))
            {
                visuals = new List<PlaybackActionRequest>();
                _playbackVisuals[request.Message.Sequence] = visuals;
            }
            visuals.RemoveAll(delegate(PlaybackActionRequest existing) { return ReferenceEquals(existing.VisualKey, request.VisualKey); });
            visuals.Add(request);
        }

        private void UnregisterPlaybackVisual(PlaybackActionRequest request)
        {
            if (request == null || request.Message == null || request.VisualKey == null) return;
            List<PlaybackActionRequest> visuals;
            if (_playbackVisuals.TryGetValue(request.Message.Sequence, out visuals))
            {
                visuals.RemoveAll(delegate(PlaybackActionRequest existing) { return ReferenceEquals(existing.VisualKey, request.VisualKey); });
                if (visuals.Count == 0) _playbackVisuals.Remove(request.Message.Sequence);
            }
            if (ReferenceEquals(_linkedVisualKey, request.VisualKey))
            {
                ClearLinkedVisual(false);
                if (_playbackItem != null && _playbackItem.Sequence == request.Message.Sequence)
                    AttachRegisteredPlaybackVisual(request.Message.Sequence);
            }
        }

        private PlaybackActionRequest[] RegisteredPlaybackVisuals(long sequence)
        {
            List<PlaybackActionRequest> visuals;
            if (!_playbackVisuals.TryGetValue(sequence, out visuals) || visuals.Count == 0) return new PlaybackActionRequest[0];
            return visuals.ToArray();
        }

        private void AttachRegisteredPlaybackVisual(long sequence)
        {
            PlaybackActionRequest[] visuals = RegisteredPlaybackVisuals(sequence);
            if (visuals.Length > 0) SetLinkedVisual(visuals[visuals.Length - 1]);
        }

        private void SyncRegisteredPlaybackVisuals(long sequence)
        {
            TimeSpan position = CurrentPlaybackPosition();
            double rate = SelectedPlaybackRate();
            foreach (PlaybackActionRequest visual in RegisteredPlaybackVisuals(sequence))
            {
                if (_pcmPlayback != null && visual.UpdateDurationVisual != null) visual.UpdateDurationVisual(_pcmPlayback.Duration);
                if (visual.SetVideoSourceVisual != null) visual.SetVideoSourceVisual(_roundVideo == null ? null : _roundVideo.Image);
                if (visual.SyncVisual == null) continue;
                try { visual.SyncVisual(position, _playbackPlaying, rate); } catch { }
            }
        }

        private void UpdateRegisteredPlaybackProgress(long sequence, TimeSpan position, bool playing)
        {
            foreach (PlaybackActionRequest visual in RegisteredPlaybackVisuals(sequence))
            {
                try
                {
                    if (visual.UpdateProgressVisual != null) visual.UpdateProgressVisual(position, playing);
                    else if (visual.SyncVisual != null) visual.SyncVisual(position, playing, SelectedPlaybackRate());
                }
                catch { }
            }
        }

        private void PauseRegisteredPlaybackVisuals(long sequence)
        {
            foreach (PlaybackActionRequest visual in RegisteredPlaybackVisuals(sequence))
            {
                try
                {
                    if (visual.PauseVisual != null) visual.PauseVisual();
                    else if (visual.SyncVisual != null) visual.SyncVisual(CurrentPlaybackPosition(), false, SelectedPlaybackRate());
                }
                catch { }
            }
        }

        private void ResumeRegisteredPlaybackVisuals(long sequence)
        {
            foreach (PlaybackActionRequest visual in RegisteredPlaybackVisuals(sequence))
            {
                try
                {
                    if (visual.ResumeVisual != null) visual.ResumeVisual();
                    else if (visual.SyncVisual != null) visual.SyncVisual(CurrentPlaybackPosition(), true, SelectedPlaybackRate());
                }
                catch { }
            }
        }

        private void StopRegisteredPlaybackVisuals(long sequence)
        {
            foreach (PlaybackActionRequest visual in RegisteredPlaybackVisuals(sequence))
            {
                try { if (visual.StopVisual != null) visual.StopVisual(); } catch { }
            }
        }

        private void RateRegisteredPlaybackVisuals(long sequence, double rate)
        {
            foreach (PlaybackActionRequest visual in RegisteredPlaybackVisuals(sequence))
            {
                try { if (visual.SetVisualRate != null) visual.SetVisualRate(rate); } catch { }
            }
        }

        private void SeekRegisteredPlaybackVisuals(long sequence, TimeSpan position)
        {
            foreach (PlaybackActionRequest visual in RegisteredPlaybackVisuals(sequence))
            {
                try { if (visual.SeekVisual != null) visual.SeekVisual(position); } catch { }
            }
        }

        private void SetLinkedVisual(PlaybackActionRequest request)
        {
            _linkedVisualKey = request.VisualKey;
            _linkedPauseVisual = request.PauseVisual;
            _linkedResumeVisual = request.ResumeVisual;
            _linkedStopVisual = request.StopVisual;
            _linkedRateVisual = request.SetVisualRate;
            _linkedSeekVisual = request.SeekVisual;
            _linkedProgressVisual = request.UpdateProgressVisual;
            if (_linkedRateVisual != null) { try { _linkedRateVisual(SelectedPlaybackRate()); } catch { } }
        }

        private void SyncLinkedVisual(PlaybackActionRequest request)
        {
            if (request == null || request.SyncVisual == null) return;
            try { request.SyncVisual(CurrentPlaybackPosition(), _playbackPlaying, SelectedPlaybackRate()); }
            catch { }
        }

        private TimeSpan CurrentPlaybackPosition()
        {
            try
            {
                if (_hasPlaybackPendingSeek) return _playbackPendingSeek;
                if (_pcmPlayback != null) return _pcmPlayback.Position;
                if (_playbackModern && _modernPlayback != null) return _modernPlayback.Position;
                if (_playbackMedia != null) return _playbackMedia.Position;
            }
            catch { }
            return TimeSpan.Zero;
        }

        private bool IsPlaybackMessageVisible()
        {
            if (_playbackItem == null || _chatList == null || !_chatList.IsVisible || _chatList.ActualHeight <= 0) return false;
            for (int index = 0; index < _messages.Count; index++)
            {
                MessageItem message = _messages[index];
                if (message == null || message.Sequence != _playbackItem.Sequence) continue;
                ListBoxItem container = _chatList.ItemContainerGenerator.ContainerFromIndex(index) as ListBoxItem;
                if (container == null || !container.IsVisible || container.ActualHeight <= 0) return false;
                try
                {
                    Point top = container.TranslatePoint(new Point(0, 0), _chatList);
                    return top.Y < _chatList.ActualHeight && top.Y + container.ActualHeight > 0;
                }
                catch { return false; }
            }
            return false;
        }

        private void UpdateRoundMiniPlayerVisibility()
        {
            if (_roundMiniPlayer == null || _roundMiniVideo == null) return;
            bool round = _playbackItem != null && String.Equals(_playbackItem.MediaType, "video_message", StringComparison.OrdinalIgnoreCase);
            bool show = round && (_playbackPlaying || _playbackOpened) && !IsPlaybackMessageVisible();
            _roundMiniPlayer.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            if (!round) { _roundMiniVideo.StopFromPlayer(); return; }
            _roundMiniVideo.SetVideoSource(_roundVideo == null ? null : _roundVideo.Image);
            if (_pcmPlayback != null) _roundMiniVideo.SetDuration(_pcmPlayback.Duration);
            _roundMiniVideo.SyncFromPlayer(CurrentPlaybackPosition(), _playbackPlaying, SelectedPlaybackRate());
            if (show) ClampRoundMiniPlayer();
        }

        private void SyncRoundVideo(bool force = false)
        {
            if (_roundVideo == null || _pcmPlayback == null) return;
            _roundVideo.SetState(_pcmPlayback.Position, _playbackPlaying, SelectedPlaybackRate(), force);
        }

        private void JumpToPlaybackMessage()
        {
            if (_playbackItem == null || _playbackItem.Sequence < 0) return;
            CloseMedia();
            JumpToSequence(_playbackItem.Sequence);
            Dispatcher.BeginInvoke(new Action(UpdateRoundMiniPlayerVisibility), DispatcherPriority.Loaded);
        }

        private void ClearLinkedVisual(bool stop)
        {
            if (stop && _playbackItem != null) StopRegisteredPlaybackVisuals(_playbackItem.Sequence);
            else if (stop && _linkedStopVisual != null) { try { _linkedStopVisual(); } catch { } }
            _linkedVisualKey = null;
            _linkedPauseVisual = null;
            _linkedResumeVisual = null;
            _linkedStopVisual = null;
            _linkedRateVisual = null;
            _linkedSeekVisual = null;
            _linkedProgressVisual = null;
        }

        private double SelectedPlaybackRate()
        {
            return _playbackRateValue;
        }

        private static string FormatPlaybackTime(TimeSpan value)
        {
            if (value < TimeSpan.Zero) value = TimeSpan.Zero;
            return value.TotalHours >= 1 ? value.ToString(@"h\:mm\:ss") : value.ToString(@"m\:ss");
        }

        private void MediaJumpRequested(object sender, PayloadRoutedEventArgs e)
        {
            CloseMedia();
            JumpToSequence(Convert.ToInt64(e.Payload, CultureInfo.InvariantCulture));
        }

        private async void MediaOpenRequested(object sender, PayloadRoutedEventArgs e)
        {
            MediaItem item = e.Payload as MediaItem;
            if (item == null) return;
            string type = (item.MediaType ?? "").ToLowerInvariant();
            if (type == "voice_message" || type == "audio_file" || type == "video_message")
            {
                if (_playbackItem != null && _playbackItem.Sequence == item.Sequence) ResumePlayback();
                else await StartPlaybackAsync(item);
                return;
            }
            bool supported = type == "photo" || type == "sticker" || type == "video_file" ||
                type == "animation";
            if (!supported) return;
            await OpenMediaRequestAsync(new MediaOpenRequest
            {
                Sequence = item.Sequence,
                Path = item.AbsoluteMediaPath,
                MediaType = item.MediaType,
                StartFullscreen = false,
                StartPosition = TimeSpan.Zero,
                WasPlaying = type == "video_file" || type == "animation"
            });
        }

        private void MediaCopyRequested(object sender, PayloadRoutedEventArgs e)
        {
            MediaItem item = e.Payload as MediaItem;
            if (item == null || String.IsNullOrWhiteSpace(item.AbsoluteMediaPath) || !File.Exists(item.AbsoluteMediaPath)) return;
            try
            {
                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(item.AbsoluteMediaPath, UriKind.Absolute);
                bitmap.EndInit();
                Clipboard.SetImage(bitmap);
            }
            catch (Exception error)
            {
                MessageBox.Show(this, error.Message, "Не удалось скопировать", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void MediaSaveRequested(object sender, PayloadRoutedEventArgs e)
        {
            MediaItem media = e.Payload as MediaItem;
            MessageItem message = e.Payload as MessageItem;
            string source = media != null ? media.AbsoluteMediaPath : (message == null ? "" : message.AbsoluteMediaPath);
            string preferredName = media != null ? media.FileName : (message == null ? "" : message.FileName);
            SaveMediaFile(source, preferredName);
            e.Handled = true;
        }

        private async void SaveMediaFile(string source, string preferredName)
        {
            if (String.IsNullOrWhiteSpace(source) || !File.Exists(source))
            {
                MessageBox.Show(this, "Исходный медиафайл не найден.", "Не удалось сохранить", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            try
            {
                string destination = await Task.Run(delegate
                {
                    string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "TeleArchive");
                    Directory.CreateDirectory(folder);
                    string name = String.IsNullOrWhiteSpace(preferredName) ? Path.GetFileName(source) : Path.GetFileName(preferredName);
                    if (String.IsNullOrWhiteSpace(Path.GetExtension(name))) name += Path.GetExtension(source);
                    foreach (char invalid in Path.GetInvalidFileNameChars()) name = name.Replace(invalid, '_');
                    string target = Path.Combine(folder, name);
                    string baseName = Path.GetFileNameWithoutExtension(name);
                    string extension = Path.GetExtension(name);
                    int copy = 2;
                    while (File.Exists(target))
                    {
                        target = Path.Combine(folder, baseName + " (" + copy.ToString(CultureInfo.InvariantCulture) + ")" + extension);
                        copy++;
                    }
                    File.Copy(source, target, false);
                    return target;
                });
                _lastDownloadedFile = destination;
                if (_downloadToastText != null) _downloadToastText.Text = "Сохранено: " + Path.GetFileName(destination) + "\nНажмите, чтобы открыть папку";
                if (_downloadToast != null) _downloadToast.Visibility = Visibility.Visible;
                if (_downloadToastTimer != null) { _downloadToastTimer.Stop(); _downloadToastTimer.Start(); }
            }
            catch (Exception error)
            {
                MessageBox.Show(this, error.Message, "Не удалось сохранить", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void OpenDownloadedFileFolder()
        {
            if (String.IsNullOrWhiteSpace(_lastDownloadedFile) || !File.Exists(_lastDownloadedFile)) return;
            try
            {
                Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = "/select,\"" + _lastDownloadedFile + "\"", UseShellExecute = true });
            }
            catch { }
            if (_downloadToastTimer != null) _downloadToastTimer.Stop();
            if (_downloadToast != null) _downloadToast.Visibility = Visibility.Collapsed;
        }

        private async void OpenRequested(object sender, PayloadRoutedEventArgs e)
        {
            MediaOpenRequest request = e.Payload as MediaOpenRequest;
            if (request != null)
            {
                await OpenMediaRequestAsync(request);
                return;
            }
            string target = Convert.ToString(e.Payload, CultureInfo.InvariantCulture);
            if (String.IsNullOrWhiteSpace(target)) return;
            OpenTarget(target, false);
        }

        private async Task OpenMediaRequestAsync(MediaOpenRequest request)
        {
            if (request == null || String.IsNullOrWhiteSpace(request.Path)) return;
            bool ordinaryVideo = String.Equals(request.MediaType, "video_file", StringComparison.OrdinalIgnoreCase);
            TimeSpan rememberedPosition;
            if (ordinaryVideo && request.Sequence >= 0 && _videoResumePositions.TryGetValue(request.Sequence, out rememberedPosition))
                request.StartPosition = rememberedPosition;
            List<MediaItem> items = null;
            ArchiveRepository repository = _repository;
            if (repository != null && request.Sequence >= 0)
            {
                string filter = MediaFilterForType(request.MediaType);
                try { items = await Task.Run(delegate { return repository.MediaAround(filter, request.Sequence, 160); }); }
                catch { items = null; }
            }
            if (items == null) items = new List<MediaItem>();
            int index = items.FindIndex(delegate(MediaItem item) { return item.Sequence == request.Sequence; });
            if (index < 0)
            {
                items.Insert(0, new MediaItem
                {
                    Sequence = request.Sequence, MediaType = request.MediaType,
                    AbsoluteMediaPath = request.Path, MediaPath = request.Path
                });
                index = 0;
            }
            Action<TimeSpan, bool> originalReturn = request.PlaybackReturned;
            Action<TimeSpan, bool> remember = delegate(TimeSpan position, bool playing)
            {
                if (ordinaryVideo && request.Sequence >= 0) _videoResumePositions[request.Sequence] = position;
                if (originalReturn != null) originalReturn(position, playing);
            };
            MediaViewerWindow viewer = new MediaViewerWindow(items, index, request.StartFullscreen,
                request.StartPosition, request.WasPlaying || ordinaryVideo, remember,
                delegate(long sequence) { CloseMedia(); CloseProfilePanel(); JumpToSequence(sequence); },
                delegate(MediaItem item) { if (item != null) SaveMediaFile(item.AbsoluteMediaPath, item.FileName); }) { Owner = this };
            viewer.ShowDialog();
        }

        private static string MediaFilterForType(string mediaType)
        {
            switch ((mediaType ?? "").ToLowerInvariant())
            {
                case "photo": return "visual";
                case "video_file": return "visual";
                case "sticker": return "sticker";
                case "animation": return "animation";
                case "video_message": return "round";
                default: return "video";
            }
        }

        private void OpenTarget(string target, bool forceImage)
        {
            try
            {
                string extension = Path.GetExtension(target).ToLowerInvariant();
                bool image = extension == ".jpg" || extension == ".jpeg" || extension == ".png" || extension == ".webp" || extension == ".bmp" || extension == ".gif";
                bool video = extension == ".mp4" || extension == ".m4v" || extension == ".mov" || extension == ".wmv" || extension == ".avi" || extension == ".mkv" || extension == ".webm";
                if (File.Exists(target) && (forceImage || image))
                {
                    MediaItem item = new MediaItem { Sequence = -1, MediaType = "photo", AbsoluteMediaPath = target, MediaPath = target };
                    MediaViewerWindow viewer = new MediaViewerWindow(new List<MediaItem> { item }, 0, false, TimeSpan.Zero, false, null, null, null) { Owner = this };
                    viewer.ShowDialog();
                }
                else if (File.Exists(target) && video)
                {
                    MediaItem item = new MediaItem { Sequence = -1, MediaType = "video_file", AbsoluteMediaPath = target, MediaPath = target };
                    MediaViewerWindow viewer = new MediaViewerWindow(new List<MediaItem> { item }, 0, false, TimeSpan.Zero, true, null, null, null) { Owner = this };
                    viewer.ShowDialog();
                }
                else Process.Start(new ProcessStartInfo { FileName = target, UseShellExecute = true });
            }
            catch (Exception error)
            {
                MessageBox.Show(this, error.Message, "Не удалось открыть", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void WindowPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.PageUp || e.Key == Key.PageDown || e.Key == Key.Up || e.Key == Key.Down || e.Key == Key.Home || e.Key == Key.End)
                ReleaseChatAnchor();
            bool control = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
            if (control && (e.Key == Key.OemPlus || e.Key == Key.Add))
            {
                e.Handled = true;
                SetInterfaceScale(_settings.InterfaceScale + 0.10);
            }
            else if (control && (e.Key == Key.OemMinus || e.Key == Key.Subtract))
            {
                e.Handled = true;
                SetInterfaceScale(_settings.InterfaceScale - 0.10);
            }
            else if (control && (e.Key == Key.D0 || e.Key == Key.NumPad0))
            {
                e.Handled = true;
                SetInterfaceScale(1.0);
            }
            else if (control && e.Key == Key.F)
            {
                e.Handled = true;
                EnterSearchMode();
            }
            else if (e.Key == Key.Escape)
            {
                if (_datePopup != null && _datePopup.IsOpen) _datePopup.IsOpen = false;
                else if (_mediaPanel.Visibility == Visibility.Visible) BackFromMedia();
                else if (_profilePanel != null && _profilePanel.Visibility == Visibility.Visible) CloseProfilePanel();
                else if (_pinnedMode) ExitPinnedMessages();
                else if (_searchMode || _searchBox.Text.Length > 0 || _sidebarRequested) ExitSearchMode();
            }
        }

        private void SetInterfaceScale(double value)
        {
            double scale = Math.Max(0.75, Math.Min(1.50, Math.Round(value * 10.0) / 10.0));
            _settings.InterfaceScale = scale;
            _interfaceScale.ScaleX = scale;
            _interfaceScale.ScaleY = scale;
            UpdateScaleTitle();
            SaveSettings();
        }

        private void UpdateScaleTitle()
        {
            Title = "TeleArchive " + Program.Version + (_settings.InterfaceScale == 1 ? "" : "  ·  " + Math.Round(_settings.InterfaceScale * 100.0) + "%");
        }

        private void SaveSettings()
        {
            try { _store.Save(_settings); } catch { }
        }

        private static T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) return null;
            for (int index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, index);
                T typed = child as T;
                if (typed != null) return typed;
                T nested = FindVisualChild<T>(child);
                if (nested != null) return nested;
            }
            return null;
        }

        private static T FindVisualAncestor<T>(DependencyObject source) where T : DependencyObject
        {
            DependencyObject current = source;
            while (current != null)
            {
                T typed = current as T;
                if (typed != null) return typed;
                try { current = VisualTreeHelper.GetParent(current); }
                catch { current = null; }
            }
            return null;
        }
    }

    internal sealed class TextPrompt : Window
    {
        private readonly TextBox _input;
        private bool _accepted;

        private TextPrompt(Window owner, string title, string message, string value)
        {
            Icon = ApplicationIcon.Image;
            Owner = owner;
            Title = title;
            Width = 420;
            Height = 210;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = Ui.Surface;
            Foreground = Ui.Text;
            Grid root = new Grid { Margin = new Thickness(20) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            TextBlock label = Ui.TextBlock(message, 13, Ui.Muted); label.Margin = new Thickness(0, 0, 0, 9); root.Children.Add(label);
            _input = new TextBox { Text = value ?? "", Background = Ui.Surface2, Foreground = Ui.Text, CaretBrush = Ui.Text, BorderBrush = Ui.Line, Padding = new Thickness(10), FontSize = 14 };
            Grid.SetRow(_input, 1); root.Children.Add(_input);
            StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
            Button cancel = new Button { Content = "Отмена", Width = 90, Height = 36, Margin = new Thickness(4), Background = Ui.Surface2, Foreground = Ui.Text, BorderBrush = Ui.Line };
            cancel.Click += delegate { Close(); }; buttons.Children.Add(cancel);
            Button save = new Button { Content = "Сохранить", Width = 100, Height = 36, Margin = new Thickness(4), Background = Ui.AccentStrong, Foreground = Brushes.White, BorderBrush = Brushes.Transparent };
            save.Click += delegate { _accepted = true; Close(); }; buttons.Children.Add(save);
            Grid.SetRow(buttons, 2); root.Children.Add(buttons);
            Content = root;
            Loaded += delegate { _input.Focus(); _input.SelectAll(); };
        }

        public static string Show(Window owner, string title, string message, string value)
        {
            TextPrompt prompt = new TextPrompt(owner, title, message, value);
            prompt.ShowDialog();
            return prompt._accepted ? prompt._input.Text : null;
        }
    }
}
