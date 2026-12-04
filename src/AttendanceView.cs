using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Views = TeacherPowerToys.ClassroomViews;

namespace TeacherPowerToys
{
    internal sealed class AttendanceView : StackPanel
    {
        private readonly Window owner;
        private readonly ClassroomStore store;
        private DateTime selected;
        private GroupProfile Group { get { return store.Group; } }

        public AttendanceView(Window owner, ClassroomStore store)
        {
            this.owner = owner;
            this.store = store;
            selected = ClassSchedule.InitialLesson(Group);
        }

        public void Refresh()
        {
            Children.Clear();
            var header = Views.Grid(0, -1);
            header.Margin = new Thickness(0, 0, 0, 12);
            var title = new StackPanel();
            title.Children.Add(Ui.Text(L.T("Календарь занятий", "Lesson calendar"), 23, Ui.WorkspaceText, true));
            var summary = Ui.Wrap(Group.ScheduleLabel + L.T(" · до ", " · until ") + Group.End.ToString("dd.MM.yyyy"), 13, Ui.WorkspaceMuted);
            summary.Margin = new Thickness(0, 3, 0, 0);
            title.Children.Add(summary);
            Views.Put(header, title, 0);
            Views.Put(header, Ui.Button(L.T("Добавить ученика", "Add student"), "plus", () => Editor.Student(owner, store)), 1);
            Children.Add(header);

            string day = ClassSchedule.Key(selected);
            var signedIn = new HashSet<Guid>(store.Data.Attendance.Where(mark => mark.Day == day).Select(mark => mark.StudentId));
            var content = Views.Grid(320, 12, 0);
            Views.Put(content, MonthView(), 0);
            Views.Put(content, Roster(signedIn), 2);
            Children.Add(content);
            UpdateHolidays(selected.Year);
        }

        private async void UpdateHolidays(int year)
        {
            if (!await HolidayCalendar.UpdateAsync(year) || selected.Year != year)
                return;

            if (ClassSchedule.IsHoliday(selected) &&
                !store.Data.Attendance.Any(mark => mark.Day == ClassSchedule.Key(selected)))
                MoveMonth(0);
            else
                Refresh();
        }

        private Border MonthView()
        {
            var month = new DateTime(selected.Year, selected.Month, 1);
            var contents = new StackPanel();
            var navigation = Views.Grid(-1, 0, -1);
            var previous = Ui.Button(L.T("Предыдущий месяц", "Previous month"), "left", () => MoveMonth(-1), false, true);
            var recorded = store.Data.Attendance.Select(mark => GroupProfile.ParseDate(mark.Day)).ToList();
            var first = recorded.Concat(new[] { Group.Start }).Min();
            var last = recorded.Concat(new[] { Group.End }).Max();
            previous.IsEnabled = month > new DateTime(first.Year, first.Month, 1);
            previous.Height = 34;
            Views.Put(navigation, previous, 0);
            string monthLabel = month.ToString("MMMM yyyy", L.Culture);
            var label = Ui.Text(L.Culture.TextInfo.ToTitleCase(monthLabel), 16, Ui.TextColor, true);
            label.TextAlignment = TextAlignment.Center;
            Views.Put(navigation, label, 1);
            var next = Ui.Button(L.T("Следующий месяц", "Next month"), "right", () => MoveMonth(1), false, true);
            next.IsEnabled = month < new DateTime(last.Year, last.Month, 1);
            next.Height = 34;
            Views.Put(navigation, next, 2);
            contents.Children.Add(navigation);

            var weekdays = new UniformGrid { Columns = 7, Margin = new Thickness(0, 12, 0, 4) };
            var dayNames = GroupProfile.Days;
            for (int index = 0; index < dayNames.Length; index++)
            {
                int dayIndex = (index + 1) % 7;
                bool scheduled = (Group.Weekdays & (1 << dayIndex)) != 0;
                var name = Ui.Text(dayNames[dayIndex], 12, scheduled ? Ui.Accent : Ui.Muted, true);
                name.TextAlignment = TextAlignment.Center;
                weekdays.Children.Add(name);
            }
            contents.Children.Add(weekdays);

            var dates = new UniformGrid { Columns = 7 };
            int offset = ((int)month.DayOfWeek + 6) % 7;
            for (int index = 0; index < offset; index++)
                dates.Children.Add(new Border());
            for (int day = 1; day <= DateTime.DaysInMonth(month.Year, month.Month); day++)
                dates.Children.Add(DayCell(month.AddDays(day - 1)));
            contents.Children.Add(dates);

            var legend = Ui.Wrap(L.T("Цветом выделены доступные занятия. Янтарным отмечены праздничные дни.", "Lesson days are highlighted. Holidays are marked in amber."), 12, Ui.Muted);
            legend.Margin = new Thickness(1, 10, 1, 0);
            contents.Children.Add(legend);
            var source = Ui.Wrap(HolidayCalendar.HasPublishedYear(month.Year)
                ? L.T("Источник праздников — XMLCalendar", "Holiday source: XMLCalendar")
                : L.T("Встроенный календарь праздников", "Built-in holiday calendar"), 12, Ui.Muted);
            source.Margin = new Thickness(1, 4, 1, 0);
            contents.Children.Add(source);
            var card = Ui.Box(Ui.Panel, Ui.Line);
            card.Padding = new Thickness(12);
            card.VerticalAlignment = VerticalAlignment.Top;
            card.Child = contents;
            return card;
        }

        private FrameworkElement DayCell(DateTime date)
        {
            string day = date.Day.ToString(CultureInfo.InvariantCulture);
            bool holiday = ClassSchedule.IsHoliday(date);
            var holidayColor = Ui.Color("#F5CB88");
            if (ClassSchedule.IsLesson(date, Group) || store.Data.Attendance.Any(mark => mark.Day == ClassSchedule.Key(date)))
            {
                bool active = date == selected;
                var button = Ui.Button(day, null, () => { selected = date; Refresh(); }, active);
                button.Padding = new Thickness(0);
                button.MinWidth = 0;
                button.Height = 32;
                button.Margin = new Thickness(2);
                AutomationProperties.SetName(button, date.ToString("dd MMMM yyyy", L.Culture));
                if (!active)
                {
                    button.Background = Ui.AccentPanel;
                    button.Foreground = Ui.Accent;
                }
                if (holiday)
                {
                    button.Background = Ui.Panel;
                    button.Foreground = holidayColor;
                    button.BorderBrush = active ? holidayColor : Ui.Line;
                    button.ToolTip = L.T("Праздничный выходной · сохранённые отметки", "Holiday · saved attendance");
                }
                return button;
            }
            var text = Ui.Text(day, 13, holiday ? holidayColor : Ui.Muted);
            text.TextAlignment = TextAlignment.Center;
            text.Height = 32;
            text.Margin = new Thickness(2);
            if (holiday)
                text.ToolTip = L.T("Праздничный выходной", "Holiday");
            return text;
        }

        private Border Roster(HashSet<Guid> signedIn)
        {
            var list = new StackPanel();
            bool scheduled = ClassSchedule.IsLesson(selected, Group);
            string day = selected.ToString("d MMMM yyyy", L.Culture);
            string hours = Group.TimeFor(selected.DayOfWeek);
            if (scheduled && !string.IsNullOrEmpty(hours))
                day += " · " + hours;
            list.Children.Add(Ui.Text(day, 20, Ui.TextColor, true));
            var count = Ui.Wrap(scheduled ? L.T("Присутствуют ", "Present: ") + signedIn.Count + L.T(" из ", " of ") + store.Data.Students.Count
                + L.T("  ·  +5 баллов за занятие", "  ·  +5 points per lesson") : signedIn.Count > 0 ? L.T("Отметки по прежнему расписанию", "Attendance from the previous schedule") : L.T("На эту дату занятия нет", "No lesson on this date"), 13, Ui.Muted);
            count.Margin = new Thickness(0, 4, 0, 9);
            list.Children.Add(count);
            if (scheduled && store.Data.Students.Count == 0)
                list.Children.Add(Ui.Wrap(L.T("Добавьте ученика, чтобы отметить присутствие.", "Add a student to record attendance."), 14, Ui.Muted));
            foreach (var student in store.Data.Students.Where(student => scheduled || signedIn.Contains(student.Id)))
                list.Children.Add(StudentRow(student, signedIn.Contains(student.Id)));
            var card = Ui.Box(Ui.Panel, Ui.Line);
            card.VerticalAlignment = VerticalAlignment.Top;
            card.Padding = new Thickness(14);
            card.Child = list;
            return card;
        }

        private Border StudentRow(Student student, bool present)
        {
            var row = Views.Grid(-1, 0, -1);
            row.Margin = new Thickness(0, 6, 0, 6);
            var avatar = ClassroomImages.Avatar(student.Name, student.Avatar, 34, StudentThemes.All[student.Theme.Value]);
            Views.Put(row, avatar, 0);
            var name = Ui.Wrap(student.Name, 15, Ui.TextColor, true);
            name.Margin = new Thickness(8, 0, 8, 0);
            Views.Put(row, name, 1);
            var mark = Ui.Button(present ? L.T("Присутствовал", "Present") : L.T("Отметить", "Mark present"), present ? "check" : null,
                () => SetPresence(student.Id, !present), present);
            mark.Height = 34;
            mark.ToolTip = present ? L.T("Снять отметку присутствия", "Remove attendance mark") : L.T("Отметить присутствие", "Mark attendance");
            AutomationProperties.SetName(mark, (present ? L.T("Снять отметку — ", "Remove attendance — ") : L.T("Отметить присутствие — ", "Mark attendance — ")) + student.Name);
            Views.Put(row, mark, 2);
            return new Border { BorderThickness = new Thickness(0, 1, 0, 0), BorderBrush = Ui.Line, Child = row };
        }

        private void MoveMonth(int offset)
        {
            var month = new DateTime(selected.Year, selected.Month, 1).AddMonths(offset);
            var lesson = ClassSchedule.ForGroup(Group).Concat(store.Data.Attendance.Select(mark => GroupProfile.ParseDate(mark.Day)))
                .Where(day => day.Year == month.Year && day.Month == month.Month).OrderBy(day => day).FirstOrDefault();
            selected = lesson == default(DateTime) ? month : lesson;
            Refresh();
        }

        private void SetPresence(Guid student, bool present)
        {
            try { store.SetAttendance(selected, student, present); }
            catch (Exception error)
            {
                if (!(error is ArgumentException || error is IOException || error is UnauthorizedAccessException ||
                      error is SerializationException || error is OverflowException))
                    throw;
                MessageBox.Show(owner, L.T("Не удалось сохранить отметку. ", "Could not save attendance. ") + error.Message,
                    Ui.AppName, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
