using System;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace TeacherPowerToys
{
    internal static class Ui
    {
        public static GroupProfile Profile { get; private set; }
        public static int StyleIndex { get { return Profile == null ? 0 : Profile.StyleIndex; } }
        public static string AppName { get { return Profile == null ? "Teacher PowerToys" : TopicTitleFor(Profile); } }
        public static string RatingTitle { get { return Profile == null || string.IsNullOrEmpty(Profile.RatingTitle) ? L.T("Баллы учеников", "Student points") : Profile.RatingTitle; } }
        public static string TasksTitle { get { return Profile == null || string.IsNullOrEmpty(Profile.TasksTitle) ? L.T("Задания", "Tasks") : Profile.TasksTitle; } }
        public static string TopicTitle { get { return TopicTitleFor(Profile); } }
        public static SolidColorBrush Background = (SolidColorBrush)Color("#071522");
        public static SolidColorBrush Sidebar = (SolidColorBrush)Color("#091A2A");
        public static SolidColorBrush Panel = (SolidColorBrush)Color("#102538");
        public static SolidColorBrush Line = (SolidColorBrush)Color("#223D51");
        public static readonly Brush TextColor = Color("#EAF5FE");
        public static readonly Brush Muted = Color("#A0BACE");
        public static Brush WorkspaceText { get { return HasLightBackground ? Color("#102030") : TextColor; } }
        public static Brush WorkspaceMuted { get { return HasLightBackground ? Color("#273849") : Muted; } }
        private static bool HasLightBackground
        {
            get
            {
                var color = Background.Color;
                return .2126 * color.ScR + .7152 * color.ScG + .0722 * color.ScB > .19;
            }
        }
        public static SolidColorBrush Accent = (SolidColorBrush)Color("#59E4DE");
        public static SolidColorBrush AccentPanel = (SolidColorBrush)Color("#113B46");
        public static readonly Brush Error = Color("#FFB9AA");
        private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
        private static readonly string[] BannerResources = { "TeacherPowerToys.Hero.png", "TeacherPowerToys.Hero.electronics.png",
            "TeacherPowerToys.Hero.modeling.png", "TeacherPowerToys.Hero.drones.png", "TeacherPowerToys.Hero.kits.png" };
        private static readonly ImageSource[] BannerImages = new ImageSource[BannerResources.Length];
        private static ImageSource groupsBanner;
        private static FontFamily defaultFont;
        private static readonly string[,] palette =
        {
            { "#071522", "#091A2A", "#102538", "#223D51", "#59E4DE", "#113B46" },
            { "#101910", "#162317", "#213326", "#365847", "#A9F48C", "#2E4B32" },
            { "#161325", "#211A30", "#302542", "#51416A", "#D8B8FF", "#47365B" },
            { "#101923", "#192533", "#26394B", "#40617A", "#9EDAFF", "#2C5268" },
            { "#201910", "#2B2117", "#3C2E20", "#624D35", "#FFD289", "#5B4329" }
        };
        internal static readonly string[] Motifs = {
            "",
            "M3,5 H21 V19 H3 Z M8,8 H16 V16 H8 Z M1,8 H3 M1,12 H3 M1,16 H3 M21,8 H23 M21,12 H23 M21,16 H23",
            "M12,2 L22,7 V17 L12,22 L2,17 V7 Z M2,7 L12,12 L22,7 M12,12 V22",
            "M8,10 H16 V14 H8 Z M8,10 L5,6 M16,10 L19,6 M8,14 L5,18 M16,14 L19,18 M2,6 H8 M16,6 H22 M2,18 H8 M16,18 H22",
            "M2,8 H22 V20 H2 Z M5,8 V4 H9 V8 M15,8 V4 H19 V8 M8,12 V16 M16,12 V16"
        };

        internal static Color ParseColor(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }

        internal static string TopicTitleFor(GroupProfile profile)
        {
            if (profile != null && !string.IsNullOrEmpty(profile.Banner))
                return profile.Banner;
            if (profile != null && (profile.CustomTopic != null || profile.Topic != 0))
                return profile.TopicName;
            return L.T("Подводная робототехника", "Underwater robotics");
        }

        internal static SolidColorBrush GroupBackground(GroupProfile profile)
        {
            return (SolidColorBrush)Color(profile == null || string.IsNullOrEmpty(profile.Background)
                ? palette[profile == null ? 0 : profile.StyleIndex, 0] : profile.Background);
        }

        internal static Brush GroupPalette(GroupProfile profile, int index) { return Color(palette[profile.StyleIndex, index]); }

        public static void ApplyProfile(ClassroomStore store)
        {
            Profile = store == null ? null : store.Group;
            int index = StyleIndex;
            Background = GroupBackground(Profile);
            Sidebar = (SolidColorBrush)Color(palette[index, 1]);
            Panel = (SolidColorBrush)Color(palette[index, 2]);
            Line = (SolidColorBrush)Color(palette[index, 3]);
            Accent = (SolidColorBrush)Color(palette[index, 4]);
            AccentPanel = (SolidColorBrush)Color(palette[index, 5]);
            var resources = Application.Current.Resources;
            SetThemeResources(resources);
            if (defaultFont == null)
                defaultFont = resources["InterfaceFont"] as FontFamily;
            var font = store == null ? null : GroupProfile.LoadFont(store.DataFolder, store.Group.FontId);
            resources["InterfaceFont"] = font ?? defaultFont ?? new FontFamily("Gilroy, Segoe UI");
        }

        public static void SetThemeResources(ResourceDictionary resources)
        {
            resources["InterfaceBackground"] = Background;
            resources["InterfaceSidebar"] = Sidebar;
            resources["InterfacePanel"] = Panel;
            resources["InterfaceLine"] = Line;
            resources["InterfaceAccent"] = Accent;
        }

        public static void SetupWindow(Window window)
        {
            window.Style = (Style)Application.Current.FindResource(typeof(Window));
            window.Language = XmlLanguage.GetLanguage(L.Culture.IetfLanguageTag);
            window.SourceInitialized += delegate
            {
                var handle = new WindowInteropHelper(window).Handle;
                int darkMode = 1;
                DwmSetWindowAttribute(handle, 20, ref darkMode, sizeof(int));
            };
        }

        public static void SetCaptionColors(Window window, Color background, Color text)
        {
            const int captionAttribute = 35;
            const int textAttribute = 36;
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero)
                return;
            int backgroundValue = background.R | (background.G << 8) | (background.B << 16);
            int textValue = text.R | (text.G << 8) | (text.B << 16);
            DwmSetWindowAttribute(handle, captionAttribute, ref backgroundValue, sizeof(int));
            DwmSetWindowAttribute(handle, textAttribute, ref textValue, sizeof(int));
        }

        public static Brush Color(string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }

        public static TextBlock Text(string value, double size = 14, Brush color = null, bool bold = false)
        {
            return new TextBlock
            {
                Text = value, FontSize = size, Foreground = color ?? TextColor,
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        public static TextBlock Wrap(string value, double size = 14, Brush color = null, bool bold = false)
        {
            var text = Text(value, size, color, bold);
            text.TextWrapping = TextWrapping.Wrap;
            return text;
        }

        public static Path Icon(string name, Brush stroke = null, double size = 18)
        {
            string shape;
            switch (name)
            {
                case "sonar": shape = "M12,3 A9,9 0 1 1 11.99,3 M12,7 A5,5 0 0 0 7,12 M12,7 A5,5 0 0 1 17,12 M12,12 L7,17 M12,11 A1,1 0 1 1 11.99,11"; break;
                case "rank": shape = "M3,20 H21 M5,20 V12 H9 V20 M10,20 V5 H14 V20 M15,20 V9 H19 V20"; break;
                case "tasks": shape = "M8,5 H5 V21 H19 V5 H16 M9,3 H15 V7 H9 Z M8,11 L10,13 L13,10 M8,17 H16"; break;
                case "people": shape = "M11,11 A3,3 0 1 0 11,5 A3,3 0 0 0 11,11 M4,20 V18 A4,4 0 0 1 8,14 H14 A4,4 0 0 1 18,18 V20 M17,5 A3,3 0 0 1 17,11 M19,14 A4,4 0 0 1 22,18 V20"; break;
                case "star": shape = "M12,2 L15,8.5 L22,9.5 L17,14.5 L18,22 L12,18.5 L6,22 L7,14.5 L2,9.5 L9,8.5 Z"; break;
                case "screen": shape = "M3,4 H21 V16 H3 Z M12,16 V21 M8,21 H16"; break;
                case "plus": shape = "M12,5 V19 M5,12 H19"; break;
                case "edit": shape = "M4,20 L5,15 L16,4 L20,8 L9,19 Z M14,6 L18,10"; break;
                case "photo": shape = "M3,5 H21 V19 H3 Z M3,16 L9,11 L14,16 L17,13 L21,17 M16,10 A1.1,1.1 0 1 1 15.99,10"; break;
                case "open": shape = "M7,17 L17,7 M8,7 H17 V16"; break;
                case "calendar": shape = "M3,5 H21 V21 H3 Z M3,10 H21 M8,3 V7 M16,3 V7 M8,14 H10 M14,14 H16 M8,18 H10"; break;
                case "left": shape = "M15,6 L9,12 L15,18"; break;
                case "right": shape = "M9,6 L15,12 L9,18"; break;
                case "up": shape = "M6,15 L12,9 L18,15"; break;
                case "down": shape = "M6,9 L12,15 L18,9"; break;
                case "trash": shape = "M4,6 H20 M6,6 L7,21 H17 L18,6 M9,6 V3 H15 V6 M10,10 V17 M14,10 V17"; break;
                case "full": shape = "M4,9 V4 H9 M15,4 H20 V9 M20,15 V20 H15 M9,20 H4 V15"; break;
                case "exit-full": shape = "M9,4 V9 H4 M20,9 H15 V4 M15,20 V15 H20 M4,15 H9 V20"; break;
                case "check": shape = "M5,12 L10,17 L19,7"; break;
                default: throw new ArgumentException("Unknown icon.", "name");
            }
            return new Path
            {
                Data = Geometry.Parse(shape), Width = size, Height = size, Stretch = Stretch.Uniform,
                Stroke = stroke ?? Accent, StrokeThickness = 1.55, StrokeLineJoin = PenLineJoin.Round,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
                VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false
            };
        }

        public static Border Box(Brush background, Brush border = null, double radius = 11)
        {
            return new Border
            {
                Background = background, BorderBrush = border, BorderThickness = new Thickness(border == null ? 0 : 1),
                CornerRadius = new CornerRadius(radius)
            };
        }

        public static StackPanel Row()
        {
            return new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        }

        public static Button Button(string caption, string icon, Action action, bool primary = false, bool iconOnly = false)
        {
            var button = new Button { HorizontalContentAlignment = HorizontalAlignment.Center };
            AutomationProperties.SetName(button, caption);
            if (primary)
                button.Style = (Style)Application.Current.FindResource("AccentButton");
            var row = Row();
            if (icon != null)
                row.Children.Add(Icon(icon, primary ? Color("#052329") : Accent, 16));
            if (iconOnly)
            {
                button.Padding = new Thickness(8, 0, 8, 0);
                button.ToolTip = caption;
            }
            else
            {
                var label = new TextBlock { Text = caption, VerticalAlignment = VerticalAlignment.Center };
                if (icon != null)
                    label.Margin = new Thickness(8, 0, 0, 0);
                row.Children.Add(label);
            }
            button.Content = row;
            button.Click += delegate { action(); };
            return button;
        }

        public static Border IconTile(string icon, double size = 36)
        {
            var tile = Box(AccentPanel, null, 8);
            tile.Width = size;
            tile.Height = size;
            tile.Child = Icon(icon, Accent, size * .46);
            return tile;
        }

        public static ScrollViewer Scroll(UIElement content)
        {
            return new ScrollViewer
            {
                Content = content, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, PanningMode = PanningMode.VerticalOnly
            };
        }

        public static Border Empty(string icon, string title, string description, Button action)
        {
            var box = Box(Panel, Line);
            box.Padding = new Thickness(24, 20, 24, 23);
            var content = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 480 };
            content.Children.Add(IconTile(icon, 38));
            var heading = Wrap(title, 17, TextColor, true);
            heading.TextAlignment = TextAlignment.Center;
            heading.Margin = new Thickness(0, 8, 0, 4);
            content.Children.Add(heading);
            var detail = Wrap(description, 13, Muted);
            detail.TextAlignment = TextAlignment.Center;
            content.Children.Add(detail);
            if (action != null)
            {
                action.HorizontalAlignment = HorizontalAlignment.Center;
                action.Margin = new Thickness(0, 12, 0, 0);
                content.Children.Add(action);
            }
            box.Child = content;
            return box;
        }

        public static Border GroupsHero(GroupsPalette palette, string heading, string detail)
        {
            const double height = 120;
            const double leftPadding = 27;
            var grid = new Grid { ClipToBounds = true };
            grid.Background = new LinearGradientBrush(((SolidColorBrush)palette.Card).Color,
                ((SolidColorBrush)palette.Background).Color, new Point(0, .5), new Point(1, .5));
            var image = new ImageBrush(groupsBanner ?? (groupsBanner = LoadImage("TeacherPowerToys.GroupsBanner.png")))
                { Stretch = Stretch.UniformToFill, AlignmentX = AlignmentX.Right };
            var artwork = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Right,
                Background = image,
                OpacityMask = new LinearGradientBrush(new GradientStopCollection
                {
                    new GradientStop(Colors.Transparent, 0),
                        new GradientStop(System.Windows.Media.Color.FromArgb(115, 255, 255, 255), .38),
                        new GradientStop(Colors.White, 1)
                    }, new Point(0, .5), new Point(.53, .5))
            };
            grid.Children.Add(artwork);
            var copy = new StackPanel { Margin = new Thickness(leftPadding, 10, 24, 10),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
            var title = Wrap(heading, 32, palette.Ink, true);
            title.LineHeight = 32 * 1.08;
            title.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            var subtitle = Wrap(detail, 14, palette.Muted);
            subtitle.Margin = new Thickness(0, 10, 0, 0);
            copy.Children.Add(title);
            copy.Children.Add(subtitle);
            grid.Children.Add(copy);
            var box = Box(palette.Card, palette.Line, 13);
            box.MinHeight = height;
            box.ClipToBounds = true;
            box.Child = grid;
            grid.SizeChanged += delegate
            {
                grid.Clip = new RectangleGeometry(new Rect(grid.RenderSize), 12, 12);
                box.MinHeight = Math.Max(height, Math.Min(176, grid.ActualWidth * .22));
                artwork.Width = grid.ActualWidth * .465;
                if (artwork.Width > 0 && grid.ActualHeight > 0 && image.ImageSource != null)
                {
                    // Use more of the empty left side as the window widens, keeping the full height of the scene.
                    double sourceWidth = artwork.Width / grid.ActualHeight * image.ImageSource.Height / image.ImageSource.Width;
                    sourceWidth = Math.Max(.40, Math.Min(1, sourceWidth));
                    image.Viewbox = new Rect(1 - sourceWidth, 0, sourceWidth, 1);
                }
                copy.MaxWidth = Math.Max(0, grid.ActualWidth * .60 - leftPadding);
            };
            return box;
        }

        public static Border Hero(string heading, string detail, double height, double headingSize, GroupProfile preview = null)
        {
            var grid = new Grid { ClipToBounds = true };
            var profile = preview ?? Profile;
            int style = profile == null ? 0 : profile.StyleIndex;
            bool customAppearance = profile != null && profile.HasCustomAppearance;
            bool ocean = profile == null || profile.UsesOceanBackdrop;
            var customBanner = profile == null ? null : ClassroomImages.Decode(profile.StyleBanner);
            ImageSource bannerImage = customBanner;
            if (bannerImage == null && !customAppearance)
                bannerImage = BannerImages[style] ?? (BannerImages[style] = LoadImage(BannerResources[style]));
            if (ocean)
                grid.Children.Add(new OceanBackdrop());
            else if (bannerImage == null && !customAppearance)
            {
                var motif = new Path { Data = Geometry.Parse(Motifs[style]), Stroke = Accent, StrokeThickness = 2,
                    Opacity = .55, Stretch = Stretch.Uniform, Width = height * 1.15, Height = height * .66,
                    HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 24, 0) };
                grid.Children.Add(motif);
            }
            Border artwork = null;
            if (bannerImage != null)
            {
                artwork = new Border
                {
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Background = new ImageBrush(bannerImage) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Center },
                    OpacityMask = new LinearGradientBrush(new GradientStopCollection
                    {
                        new GradientStop(Colors.Transparent, 0),
                        new GradientStop(Colors.Black, .18)
                    }, new Point(0, .5), new Point(1, .5))
                };
                grid.Children.Add(artwork);
            }
            grid.Children.Add(new Border
            {
                Background = new LinearGradientBrush(
                    new GradientStopCollection
                    {
                        new GradientStop((Color)ColorConverter.ConvertFromString("#F0081829"), 0),
                        new GradientStop((Color)ColorConverter.ConvertFromString("#D0081829"), .35),
                        new GradientStop((Color)ColorConverter.ConvertFromString("#17081829"), .75)
                    }, new Point(0, 0.5), new Point(1, 0.5))
            });
            var copy = new StackPanel { Margin = new Thickness(27, 10, 24, 10), VerticalAlignment = VerticalAlignment.Center };
            if (!ocean && artwork != null)
                copy.HorizontalAlignment = HorizontalAlignment.Left;
            var title = Wrap(heading, headingSize, TextColor, true);
            title.LineHeight = headingSize * 1.08;
            title.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            var subtitle = Wrap(detail, 14, Color("#BADEED"));
            subtitle.Margin = new Thickness(0, 10, 0, 0);
            copy.Children.Add(title);
            copy.Children.Add(subtitle);
            grid.Children.Add(copy);

            var box = Box(preview == null ? Panel : GroupPalette(preview, 2),
                preview == null ? Line : GroupPalette(preview, 3), 13);
            box.MinHeight = height;
            box.ClipToBounds = true;
            grid.SizeChanged += delegate
            {
                grid.Clip = new RectangleGeometry(new Rect(grid.RenderSize), 12, 12);
                if (artwork != null)
                    artwork.Width = Math.Min(grid.ActualWidth, height * 3.85);
                if ((!ocean || customBanner != null) && artwork != null)
                    copy.MaxWidth = Math.Max(0, grid.ActualWidth * .60 - copy.Margin.Left);
            };
            box.Child = grid;
            return box;
        }

        public static string Number(long value) { return value.ToString("N0", L.Culture); }

        public static string Points(long value)
        {
            if (L.IsEnglish)
                return Number(value) + (value == 1 ? " point" : " points");
            var lastTwo = value % 100;
            var last = value % 10;
            string noun = lastTwo >= 11 && lastTwo <= 14 ? "баллов"
                : last == 1 ? "балл" : last >= 2 && last <= 4 ? "балла" : "баллов";
            return Number(value) + " " + noun;
        }

        public static string Initials(string name)
        {
            return string.Concat(name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Take(2).Select(part => StringInfo.GetNextTextElement(part))).ToUpper(Russian);
        }

        private static ImageSource LoadImage(string resource)
        {
            using (var stream = typeof(Ui).Assembly.GetManifestResourceStream(resource))
            {
                if (stream == null)
                    return null;
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                return image;
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    }
}
