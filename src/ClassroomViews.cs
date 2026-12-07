using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace TeacherPowerToys
{
    internal enum ClassroomTab { Rating, Tasks, Attendance, Style }

    internal static class ClassroomViews
    {
        public static Grid Grid(params double[] widths)
        {
            var grid = new Grid();
            foreach (double width in widths)
                grid.ColumnDefinitions.Add(new ColumnDefinition
                {
                    Width = width < 0 ? GridLength.Auto : width == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(width)
                });
            return grid;
        }

        public static void Put(Grid grid, UIElement item, int column, int row = 0)
        {
            System.Windows.Controls.Grid.SetColumn(item, column);
            System.Windows.Controls.Grid.SetRow(item, row);
            grid.Children.Add(item);
        }

        public static Button Tab(string title, string icon, Action select, bool selected)
        {
            var tab = Ui.Button(title, icon, select);
            tab.Background = selected ? Ui.AccentPanel : System.Windows.Media.Brushes.Transparent;
            tab.BorderBrush = selected ? (Ui.UsesGroupPalette(Ui.Profile) ? Ui.Line : Ui.Color("#2C5967")) : Brushes.Transparent;
            tab.Foreground = selected ? Ui.Accent : Ui.Muted;
            return tab;
        }

        public static UniformGrid StudentCards(IReadOnlyCollection<Student> students, bool show,
            Action<Student> award = null, Action<Student> edit = null, Action<Student> remove = null)
        {
            bool single = show && students.Count == 1;
            int count = Math.Max(1, students.Count);
            var cards = new UniformGrid { Columns = single ? 1 : 2, Margin = new Thickness(-6, 0, -6, 0) };
            if (show)
                cards.MaxWidth = single ? 532 : count * 340.0 + 12;
            cards.SizeChanged += delegate
            {
                int columns = Math.Min(6, Math.Max(show ? 1 : 2, (int)(cards.ActualWidth / (show ? 222 : 203))));
                if (show)
                    columns = Math.Min(columns, count);
                if (cards.Columns != columns)
                    cards.Columns = columns;
            };
            foreach (var student in students)
            {
                var theme = StudentThemes.All[student.Theme.Value];
                var card = Ui.Box(theme.Background, theme.Outline);
                card.Margin = new Thickness(6, 0, 6, 12);
                var content = Grid(0);
                content.Margin = new Thickness(single ? 26 : show ? 16 : 12);
                content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var avatar = ClassroomImages.Avatar(student.Name, student.Avatar, single ? 116 : show ? 76 : 52, theme);
                Put(content, avatar, 0);

                var name = Ui.Wrap(student.Name, single ? 36 : show ? 24 : 17, Ui.TextColor, true);
                name.TextAlignment = TextAlignment.Center;
                name.Margin = new Thickness(0, 9, 0, 8);
                Put(content, name, 0, 1);

                var total = Ui.Wrap(Ui.Points(student.Points), single ? 30 : show ? 22 : 16, theme.Accent, true);
                total.TextAlignment = TextAlignment.Center;
                if (show)
                {
                    var badge = Ui.Box(theme.Badge, null, 8);
                    badge.HorizontalAlignment = HorizontalAlignment.Center;
                    badge.Padding = new Thickness(10, 4, 10, 5);
                    badge.Child = total;
                    Put(content, badge, 0, 2);
                }
                else
                {
                    var history = Ui.Button(L.T("История баллов — ", "Point history — ") + student.Name, null,
                        () => new PointHistoryWindow(Window.GetWindow(card), student).ShowDialog(), false, true);
                    history.Background = theme.Badge;
                    history.BorderBrush = theme.Outline;
                    history.HorizontalAlignment = HorizontalAlignment.Center;
                    history.Height = 34;
                    history.Content = total;
                    Put(content, history, 0, 2);
                }

                if (!show)
                {
                    content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                    var actions = Ui.Row();
                    actions.HorizontalAlignment = HorizontalAlignment.Center;
                    actions.Margin = new Thickness(0, 9, 0, 0);
                    var points = Ui.Button(L.T("Начислить баллы — ", "Award points — ") + student.Name, "plus", () => award(student), false, true);
                    points.Height = 30;
                    actions.Children.Add(points);
                    var change = Ui.Button(L.T("Изменить карточку — ", "Edit card — ") + student.Name, "edit", () => edit(student), false, true);
                    change.Height = 30;
                    change.Margin = new Thickness(6, 0, 0, 0);
                    actions.Children.Add(change);
                    var delete = Ui.Button(L.T("Удалить ученика — ", "Delete student — ") + student.Name, "trash", () => remove(student), false, true);
                    delete.Height = 30;
                    delete.Margin = new Thickness(6, 0, 0, 0);
                    actions.Children.Add(delete);
                    Put(content, actions, 0, 3);
                }
                var layers = Grid(0);
                layers.Children.Add(theme.Illustration(show ? 52 : 44));
                layers.Children.Add(content);
                card.Child = layers;
                cards.Children.Add(card);
            }
            return cards;
        }

        public static ContentControl TaskBoard(Window owner, ClassroomStore store, bool show,
            out FrameworkElement picker, Action<LessonTask> edit = null, Action<LessonTask> remove = null, bool archived = false)
        {
            var board = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
            var limit = Ui.Text("", 11, Ui.WorkspaceMuted);
            Action<int> render = count =>
            {
                limit.Visibility = Visibility.Collapsed;
                var tasks = store.OrderedTasks(show, archived).ToList();
                board.Content = tasks.Count == 0
                    ? (UIElement)(archived
                        ? Ui.Empty("tasks", L.T("Архив пуст", "The archive is empty"), L.T("Здесь появятся задания, удалённые из ленты.", "Archived tasks will appear here."), null)
                        : show
                        ? Ui.Empty("tasks", L.T("Заданий пока нет", "No tasks yet"), L.T("Здесь появятся карточки для занятия.", "Lesson cards will appear here."), null)
                        : Ui.Empty("tasks", L.T("Пока нет заданий", "No tasks yet"), L.T("Создайте карточку с описанием и укажите, сколько баллов она приносит.", "Create a card with a description and a point value."), null))
                    : TaskCards(tasks, show, count, actual =>
                    {
                        limit.Text = L.T("Помещается ", "Fits ") + Ui.Number(actual);
                        limit.Visibility = count > actual ? Visibility.Visible : Visibility.Collapsed;
                    }, edit, remove);
            };
            var bar = Ui.Row();
            var orderCaption = Ui.Text(L.T("Сортировка", "Sort by"), 13, Ui.WorkspaceMuted, true);
            orderCaption.Margin = new Thickness(0, 0, 8, 0);
            orderCaption.VerticalAlignment = VerticalAlignment.Center;
            bar.Children.Add(orderCaption);
            var orderPicker = new ComboBox { Width = 224, Margin = new Thickness(0, 0, 16, 0) };
            AutomationProperties.SetName(orderPicker, orderCaption.Text);
            foreach (var label in new[] { L.T("Сначала новые", "Newest first"), L.T("Сначала старые", "Oldest first"), L.T("По алфавиту (А–Я)", "Title (A–Z)"), L.T("По алфавиту (Я–А)", "Title (Z–A)"),
                L.T("Сначала больше баллов", "Most points first"), L.T("Сначала меньше баллов", "Fewest points first") })
                orderPicker.Items.Add(new ComboBoxItem { Content = label });
            orderPicker.SelectedIndex = (int)store.GetTaskOrder(show);
            orderPicker.SelectionChanged += delegate
            {
                var order = (TaskOrder)orderPicker.SelectedIndex;
                if (orderPicker.SelectedIndex < 0 || order == store.GetTaskOrder(show))
                    return;
                try { store.SetTaskOrder(show, order); }
                catch (Exception error)
                {
                    if (!(error is IOException || error is UnauthorizedAccessException || error is SerializationException))
                        throw;
                    orderPicker.SelectedIndex = (int)store.GetTaskOrder(show);
                    MessageBox.Show(owner, L.T("Не удалось сохранить сортировку. ", "Could not save sort order. ") + error.Message,
                        Ui.AppName, MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                render(store.TaskColumns(show));
            };
            bar.Children.Add(orderPicker);
            var labels = new StackPanel { Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            var caption = Ui.Text(L.T("Карточек в ряду", "Cards per row"), 13, Ui.WorkspaceMuted, true);
            labels.Children.Add(caption);
            labels.Children.Add(limit);
            bar.Children.Add(labels);
            var choice = new ComboBox
            {
                Width = 75,
                ToolTip = L.T("В узком окне может помещаться меньше карточек.", "Fewer cards may fit in a narrow window.")
            };
            AutomationProperties.SetName(choice, caption.Text);
            choice.Items.Add(new ComboBoxItem { Content = L.T("Авто", "Auto") });
            for (int count = 1; count <= ClassroomStore.MaxTaskColumns; count++)
                choice.Items.Add(new ComboBoxItem { Content = Ui.Number(count) });
            choice.SelectedIndex = store.TaskColumns(show);
            choice.SelectionChanged += delegate
            {
                int count = choice.SelectedIndex;
                if (count < 0 || count == store.TaskColumns(show))
                    return;
                try { store.SetTaskColumns(show, count); }
                catch (Exception error)
                {
                    if (!(error is IOException || error is UnauthorizedAccessException || error is SerializationException))
                        throw;
                    choice.SelectedIndex = store.TaskColumns(show);
                    MessageBox.Show(owner, L.T("Не удалось сохранить раскладку. ", "Could not save the layout. ") + error.Message,
                        Ui.AppName, MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                render(count);
            };
            bar.Children.Add(choice);
            picker = bar;
            render(choice.SelectedIndex);
            return board;
        }

        internal static WrapPanel TaskCards(IEnumerable<LessonTask> tasks, bool show, int preferredColumns,
            Action<int> onColumnsChanged, Action<LessonTask> edit, Action<LessonTask> remove, bool openDetails = false)
        {
            bool compact = preferredColumns >= 4;
            var cards = new WrapPanel { Margin = new Thickness(-6, 0, -6, 0) };
            cards.SizeChanged += delegate
            {
                double width = cards.ActualWidth;
                if (width <= 0)
                    return;
                int automatic = width >= (show ? 1370 : 1160) ? 3 : width >= (show ? 685 : 490) ? 2 : 1;
                int fits = Math.Max(1, (int)(width / 180));
                int columns = preferredColumns == 0 ? automatic : Math.Min(preferredColumns, fits);
                cards.ItemWidth = Math.Max(1, Math.Floor(width / columns));
                if (onColumnsChanged != null)
                    onColumnsChanged(columns);
            };
            foreach (var task in tasks)
            {
                var photo = ClassroomImages.Decode(task.Picture);
                if (photo != null)
                {
                    cards.Children.Add(ImageTaskCard(task, photo, show, preferredColumns, edit, remove));
                    continue;
                }
                var card = Ui.Box(Ui.Panel, Ui.Line);
                card.Margin = new Thickness(6, 0, 6, 12);
                card.Padding = new Thickness(compact ? 12 : show ? 23 : 16);
                card.VerticalAlignment = VerticalAlignment.Top;
                var contents = Grid(0);
                contents.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                contents.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                if (!show || openDetails)
                    contents.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                var top = Grid(-1, 0);
                var icon = Ui.IconTile("tasks", compact ? 30 : show ? 43 : 36);
                icon.HorizontalAlignment = HorizontalAlignment.Left;
                Put(top, icon, 0);
                Put(top, Reward(task, show, compact), 1);
                Put(contents, top, 0);

                var details = new StackPanel
                {
                    Margin = new Thickness(0, compact ? 8 : show ? 14 : 11, 0, 0),
                    MinHeight = compact ? 0 : show ? 70 : 57
                };
                details.Children.Add(Ui.Wrap(task.Title, show ? (compact ? 22 : 29) : (compact ? 17 : 19), Ui.TextColor, true));
                if (!string.IsNullOrEmpty(task.Description))
                {
                    var description = Ui.Wrap(task.Description, show ? (compact ? 16 : 22) : 14, Ui.Muted);
                    description.Margin = new Thickness(0, compact ? 5 : 9, 0, 0);
                    details.Children.Add(description);
                }
                Put(contents, details, 0, 1);

                if (!show)
                {
                    var actions = TaskActions(task, edit, remove, compact);
                    actions.Margin = new Thickness(0, compact ? 8 : 14, 0, 0);
                    Put(contents, actions, 0, 2);
                }
                else if (openDetails)
                {
                    var open = Ui.Button(L.T("Открыть задание", "Open task"), "open",
                        () => TaskDetails.Open(Window.GetWindow(card), task));
                    open.Margin = new Thickness(0, 8, 0, 0);
                    open.HorizontalAlignment = HorizontalAlignment.Left;
                    Put(contents, open, 0, 2);
                }
                card.Child = contents;
                cards.Children.Add(card);
            }
            return cards;
        }

        private static Border ImageTaskCard(LessonTask task, ImageSource photo, bool show, int columns,
            Action<LessonTask> edit, Action<LessonTask> remove)
        {
            int density = Math.Max(0, columns - 3);
            bool compact = density > 0;
            var card = Ui.Box(Ui.Panel, Ui.Line);
            card.Margin = new Thickness(6, 0, 6, 12);
            card.VerticalAlignment = VerticalAlignment.Top;
            var content = new StackPanel();
            var toolbar = Grid(-1, 0);
            toolbar.Margin = compact ? new Thickness(8, 5, 8, 5) : new Thickness(12, 8, 12, 8);
            if (!show)
                Put(toolbar, TaskActions(task, edit, remove, true), 0);
            Put(toolbar, Reward(task, show, compact), 1);
            content.Children.Add(toolbar);

            double maxImageHeight = show ? 400 - density * 60 : 352 - density * 52;
            double aspect = compact ? Math.Min(1, photo.Height / photo.Width) : 1;
            const double coverPadding = 6;
            var cover = new Border
            {
                Height = maxImageHeight,
                Background = Ui.Background,
                Padding = new Thickness(coverPadding),
                Child = new Image { Source = photo, Stretch = Stretch.Uniform }
            };
            cover.SizeChanged += delegate(object sender, SizeChangedEventArgs args)
            {
                if (args.WidthChanged)
                {
                    double imageWidth = Math.Max(0, args.NewSize.Width - 2 * coverPadding);
                    cover.Height = Math.Min(imageWidth * aspect + 2 * coverPadding, maxImageHeight);
                }
            };
            content.Children.Add(cover);

            var footer = Grid(0, -1);
            footer.Margin = compact ? new Thickness(10, 8, 8, 8) : new Thickness(14, 12, 13, 12);
            var captions = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
            captions.Children.Add(Ui.Wrap(task.Title, show ? (compact ? 20 : 25) : (compact ? 16 : 18), Ui.TextColor, true));
            if (!string.IsNullOrWhiteSpace(task.Description))
            {
                var description = Ui.Wrap(task.Description, show ? (compact ? 15 : 17) : 13, Ui.Muted);
                description.Margin = new Thickness(0, 3, 0, 0);
                captions.Children.Add(description);
            }
            Put(footer, captions, 0);
            var open = Ui.Button(L.T("Открыть задание — ", "Open task — ") + task.Title, "open",
                () => TaskDetails.Open(Window.GetWindow(card), task), false, true);
            open.VerticalAlignment = VerticalAlignment.Top;
            if (compact)
                open.Height = 34;
            Put(footer, open, 1);
            content.Children.Add(footer);
            card.Child = content;
            return card;
        }

        private static Border Reward(LessonTask task, bool show, bool compact)
        {
            var reward = Ui.Box(Ui.AccentPanel, Ui.UsesGroupPalette(Ui.Profile) ? Ui.Line : Ui.Color("#245563"), 8);
            reward.Padding = compact ? new Thickness(6, 4, 6, 4) : new Thickness(10, 5, 10, 5);
            reward.VerticalAlignment = VerticalAlignment.Center;
            reward.HorizontalAlignment = HorizontalAlignment.Right;
            var label = Ui.Wrap("+" + Ui.Points(task.Points), show ? (compact ? 15 : 19) : (compact ? 12 : 14), Ui.Accent, true);
            label.TextAlignment = TextAlignment.Center;
            reward.Child = label;
            return reward;
        }

        private static StackPanel TaskActions(LessonTask task, Action<LessonTask> edit, Action<LessonTask> remove, bool compact)
        {
            var actions = Ui.Row();
            var editButton = Ui.Button(task.IsArchived ? L.T("Восстановить", "Restore") : L.T("Изменить", "Edit"),
                task.IsArchived ? "check" : "edit", () => edit(task), false, compact);
            editButton.Height = 34;
            actions.Children.Add(editButton);
            var delete = Ui.Button((task.IsArchived ? L.T("Удалить навсегда — ", "Delete permanently — ") : L.T("Удалить в архив — ", "Move to archive — ")) + task.Title,
                "trash", () => remove(task), false, true);
            delete.Margin = new Thickness(6, 0, 0, 0);
            delete.Height = 34;
            actions.Children.Add(delete);
            return actions;
        }
    }
}
