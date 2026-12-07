using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Views = TeacherPowerToys.ClassroomViews;

namespace TeacherPowerToys
{
    internal sealed class GroupPreview : Window
    {
        public GroupPreview(Window owner, GroupProfile draft, FontFamily font)
        {
            Ui.SetupWindow(this);
            Resources.MergedDictionaries.Add(Program.ControlTheme);
            if (Ui.UsesGroupPalette(draft))
                Resources.MergedDictionaries.Add(Ui.GroupControlResources(draft));
            Background = Ui.GroupPalette(draft, 1);
            SourceInitialized += delegate { Ui.RefreshCaption(this, resetColors: true, preview: draft); };
            Owner = owner;
            Title = L.T("Предпросмотр оформления", "Style preview");
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Width = 660;
            Height = 420;
            if (font != null)
                FontFamily = font;

            string topic = Ui.TopicTitleFor(draft);
            string group = string.IsNullOrWhiteSpace(draft.Name) ? L.T("Учебная группа", "Lesson group") : draft.Name;
            string heading = string.IsNullOrWhiteSpace(topic) ? group : topic;
            var canvas = new DockPanel { Background = Ui.GroupBackground(draft) };
            var header = Ui.Box(Ui.GroupPalette(draft, 1), null, 0);
            header.Padding = new Thickness(18, 13, 18, 12);
            header.Child = Ui.Wrap(heading, 17, Ui.GroupInk(draft), true);
            DockPanel.SetDock(header, Dock.Top);
            canvas.Children.Add(header);

            var close = Ui.Button(L.T("Закрыть", "Close"), null, Close);
            close.IsCancel = true;
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.Margin = new Thickness(18, 4, 18, 14);
            DockPanel.SetDock(close, Dock.Bottom);
            canvas.Children.Add(close);

            var body = new StackPanel { Margin = new Thickness(18, 14, 18, 10) };
            body.Children.Add(Ui.Hero(heading, group, 120, 27, draft));

            var cards = Views.Grid(0, 10, 0);
            cards.Margin = new Thickness(0, 12, 0, 0);
            Views.Put(cards, Sample(draft, string.IsNullOrWhiteSpace(draft.RatingTitle)
                ? L.T("Баллы учеников", "Student points") : draft.RatingTitle, Ui.Points(12)), 0);
            Views.Put(cards, Sample(draft, string.IsNullOrWhiteSpace(draft.TasksTitle)
                ? L.T("Задания", "Tasks") : draft.TasksTitle, L.T("Пример карточки", "Example card")), 2);
            body.Children.Add(cards);
            canvas.Children.Add(Ui.Scroll(body));
            Content = canvas;
        }

        private static Border Sample(GroupProfile draft, string title, string detail)
        {
            var content = new StackPanel();
            content.Children.Add(Ui.Wrap(title, 16, Ui.GroupInk(draft), true));
            var text = Ui.Wrap(detail, 13, Ui.GroupPalette(draft, 4));
            text.Margin = new Thickness(0, 5, 0, 0);
            content.Children.Add(text);
            var card = Ui.Box(Ui.GroupPalette(draft, 2), Ui.GroupPalette(draft, 3));
            card.Padding = new Thickness(12);
            card.Child = content;
            return card;
        }
    }
}
