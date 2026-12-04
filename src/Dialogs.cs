using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace TeacherPowerToys
{
    internal sealed class Editor : Window
    {
        private readonly StackPanel fields = new StackPanel();
        private readonly StackPanel actions = Ui.Row();
        private readonly TextBlock errorText = Ui.Wrap("", 13, Ui.Error);
        private Control firstField;

        private Editor(Window owner, string title, string subtitle, string submit, Action save)
        {
            Ui.SetupWindow(this);
            Owner = owner;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.Height;
            Width = 510;
            Title = title + " · " + Ui.AppName;

            var surface = new StackPanel { Margin = new Thickness(25, 19, 25, 23) };
            surface.Children.Add(Ui.Text(title, 25, Ui.TextColor, true));
            var caption = Ui.Wrap(subtitle, 14, Ui.Muted);
            caption.Margin = new Thickness(0, 5, 0, 10);
            surface.Children.Add(caption);
            surface.Children.Add(fields);
            errorText.Visibility = Visibility.Collapsed;
            errorText.Margin = new Thickness(0, 12, 0, 0);
            surface.Children.Add(errorText);

            actions.HorizontalAlignment = HorizontalAlignment.Right;
            actions.Margin = new Thickness(0, 20, 0, 0);
            var cancel = Ui.Button(L.T("Отмена", "Cancel"), null, Close);
            cancel.IsCancel = true;
            actions.Children.Add(cancel);
            var commit = Ui.Button(submit, "check", delegate
            {
                try
                {
                    save();
                }
                catch (Exception error)
                {
                    if (!(error is ArgumentException || error is IOException ||
                    error is UnauthorizedAccessException || error is SerializationException || error is OverflowException))
                        throw;
                    bool validation = error is ArgumentException;
                    ShowError(validation ? error.Message : L.T("Не удалось сохранить данные. ", "Could not save changes. ") + error.Message);
                    return;
                }
                DialogResult = true;
            }, true);
            commit.IsDefault = true;
            commit.Margin = new Thickness(8, 0, 0, 0);
            actions.Children.Add(commit);
            surface.Children.Add(actions);
            var scroll = Ui.Scroll(surface);
            scroll.MaxHeight = Math.Max(320, SystemParameters.WorkArea.Height - 90);
            Content = scroll;
            Loaded += delegate { firstField.Focus(); };
        }

        public static bool Group(Window owner, ClassroomStore store, bool creating)
        {
            const int nameLimit = 25;
            const int headingLimit = 20;
            var group = store.Group;
            GroupThemeLibrary library;
            try
            {
                library = GroupThemeLibrary.Load(store.DataFolder);
                library.Include(group, false);
            }
            catch (Exception error)
            {
                if (!(error is IOException || error is UnauthorizedAccessException || error is SerializationException))
                    throw;
                MessageBox.Show(owner, L.T("Не удалось открыть список тем. ", "Could not open the theme list.") + error.Message,
                    Ui.AppName, MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            var today = ClassSchedule.MoscowToday();
            var end = new DateTime(today.Month > 5 ? today.Year + 1 : today.Year, 5, 31);
            var name = Input(creating ? "" : group.Name, nameLimit);
            string addNew = L.T("Новое", "New");
            var presetTopics = GroupProfile.Topics;
            var presetStyles = new[] { L.T("По теме занятия", "Use lesson topic") }.Concat(GroupProfile.Styles).ToArray();
            var savedTopics = library.Topics.ToList();
            var savedStyles = library.Styles.ToList();
            int firstCustomTopic = presetTopics.Length;
            int firstCustomStyle = presetStyles.Length;
            int newTopicIndex = firstCustomTopic + savedTopics.Count;
            int newStyleIndex = firstCustomStyle + savedStyles.Count;
            var topic = Options(presetTopics.Concat(savedTopics).Concat(new[] { addNew }),
                group.CustomTopic == null ? group.Topic : firstCustomTopic + savedTopics.FindIndex(
                    value => string.Equals(value, group.CustomTopic, StringComparison.OrdinalIgnoreCase)));
            var style = Options(presetStyles.Concat(savedStyles.Select(value => value.Name)).Concat(new[] { addNew }),
                group.CustomStyle == null ? (group.Style ?? -1) + 1 : firstCustomStyle + savedStyles.FindIndex(
                    value => string.Equals(value.Name, group.CustomStyle, StringComparison.OrdinalIgnoreCase)));
            var topicName = Input("", nameLimit);
            var styleName = Input("", nameLimit);
            var styleBanners = new Dictionary<int, string>();
            for (int i = 0; i < savedStyles.Count; i++)
                styleBanners[firstCustomStyle + i] = savedStyles[i].Banner;
            styleBanners[style.SelectedIndex] = group.StyleBanner;
            var editedBanners = new HashSet<int>();
            var startDate = Input((creating ? today : group.Start).ToString("dd.MM.yyyy"), 10);
            var endDate = Input((creating ? end : group.End).ToString("dd.MM.yyyy"), 10);
            var time = Input(group.Time ?? "", 5);
            var banner = Input(group.Banner ?? "", headingLimit);
            var ratingTitle = Input(group.RatingTitle ?? "", headingLimit);
            var tasksTitle = Input(group.TasksTitle ?? "", headingLimit);
            var background = Input(group.Background ?? "", 7);
            var days = Enumerable.Range(1, 7).Select(number => number % 7).Select(number =>
                new CheckBox { Content = GroupProfile.Days[number], Tag = number, Foreground = Ui.TextColor,
                    Margin = new Thickness(0, 0, 10, 0), IsChecked = !creating && (group.Weekdays & (1 << number)) != 0 }).ToArray();
            var dayTimes = days.ToDictionary(day => (int)day.Tag, day =>
            {
                string custom;
                return Input(group.DayTimes != null && group.DayTimes.TryGetValue((int)day.Tag, out custom) ? custom : "", 5);
            });
            string pendingFont = null;
            string fontId = group.FontId;
            Func<GroupProfile> appearance = delegate
            {
                string hex = background.Text.Trim();
                if (hex.Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(hex, "^#[0-9A-Fa-f]{6}$"))
                    throw new ArgumentException(L.T("Укажите цвет как #RRGGBB, например #102435.", "Enter a color as #RRGGBB, for example #102435."));
                int topicIndex = topic.SelectedIndex;
                int styleIndex = style.SelectedIndex;
                string customTopic = topicIndex == newTopicIndex ? LimitedGroupText(topicName)
                    : topicIndex >= firstCustomTopic ? savedTopics[topicIndex - firstCustomTopic] : null;
                string customStyle = styleIndex == newStyleIndex ? LimitedGroupText(styleName)
                    : styleIndex >= firstCustomStyle ? savedStyles[styleIndex - firstCustomStyle].Name : null;
                string styleBanner;
                styleBanners.TryGetValue(styleIndex, out styleBanner);
                return new GroupProfile
                {
                    Name = LimitedGroupText(name), Topic = customTopic == null ? topicIndex : 0,
                    Style = customStyle != null || styleIndex == 0 ? (int?)null : styleIndex - 1,
                    CustomTopic = customTopic, TopicPicture = group.TopicPicture,
                    CustomStyle = customStyle, StyleBanner = styleBanner,
                    Brand = group.Brand, Banner = LimitedGroupText(banner), RatingTitle = LimitedGroupText(ratingTitle),
                    TasksTitle = LimitedGroupText(tasksTitle), Background = hex, FontId = fontId
                };
            };
            var editor = new Editor(owner, creating ? L.T("Новая группа", "New group") : L.T("Стиль и расписание", "Style and schedule"),
                L.T("Пустые поля оформления используют значения выбранной темы.", "Leave style fields blank to use the selected theme defaults."), L.T("Сохранить", "Save"), delegate
            {
                var profile = appearance();
                if (string.IsNullOrEmpty(profile.Name))
                    throw new ArgumentException(L.T("Укажите название группы.", "Enter a group name."));
                if (profile.CustomTopic == "")
                    throw new ArgumentException(L.T("Введите название новой темы занятия.", "Enter a name for the new lesson topic."));
                if (profile.CustomStyle == "")
                    throw new ArgumentException(L.T("Введите название новой темы оформления.", "Enter a name for the new visual theme."));
                if (topic.SelectedIndex == newTopicIndex &&
                    presetTopics.Concat(savedTopics).Contains(profile.CustomTopic, StringComparer.OrdinalIgnoreCase))
                    throw new ArgumentException(L.T("Такая тема занятия уже есть. Выберите её из списка.", "This lesson topic already exists. Select it from the list."));
                if (style.SelectedIndex == newStyleIndex &&
                    presetStyles.Concat(savedStyles.Select(value => value.Name)).Contains(profile.CustomStyle, StringComparer.OrdinalIgnoreCase))
                    throw new ArgumentException(L.T("Такое оформление уже есть. Выберите его из списка.", "This visual style already exists. Select it from the list."));
                int weekdays = days.Where(day => day.IsChecked == true).Sum(day => 1 << (int)day.Tag);
                if (weekdays == 0)
                    throw new ArgumentException(L.T("Выберите дни занятий.", "Select lesson days."));
                DateTime from, until, parsedTime;
                if (!DateTime.TryParseExact(startDate.Text.Trim(), "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out from) ||
                    !DateTime.TryParseExact(endDate.Text.Trim(), "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out until) ||
                    until < from || from.Year < 2000 || until.Year > 2100)
                    throw new ArgumentException(L.T("Укажите период занятий в формате ДД.ММ.ГГГГ. Дата окончания должна быть не раньше даты начала.", "Enter dates in DD.MM.YYYY format. The end date must be on or after the start date."));
                string hours = time.Text.Trim();
                if (hours.Length > 0 && !DateTime.TryParseExact(hours, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedTime))
                    throw new ArgumentException(L.T("Укажите время в формате ЧЧ:ММ.", "Enter a time in HH:MM format."));
                var overrides = new Dictionary<int, string>();
                foreach (var day in days.Where(day => day.IsChecked == true))
                {
                    int index = (int)day.Tag;
                    string dayTime = dayTimes[index].Text.Trim();
                    if (dayTime.Length == 0)
                        continue;
                    if (!DateTime.TryParseExact(dayTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedTime))
                        throw new ArgumentException(L.T("Проверьте время для «", "Check the time for “") + GroupProfile.Days[index] + L.T("». Формат ЧЧ:ММ.", "”. Use HH:MM."));
                    overrides.Add(index, dayTime);
                }
                if (pendingFont != null)
                {
                    fontId = Guid.NewGuid().ToString("N");
                    string target = Path.Combine(store.DataFolder, "fonts", fontId);
                    Directory.CreateDirectory(target);
                    File.Copy(pendingFont, Path.Combine(target, "font" + Path.GetExtension(pendingFont)));
                    pendingFont = null;
                }
                profile.Weekdays = weekdays;
                profile.Time = hours;
                profile.DayTimes = overrides.Count == 0 ? null : overrides;
                profile.From = ClassSchedule.Key(from);
                profile.Until = ClassSchedule.Key(until);
                profile.FontId = fontId;
                library.Include(profile, editedBanners.Contains(style.SelectedIndex));
                library.Save();
                store.SaveGroup(profile);
            });
            editor.Field(L.T("Название группы", "Group name"), name);
            editor.Field(L.T("Тема занятия", "Lesson topic"), topic);
            var topicFields = editor.CustomFields(topic, newTopicIndex);
            editor.Field(L.T("Название новой темы занятия", "New lesson topic name"), topicName, topicFields);
            var weekdaysRow = new System.Windows.Controls.Primitives.UniformGrid { Columns = 7, Margin = new Thickness(0, 4, 0, 0) };
            foreach (var day in days)
            {
                int index = (int)day.Tag;
                var cell = new StackPanel { Margin = new Thickness(0, 0, 3, 0) };
                var field = dayTimes[index];
                field.Padding = new Thickness(4, 7, 2, 7);
                AutomationProperties.SetName(field, L.T("Время в день ", "Time on ") + GroupProfile.Days[index]);
                field.IsEnabled = day.IsChecked == true;
                day.Checked += delegate { field.IsEnabled = true; };
                day.Unchecked += delegate { field.IsEnabled = false; };
                cell.Children.Add(day);
                cell.Children.Add(field);
                weekdaysRow.Children.Add(cell);
            }
            editor.fields.Children.Add(Ui.Text(L.T("Дни занятий и время по дням", "Lesson days and times"), 13, Ui.TextColor, true));
            editor.fields.Children.Add(weekdaysRow);
            editor.Field(L.T("Время занятия (ЧЧ:ММ)", "Lesson time (HH:MM)"), time);
            editor.Field(L.T("Начало периода (ДД.ММ.ГГГГ)", "Start date (DD.MM.YYYY)"), startDate);
            editor.Field(L.T("Конец периода (ДД.ММ.ГГГГ)", "End date (DD.MM.YYYY)"), endDate);
            editor.Field(L.T("Визуальное оформление", "Visual style"), style);
            var styleFields = editor.CustomFields(style, newStyleIndex);
            editor.Field(L.T("Название нового оформления", "New visual style name"), styleName, styleFields);
            var bannerFields = new StackPanel();
            editor.fields.Children.Add(bannerFields);
            Action refreshBanner = delegate
            {
                bannerFields.Children.Clear();
                int selection = style.SelectedIndex;
                string picture;
                styleBanners.TryGetValue(selection, out picture);
                editor.ImageField(L.T("Баннер оформления", "Style banner"), false, picture, ImagePreview, value =>
                {
                    styleBanners[selection] = value;
                    editedBanners.Add(selection);
                }, bannerFields, 1600);
            };
            style.SelectionChanged += delegate { refreshBanner(); };
            refreshBanner();
            var bannerHint = Ui.Wrap(L.T("Рекомендуемый размер — 1540 × 400 пикселей (примерно 4:1).",
                "Recommended size: 1540 × 400 pixels (about 4:1)."), 12, Ui.Muted);
            bannerHint.Margin = new Thickness(0, 7, 0, 0);
            editor.fields.Children.Add(bannerHint);
            editor.Field(L.T("Надпись на главном баннере", "Main banner text"), banner);
            var bannerTextHint = Ui.Wrap(L.T("Текст баннера также отображается в верхней панели.", "The banner text also appears in the top bar."), 12, Ui.Muted);
            bannerTextHint.Margin = new Thickness(0, 5, 0, 0);
            editor.fields.Children.Add(bannerTextHint);
            editor.Field(L.T("Заголовок рейтинга", "Leaderboard heading"), ratingTitle);
            editor.Field(L.T("Заголовок заданий", "Tasks heading"), tasksTitle);
            editor.Field(L.T("Цвет фона (#RRGGBB)", "Background color (#RRGGBB)"), background);

            var fontLabel = Ui.Wrap(fontId == null ? L.T("Шрифт по умолчанию", "Default font") : L.T("Загруженный шрифт", "Uploaded font"), 13, Ui.Muted);
            fontLabel.Margin = new Thickness(0, 10, 0, 5);
            editor.fields.Children.Add(fontLabel);
            var fontButtons = Ui.Row();
            fontButtons.Children.Add(Ui.Button(L.T("Загрузить шрифт", "Upload font"), null, delegate
            {
                var picker = new OpenFileDialog { Title = L.T("Выберите файл шрифта", "Choose a font file"), Filter = L.T("Шрифты (*.ttf;*.otf)|*.ttf;*.otf", "Fonts (*.ttf;*.otf)|*.ttf;*.otf") };
                if (picker.ShowDialog(editor) != true)
                    return;
                try
                {
                    string extension = Path.GetExtension(picker.FileName).ToLowerInvariant();
                    if (extension != ".ttf" && extension != ".otf")
                        throw new ArgumentException();
                    var glyph = new GlyphTypeface(new Uri(picker.FileName));
                    fontLabel.Text = string.Join(", ", glyph.FamilyNames.Values.Distinct());
                    pendingFont = picker.FileName;
                    editor.errorText.Visibility = Visibility.Collapsed;
                }
                catch (Exception error)
                {
                    if (!(error is ArgumentException || error is IOException || error is NotSupportedException ||
                        error is UnauthorizedAccessException || error is FormatException)) throw;
                    editor.ShowError(L.T("Не удалось открыть шрифт. Выберите исправный файл TTF или OTF.", "Could not open the font. Choose a valid TTF or OTF file."));
                }
            }));
            var reset = Ui.Button(L.T("Вернуть стандартный", "Restore default"), null, delegate { pendingFont = null; fontId = null; fontLabel.Text = L.T("Шрифт по умолчанию", "Default font"); });
            reset.Margin = new Thickness(8, 0, 0, 0);
            fontButtons.Children.Add(reset);
            editor.fields.Children.Add(fontButtons);
            var fontHint = Ui.Wrap(L.CyrillicFontHint, 12, Ui.Muted);
            fontHint.Margin = new Thickness(0, 8, 0, 0);
            editor.fields.Children.Add(fontHint);
            var preview = Ui.Button(L.T("Предпросмотр", "Preview"), null, delegate
            {
                try
                {
                    var draft = appearance();
                    var font = pendingFont == null ? GroupProfile.LoadFont(store.DataFolder, fontId)
                        : GroupProfile.PreviewFont(pendingFont);
                    new GroupPreview(editor, draft, font).ShowDialog();
                }
                catch (Exception error)
                {
                    if (!(error is ArgumentException || error is IOException || error is UnauthorizedAccessException ||
                        error is FormatException || error is NotSupportedException))
                        throw;
                    editor.ShowError(error.Message);
                }
            });
            preview.Margin = new Thickness(8, 0, 0, 0);
            editor.actions.Children.Insert(1, preview);
            return editor.ShowDialog() == true;
        }

        private StackPanel CustomFields(ComboBox selector, int customIndex)
        {
            var section = new StackPanel();
            Action refresh = () => section.Visibility = selector.SelectedIndex == customIndex ? Visibility.Visible : Visibility.Collapsed;
            selector.SelectionChanged += delegate { refresh(); };
            refresh();
            fields.Children.Add(section);
            return section;
        }

        private static string LimitedGroupText(TextBox field)
        {
            string value = field.Text.Trim();
            if (value.Length > field.MaxLength)
                throw new ArgumentException(string.Format(L.Culture,
                    L.T("Поле «{0}» должно содержать не больше {1} символов.", "The “{0}” field must contain at most {1} characters."),
                    AutomationProperties.GetName(field), field.MaxLength));
            return value;
        }

        private static ComboBox Options(System.Collections.Generic.IEnumerable<string> labels, int selected)
        {
            var result = new ComboBox();
            foreach (var label in labels)
                result.Items.Add(new ComboBoxItem { Content = label });
            result.SelectedIndex = selected;
            return result;
        }

        public static void Student(Window owner, ClassroomStore store, Student selected = null)
        {
            var name = Input(selected == null ? "" : selected.Name, ClassroomStore.MaxNameLength);
            var total = Input(selected == null ? "0" : selected.Points.ToString(CultureInfo.InvariantCulture), 20);
            string avatar = selected == null ? null : selected.Avatar;
            var theme = new ComboBox();
            foreach (var option in StudentThemes.All)
                theme.Items.Add(new ComboBoxItem { Content = StudentThemes.DisplayName(option.Name) });
            theme.SelectedIndex = selected == null ? StudentThemes.Next(store.Data.Students) : selected.Theme.Value;
            var editor = new Editor(owner, selected == null ? L.T("Новый ученик", "New student") : L.T("Карточка ученика", "Student card"),
                L.T("Имя, аватарка и баллы будут видны на экране показа.", "The name, avatar and points will appear on the presentation screen."), L.T("Сохранить", "Save"),
                () => store.SaveStudent(selected == null ? (Guid?)null : selected.Id, name.Text,
                    ParseTotal(total), avatar, theme.SelectedIndex));
            editor.Field(L.T("Имя ученика", "Student name"), name);
            editor.Field(L.T("Всего баллов", "Total points"), total);
            editor.Field(L.T("Оформление карточки", "Card theme"), theme);
            Func<string, Border> avatarView = picture =>
                ClassroomImages.Avatar(name.Text, picture, 96, StudentThemes.All[theme.SelectedIndex]);
            var preview = editor.ImageField(L.T("Аватарка", "Avatar"), true, avatar, avatarView, picture => avatar = picture);
            theme.SelectionChanged += delegate
            {
                if (theme.SelectedIndex >= 0)
                    preview.Content = avatarView(avatar);
            };
            name.TextChanged += delegate
            {
                if (avatar == null)
                    preview.Content = avatarView(null);
            };
            editor.ShowDialog();
        }

        public static void Task(Window owner, ClassroomStore store, LessonTask selected = null)
        {
            var title = Input(selected == null ? "" : selected.Title, ClassroomStore.MaxTitleLength);
            var description = Input(selected == null ? "" : selected.Description, ClassroomStore.MaxDescriptionLength);
            description.AcceptsReturn = true;
            description.TextWrapping = TextWrapping.Wrap;
            description.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            description.Height = 104;
            description.VerticalContentAlignment = VerticalAlignment.Top;
            var points = Input(selected == null ? "" : selected.Points.ToString(CultureInfo.InvariantCulture), 9);
            string picture = selected == null ? null : selected.Picture;
            var editor = new Editor(owner, selected == null ? L.T("Новое задание", "New task") : L.T("Редактировать задание", "Edit task"),
                L.T("Карточка появится на экране показа.", "The card will appear on the presentation screen."), L.T("Сохранить", "Save"),
                () => store.SaveTask(selected == null ? (Guid?)null : selected.Id, title.Text, description.Text, ParsePoints(points), picture));
            editor.Field(L.T("Название", "Title"), title);
            editor.Field(L.T("Описание (необязательно)", "Description (optional)"), description);
            editor.Field(L.T("Баллы за выполнение", "Points for completion"), points);
            editor.ImageField(L.T("Изображение задания", "Task image"), false, picture, ImagePreview, value => picture = value);
            editor.ShowDialog();
        }

        public static void Award(Window owner, ClassroomStore store, Student selected = null)
        {
            var students = new ComboBox();
            foreach (var student in store.Data.Students)
            {
                int index = students.Items.Add(new ComboBoxItem { Content = student.Name + "  ·  " + Ui.Points(student.Points), Tag = student.Id });
                if (selected != null && student.Id == selected.Id)
                    students.SelectedIndex = index;
            }
            if (students.SelectedIndex < 0)
                students.SelectedIndex = 0;

            var points = Input("", 9);
            var tasks = new ComboBox();
            var note = Input("", ClassroomStore.MaxPointNoteLength);
            var editor = new Editor(owner, L.T("Начислить баллы", "Award points"),
                L.T("Выберите ученика и укажите, на сколько изменить его результат.", "Choose a student and enter the number of points to add or subtract."), L.T("Сохранить", "Save"),
                delegate
                {
                    var student = (ComboBoxItem)students.SelectedItem;
                    if (student == null)
                        throw new ArgumentException(L.T("Выберите ученика.", "Select a student."));
                    var task = ((ComboBoxItem)tasks.SelectedItem).Tag as LessonTask;
                    store.Award((Guid)student.Tag, ParsePoints(points), task == null ? (Guid?)null : task.Id, note.Text);
                });
            editor.Field(L.T("Ученик", "Student"), students);
            tasks.Items.Add(new ComboBoxItem { Content = L.T("Вручную", "Manual entry") });
            foreach (var task in store.OrderedTasks(false))
                tasks.Items.Add(new ComboBoxItem { Content = task.Title + "  ·  +" + Ui.Number(task.Points), Tag = task });
            tasks.SelectedIndex = 0;
            tasks.SelectionChanged += delegate
            {
                var task = tasks.SelectedItem as ComboBoxItem;
                var lessonTask = task == null ? null : task.Tag as LessonTask;
                points.Text = lessonTask == null ? "" : lessonTask.Points.ToString(CultureInfo.InvariantCulture);
            };
            if (tasks.Items.Count > 1)
                editor.Field(L.T("Выполненное задание", "Completed task"), tasks);
            editor.Field(L.T("Баллы", "Points"), points);
            editor.Field(L.T("За что начислены баллы (необязательно)", "Reason for the points (optional)"), note);
            var hint = Ui.Wrap(L.T("Для списания введите число со знаком минус.", "Enter a negative number to deduct points."), 12, Ui.Muted);
            hint.Margin = new Thickness(0, 6, 0, 0);
            editor.fields.Children.Add(hint);
            if (selected != null)
                editor.firstField = points;
            editor.ShowDialog();
        }

        private void Field(string label, Control input, Panel section = null)
        {
            var caption = new Label
            {
                Content = label, Target = input, Foreground = Ui.TextColor,
                FontWeight = FontWeights.SemiBold, FontSize = 13, Padding = new Thickness(0, 10, 0, 5)
            };
            AutomationProperties.SetName(input, label);
            var target = section ?? fields;
            target.Children.Add(caption);
            target.Children.Add(input);
            if (firstField == null)
                firstField = input;
        }

        private ContentControl ImageField(string label, bool avatar, string current, Func<string, Border> render,
            Action<string> set, Panel section = null, int maxSide = 1080)
        {
            var caption = Ui.Text(label, 13, Ui.TextColor, true);
            caption.Margin = new Thickness(0, 11, 0, 6);
            var target = section ?? fields;
            target.Children.Add(caption);

            var row = ClassroomViews.Grid(0, 12, -1);
            var preview = new ContentControl
            {
                HorizontalContentAlignment = avatar ? HorizontalAlignment.Left : HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Center,
                Content = render(current)
            };
            ClassroomViews.Put(row, preview, 0);
            var remove = Ui.Button(avatar ? L.T("Убрать фото", "Remove photo") : L.T("Убрать изображение", "Remove image"), "trash", delegate
            {
                set(null);
                preview.Content = render(null);
                errorText.Visibility = Visibility.Collapsed;
            });
            remove.IsEnabled = current != null;
            remove.Click += delegate { remove.IsEnabled = false; };
            var choose = Ui.Button(avatar ? L.T("Выбрать фото", "Choose photo") : L.T("Выбрать изображение", "Choose image"), "photo", delegate
            {
                var picker = new OpenFileDialog
                {
                    Title = avatar ? L.T("Выберите фото ученика", "Choose a student photo") : label,
                    Filter = L.T("Изображения (*.jpg, *.png, *.bmp, *.gif, *.tiff)|*.jpg;*.jpeg;*.jfif;*.png;*.bmp;*.gif;*.tif;*.tiff|Все файлы|*.*", "Images (*.jpg, *.png, *.bmp, *.gif, *.tiff)|*.jpg;*.jpeg;*.jfif;*.png;*.bmp;*.gif;*.tif;*.tiff|All files|*.*"),
                    CheckFileExists = true
                };
                if (picker.ShowDialog(this) != true)
                    return;
                try
                {
                    string picture = ClassroomImages.Import(picker.FileName, avatar, maxSide);
                    preview.Content = render(picture);
                    set(picture);
                    remove.IsEnabled = true;
                    errorText.Visibility = Visibility.Collapsed;
                }
                catch (Exception error)
                {
                    if (!(error is ArgumentException || error is IOException || error is UnauthorizedAccessException ||
                          error is ExternalException || error is OutOfMemoryException))
                        throw;
                    ShowError(L.T("Не удалось открыть изображение. ", "Could not open the image. ") + error.Message);
                }
            });
            var actions = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            actions.Children.Add(choose);
            remove.Margin = new Thickness(0, 8, 0, 0);
            actions.Children.Add(remove);
            ClassroomViews.Put(row, actions, 2);
            target.Children.Add(row);
            return preview;
        }

        private static Border ImagePreview(string encoded)
        {
            var photo = ClassroomImages.Decode(encoded);
            var preview = Ui.Box(Ui.Panel, Ui.Line, 7);
            preview.Height = 132;
            if (photo == null)
                preview.Child = Ui.Icon("photo", Ui.Muted, 23);
            else
                preview.Child = new Image { Source = photo, Stretch = Stretch.Uniform, Margin = new Thickness(4) };
            return preview;
        }

        private void ShowError(string message)
        {
            errorText.Text = message;
            errorText.Visibility = Visibility.Visible;
            errorText.BringIntoView();
        }

        private static TextBox Input(string value, int limit)
        {
            return new TextBox { Text = value, MaxLength = limit, FontSize = 15 };
        }

        private static int ParsePoints(TextBox input)
        {
            int value;
            if (!int.TryParse(input.Text.Replace('−', '-'), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                throw new ArgumentException(L.T("Введите целое число баллов.", "Enter a whole number of points."));
            return value;
        }

        private static long ParseTotal(TextBox input)
        {
            long value;
            if (!long.TryParse(input.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) || value < 0)
                throw new ArgumentException(L.T("Укажите общее количество баллов целым неотрицательным числом.", "Enter a whole number of points of zero or more."));
            return value;
        }
    }
}
