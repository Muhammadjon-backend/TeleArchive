using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;

namespace TeleArchiveNative
{
    internal static partial class Ui
    {
        public static readonly SolidColorBrush OutgoingTime = LiveBrush("#A9D4F2");
        public static readonly SolidColorBrush Service = LiveBrush("#395362");
        public static readonly SolidColorBrush ReplyFill = LiveBrush("#284C88AB");
        public static readonly SolidColorBrush Selection = LiveBrush("#2B4D67");
        private static readonly Brush[] AvatarColors = {
            AvatarGradient("#438BC9", "#346CB2"), AvatarGradient("#C87662", "#AF536B"),
            AvatarGradient("#72994C", "#3D865D"), AvatarGradient("#9B7BCB", "#7662B4"),
            AvatarGradient("#42A89E", "#308598"), AvatarGradient("#CB9150", "#B46B47")
        };

        private static Brush AvatarGradient(string first, string second)
        {
            LinearGradientBrush brush = new LinearGradientBrush(
                (Color)ColorConverter.ConvertFromString(first), (Color)ColorConverter.ConvertFromString(second), 75);
            brush.Freeze();
            return brush;
        }

        public static Border Avatar(string name, double size, bool saved)
        {
            uint hash = 17;
            foreach (char c in name ?? "") hash = unchecked(hash * 31 + c);
            TextBlock mark = new TextBlock {
                Text = saved ? "" : Initials(name), FontSize = size * (saved ? .45 : .37),
                FontFamily = saved ? IconFont : new FontFamily("Segoe UI"), FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            };
            return new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size / 2),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Background = AvatarColors[saved ? 0 : (int)(hash % (uint)AvatarColors.Length)], Child = mark };
        }

        public static string MessageCountText(long count)
        {
            long last = count % 10, tens = count % 100;
            string noun = tens >= 11 && tens <= 14 ? "сообщений" : last == 1 ? "сообщение" :
                last >= 2 && last <= 4 ? "сообщения" : "сообщений";
            return count.ToString("N0", CultureInfo.GetCultureInfo("ru-RU")) + " " + noun;
        }

        // One frozen tile for the whole viewport, independent of the recycled message rows.
        public static DrawingBrush ChatWallpaper(bool light)
        {
            var drawings = new DrawingGroup();
            var pen = new Pen(Brush(light ? "#1A427C65" : "#1D85B6B7"), 1.45) {
                LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            using (var dc = drawings.Open())
            {
                dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 250, 216));
                string[] lines = {
                    "M22,32 L51,22 42,48 36,38 22,32 Z M36,38 L47,26",
                    "M125,21 Q126,13 133,16 Q138,8 145,15 Q152,15 151,21 Q151,25 146,25 L131,25 Q125,25 125,21 Z",
                    "M196,73 L207,69 216,81 201,87 Z M198,75 L207,79 212,76",
                    "M64,106 Q64,98 73,97 L84,97 Q92,98 92,105 L92,109 Q92,115 84,116 L74,116 67,122 68,115 Q64,114 64,109 Z",
                    "M146,153 L150,143 154,152 164,155 155,160 152,169 148,160 139,157 Z",
                    "M19,175 Q23,165 29,173 Q34,166 38,172 Q41,179 28,187 Q20,180 19,175 Z",
                    "M222,181 L224,187 230,189 224,191 222,197 220,191 215,189 220,187 Z"
                };
                foreach (string shape in lines) dc.DrawGeometry(null, pen, Geometry.Parse(shape));
                dc.DrawEllipse(null, pen, new Point(98,59), 2, 2);
                dc.DrawEllipse(null, pen, new Point(185,119), 2.5, 2.5);
                dc.DrawEllipse(null, pen, new Point(94,190), 2, 2);
            }
            var tile = new DrawingBrush(drawings) { TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute,
                Viewport = new Rect(0, 0, 250, 216), Stretch = Stretch.None };
            tile.Freeze();
            return tile;
        }

        public static ControlTemplate ButtonSurface(double radius)
        {
            var root = new FrameworkElementFactory(typeof(Grid));
            var frame = new FrameworkElementFactory(typeof(Border));
            frame.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            frame.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            frame.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            frame.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            root.AppendChild(frame);
            var shade = new FrameworkElementFactory(typeof(Border), "Shade");
            shade.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            shade.SetValue(Border.BackgroundProperty, Brush("#FF8699A7"));
            shade.SetValue(UIElement.OpacityProperty, 0.0);
            root.AppendChild(shade);
            var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
            root.AppendChild(presenter);
            var template = new ControlTemplate(typeof(Button)) { VisualTree = root };
            foreach (var state in new[] { UIElement.IsMouseOverProperty, ButtonBase.IsPressedProperty, UIElement.IsKeyboardFocusedProperty })
            {
                var trigger = new Trigger { Property = state, Value = true };
                trigger.Setters.Add(new Setter(UIElement.OpacityProperty, state == ButtonBase.IsPressedProperty ? .25 : .14, "Shade"));
                template.Triggers.Add(trigger);
            }
            var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabled.Setters.Add(new Setter(UIElement.OpacityProperty, .48));
            template.Triggers.Add(disabled);
            return template;
        }

        public static readonly ControlTemplate ActionTemplate = ButtonSurface(9);
        public static readonly ControlTemplate ToolTemplate = ButtonSurface(20);
        public static readonly ControlTemplate TileTemplate = ButtonSurface(2);

        public static Button SectionTab(string title)
        {
            var grid = new Grid();
            var label = TextBlock(title, 13, Muted);
            label.TextWrapping = TextWrapping.NoWrap;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.FontWeight = FontWeights.SemiBold;
            grid.Children.Add(label);
            grid.Children.Add(new Border { Height = 3, VerticalAlignment = VerticalAlignment.Bottom,
                CornerRadius = new CornerRadius(2,2,0,0), Background = Accent, Visibility = Visibility.Hidden });
            return new Button { Content = grid, Padding = new Thickness(9,0,9,0), BorderThickness = new Thickness(0),
                Background = Brushes.Transparent, Cursor = System.Windows.Input.Cursors.Hand,
                HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Stretch,
                Template = ActionTemplate };
        }

        public static void SelectTab(Button tab, bool selected)
        {
            var grid = (Grid)tab.Content;
            ((TextBlock)grid.Children[0]).Foreground = selected ? Accent : Muted;
            grid.Children[1].Visibility = selected ? Visibility.Visible : Visibility.Hidden;
        }

        public static readonly ControlTemplate VerticalRail = ScrollRail(true);
        public static readonly ControlTemplate HorizontalRail = ScrollRail(false);

        private static ControlTemplate ScrollRail(bool vertical)
        {
            string xaml = @"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>
              <Grid Background='Transparent'>
                <Grid.Resources>
                  <ControlTemplate x:Key='Page' TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate>
                </Grid.Resources>
                <Track x:Name='PART_Track' Orientation='{TemplateBinding Orientation}' IsDirectionReversed='REVERSE'
                       ViewportSize='{TemplateBinding ViewportSize}'>
                  <Track.DecreaseRepeatButton><RepeatButton Focusable='False' Template='{StaticResource Page}' Command='ScrollBar.PAGE_BEFORE'/></Track.DecreaseRepeatButton>
                  <Track.Thumb><Thumb Focusable='False'><Thumb.Template><ControlTemplate TargetType='Thumb'>
                    <Border Margin='1' Background='#828198A5' CornerRadius='3'/>
                  </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
                  <Track.IncreaseRepeatButton><RepeatButton Focusable='False' Template='{StaticResource Page}' Command='ScrollBar.PAGE_AFTER'/></Track.IncreaseRepeatButton>
                </Track>
              </Grid>
            </ControlTemplate>";
            return (ControlTemplate)System.Windows.Markup.XamlReader.Parse(xaml.Replace("REVERSE", vertical ? "True" : "False")
                .Replace("PAGE_BEFORE", vertical ? "PageUpCommand" : "PageLeftCommand")
                .Replace("PAGE_AFTER", vertical ? "PageDownCommand" : "PageRightCommand"));
        }

        public static Style ListRowStyle(bool selectable)
        {
            var frame = new FrameworkElementFactory(typeof(Border));
            frame.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            frame.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));
            var style = new Style(typeof(ListBoxItem));
            style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
            style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
            style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(ListBoxItem)) { VisualTree = frame }));
            if (selectable)
            {
                var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
                hover.Setters.Add(new Setter(Control.BackgroundProperty, new Binding { Source = SurfaceHover }));
                style.Triggers.Add(hover);
                var active = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true };
                active.Setters.Add(new Setter(Control.BackgroundProperty, new Binding { Source = Selection }));
                style.Triggers.Add(active);
            }
            return style;
        }
    }
}
