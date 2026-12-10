using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Views = TeacherPowerToys.ClassroomViews;
using Screen = System.Windows.Forms.Screen;

namespace TeacherPowerToys
{
    internal sealed class PresentationWindow : Window
    {
        private readonly ClassroomStore store;
        private readonly Window teacher;
        private readonly StackPanel tabs = Ui.Row();
        private readonly TextBlock groupCode = Ui.Text("", 17, Ui.Accent, true);
        private Border groupCodeBadge;
        private readonly StackPanel fullScreenControl = Ui.Row();
        private readonly StackPanel page = new StackPanel { Margin = new Thickness(32, 21, 32, 25), MaxWidth = 1800 };
        private readonly ScrollViewer scroll;
        private ClassroomTab active;
        private bool fullScreen;
        private readonly TextBlock brandName = Ui.Wrap("", 19, Ui.TextColor, true);
        private readonly FishBackdrop backdrop = new FishBackdrop { IsHitTestVisible = false, ClipToBounds = true };
        private WindowState previousState;
        private NativeRect previousBounds;

        public ClassroomTab ActiveTab { get { return active; } }
        public bool CanScrollUp { get { return scroll.VerticalOffset > 0; } }
        public bool CanScrollDown { get { return scroll.VerticalOffset < scroll.ScrollableHeight; } }
        public bool IsOnSeparateScreen
        {
            get
            {
                if (teacher == null || !IsVisible || WindowState == WindowState.Minimized)
                    return false;
                var teacherHandle = new WindowInteropHelper(teacher).Handle;
                var presentationHandle = new WindowInteropHelper(this).Handle;
                return teacherHandle != IntPtr.Zero && presentationHandle != IntPtr.Zero &&
                    Screen.FromHandle(teacherHandle).DeviceName != Screen.FromHandle(presentationHandle).DeviceName;
            }
        }
        public event Action ControlsChanged;

        public PresentationWindow(ClassroomStore store, ClassroomTab initial, Window teacher = null)
        {
            this.store = store;
            this.teacher = teacher;
            Ui.SetupWindow(this);
            Title = Ui.AppName + L.T(" · Экран показа", " · Presentation");
            Width = 1110;
            Height = 750;
            MinWidth = 610;
            MinHeight = 470;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            var layout = Views.Grid(0);
            layout.SetResourceReference(Panel.BackgroundProperty, "InterfaceBackground");
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Views.Put(layout, Header(), 0);
            Views.Put(layout, backdrop, 0, 1);
            scroll = Ui.Scroll(page);
            scroll.ScrollChanged += delegate { NotifyControls(); };
            Views.Put(layout, scroll, 0, 1);
            var frame = new Grid { ClipToBounds = true };
            frame.SetResourceReference(Panel.BackgroundProperty, "InterfaceBackground");
            var scale = new ScaleTransform(1, 1);
            layout.LayoutTransform = scale;
            frame.Children.Add(layout);
            frame.SizeChanged += delegate(object sender, SizeChangedEventArgs args)
            {
                var size = args.NewSize;
                scale.ScaleX = scale.ScaleY = Math.Max(1, Math.Min(size.Width / 1600, size.Height / 900));
            };
            Content = frame;

            SelectTab(initial);
            RefreshFullScreenButton();
            PreviewKeyDown += HandleKey;
            store.Changed += OnChanged;
            LocationChanged += OnScreenChanged;
            StateChanged += OnScreenChanged;
            if (teacher != null)
                teacher.LocationChanged += OnScreenChanged;
            Closed += delegate
            {
                store.Changed -= OnChanged;
                if (teacher != null)
                    teacher.LocationChanged -= OnScreenChanged;
            };
            ContentRendered += PositionOnProjector;
        }

        private UIElement Header()
        {
            var row = Views.Grid(0, -1, -1, -1);
            var brand = Views.Grid(-1, 0);
            Views.Put(brand, Ui.IconTile("sonar", 36), 0);
            brandName.Margin = new Thickness(9, 0, 0, 0);
            Views.Put(brand, brandName, 1);
            Views.Put(row, brand, 0);
            groupCode.SetResourceReference(TextBlock.ForegroundProperty, "InterfaceAccent");
            groupCodeBadge = Ui.Box(Ui.AccentPanel, Ui.Line, 8);
            groupCodeBadge.SetResourceReference(Border.BackgroundProperty, "InterfaceAccentPanel");
            groupCodeBadge.SetResourceReference(Border.BorderBrushProperty, "InterfaceLine");
            groupCodeBadge.Visibility = Visibility.Collapsed;
            groupCodeBadge.Padding = new Thickness(10, 7, 10, 7);
            groupCodeBadge.Margin = new Thickness(8, 0, 12, 0);
            groupCodeBadge.VerticalAlignment = VerticalAlignment.Center;
            groupCodeBadge.Child = groupCode;
            Views.Put(row, groupCodeBadge, 1);
            Views.Put(row, tabs, 2);
            fullScreenControl.Margin = new Thickness(12, 0, 0, 0);
            Views.Put(row, fullScreenControl, 3);
            row.Margin = new Thickness(32, 14, 32, 14);
            var header = new Border
            {
                BorderThickness = new Thickness(0, 0, 0, 1), Child = row
            };
            header.SetResourceReference(Border.BackgroundProperty, "InterfaceSidebar");
            header.SetResourceReference(Border.BorderBrushProperty, "InterfaceLine");
            return header;
        }

        public void SetGroupCode(string code)
        {
            bool available = !string.IsNullOrEmpty(code);
            groupCode.Text = available ? L.T("Код группы ", "Group code ") + code : "";
            groupCodeBadge.Visibility = available ? Visibility.Visible : Visibility.Collapsed;
        }

        public void SelectTab(ClassroomTab tab)
        {
            active = tab;
            RefreshTabs();
            RenderPage();
            scroll.ScrollToTop();
            NotifyControls();
        }

        public void ScrollBy(double offset)
        {
            scroll.ScrollToVerticalOffset(Math.Max(0, Math.Min(scroll.ScrollableHeight, scroll.VerticalOffset + offset)));
        }

        private void OnScreenChanged(object sender, EventArgs args) { NotifyControls(); }

        private void NotifyControls()
        {
            var changed = ControlsChanged;
            if (changed != null)
                changed();
        }

        private void RefreshTabs()
        {
            tabs.Children.Clear();
            tabs.Children.Add(Views.Tab(L.T("Рейтинг", "Leaderboard"), "rank", () => SelectTab(ClassroomTab.Rating), active == ClassroomTab.Rating));
            var tasks = Views.Tab(L.T("Задания", "Tasks"), "tasks", () => SelectTab(ClassroomTab.Tasks), active == ClassroomTab.Tasks);
            tasks.Margin = new Thickness(4, 0, 0, 0);
            tabs.Children.Add(tasks);
        }

        private void OnChanged(ClassroomTab tab)
        {
            if (tab == ClassroomTab.Style)
            {
                Ui.RefreshCaption(this, resetColors: true);
                RefreshTabs();
                NotifyControls();
            }
            if (tab == ClassroomTab.Style || active == tab || (active == ClassroomTab.Rating && tab == ClassroomTab.Attendance))
                RenderPage();
        }

        private void RenderPage()
        {
            page.Children.Clear();
            Title = Ui.AppName + L.T(" · Экран показа", " · Presentation");
            brandName.Text = Ui.AppName;
            backdrop.Visibility = store.Group.UsesOceanBackdrop ? Visibility.Visible : Visibility.Collapsed;
            bool rating = active == ClassroomTab.Rating;
            var banner = Ui.Hero(rating ? Ui.RatingTitle : Ui.TasksTitle,
                Ui.TopicTitle, rating ? 145 : 108, 36);
            banner.Margin = new Thickness(0, 0, 0, rating ? 17 : 10);
            page.Children.Add(banner);
            if (rating)
            {
                page.Children.Add(store.Data.Students.Count == 0
                    ? (UIElement)Ui.Empty("people", L.T("Рейтинг пока пуст", "The leaderboard is empty"), L.T("Здесь появятся результаты группы.", "Group results will appear here."), null)
                    : Views.StudentCards(store.Data.Students, true));
                return;
            }

            FrameworkElement picker;
            var board = Views.TaskBoard(this, store, true, out picker);
            picker.HorizontalAlignment = HorizontalAlignment.Right;
            picker.Margin = new Thickness(0, 0, 0, 10);
            page.Children.Add(picker);
            page.Children.Add(board);
        }

        private void PositionOnProjector(object sender, EventArgs args)
        {
            ContentRendered -= PositionOnProjector;
            var source = teacher == null ? Screen.PrimaryScreen : Screen.FromHandle(new WindowInteropHelper(teacher).Handle);
            var projector = Screen.AllScreens.FirstOrDefault(screen => screen.DeviceName != source.DeviceName);
            if (projector != null)
                EnterFullScreen(projector);
            NotifyControls();
        }

        private void HandleKey(object sender, KeyEventArgs args)
        {
            if (args.Key == Key.F11)
            {
                ToggleFullScreen();
                args.Handled = true;
            }
            else if (args.Key == Key.Escape && fullScreen)
            {
                ExitFullScreen();
                args.Handled = true;
            }
        }

        private void RefreshFullScreenButton()
        {
            fullScreenControl.Children.Clear();
            var button = Ui.Button(fullScreen ? L.T("Выйти из полноэкранного режима (Esc)", "Exit full screen (Esc)") : L.T("На весь экран (F11)", "Full screen (F11)"),
                fullScreen ? "exit-full" : "full", ToggleFullScreen, false, true);
            fullScreenControl.Children.Add(button);
        }

        private void ToggleFullScreen()
        {
            if (fullScreen)
                ExitFullScreen();
            else
                EnterFullScreen(Screen.FromHandle(new WindowInteropHelper(this).Handle));
        }

        private void EnterFullScreen(Screen screen)
        {
            var handle = new WindowInteropHelper(this).Handle;
            previousState = WindowState;
            WindowState = WindowState.Normal;
            GetWindowRect(handle, out previousBounds);
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            var bounds = screen.Bounds;
            SetWindowPos(handle, IntPtr.Zero, bounds.Left, bounds.Top, bounds.Width, bounds.Height, 0x34);
            fullScreen = true;
            RefreshFullScreenButton();
        }

        private void ExitFullScreen()
        {
            WindowStyle = WindowStyle.SingleBorderWindow;
            ResizeMode = ResizeMode.CanResize;
            var handle = new WindowInteropHelper(this).Handle;
            SetWindowPos(handle, IntPtr.Zero, previousBounds.Left, previousBounds.Top,
                previousBounds.Right - previousBounds.Left, previousBounds.Bottom - previousBounds.Top, 0x34);
            WindowState = previousState;
            fullScreen = false;
            RefreshFullScreenButton();
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr handle, out NativeRect bounds);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr handle, IntPtr after, int x, int y, int width, int height, uint flags);
    }
}
