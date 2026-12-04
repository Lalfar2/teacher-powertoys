using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Markup;

namespace TeacherPowerToys
{
    internal sealed class GroupsWindow : Window
    {
        private readonly string folder;
        public ClassroomStore Selected { get; private set; }

        public GroupsWindow(string folder)
        {
            this.folder = folder;
            Ui.SetupWindow(this);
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
                    page.Children.Add(Ui.Wrap(L.T("Не удалось открыть файл группы ", "Could not open group file ") + Path.GetFileName(path), 14, Ui.Error));
                }
            }
            var layout = new DockPanel();
            var footer = Ui.Row();
            footer.HorizontalAlignment = HorizontalAlignment.Right;
            footer.Margin = new Thickness(25, 0, 25, 18);
            var label = Ui.Text(L.T("Язык", "Language"), 13, Ui.Muted, true);
            label.Margin = new Thickness(0, 0, 8, 0);
            footer.Children.Add(label);
            var language = new ComboBox { Width = 124 };
            language.Items.Add(new ComboBoxItem { Content = "Русский" });
            language.Items.Add(new ComboBoxItem { Content = "English" });
            language.SelectedIndex = L.IsEnglish ? 1 : 0;
            AutomationProperties.SetName(language, label.Text);
            language.SelectionChanged += delegate
            {
                if (language.SelectedIndex < 0 || (language.SelectedIndex == 1) == L.IsEnglish)
                    return;
                try { L.Save(folder, language.SelectedIndex == 1); }
                catch (Exception error)
                {
                    if (!(error is IOException || error is UnauthorizedAccessException)) throw;
                    language.SelectedIndex = L.IsEnglish ? 1 : 0;
                    MessageBox.Show(this, L.T("Не удалось сохранить язык интерфейса. ", "Could not save the interface language. ")
                        + error.Message, Ui.AppName, MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                Render();
            };
            footer.Children.Add(language);
            DockPanel.SetDock(footer, Dock.Bottom);
            layout.Children.Add(footer);
            layout.Children.Add(Ui.Scroll(page));
            Content = layout;
        }

        private FrameworkElement GroupTile(ClassroomStore store)
        {
            var group = store.Group;
            var grid = ClassroomViews.Grid(0, -1);
            var labels = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
            labels.Children.Add(Ui.Wrap(group.DisplayName, 20, Ui.TextColor, true));
            var schedule = Ui.Wrap(GroupProfile.Topics[group.Topic] + " · " + group.ScheduleLabel, 14, Ui.Muted);
            schedule.Margin = new Thickness(0, 5, 0, 0);
            labels.Children.Add(schedule);
            ClassroomViews.Put(grid, labels, 0);
            ClassroomViews.Put(grid, Ui.Button(L.T("Открыть", "Open"), "right", () => Open(store)), 1);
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
