using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

namespace TeleArchiveNative
{
    internal static partial class Ui
    {
        public static FrameworkElement TransportIcon(string glyph)
        {
            string geometry = null;
            if (glyph == PlayGlyph) geometry = "M 5,3 L 17,10 L 5,17 Z";
            else if (glyph == PauseGlyph) geometry = "M 5,3 L 8,3 L 8,17 L 5,17 Z M 12,3 L 15,3 L 15,17 L 12,17 Z";
            else if (glyph == PreviousGlyph) geometry = "M 10,4 L 2,10 L 10,16 Z M 18,4 L 10,10 L 18,16 Z";
            else if (glyph == NextGlyph) geometry = "M 2,4 L 10,10 L 2,16 Z M 10,4 L 18,10 L 10,16 Z";
            if (geometry != null)
            {
                Path path = new Path { Data = Geometry.Parse(geometry), Width = 17, Height = 17, Stretch = Stretch.Uniform };
                path.SetBinding(Shape.FillProperty, new Binding("Foreground") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1) });
                return path;
            }
            TextBlock fallback = new TextBlock { Text = glyph, FontFamily = IconFont, FontSize = 17, VerticalAlignment = VerticalAlignment.Center };
            fallback.SetBinding(System.Windows.Controls.TextBlock.ForegroundProperty, new Binding("Foreground") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1) });
            return fallback;
        }
        public static FrameworkElement MediaChevron(bool left)
        {
            return new Path
            {
                Data = Geometry.Parse(left ? "M 10,1 L 2,10 L 10,19" : "M 2,1 L 10,10 L 2,19"),
                Stroke = Ui.Brush("#D9FFFFFF"), StrokeThickness = 1.8, StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, Width = 11, Height = 21, Stretch = Stretch.Uniform
            };
        }
        public static Button TransportButton(string glyph, string tooltip)
        {
            Button button = IconButton(glyph, tooltip);
            button.Content = glyph == "1×" ? RateIcon("1×") : TransportIcon(glyph);
            button.Width = 28; button.Height = 30; button.Margin = new Thickness(0);
            button.Foreground = Accent; button.BorderThickness = new Thickness(0);
            return button;
        }
        public static FrameworkElement RateIcon(string label)
        {
            return new Border { BorderBrush = Muted, BorderThickness = new Thickness(0, 1, 0, 1), Padding = new Thickness(1, 0, 1, 0),
                Child = Ui.TextBlock(label, 12, Muted) };
        }
        public static ControlTemplate CircleButtonTemplate()
        {
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(24));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(content);
            return new ControlTemplate(typeof(Button)) { VisualTree = border };
        }
        public static void StyleSlimSlider(Slider slider)
        {
            const string template = @"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Slider'>
 <Grid Background='Transparent'>
  <Track x:Name='PART_Track' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' VerticalAlignment='Center'
   Minimum='{TemplateBinding Minimum}' Maximum='{TemplateBinding Maximum}' Value='{Binding Value, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}'>
   <Track.DecreaseRepeatButton><RepeatButton IsTabStop='False'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Height='4' CornerRadius='2' Background='{Binding Foreground, RelativeSource={RelativeSource AncestorType=Slider}}'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
   <Track.IncreaseRepeatButton><RepeatButton IsTabStop='False'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Height='4' CornerRadius='2' Background='#403F5667'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.IncreaseRepeatButton>
   <Track.Thumb><Thumb Width='10' Height='10'><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse Fill='{Binding Foreground, RelativeSource={RelativeSource AncestorType=Slider}}'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
  </Track>
 </Grid></ControlTemplate>";
            slider.Template = (ControlTemplate)XamlReader.Parse(template);
            slider.Foreground = Accent; slider.Background = Brushes.Transparent;
            Ui.BindPointerScrub(slider, delegate { }, delegate { }, 5);
        }
    }

    public sealed class TimelineSlider : Slider
    {
        public TimelineSlider()
        {
            FrameworkElementFactory surface = new FrameworkElementFactory(typeof(Border));
            surface.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            Template = new ControlTemplate(typeof(Slider)) { VisualTree = surface };
            Background = Brushes.Transparent; Cursor = Cursors.Hand;
        }
        protected override void OnValueChanged(double oldValue, double newValue) { base.OnValueChanged(oldValue, newValue); InvalidateVisual(); }
        protected override void OnMouseEnter(MouseEventArgs e) { base.OnMouseEnter(e); InvalidateVisual(); }
        protected override void OnMouseLeave(MouseEventArgs e) { base.OnMouseLeave(e); InvalidateVisual(); }
        protected override void OnRender(DrawingContext drawing)
        {
            drawing.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
            double width = Math.Max(0, ActualWidth), y = Math.Max(0, ActualHeight - 4);
            drawing.DrawRectangle(Ui.Line, null, new Rect(0, y, width, 4));
            double ratio = Maximum > Minimum ? PlaybackGeometry.Unit((Value - Minimum) / (Maximum - Minimum)) : 0;
            drawing.DrawRectangle(Ui.Accent, null, new Rect(0, y, width * ratio, 4));
            if (IsMouseOver || IsMouseCaptured) drawing.DrawEllipse(Ui.Accent, null, new Point(width * ratio, y + 2), 3, 3);
        }
    }

    public sealed class PlaybackRateControl : Border
    {
        private readonly TextBlock _label;
        private readonly Slider _slider;
        private readonly List<Button> _choices = new List<Button>();
        private readonly Action<double> _changed;
        private bool _updating;
        private bool _scrubbing;
        public PlaybackRateControl(double rate, Action<double> changed, Action close)
        {
            _changed = changed;
            Width = 228; Background = Ui.Surface; CornerRadius = new CornerRadius(7);
            BorderBrush = Ui.Line; BorderThickness = new Thickness(1); Padding = new Thickness(0, 0, 0, 6);
            StackPanel content = new StackPanel();
            Grid header = new Grid { Height = 48, Margin = new Thickness(15, 0, 14, 0) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _label = Ui.TextBlock("", 12, Ui.Text); _label.FontWeight = FontWeights.SemiBold; _label.VerticalAlignment = VerticalAlignment.Center;
            header.Children.Add(_label);
            _slider = new Slider { Minimum = 0.5, Maximum = 2, TickFrequency = 0.1, IsSnapToTickEnabled = true,
                Value = rate, Height = 24, VerticalAlignment = VerticalAlignment.Center, SmallChange = 0.1 };
            Ui.StyleSlimSlider(_slider); Grid.SetColumn(_slider, 1); header.Children.Add(_slider);
            content.Children.Add(header);
            content.Children.Add(new Border { Height = 6, Background = Ui.Surface2, Margin = new Thickness(0, 0, 0, 6) });
            string[] labels = { "Медленно", "Обычно", "Средне", "Быстро", "Очень быстро", "Максимально" };
            double[] rates = { 0.5, 1.0, 1.2, 1.5, 1.7, 2.0 };
            for (int index = 0; index < rates.Length; index++)
            {
                double value = rates[index];
                Button choice = Ui.IconButton("", "Скорость " + value.ToString(CultureInfo.InvariantCulture));
                choice.Width = Double.NaN; choice.Height = 38; choice.Margin = new Thickness(0); choice.Tag = value;
                Grid row = new Grid { Width = 198 };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) });
                TextBlock number = Ui.TextBlock(value.ToString("0.0", CultureInfo.InvariantCulture) + "×", 11, Ui.Muted); row.Children.Add(number);
                TextBlock text = Ui.TextBlock(labels[index], 13, Ui.Text); Grid.SetColumn(text, 1); row.Children.Add(text);
                TextBlock check = Ui.TextBlock("✓", 18, Ui.Accent); Grid.SetColumn(check, 2); row.Children.Add(check);
                choice.Content = row;
                choice.Click += delegate { Set(value); if (close != null) close(); };
                _choices.Add(choice); content.Children.Add(choice);
            }
            Child = content;
            _slider.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(delegate { _scrubbing = true; }), true);
            Action commit = delegate
            {
                if (!_scrubbing) return;
                _scrubbing = false;
                if (_changed != null) _changed(_slider.Value);
            };
            _slider.AddHandler(UIElement.PreviewMouseLeftButtonUpEvent, new MouseButtonEventHandler(delegate { commit(); }), true);
            _slider.LostMouseCapture += delegate { commit(); };
            _slider.ValueChanged += delegate
            {
                if (_updating) return;
                double value = _slider.Value; Refresh(value);
                if (!_scrubbing && _changed != null) _changed(value);
            };
            Refresh(rate);
        }
        private void Set(double value) { Refresh(value); if (_changed != null) _changed(value); }
        private void Refresh(double value)
        {
            _updating = true; _slider.Value = value;
            _label.Text = value.ToString("0.0", CultureInfo.InvariantCulture) + "×";
            foreach (Button button in _choices)
            {
                bool selected = Math.Abs((double)button.Tag - value) < 0.01;
                Grid grid = button.Content as Grid;
                ((TextBlock)grid.Children[0]).Foreground = selected ? Ui.Accent : Ui.Muted;
                ((TextBlock)grid.Children[1]).Foreground = selected ? Ui.Accent : Ui.Text;
                grid.Children[2].Visibility = selected ? Visibility.Visible : Visibility.Hidden;
            }
            _updating = false;
        }
    }
}
