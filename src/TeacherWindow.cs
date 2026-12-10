using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Views = TeacherPowerToys.ClassroomViews;

namespace TeacherPowerToys
{
    internal sealed class TeacherWindow : Window
    {
        private readonly ClassroomStore store;
        private readonly StackPanel tabs = new StackPanel();
        private readonly ContentControl workspace = new ContentControl();
        private readonly TextBlock studentCount = Ui.Text("", 23, Ui.TextColor, true);
        private readonly TextBlock taskCount = Ui.Text("", 23, Ui.TextColor, true);
        private readonly TextBlock total = Ui.Text("", 23, Ui.TextColor, true);
        private readonly TextBlock saveTime = Ui.Wrap("", 12, Ui.TextColor);
        private readonly TextBlock saveAction = Ui.Wrap("", 11, Ui.Muted);
        private readonly TextBlock brandName = Ui.Wrap("", 17, Ui.TextColor, true);
        private readonly TextBlock groupName = Ui.Wrap("", 11, Ui.Muted);
        private readonly ContentControl hero = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        private readonly FishBackdrop backdrop = new FishBackdrop { IsHitTestVisible = false, ClipToBounds = true };
        private readonly ScrollViewer scroll;
        private readonly ContentControl presentationControls = new ContentControl
        {
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 22, 22)
        };
        private AttendanceView attendance;
        private ClassroomTab active;
        private bool viewingArchive;
        private PresentationWindow presentation;
        private ClassroomShare studentShare;

        public bool ReturnToGroups { get; private set; }

        public TeacherWindow(ClassroomStore store, bool allowSwitching = false)
        {
            this.store = store;
            Ui.SetupWindow(this);
            Title = Ui.AppName + L.T(" · Панель преподавателя", " · Teacher dashboard");
            Width = 1220;
            Height = 820;
            MinWidth = 910;
            MinHeight = 560;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowState = WindowState.Maximized;

            var shell = Views.Grid(205, 0);
            shell.SetResourceReference(Panel.BackgroundProperty, "InterfaceBackground");
            Views.Put(shell, Sidebar(allowSwitching), 0);
            var main = Views.Grid(0);
            main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Views.Put(main, TopBar(), 0);
            Views.Put(main, backdrop, 0, 1);

            var page = new StackPanel { Margin = new Thickness(27, 21, 27, 26), MaxWidth = 1460 };
            page.Children.Add(hero);
            page.Children.Add(Metrics());
            workspace.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            page.Children.Add(workspace);
            scroll = Ui.Scroll(page);
            Views.Put(main, scroll, 0, 1);
            Views.Put(shell, main, 1);
            Views.Put(shell, presentationControls, 1);
            Content = shell;

            RefreshProfile();
            SelectTab(ClassroomTab.Rating);
            UpdateMetrics();
            RefreshSaveStatus();
            store.Saved += RefreshSaveStatus;
            store.Changed += OnChanged;
            Closed += delegate
            {
                store.Changed -= OnChanged;
                store.Saved -= RefreshSaveStatus;
                CloseStudentAccess();
                if (presentation != null)
                    presentation.Close();
            };
        }

        private UIElement Sidebar(bool allowSwitching)
        {
            var layout = Views.Grid(0);
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var brand = Views.Grid(-1, 0);
            brand.Margin = new Thickness(17, 24, 12, 28);
            var logo = Ui.IconTile("sonar", 37);
            Views.Put(brand, logo, 0);
            var brandText = new StackPanel { Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            brandText.Children.Add(brandName);
            brandText.Children.Add(groupName);
            Views.Put(brand, brandText, 1);
            Views.Put(layout, brand, 0);

            tabs.Margin = new Thickness(13, 0, 13, 0);
            var navigation = new StackPanel();
            navigation.Children.Add(tabs);
            if (allowSwitching)
            {
                var groups = Ui.Button(L.T("Сменить группу", "Switch group"), "left", () => { ReturnToGroups = true; Close(); });
                groups.Margin = new Thickness(13, 15, 13, 0);
                navigation.Children.Add(groups);
            }
            Views.Put(layout, navigation, 0, 1);
            var local = Views.Grid(-1, 0);
            local.Margin = new Thickness(18, 14, 12, 22);
            var online = Ui.Box(Ui.Accent, null, 4);
            online.SetResourceReference(Border.BackgroundProperty, "InterfaceAccent");
            online.Width = online.Height = 7;
            online.Margin = new Thickness(0, 4, 8, 0);
            online.VerticalAlignment = VerticalAlignment.Top;
            Views.Put(local, online, 0);
            var saveInfo = new StackPanel();
            saveAction.Margin = new Thickness(0, 5, 0, 0);
            saveInfo.Children.Add(saveTime);
            saveInfo.Children.Add(saveAction);
            Views.Put(local, saveInfo, 1);
            Views.Put(layout, local, 0, 2);

            var sidebar = new Border
            {
                Child = layout, BorderThickness = new Thickness(0, 0, 1, 0)
            };
            sidebar.SetResourceReference(Border.BackgroundProperty, "InterfaceSidebar");
            sidebar.SetResourceReference(Border.BorderBrushProperty, "InterfaceLine");
            return sidebar;
        }

        private UIElement TopBar()
        {
            var row = Views.Grid(0, -1);
            row.Margin = new Thickness(27, 14, 27, 14);
            Views.Put(row, Ui.Text(L.T("Панель преподавателя", "Teacher dashboard"), 19, Ui.TextColor, true), 0);
            var button = Ui.Button(L.T("Открыть показ", "Open presentation"), "screen", OpenPresentation);
            button.ToolTip = L.T("Отдельное окно для экрана или проектора", "A separate window for your display or projector");
            var actions = Ui.Row();
            var access = Ui.Button(L.T("Доступ ученикам", "Student access"), "people", ManageStudentAccess);
            access.Margin = new Thickness(0, 0, 8, 0);
            actions.Children.Add(access);
            actions.Children.Add(button);
            Views.Put(row, actions, 1);
            return new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 0, 1), Child = row };
        }

        private void ManageStudentAccess()
        {
            new StudentAccessWindow(this, store.Group.DisplayName, studentShare == null ? null : studentShare.Code,
                StartStudentAccess, CloseStudentAccess).ShowDialog();
        }

        private string StartStudentAccess()
        {
            string code;
            if (studentShare == null)
            {
                studentShare = new ClassroomShare(store);
                code = studentShare.Code;
            }
            else
                code = studentShare.RotateCode();
            if (presentation != null)
                presentation.SetGroupCode(code);
            return code;
        }

        private void CloseStudentAccess()
        {
            if (studentShare == null) return;
            studentShare.Dispose();
            studentShare = null;
            if (presentation != null)
                presentation.SetGroupCode(null);
        }

        private void RefreshSaveStatus()
        {
            var saved = store.Data.LastSavedUtc;
            if (saved.HasValue)
            {
                var moscow = TimeZoneInfo.FindSystemTimeZoneById("Russian Standard Time");
                var date = TimeZoneInfo.ConvertTimeFromUtc(saved.Value, moscow);
                saveTime.Text = L.T("Изменения внесены\n", "Last saved\n") + date.ToString(L.T("dd.MM.yyyy 'в' HH:mm:ss", "dd.MM.yyyy 'at' HH:mm:ss"));
            }
            else
            {
                saveTime.Text = L.T("Изменений пока нет", "No changes yet");
            }
            saveAction.Text = L.Record(store.Data.LastSaveAction) ?? "";
            saveAction.Visibility = string.IsNullOrEmpty(saveAction.Text) ? Visibility.Collapsed : Visibility.Visible;
        }

        private UIElement Metrics()
        {
            var row = Views.Grid(0, 12, 0, 12, 0);
            row.Margin = new Thickness(0, 13, 0, 20);
            Views.Put(row, Metric("people", L.T("Ученики", "Students"), studentCount), 0);
            Views.Put(row, Metric("tasks", L.T("Задания", "Tasks"), taskCount), 2);
            Views.Put(row, Metric("star", L.T("Баллы группы", "Group points"), total), 4);
            return row;
        }

        private static UIElement Metric(string icon, string label, TextBlock value)
        {
            var contents = Views.Grid(-1, 0);
            var tile = Ui.IconTile(icon, 37);
            tile.Margin = new Thickness(0, 10, 11, 10);
            Views.Put(contents, tile, 0);
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            text.Children.Add(Ui.Text(label, 12, Ui.Muted));
            text.Children.Add(value);
            Views.Put(contents, text, 1);
            var box = Ui.Box(Ui.Panel, Ui.Line);
            box.SetResourceReference(Border.BackgroundProperty, "InterfacePanel");
            box.SetResourceReference(Border.BorderBrushProperty, "InterfaceLine");
            box.Padding = new Thickness(13, 5, 12, 5);
            box.Child = contents;
            return box;
        }

        private void UpdateMetrics()
        {
            studentCount.Text = Ui.Number(store.Data.Students.Count);
            taskCount.Text = Ui.Number(store.ActiveTaskCount);
            // Summing as decimals keeps the group total exact even if individual scores get large.
            total.Text = store.Data.Students.Sum(student => (decimal)student.Points)
                .ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));
            total.TextTrimming = TextTrimming.CharacterEllipsis;
            total.ToolTip = total.Text;
        }

        private void SelectTab(ClassroomTab tab)
        {
            active = tab;
            RefreshTabs();
            RenderSection();
            scroll.ScrollToTop();
        }

        private void RefreshTabs()
        {
            tabs.Children.Clear();
            AddTab(L.T("Рейтинг", "Leaderboard"), "rank", ClassroomTab.Rating);
            AddTab(L.T("Задания", "Tasks"), "tasks", ClassroomTab.Tasks);
            AddTab(L.T("Календарь", "Calendar"), "calendar", ClassroomTab.Attendance);
            AddTab(L.T("Настройки", "Settings"), "star", ClassroomTab.Style);
        }

        private void AddTab(string title, string icon, ClassroomTab tab)
        {
            var button = Views.Tab(title, icon, () => SelectTab(tab), active == tab);
            button.HorizontalContentAlignment = HorizontalAlignment.Left;
            button.Height = 44;
            button.Margin = new Thickness(0, 0, 0, 5);
            tabs.Children.Add(button);
        }

        private void OnChanged(ClassroomTab tab)
        {
            if (tab == ClassroomTab.Style)
            {
                Ui.ApplyProfile(store);
                Ui.RefreshCaption(this, resetColors: true);
                RefreshProfile();
                RefreshTabs();
                attendance = null;
                RenderSection();
                return;
            }
            UpdateMetrics();
            if (active == ClassroomTab.Attendance && tab != ClassroomTab.Tasks)
                attendance.Refresh();
            else if (active == tab || (active == ClassroomTab.Rating && tab == ClassroomTab.Attendance))
                RenderSection();
        }

        private void RefreshProfile()
        {
            Title = Ui.AppName + L.T(" · Панель преподавателя", " · Teacher dashboard");
            brandName.Text = Ui.AppName;
            groupName.Text = store.Group.DisplayName;
            backdrop.Visibility = store.Group.UsesOceanBackdrop ? Visibility.Visible : Visibility.Collapsed;
            hero.Content = Ui.Hero(Ui.TopicTitle, store.Group.DisplayName + " · " + store.Group.ScheduleLabel, 184, 31);
        }

        private void RenderSection()
        {
            if (active == ClassroomTab.Style)
            {
                var controls = new StackPanel();
                controls.Children.Add(Ui.Wrap(L.T("Оформление и расписание", "Appearance and schedule"), 25, Ui.WorkspaceText, true));
                var details = Ui.Wrap(store.Group.TopicName + " · " + store.Group.StyleName
                    + "\n" + store.Group.ScheduleLabel + " · " + store.Group.Start.ToString("dd.MM.yyyy")
                    + " – " + store.Group.End.ToString("dd.MM.yyyy"), 15, Ui.WorkspaceMuted);
                details.Margin = new Thickness(0, 9, 0, 12);
                controls.Children.Add(details);
                var edit = Ui.Button(L.T("Настроить группу", "Group settings"), "edit", () => Editor.Group(this, store, false), true);
                edit.HorizontalAlignment = HorizontalAlignment.Left;
                controls.Children.Add(edit);
                var fontHint = Ui.Wrap(L.CyrillicFontHint, 13, Ui.WorkspaceMuted);
                fontHint.Margin = new Thickness(0, 10, 0, 0);
                controls.Children.Add(fontHint);
                var transfer = Ui.Wrap(L.T("Перенос данных", "Data transfer"), 25, Ui.WorkspaceText, true);
                transfer.Margin = new Thickness(0, 24, 0, 6);
                controls.Children.Add(transfer);
                var transferHint = Ui.Wrap(L.T("Сохраните файлы на флешку. Группу можно загрузить в окне выбора групп, а задания — в настройках нужной группы.",
                    "Save the files to a USB drive. Import a group in the group picker or import tasks in the settings for your chosen group."), 14, Ui.WorkspaceMuted);
                transferHint.Margin = new Thickness(0, 0, 0, 8);
                controls.Children.Add(transferHint);
                var transferActions = new WrapPanel();
                foreach (var button in new[]
                {
                    Ui.Button(L.T("Экспорт группы", "Export group"), "open", () => TransferDialog.Export(this, store, true)),
                    Ui.Button(L.T("Экспорт заданий", "Export tasks"), "open", () => TransferDialog.Export(this, store, false)),
                    Ui.Button(L.T("Импорт заданий", "Import tasks"), "down", () => TransferDialog.ImportTasks(this, store))
                })
                {
                    button.Margin = new Thickness(0, 0, 8, 8);
                    transferActions.Children.Add(button);
                }
                controls.Children.Add(transferActions);
                workspace.Content = controls;
                return;
            }
            if (active == ClassroomTab.Attendance)
            {
                if (attendance == null)
                    attendance = new AttendanceView(this, store);
                attendance.Refresh();
                workspace.Content = attendance;
                return;
            }
            var content = new StackPanel();
            var header = Views.Grid(0, -1);
            header.Margin = new Thickness(0, 0, 0, 12);
            var actions = Ui.Row();
            Views.Put(header, actions, 1);
            content.Children.Add(header);

            if (active == ClassroomTab.Rating)
            {
                Views.Put(header, Ui.Wrap(Ui.RatingTitle, 23, Ui.WorkspaceText, true), 0);
                var award = Ui.Button(L.T("Начислить баллы", "Award points"), "star", () => Editor.Award(this, store));
                award.IsEnabled = store.Data.Students.Count > 0;
                award.Margin = new Thickness(0, 0, 7, 0);
                actions.Children.Add(award);
                actions.Children.Add(Ui.Button(L.T("Добавить ученика", "Add student"), "plus", AddStudent, true));
                content.Children.Add(store.Data.Students.Count == 0
                    ? (UIElement)Ui.Empty("people", L.T("В рейтинге пока нет учеников", "No students on the leaderboard yet"),
                        L.T("Добавьте участников, чтобы начислять баллы за выполненные задания.", "Add students to award points for completed tasks."), null)
                    : Views.StudentCards(store.Data.Students, false,
                        student => Editor.Award(this, store, student), student => Editor.Student(this, store, student),
                        RemoveStudent));
            }
            else
            {
                Views.Put(header, Ui.Wrap(viewingArchive ? L.T("Архив заданий", "Task archive") : Ui.TasksTitle, 23, Ui.WorkspaceText, true), 0);
                FrameworkElement picker;
                ContentControl board;
                if (viewingArchive)
                {
                    actions.Children.Add(Ui.Button(L.T("К заданиям", "Back to tasks"), "left", ToggleTaskArchive));
                    board = Views.TaskBoard(this, store, false, out picker,
                        task => SetTaskArchived(task, false), DeleteArchivedTask, true);
                }
                else
                {
                    var archive = Ui.Button(L.T("Архив", "Archive"), "tasks", ToggleTaskArchive);
                    archive.Margin = new Thickness(0, 0, 7, 0);
                    actions.Children.Add(archive);
                    actions.Children.Add(Ui.Button(L.T("Добавить задание", "Add task"), "plus", AddTask, true));
                    board = Views.TaskBoard(this, store, false, out picker,
                        task => Editor.Task(this, store, task), task => SetTaskArchived(task, true));
                }
                picker.Margin = new Thickness(0, 0, 0, 12);
                content.Children.Add(picker);
                content.Children.Add(board);
            }
            workspace.Content = content;
        }

        private void AddStudent() { Editor.Student(this, store); }

        private void AddTask() { Editor.Task(this, store); }

        private void ToggleTaskArchive()
        {
            viewingArchive = !viewingArchive;
            RenderSection();
            scroll.ScrollToTop();
        }

        private void SetTaskArchived(LessonTask task, bool archived)
        {
            SaveCardChange(() => store.SetTaskArchived(task.Id, archived),
                archived ? L.T("Не удалось переместить задание в архив. ", "Could not archive the task. ") : L.T("Не удалось восстановить задание. ", "Could not restore the task. "));
        }

        private void DeleteArchivedTask(LessonTask task)
        {
            ConfirmDeletion(L.T("Удалить задание «", "Delete task “") + task.Title + L.T("» навсегда? Восстановить его будет нельзя.", "” permanently? It cannot be restored."),
                L.T("Удаление задания", "Delete task"), () => store.DeleteArchivedTask(task.Id));
        }

        private void RemoveStudent(Student student)
        {
            ConfirmDeletion(L.T("Удалить карточку ученика «", "Delete the student card for “") + student.Name + L.T("» вместе с баллами и отметками посещения?", "” along with their points and attendance?"),
                L.T("Удаление ученика", "Delete student"), () => store.DeleteStudent(student.Id));
        }

        private void ConfirmDeletion(string question, string title, Action delete)
        {
            var answer = MessageBox.Show(this, question, title,
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
            if (answer != MessageBoxResult.Yes)
                return;
            SaveCardChange(delete, L.T("Не удалось сохранить удаление. ", "Could not save the deletion. "));
        }

        private void SaveCardChange(Action save, string failureMessage)
        {
            try { save(); }
            catch (Exception error)
            {
                if (!(error is IOException || error is UnauthorizedAccessException || error is SerializationException))
                    throw;
                MessageBox.Show(this, failureMessage + error.Message, Title,
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenPresentation()
        {
            if (presentation == null)
            {
                var shownTab = active == ClassroomTab.Tasks ? ClassroomTab.Tasks : ClassroomTab.Rating;
                presentation = new PresentationWindow(store, shownTab, this);
                presentation.SetGroupCode(studentShare == null ? null : studentShare.Code);
                presentationControls.Content = new PresentationControls(presentation);
                presentation.Closed += delegate
                {
                    presentationControls.Content = null;
                    presentation = null;
                };
                presentation.Show();
            }
            else
            {
                if (presentation.WindowState == WindowState.Minimized)
                    presentation.WindowState = WindowState.Normal;
                presentation.Activate();
            }
        }
    }
}
