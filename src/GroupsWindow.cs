using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Controls;

namespace TeacherPowerToys
{
    internal sealed class GroupsWindow : Window
    {
        public ClassroomStore Selected { get; private set; }

        public GroupsWindow(string folder)
        {
            Ui.SetupWindow(this);
            Title = Ui.AppName + " · Учебные группы";
            Width = 730;
            Height = 620;
            MinWidth = 480;
            MinHeight = 340;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            var page = new StackPanel { Margin = new Thickness(25) };
            page.Children.Add(Ui.Hero("Учебные группы", "Выберите группу для занятия", 120, 32));
            var create = Ui.Button("Создать группу", "plus", delegate
            {
                var store = new ClassroomStore(Path.Combine(folder, "group-" + Guid.NewGuid().ToString("N") + ".json"));
                if (Editor.Group(this, store, true))
                    Open(store);
            }, true);
            create.HorizontalAlignment = HorizontalAlignment.Right;
            create.Margin = new Thickness(0, 14, 0, 12);
            page.Children.Add(create);
            var legacy = Path.Combine(folder, "classroom.json");
            var files = Directory.GetFiles(folder, "group-*.json").OrderBy(path => path);
            foreach (var path in (File.Exists(legacy) ? new[] { legacy } : new string[0]).Concat(files))
            {
                try { page.Children.Add(GroupTile(new ClassroomStore(path))); }
                catch (Exception error)
                {
                    if (!(error is IOException || error is UnauthorizedAccessException || error is SerializationException)) throw;
                    page.Children.Add(Ui.Wrap("Не удалось открыть файл группы " + Path.GetFileName(path), 14, Ui.Error));
                }
            }
            Content = Ui.Scroll(page);
        }

        private FrameworkElement GroupTile(ClassroomStore store)
        {
            var group = store.Group;
            var grid = ClassroomViews.Grid(0, -1);
            var labels = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
            labels.Children.Add(Ui.Wrap(group.Name, 20, Ui.TextColor, true));
            var schedule = Ui.Wrap(GroupProfile.Topics[group.Topic] + " · " + group.ScheduleLabel, 14, Ui.Muted);
            schedule.Margin = new Thickness(0, 5, 0, 0);
            labels.Children.Add(schedule);
            ClassroomViews.Put(grid, labels, 0);
            ClassroomViews.Put(grid, Ui.Button("Открыть", "right", () => Open(store)), 1);
            var tile = Ui.Box(Ui.Panel, Ui.Line);
            tile.Padding = new Thickness(15);
            tile.Margin = new Thickness(0, 0, 0, 10);
            tile.Child = grid;
            return tile;
        }

        private void Open(ClassroomStore store)
        {
            Selected = store;
            DialogResult = true;
        }
    }
}
