using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace TeacherPowerToys
{
    internal static class L
    {
        internal const string FileName = "interface-language.txt";
        private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

        public static bool IsEnglish { get; private set; }
        public static CultureInfo Culture { get { return IsEnglish ? English : Russian; } }
        public static string T(string russian, string english) { return IsEnglish ? english : russian; }

        public static void Load(string folder)
        {
            IsEnglish = false;
            try { IsEnglish = File.ReadAllText(Path.Combine(folder, FileName)).Trim() == "en"; }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public static void Save(string folder, bool english)
        {
            string path = Path.Combine(folder, FileName);
            string pending = path + ".tmp";
            File.WriteAllText(pending, english ? "en" : "ru");
            if (File.Exists(path))
                File.Replace(pending, path, null);
            else
                File.Move(pending, path);
            IsEnglish = english;
        }

        public static string CyrillicFontHint
        {
            get
            {
                return T("Перед загрузкой шрифта проверьте, что он поддерживает кириллицу, включая буквы Ё и ё.",
                    "Before uploading a font, check that it supports Cyrillic, including Ё and ё.");
            }
        }

        // Existing databases store Russian descriptions; translate the app's prefix and keep user text as entered.
        private static readonly Dictionary<string, string> Records = new Dictionary<string, string>
        {
            { "Ранее сохранённые данные", "Previously saved data" },
            { "Начальные баллы", "Starting points" },
            { "Корректировка общего количества баллов", "Total points adjusted" },
            { "Ручное начисление", "Manual award" },
            { "Ручное списание", "Manual deduction" },
            { "Задание «", "Task «" },
            { "Посещение занятия · ", "Lesson attendance · " },
            { "Снята отметка о посещении · ", "Attendance mark removed · " },
            { "Изменена карточка · ", "Edited student card · " },
            { "Добавлен ученик · ", "Added student · " },
            { "Удалён ученик · ", "Deleted student · " },
            { "Начислены баллы · ", "Awarded points · " },
            { "Списаны баллы · ", "Deducted points · " },
            { "Отмечено присутствие · ", "Marked present · " },
            { "Снята отметка · ", "Removed attendance mark · " },
            { "Изменено задание · ", "Edited task · " },
            { "Добавлено задание · ", "Added task · " },
            { "Задание в архиве · ", "Archived task · " },
            { "Задание восстановлено · ", "Restored task · " },
            { "Задание удалено навсегда · ", "Permanently deleted task · " },
            { "Настройки группы · ", "Group settings · " },
            { "Раскладка на экране показа", "Presentation layout" },
            { "Раскладка заданий в панели", "Dashboard task layout" },
            { "Порядок заданий на экране показа", "Presentation task order" },
            { "Порядок заданий в панели", "Dashboard task order" }
        };

        public static string Record(string value)
        {
            if (IsEnglish && !string.IsNullOrEmpty(value))
                foreach (var entry in Records)
                    if (value.StartsWith(entry.Key, StringComparison.Ordinal))
                        return entry.Value + value.Substring(entry.Key.Length);
            return value;
        }
    }
}
