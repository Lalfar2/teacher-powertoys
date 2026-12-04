using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace TeacherPowerToys
{
    internal sealed class PresentationControls : Border
    {
        private const double ScrollStep = 120;
        private readonly PresentationWindow presentation;
        private readonly Button rating;
        private readonly Button tasks;
        private readonly Button up;
        private readonly Button down;

        public PresentationControls(PresentationWindow presentation)
        {
            this.presentation = presentation;
            SetResourceReference(BackgroundProperty, "InterfaceSidebar");
            SetResourceReference(BorderBrushProperty, "InterfaceLine");
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(10);
            Padding = new Thickness(10, 8, 10, 10);

            string caption = L.T("Управление показом", "Presentation controls");
            AutomationProperties.SetName(this, caption);
            var content = new StackPanel();
            var title = Ui.Text(caption, 12, Ui.Muted, true);
            title.Margin = new Thickness(2, 0, 0, 6);
            content.Children.Add(title);
            var buttons = Ui.Row();
            rating = Ui.Button(L.T("Рейтинг", "Leaderboard"), null,
                () => presentation.SelectTab(ClassroomTab.Rating));
            tasks = Ui.Button(L.T("Задания", "Tasks"), null,
                () => presentation.SelectTab(ClassroomTab.Tasks));
            up = Ui.Button(L.T("Прокрутить показ вверх", "Scroll presentation up"), "up",
                () => presentation.ScrollBy(-ScrollStep), false, true);
            down = Ui.Button(L.T("Прокрутить показ вниз", "Scroll presentation down"), "down",
                () => presentation.ScrollBy(ScrollStep), false, true);
            foreach (var button in new[] { rating, tasks, up, down })
            {
                button.Height = 32;
                buttons.Children.Add(button);
            }
            tasks.Margin = new Thickness(4, 0, 0, 0);
            up.Margin = new Thickness(12, 0, 0, 0);
            down.Margin = new Thickness(4, 0, 0, 0);
            content.Children.Add(buttons);
            Child = content;

            PreviewMouseWheel += delegate(object sender, System.Windows.Input.MouseWheelEventArgs args)
            {
                presentation.ScrollBy(-args.Delta * ScrollStep / 120);
                args.Handled = true;
            };
            presentation.ControlsChanged += Refresh;
            presentation.Closed += delegate { presentation.ControlsChanged -= Refresh; };
            Refresh();
        }

        private void Refresh()
        {
            Visibility = presentation.IsOnSeparateScreen ? Visibility.Visible : Visibility.Collapsed;
            MarkSelected(rating, presentation.ActiveTab == ClassroomTab.Rating);
            MarkSelected(tasks, presentation.ActiveTab == ClassroomTab.Tasks);
            up.IsEnabled = presentation.CanScrollUp;
            down.IsEnabled = presentation.CanScrollDown;
        }

        private static void MarkSelected(Button button, bool selected)
        {
            button.Background = selected ? Ui.AccentPanel : Brushes.Transparent;
            button.Foreground = selected ? Ui.Accent : Ui.Muted;
            button.BorderBrush = selected ? Ui.Line : Brushes.Transparent;
            AutomationProperties.SetItemStatus(button, selected ? L.T("Открыто на экране показа", "Open on the presentation screen") : "");
        }
    }
}
