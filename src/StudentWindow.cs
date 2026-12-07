using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using Views = TeacherPowerToys.ClassroomViews;

namespace TeacherPowerToys
{
    internal sealed class StudentWindow : Window
    {
        private readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        private IPEndPoint teacher;
        private ClassroomSnapshot snapshot;
        private ClassroomTab active;
        private string enteredCode = "";
        private int generation;
        private bool loading;
        private ScrollViewer viewer;

        public StudentWindow()
        {
            Ui.SetupWindow(this);
            Title = L.T("Teacher PowerToys · Ученик", "Teacher PowerToys · Student");
            Width = 990;
            Height = 720;
            MinWidth = 550;
            MinHeight = 400;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            timer.Tick += async delegate { await RefreshAsync(); };
            Closed += delegate { timer.Stop(); generation++; };
            Login();
        }

        private void Login(string status = null)
        {
            timer.Stop();
            generation++;
            loading = false;
            teacher = null;
            snapshot = null;
            viewer = null;
            foreach (var detail in OwnedWindows.OfType<Window>().ToArray()) detail.Close();
            Ui.ApplyAppearance(null, lightPalette: GroupsPalette.White);
            Background = Ui.Background;
            Ui.RefreshCaption(this);
            var form = new StackPanel
            {
                Width = 400, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            };
            form.Children.Add(Ui.Wrap(L.T("Вход в группу", "Join your group"), 30, Ui.TextColor, true));
            var hint = Ui.Wrap(L.T("Введите 8 цифр, которые выдал учитель.", "Enter the 8 digits given to you by your teacher."), 15, Ui.Muted);
            hint.Margin = new Thickness(0, 9, 0, 16);
            form.Children.Add(hint);
            var label = Ui.Text(L.T("Код группы", "Group code"), 13, Ui.Muted, true);
            form.Children.Add(label);
            var input = new TextBox { Text = enteredCode, Margin = new Thickness(0, 5, 0, 10), MaxLength = ClassroomPairing.CodeLength };
            AutomationProperties.SetName(input, label.Text);
            form.Children.Add(input);
            var message = Ui.Wrap(status ?? "", 13, Ui.Muted);
            Button join = null;
            join = Ui.Button(L.T("Войти", "Join"), "right", async delegate
            {
                enteredCode = input.Text.Trim();
                if (!ClassroomPairing.ValidCode(enteredCode))
                {
                    message.Text = L.T("Код группы должен состоять из 8 цифр.", "The group code must contain 8 digits.");
                    return;
                }
                join.IsEnabled = input.IsEnabled = false;
                message.Text = L.T("Подключение к группе…", "Connecting to the group…");
                await RefreshAsync();
            }, true);
            join.IsDefault = true;
            join.HorizontalAlignment = HorizontalAlignment.Right;
            form.Children.Add(join);
            message.Margin = new Thickness(0, 11, 0, 0);
            form.Children.Add(message);
            Content = form;
            Dispatcher.BeginInvoke(new Action(() => input.Focus()));
        }

        private async Task RefreshAsync()
        {
            if (loading)
                return;
            var address = teacher;
            string code = enteredCode;
            int attempt = generation;
            long previous = snapshot == null ? 0 : snapshot.Revision;
            loading = true;
            try
            {
                ClassroomSnapshot result;
                if (address == null)
                {
                    var joined = await Task.Run(() => ClassroomShare.JoinAsync(code));
                    address = joined.Address;
                    result = joined.Snapshot;
                }
                else
                    result = await Task.Run(() => ClassroomShare.FetchAsync(address, code, previous));
                if (attempt != generation)
                    return;
                teacher = address;
                if (result != null)
                {
                    bool first = snapshot == null;
                    snapshot = result;
                    if (first)
                    {
                        active = ClassroomTab.Rating;
                        timer.Start();
                    }
                    Render(first);
                }
            }
            catch (Exception error)
            {
                if (!ClassroomShare.IsConnectionError(error))
                    throw;
                if (attempt == generation)
                    Login(previous == 0
                        ? L.T("Не удалось войти. Проверьте код и подключение к сети класса.", "Could not join. Check the code and the classroom network.")
                        : L.T("Связь с группой потеряна. Попробуйте войти снова.", "Connection lost. Try joining again."));
            }
            finally
            {
                if (attempt == generation)
                    loading = false;
            }
        }

        private void SelectTab(ClassroomTab tab)
        {
            active = tab;
            Render(true);
        }

        private void Render(bool resetScroll)
        {
            double offset = resetScroll || viewer == null ? 0 : viewer.VerticalOffset;
            Ui.ApplyAppearance(snapshot.Group);
            Background = Ui.Background;
            Ui.RefreshCaption(this, resetColors: true);
            var surface = new DockPanel { Background = Ui.Background };
            var header = Views.Grid(0, -1);
            header.Margin = new Thickness(24, 11, 24, 11);
            Views.Put(header, Ui.Wrap(snapshot.Group.DisplayName, 19, Ui.TextColor, true), 0);
            var actions = Ui.Row();
            var scores = Views.Tab(L.T("Рейтинг", "Leaderboard"), "rank", () => SelectTab(ClassroomTab.Rating), active == ClassroomTab.Rating);
            var tasks = Views.Tab(L.T("Задания", "Tasks"), "tasks", () => SelectTab(ClassroomTab.Tasks), active == ClassroomTab.Tasks);
            var exit = Ui.Button(L.T("Выйти", "Leave"), "left", () => Login());
            tasks.Margin = new Thickness(4, 0, 0, 0);
            exit.Margin = new Thickness(8, 0, 0, 0);
            actions.Children.Add(scores);
            actions.Children.Add(tasks);
            actions.Children.Add(exit);
            Views.Put(header, actions, 1);
            var top = new Border { Background = Ui.Sidebar, BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 0, 1), Child = header };
            DockPanel.SetDock(top, Dock.Top);
            surface.Children.Add(top);

            var page = new StackPanel { Margin = new Thickness(24, 18, 24, 24), MaxWidth = 1800 };
            bool rating = active == ClassroomTab.Rating;
            var hero = Ui.Hero(rating ? Ui.RatingTitle : Ui.TasksTitle, Ui.TopicTitle, rating ? 145 : 108, 32);
            hero.Margin = new Thickness(0, 0, 0, 13);
            page.Children.Add(hero);
            if (rating)
                page.Children.Add(snapshot.Students.Length == 0
                    ? (UIElement)Ui.Empty("people", L.T("Рейтинг пока пуст", "The leaderboard is empty"),
                        L.T("Здесь появятся результаты группы.", "Group results will appear here."), null)
                    : Views.StudentCards(snapshot.Students, true));
            else
                page.Children.Add(snapshot.Tasks.Length == 0
                    ? (UIElement)Ui.Empty("tasks", L.T("Заданий пока нет", "No tasks yet"),
                        L.T("Здесь появятся задания для вашей группы.", "Your group's tasks will appear here."), null)
                    : Views.TaskCards(snapshot.Tasks, true, 0, null, null, null, true));
            viewer = Ui.Scroll(page);
            surface.Children.Add(viewer);
            Content = surface;
            viewer.ScrollToVerticalOffset(offset);
        }
    }
}
