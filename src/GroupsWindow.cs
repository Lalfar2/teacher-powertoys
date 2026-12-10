using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using Ellipse = System.Windows.Shapes.Ellipse;

namespace TeacherPowerToys
{
    internal sealed class GroupsWindow : Window
    {
        private readonly string folder;
        private GroupsPalette palette;
        public ClassroomStore Selected { get; private set; }

        public GroupsWindow(string folder)
        {
            this.folder = folder;
            Ui.SetupWindow(this);
            palette = GroupsPalette.Load(folder);
            SourceInitialized += delegate { ApplyCaptionColors(); };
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
            Background = palette.Background;
            ApplyCaptionColors();
            var page = new StackPanel { Margin = new Thickness(25) };
            page.Children.Add(Ui.GroupsHero(palette, L.T("Учебные группы", "Groups"),
                L.T("Выберите группу для занятия", "Choose a group for the lesson")));
            var create = Ui.Button(L.T("Создать группу", "Create group"), "plus", delegate
            {
                var store = new ClassroomStore(Path.Combine(folder, "group-" + Guid.NewGuid().ToString("N") + ".json"));
                if (Editor.Group(this, store, true))
                    Open(store);
            });
            StyleButton(create, palette.Create, palette.CreateHover, palette.CreateInk, Brushes.Transparent);
            var import = Ui.Button(L.T("Импорт группы", "Import group"), "down", () => TransferDialog.ImportGroup(this, folder, Render));
            StyleButton(import, palette.Small, palette.SmallHover, palette.Ink, palette.Line);
            import.Margin = new Thickness(0, 0, 8, 0);
            var actions = Ui.Row();
            actions.HorizontalAlignment = HorizontalAlignment.Right;
            actions.Margin = new Thickness(0, 14, 0, 12);
            actions.Children.Add(import);
            actions.Children.Add(create);
            page.Children.Add(actions);
            var legacy = Path.Combine(folder, "classroom.json");
            var files = (File.Exists(legacy) ? new[] { legacy } : new string[0])
                .Concat(Directory.GetFiles(folder, "group-*.json").OrderBy(path => path)).ToArray();
            if (files.Length == 0)
                page.Children.Add(EmptyGroups());
            foreach (var path in files)
            {
                try { page.Children.Add(GroupTile(new ClassroomStore(path))); }
                catch (Exception error)
                {
                    if (!(error is IOException || error is UnauthorizedAccessException || error is SerializationException)) throw;
                    page.Children.Add(Ui.Wrap(L.T("Не удалось открыть файл группы ", "Could not open group file ") + Path.GetFileName(path), 14, palette.Ink));
                }
            }
            var layout = new DockPanel { Background = palette.Background };
            var languages = Ui.Row();
            languages.Children.Add(LanguageButton("RU", "Русский", false));
            var separator = Ui.Text("|", 13, palette.Muted);
            separator.Margin = new Thickness(4, 0, 4, 0);
            languages.Children.Add(separator);
            languages.Children.Add(LanguageButton("EN", "English", true));
            var toggle = Ui.Box(palette.Card, palette.Line, 8);
            toggle.Padding = new Thickness(3);
            toggle.Child = languages;
            var controls = Ui.Row();
            controls.HorizontalAlignment = HorizontalAlignment.Right;
            controls.Children.Add(PaletteButton());
            controls.Children.Add(toggle);
            var footer = new Border
            {
                Background = palette.Background, BorderBrush = palette.Line, BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(25, 11, 25, 16), Child = controls
            };
            DockPanel.SetDock(footer, Dock.Bottom);
            layout.Children.Add(footer);
            var list = Ui.Scroll(page);
            list.Margin = new Thickness(0, 0, 0, 10);
            if (palette != GroupsPalette.All[0])
            {
                list.Resources["ScrollBarTrackBrush"] = palette.Background;
                list.Resources["ScrollBarThumbBrush"] = palette.Muted;
                list.Resources["ScrollBarThumbHoverBrush"] = palette.Ink;
            }
            layout.Children.Add(list);
            Content = layout;
        }

        private Button LanguageButton(string caption, string name, bool english)
        {
            bool selected = english == L.IsEnglish;
            var button = Ui.Button(caption, null, () => SetLanguage(english));
            StyleButton(button, selected ? palette.Small : Brushes.Transparent, palette.SmallHover,
                selected ? palette.Ink : palette.Muted, selected ? palette.Line : Brushes.Transparent);
            button.Height = 30;
            button.Padding = new Thickness(10, 0, 10, 0);
            button.ToolTip = name;
            AutomationProperties.SetName(button, name);
            AutomationProperties.SetItemStatus(button, selected ? L.T("Выбран", "Selected") : "");
            return button;
        }

        private Button PaletteButton()
        {
            var menu = new ContextMenu
            {
                Background = palette.Card, Foreground = palette.Ink, BorderBrush = palette.Line, Placement = PlacementMode.Top
            };
            foreach (var option in GroupsPalette.All)
            {
                var entry = new MenuItem
                {
                    Header = option.Name, IsCheckable = true, IsChecked = option == palette,
                    Icon = new Ellipse { Width = 13, Height = 13, Fill = option.Swatch, Stroke = option.Ink }
                };
                entry.Click += delegate
                {
                    if (option == palette)
                    {
                        entry.IsChecked = true;
                        return;
                    }
                    try { option.Save(folder); }
                    catch (Exception error)
                    {
                        if (!(error is IOException || error is UnauthorizedAccessException)) throw;
                        entry.IsChecked = false;
                        MessageBox.Show(this, L.T("Не удалось сохранить оформление. ", "Could not save the appearance. ")
                            + error.Message, Ui.AppName, MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    palette = option;
                    Render();
                };
                menu.Items.Add(entry);
            }

            var button = Ui.Button(L.T("Оформление окна выбора группы", "Group picker appearance"), null,
                () => menu.IsOpen = true, false, true);
            button.ContextMenu = menu;
            menu.PlacementTarget = button;
            StyleButton(button, Brushes.Transparent, Brushes.Transparent, palette.Ink, Brushes.Transparent);
            button.Width = button.MinWidth = button.Height = 36;
            button.Padding = new Thickness(0);
            button.Margin = new Thickness(0, 0, 8, 0);
            AutomationProperties.SetItemStatus(button, palette.Name);
            var circles = new Grid();
            var outer = new Ellipse { Width = 34, Height = 34, Fill = palette.Small, Stroke = palette.Line };
            circles.Children.Add(outer);
            circles.Children.Add(new Ellipse { Width = 16, Height = 16, Fill = palette.Swatch, Stroke = palette.Ink });
            button.Content = circles;
            button.MouseEnter += delegate { outer.Fill = palette.SmallHover; };
            button.MouseLeave += delegate { outer.Fill = palette.Small; };
            return button;
        }

        private void ApplyCaptionColors() { Ui.SetCaptionColors(this, palette.Caption, palette.CaptionText); }

        private void StyleButton(Button button, Brush background, Brush hover, Brush foreground, Brush border)
        {
            button.Template = (ControlTemplate)FindResource("GroupsButtonTemplate");
            button.Background = background;
            button.Tag = hover;
            button.Foreground = foreground;
            button.BorderBrush = border;
            var row = button.Content as StackPanel;
            if (row != null)
                foreach (var icon in row.Children.OfType<System.Windows.Shapes.Path>())
                    icon.Stroke = foreground;
        }

        private Border EmptyGroups()
        {
            var panel = new StackPanel();
            panel.Children.Add(Ui.Wrap(L.T("Пока нет групп", "No groups yet"), 17, palette.Ink, true));
            var hint = Ui.Wrap(L.T("Создайте группу, чтобы начать работу.", "Create a group to get started."), 13, palette.Muted);
            hint.Margin = new Thickness(0, 5, 0, 0);
            panel.Children.Add(hint);
            var box = Ui.Box(palette.Card, palette.Line);
            box.Padding = new Thickness(16);
            box.Child = panel;
            return box;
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
            labels.Children.Add(Ui.Wrap(group.DisplayName, 20, palette.Ink, true));
            var schedule = Ui.Wrap(group.TopicName + " · " + group.ScheduleLabel, 14, palette.Muted);
            schedule.Margin = new Thickness(0, 5, 0, 0);
            labels.Children.Add(schedule);
            var open = Ui.Button(L.T("Открыть группу — ", "Open group — ") + group.DisplayName, null, () => Open(store));
            open.Content = labels;
            open.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            open.Height = double.NaN;
            open.MinHeight = 75;
            open.Padding = new Thickness(15, 13, 65, 13);
            StyleButton(open, palette.Card, palette.CardHover, palette.Ink, palette.Line);

            var delete = Ui.Button(L.T("Удалить группу — ", "Delete group — ") + group.DisplayName,
                "trash", () => ConfirmGroupDeletion(store), false, true);
            StyleButton(delete, palette.Small, palette.SmallHover, palette.Ink, palette.Line);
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
