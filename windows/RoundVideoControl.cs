using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace TeleArchiveNative
{
    // One video decoder belongs to the playback session. Every circle, including
    // the floating one, displays this same VideoDrawing. UI copies own no player.
    internal sealed class RoundVideoSession : IDisposable
    {
        private readonly MediaPlayer _player;
        private readonly VideoDrawing _drawing;
        private bool _opened, _disposed, _playing, _ended;
        private TimeSpan _position;
        private double _rate = 1;
        public ImageSource Image { get; private set; }
        public event Action Opened;
        public event Action<Exception> Failed;

        public RoundVideoSession(string path)
        {
            _player = new MediaPlayer { Volume = 0, IsMuted = true, ScrubbingEnabled = true };
            _drawing = new VideoDrawing { Player = _player, Rect = new Rect(0, 0, 1, 1) };
            Image = new DrawingImage(_drawing);
            _player.MediaOpened += delegate
            {
                if (_disposed) return;
                _opened = true;
                _drawing.Rect = new Rect(0, 0, Math.Max(1, _player.NaturalVideoWidth), Math.Max(1, _player.NaturalVideoHeight));
                Apply(true);
                Action opened = Opened; if (opened != null) opened();
            };
            _player.MediaEnded += delegate
            {
                // Audio owns completion and advances the combined queue once.
                // Never rewind the last video frame or send an inline pause.
                _ended = true;
                _player.Pause();
            };
            _player.MediaFailed += delegate(object sender, ExceptionEventArgs e)
            {
                if (_disposed) return;
                Action<Exception> failed = Failed; if (failed != null) failed(e.ErrorException);
            };
            _player.Open(new Uri(path, UriKind.Absolute));
        }

        public void SetState(TimeSpan position, bool playing, double rate, bool seek)
        {
            if (_disposed) return;
            bool changed = playing != _playing || Math.Abs(rate - _rate) > 0.001;
            _position = position; _playing = playing; _rate = rate;
            if (seek) _ended = false;
            if (_opened && (changed || seek)) Apply(seek);
        }
        private void Apply(bool seek)
        {
            if (_disposed || !_opened) return;
            _player.Volume = 0; _player.IsMuted = true;
            _player.SpeedRatio = _rate;
            if (seek) _player.Position = _position < TimeSpan.Zero ? TimeSpan.Zero : _position;
            if (_playing && !_ended) _player.Play(); else _player.Pause();
        }
        public void Dispose() { if (_disposed) return; _disposed = true; _player.Close(); _drawing.Player = null; }
    }

    public sealed class RoundVideoControl : Grid
    {
        private readonly AsyncImage _poster;
        private readonly Image _video;
        private readonly ProgressRingControl _ring;
        private double _duration;
        private bool _playing;
        public Action<bool> PlaybackChanged { get; set; }
        public Action<double> SeekRequested { get; set; }

        public RoundVideoControl(string poster, double size)
        {
            Width = size; Height = size; Background = Brushes.Transparent;
            Grid picture = new Grid { Margin = new Thickness(4), Background = Brushes.Black, Cursor = Cursors.Hand };
            picture.SizeChanged += delegate
            {
                picture.Clip = new EllipseGeometry(new Point(picture.ActualWidth / 2, picture.ActualHeight / 2),
                    picture.ActualWidth / 2, picture.ActualHeight / 2);
            };
            _poster = new AsyncImage { PreserveAspect = true };
            _poster.Load(poster, 540); picture.Children.Add(_poster);
            _video = new Image { Stretch = Stretch.Uniform, Visibility = Visibility.Collapsed };
            picture.Children.Add(_video); Children.Add(picture);
            _ring = new ProgressRingControl();
            _ring.SeekRequested = delegate(double fraction) { if (SeekRequested != null) SeekRequested(fraction); };
            Children.Add(_ring);
            picture.MouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs e)
            {
                if (PlaybackChanged != null) PlaybackChanged(!_playing);
                e.Handled = true;
            };
        }
        public void LoadPoster(string path) { _poster.Load(path, 540); }
        public void SetVideoSource(object source)
        {
            _video.Source = source as ImageSource;
            bool show = _video.Source != null;
            _video.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            _poster.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
        }
        public void SetDuration(TimeSpan duration) { _duration = Math.Max(0, duration.TotalSeconds); }
        public void SyncFromPlayer(TimeSpan position, bool playing, double rate)
        {
            _playing = playing;
            if (!_ring.IsSeeking) _ring.Progress = _duration <= 0 ? 0 : position.TotalSeconds / _duration;
        }
        public void PauseFromPlayer() { _playing = false; }
        public void ResumeFromPlayer() { _playing = true; }
        public void StopFromPlayer() { _playing = false; _ring.Progress = 0; SetVideoSource(null); }
        public bool PointerOnRing(Point point) { return _ring.OnRing(point); }
    }

    public sealed class ProgressRingControl : FrameworkElement
    {
        private double _progress;
        public Action<double> SeekRequested { get; set; }
        public bool IsSeeking { get; private set; }
        public double Progress { get { return _progress; } set { _progress = PlaybackGeometry.Unit(value); InvalidateVisual(); } }
        public ProgressRingControl()
        {
            Cursor = Cursors.Hand;
            MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                IsSeeking = true; CaptureMouse(); Move(e); e.Handled = true;
            };
            MouseMove += delegate(object sender, MouseEventArgs e)
            {
                if (IsSeeking && IsMouseCaptured) { Move(e); e.Handled = true; }
            };
            MouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs e)
            {
                if (!IsSeeking) return;
                Move(e); IsSeeking = false; ReleaseMouseCapture();
                if (SeekRequested != null) SeekRequested(Progress);
                e.Handled = true;
            };
            LostMouseCapture += delegate { IsSeeking = false; };
        }
        private void Move(MouseEventArgs e) { Point p = e.GetPosition(this); Progress = PlaybackGeometry.Circular(p.X, p.Y, ActualWidth, ActualHeight); }
        public bool OnRing(Point point)
        {
            double dx = point.X - ActualWidth / 2, dy = point.Y - ActualHeight / 2;
            double radius = Math.Min(ActualWidth, ActualHeight) / 2;
            double distance = Math.Sqrt(dx * dx + dy * dy);
            return radius > 0 && distance <= radius && distance >= radius - 16;
        }
        protected override HitTestResult HitTestCore(PointHitTestParameters test)
        {
            return OnRing(test.HitPoint) ? new PointHitTestResult(this, test.HitPoint) : null;
        }
        protected override void OnRender(DrawingContext drawing)
        {
            double radius = Math.Max(0, Math.Min(ActualWidth, ActualHeight) / 2 - 2);
            if (radius <= 0) return;
            Point center = new Point(ActualWidth / 2, ActualHeight / 2);
            drawing.DrawEllipse(null, new Pen(Ui.Brush("#664EA4E6"), 2), center, radius, radius);
            if (_progress <= 0) return;
            Pen pen = new Pen(Ui.Accent, 2.5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            if (_progress >= 0.999999) { drawing.DrawEllipse(null, pen, center, radius, radius); return; }
            double angle = _progress * Math.PI * 2;
            Point end = new Point(center.X + radius * Math.Sin(angle), center.Y - radius * Math.Cos(angle));
            StreamGeometry arc = new StreamGeometry();
            using (StreamGeometryContext context = arc.Open())
            {
                context.BeginFigure(new Point(center.X, center.Y - radius), false, false);
                context.ArcTo(end, new Size(radius, radius), 0, _progress > 0.5, SweepDirection.Clockwise, true, false);
            }
            drawing.DrawGeometry(null, pen, arc);
        }
    }
}
