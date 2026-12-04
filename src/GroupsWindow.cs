using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Markup;
using System.Windows.Media;

namespace TeacherPowerToys
{
    internal sealed class GroupsWindow : Window
    {
        private readonly string folder;
        private static readonly Brush Denim = Ui.Color("#202936");
        private static readonly Brush Card = Ui.Color("#303D4D");
        private static readonly Brush Edge = Ui.Color("#49586A");
        private static readonly Brush ButtonFill = Ui.Color("#425369");
        private static readonly Brush Peach = Ui.Color("#DBAB93");
        public ClassroomStore Selected { get; private set; }

        public GroupsWindow(string folder)
        {
            this.folder = folder;
            Ui.SetupWindow(this);
            Background = Denim;
            Width = 730;
            Height = 620;
            MinWidth = 480;
            MinHeight = 340;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Render();
        }

        private void Render()
        {
            Title = Ui.AppName + L.T(" · Учебные группы", " · Groups");
            Language = XmlLanguage.GetLanguage(L.Culture.IetfLanguageTag);
            var page = new StackPanel { Margin = new Thickness(25) };
            page.Children.Add(Ui.Hero(L.T("Учебные группы", "Groups"), L.T("Выберите группу для занятия", "Choose a group for the lesson"), 120, 32));
            var create = Ui.Button(L.T("Создать группу", "Create group"), "plus", delegate
            {
                var store = new ClassroomStore(Path.Combine(folder, "group-" + Guid.NewGuid().ToString("N") + ".json"));
                if (Editor.Group(this, store, true))
                    Open(store);
            }, true);
            create.Background = Peach;
            create.BorderBrush = Peach;
            create.HorizontalAlignment = HorizontalAlignment.Right;
            create.Margin = new Thickness(0, 14, 0, 12);
            page.Children.Add(create);
            var legacy = Path.Combine(folder, "classroom.json");
            var files = (File.Exists(legacy) ? new[] { legacy } : new string[0])
                .Concat(Directory.GetFiles(folder, "group-*.json").OrderBy(path => path)).ToArray();
            if (files.Length == 0)
                page.Children.Add(Ui.Empty("people", L.T("Пока нет групп", "No groups yet"),
                    L.T("Создайте группу, чтобы начать работу.", "Create a group to get started."), null));
            foreach (var path in files)
            {
                try { page.Children.Add(GroupTile(new ClassroomStore(path))); }
                catch (Exception error)
                {
                    if (!(error is IOException || error is UnauthorizedAccessException || error is SerializationException)) throw;
                    page.Children.Add(Ui.Wrap(L.T("Не удалось открыть файл группы ", "Could not open group file ") + Path.GetFileName(path), 14, Ui.Error));
                }
            }
            var layout = new DockPanel();
            var languages = Ui.Row();
            languages.Children.Add(LanguageButton("RU", "Русский", false));
            var separator = Ui.Text("|", 13, Ui.Muted);
            separator.Margin = new Thickness(4, 0, 4, 0);
            languages.Children.Add(separator);
            languages.Children.Add(LanguageButton("EN", "English", true));
            var toggle = Ui.Box(Card, Edge, 8);
            toggle.HorizontalAlignment = HorizontalAlignment.Right;
            toggle.Padding = new Thickness(3);
            toggle.Child = languages;
            var footer = new Border
            {
                Background = Denim, BorderBrush = Edge, BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(25, 11, 25, 16), Child = toggle
            };
            DockPanel.SetDock(footer, Dock.Bottom);
            layout.Children.Add(footer);
            var list = Ui.Scroll(page);
            list.Margin = new Thickness(0, 0, 0, 10);
            layout.Children.Add(list);
            Content = layout;
        }

        private Button LanguageButton(string caption, string name, bool english)
        {
            bool selected = english == L.IsEnglish;
            var button = ClassroomViews.Tab(caption, null, () => SetLanguage(english), selected);
            if (selected)
            {
                button.Background = ButtonFill;
                button.BorderBrush = Edge;
                button.Foreground = Ui.TextColor;
            }
            button.Height = 30;
            button.Padding = new Thickness(10, 0, 10, 0);
            button.ToolTip = name;
            AutomationProperties.SetName(button, name);
            AutomationProperties.SetItemStatus(button, selected ? L.T("Выбран", "Selected") : "");
            return button;
        }

        private void SetLanguage(bool english)
        {
            if (english == L.IsEnglish)
                return;
            try { L.Save(folder, english); }
            catch (Exception error)
            {
                if (!(error is IOException || error is UnauthorizedAccessException)) throw;
                MessageBox.Show(this, L.T("Не удалось сохранить язык интерфейса. ", "Could not save the interface language. ")
                    + error.Message, Ui.AppName, MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            Render();
        }

        private FrameworkElement GroupTile(ClassroomStore store)
        {
            var group = store.Group;
            var labels = new StackPanel();
            labels.Children.Add(Ui.Wrap(group.DisplayName, 20, Ui.TextColor, true));
            var schedule = Ui.Wrap(group.TopicName + " · " + group.ScheduleLabel, 14, Ui.Muted);
            schedule.Margin = new Thickness(0, 5, 0, 0);
            labels.Children.Add(schedule);
            var open = Ui.Button(L.T("Открыть группу — ", "Open group — ") + group.DisplayName, null, () => Open(store));
            open.Content = labels;
            open.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            open.Height = double.NaN;
            open.MinHeight = 75;
            open.Padding = new Thickness(15, 13, 65, 13);
            open.Background = Card;
            open.BorderBrush = Edge;

            var delete = Ui.Button(L.T("Удалить группу — ", "Delete group — ") + group.DisplayName,
                "trash", () => ConfirmGroupDeletion(store), false, true, Ui.TextColor);
            delete.Background = ButtonFill;
            delete.BorderBrush = Edge;
            delete.HorizontalAlignment = HorizontalAlignment.Right;
            delete.VerticalAlignment = VerticalAlignment.Center;
            delete.Margin = new Thickness(0, 0, 15, 0);

            var tile = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            tile.Children.Add(open);
            tile.Children.Add(delete);
            return tile;
        }

        private void Open(ClassroomStore store)
        {
            Selected = store;
            DialogResult = true;
        }

        private void ConfirmGroupDeletion(ClassroomStore store)
        {
            string title = L.T("Удаление группы", "Delete group");
            string message = string.Format(L.Culture,
                L.T("Удалить группу «{0}»? Вместе с ней будут удалены ученики, баллы, посещаемость и задания. Восстановить группу будет нельзя.",
                    "Delete “{0}”? Its students, points, attendance and tasks will be permanently deleted."),
                store.Group.DisplayName);
            if (MessageBox.Show(this, message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No)
                != MessageBoxResult.Yes)
                return;
            try { store.DeleteGroup(); }
            catch (Exception error)
            {
                if (!(error is IOException || error is UnauthorizedAccessException))
                    throw;
                MessageBox.Show(this, L.T("Не удалось удалить группу. ", "Could not delete the group. ") + error.Message,
                    title, MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            Render();
        }
    }
}
