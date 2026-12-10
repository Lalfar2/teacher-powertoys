using System;
using System.IO;
using System.Runtime.Serialization;
using System.Windows;
using Microsoft.Win32;

namespace TeacherPowerToys
{
    internal static class TransferDialog
    {
        public static void Export(Window owner, ClassroomStore store, bool group)
        {
            string extension = group ? ".tpgroup" : ".tptasks";
            var dialog = new SaveFileDialog
            {
                Title = group ? L.T("Экспорт группы", "Export group") : L.T("Экспорт заданий", "Export tasks"),
                Filter = Filter(group),
                DefaultExt = extension,
                FileName = group ? L.T("Группа", "Group") : L.T("Задания", "Tasks")
            };
            if (dialog.ShowDialog(owner) != true)
                return;
            Run(owner, delegate
            {
                if (!string.Equals(Path.GetExtension(dialog.FileName), extension, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException(L.T("Используйте расширение ", "Use the file extension ") + extension);
                if (group)
                    ClassroomTransfer.ExportGroup(store, dialog.FileName);
                else
                    ClassroomTransfer.ExportTasks(store, dialog.FileName);
            });
        }

        public static void ImportGroup(Window owner, string folder, Action refresh)
        {
            string path = SelectFile(owner, true);
            if (path == null)
                return;
            Run(owner, delegate
            {
                ClassroomTransfer.ImportGroup(folder, path);
                refresh();
                MessageBox.Show(owner, L.T("Группа добавлена в список.", "The group was added to the list."),
                    L.T("Импорт группы", "Import group"), MessageBoxButton.OK, MessageBoxImage.Information);
            });
        }

        public static void ImportTasks(Window owner, ClassroomStore store)
        {
            string path = SelectFile(owner, false);
            if (path == null)
                return;
            Run(owner, delegate
            {
                int added = ClassroomTransfer.ImportTasks(store, path);
                string result = added > 0 ? L.T("Добавлено заданий — ", "Tasks added — ") + Ui.Number(added)
                    : L.T("В файле нет новых заданий для этой группы.", "The file contains no new tasks for this group.");
                MessageBox.Show(owner, result, L.T("Импорт заданий", "Import tasks"),
                    MessageBoxButton.OK, MessageBoxImage.Information);
            });
        }

        private static string SelectFile(Window owner, bool group)
        {
            var dialog = new OpenFileDialog
            {
                Title = group ? L.T("Выберите файл группы", "Choose a group file") : L.T("Выберите файл заданий", "Choose a task file"),
                Filter = Filter(group),
                CheckFileExists = true
            };
            return dialog.ShowDialog(owner) == true ? dialog.FileName : null;
        }

        private static string Filter(bool group)
        {
            return group ? L.T("Файл группы", "Group file") + " (*.tpgroup)|*.tpgroup"
                : L.T("Файл заданий", "Task file") + " (*.tptasks)|*.tptasks";
        }

        private static void Run(Window owner, Action transfer)
        {
            try { transfer(); }
            catch (Exception error)
            {
                if (!(error is IOException || error is UnauthorizedAccessException || error is SerializationException ||
                      error is System.Xml.XmlException || error is FormatException || error is ArgumentException))
                    throw;
                MessageBox.Show(owner, L.T("Не удалось перенести данные. ", "Could not transfer the data. ") + error.Message,
                    Ui.AppName, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
