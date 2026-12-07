using System;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;

namespace TeacherPowerToys
{
    internal sealed class StudentAccessWindow : Window
    {
        public StudentAccessWindow(Window owner, string group, string currentCode, Func<string> start, Action stop)
        {
            Ui.SetupWindow(this);
            Owner = owner;
            Title = L.T("Доступ ученикам", "Student access");
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Width = 480;
            SizeToContent = SizeToContent.Height;
            var content = new StackPanel { Margin = new Thickness(22) };
            content.Children.Add(Ui.Wrap(group, 23, Ui.TextColor, true));
            var hint = Ui.Wrap(L.T("Передайте код только своей группе. Ученики вводят его в ученической версии на компьютерах в той же сети.",
                "Share the code with this group only. Students enter it in the student app on computers on the same network."), 14, Ui.Muted);
            hint.Margin = new Thickness(0, 7, 0, 14);
            content.Children.Add(hint);

            var code = new TextBox { Text = currentCode ?? "", IsReadOnly = true, FontSize = 24, TextAlignment = TextAlignment.Center };
            System.Windows.Automation.AutomationProperties.SetName(code, L.T("Код группы", "Group code"));
            content.Children.Add(Ui.Text(L.T("Код группы", "Group code"), 13, Ui.Muted));
            code.Margin = new Thickness(0, 4, 0, 8);
            content.Children.Add(code);
            var note = Ui.Wrap("", 13, Ui.Muted);
            content.Children.Add(note);
            var actions = Ui.Row();
            actions.Margin = new Thickness(0, 12, 0, 0);
            var end = Ui.Button(L.T("Закрыть доступ", "Stop sharing"), null, () => { stop(); code.Text = ""; });
            var copy = Ui.Button(L.T("Скопировать код", "Copy code"), null, delegate
            {
                try { Clipboard.SetText(code.Text); }
                catch (System.Runtime.InteropServices.ExternalException) { code.Focus(); code.SelectAll(); }
            });
            var begin = Ui.Button(L.T("Новый код", "New code"), "plus", delegate
            {
                try { code.Text = start(); }
                catch (SocketException)
                {
                    code.Text = "";
                    note.Text = L.T("Не удалось открыть доступ в этой сети.", "Could not start sharing on this network.");
                }
            }, true);
            foreach (var button in new[] { begin, copy, end })
            {
                button.Margin = new Thickness(0, 0, 6, 0);
                actions.Children.Add(button);
            }
            Action refresh = delegate
            {
                bool open = code.Text.Length != 0;
                copy.IsEnabled = end.IsEnabled = open;
                note.Text = open ? L.T("Доступ открыт. Новый код сразу отключит предыдущий.", "Sharing is on. A new code revokes the previous code.")
                    : L.T("Доступ закрыт.", "Sharing is off.");
            };
            code.TextChanged += delegate { refresh(); };
            refresh();
            content.Children.Add(actions);
            Content = content;
        }
    }
}
