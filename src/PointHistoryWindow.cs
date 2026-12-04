using System;
using System.Windows;
using System.Windows.Controls;
using Views = TeacherPowerToys.ClassroomViews;

namespace TeacherPowerToys
{
    internal sealed class PointHistoryWindow : Window
    {
        public PointHistoryWindow(Window owner, Student student)
        {
            Ui.SetupWindow(this);
            Owner = owner;
            Title = L.T("История баллов · ", "Point history · ") + student.Name;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Width = 560;
            Height = 510;
            MinWidth = 380;
            MinHeight = 330;

            var layout = new DockPanel { Margin = new Thickness(22) };
            var header = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            header.Children.Add(Ui.Wrap(student.Name, 24, Ui.TextColor, true));
            header.Children.Add(Ui.Wrap(L.T("Всего · ", "Total · ") + Ui.Points(student.Points), 17, Ui.Accent, true));
            DockPanel.SetDock(header, Dock.Top);
            layout.Children.Add(header);

            var close = Ui.Button(L.T("Закрыть", "Close"), null, Close);
            close.IsCancel = true;
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.Margin = new Thickness(0, 12, 0, 0);
            DockPanel.SetDock(close, Dock.Bottom);
            layout.Children.Add(close);

            var entries = new StackPanel();
            long previousBalance = student.Points;
            var history = student.PointHistory;
            var moscow = TimeZoneInfo.FindSystemTimeZoneById("Russian Standard Time");
            if (history != null)
            {
                for (int i = history.Count - 1; i >= 0; i--)
                {
                    var change = history[i];
                    previousBalance -= change.Delta;
                    string time = TimeZoneInfo.ConvertTimeFromUtc(change.RecordedUtc, moscow).ToString("dd.MM.yyyy · HH:mm");
                    string delta = (change.Delta > 0 ? "+" : "−") + Ui.Number(Math.Abs(change.Delta));
                    entries.Children.Add(Entry(L.Record(change.Reason), time, delta, change.Delta < 0));
                }
            }
            if (previousBalance > 0)
                entries.Children.Add(Entry(L.T("Баллы до начала учёта", "Points before tracking began"), L.T("Причины прежних начислений не записывались", "Reasons for earlier points were not recorded"),
                    Ui.Points(previousBalance), false));
            if (entries.Children.Count == 0)
                entries.Children.Add(Ui.Wrap(L.T("У этого ученика пока нет операций с баллами.", "This student has no point changes yet."), 14, Ui.Muted));

            layout.Children.Add(Ui.Scroll(entries));
            Content = layout;
        }

        private static Border Entry(string reason, string time, string points, bool debit)
        {
            var row = Views.Grid(0, 12, -1);
            var details = new StackPanel();
            details.Children.Add(Ui.Wrap(reason, 15, Ui.TextColor, true));
            var date = Ui.Wrap(time, 12, Ui.Muted);
            date.Margin = new Thickness(0, 3, 0, 0);
            details.Children.Add(date);
            Views.Put(row, details, 0);
            var value = Ui.Text(points, 16, debit ? Ui.Error : Ui.Accent, true);
            value.VerticalAlignment = VerticalAlignment.Center;
            Views.Put(row, value, 2);
            var card = Ui.Box(Ui.Panel, Ui.Line, 8);
            card.Padding = new Thickness(12, 8, 12, 8);
            card.Margin = new Thickness(0, 0, 0, 6);
            card.Child = row;
            return card;
        }
    }
}
