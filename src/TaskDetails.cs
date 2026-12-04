using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace TeacherPowerToys
{
    internal static class TaskDetails
    {
        public static void Open(Window owner, LessonTask task)
        {
            var view = new Window
            {
                Owner = owner, Title = task.Title + " · " + Ui.AppName, ShowInTaskbar = false,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Width = Math.Min(920, owner.ActualWidth), Height = Math.Min(760, owner.ActualHeight),
                MinWidth = 430, MinHeight = 360
            };
            Ui.SetupWindow(view);
            view.PreviewKeyDown += delegate(object sender, KeyEventArgs args)
            {
                if (args.Key == Key.Escape)
                    view.Close();
            };

            var content = new StackPanel { Margin = new Thickness(24) };
            var photo = ClassroomImages.Decode(task.Picture);
            if (photo != null)
            {
                var surface = Ui.Box(Ui.Panel, Ui.Line);
                surface.Child = new Image
                {
                    Source = photo, MaxHeight = 380, Stretch = Stretch.Uniform,
                    Margin = new Thickness(8)
                };
                content.Children.Add(surface);
            }

            var title = Ui.Wrap(task.Title, 31, Ui.TextColor, true);
            title.Margin = new Thickness(0, 14, 0, 5);
            content.Children.Add(title);
            content.Children.Add(Ui.Text("+" + Ui.Points(task.Points), 21, Ui.Accent, true));
            if (!string.IsNullOrWhiteSpace(task.Description))
            {
                var description = Ui.Wrap(task.Description, 21, Ui.TextColor);
                description.Margin = new Thickness(0, 12, 0, 0);
                content.Children.Add(description);
            }

            var close = Ui.Button(L.T("Закрыть", "Close"), null, view.Close);
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.Margin = new Thickness(0, 16, 0, 0);
            content.Children.Add(close);
            view.Content = Ui.Scroll(content);
            view.Show();
        }
    }
}
