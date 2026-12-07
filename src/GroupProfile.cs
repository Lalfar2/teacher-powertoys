using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Windows.Media;

namespace TeacherPowerToys
{
    [DataContract]
    internal sealed class GroupProfile
    {
        private static readonly string[] RussianTopics = { "Робототехника", "Схемотехника", "3D-моделирование", "Управление дронами", "Робототехника на основе наборов",
            "Иностранные языки", "Программирование", "Математика", "Окружающий мир" };
        private static readonly string[] EnglishTopics = { "Robotics", "Electronics", "3D modeling", "Drone piloting", "Kit-based robotics",
            "Foreign languages", "Programming", "Mathematics", "Environmental studies" };
        private static readonly string[] RussianStyles = { "Подводная лаборатория", "Электронная мастерская", "3D-студия", "Лётная станция", "Конструкторское бюро",
            "Языковой клуб", "Студия кода", "Математическая студия", "Лаборатория природы" };
        private static readonly string[] EnglishStyles = { "Underwater lab", "Electronics workshop", "3D studio", "Flight station", "Design workshop",
            "Language club", "Coding studio", "Math studio", "Nature lab" };
        private static readonly string[] RussianDays = { "Вс", "Пн", "Вт", "Ср", "Чт", "Пт", "Сб" };
        private static readonly string[] EnglishDays = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
        private const string LegacyName = "Группа по четвергам";

        public static string[] Topics { get { return L.IsEnglish ? EnglishTopics : RussianTopics; } }
        public static string[] Styles { get { return L.IsEnglish ? EnglishStyles : RussianStyles; } }
        public static string[] Days { get { return L.IsEnglish ? EnglishDays : RussianDays; } }

        [DataMember] public string Name { get; set; }
        [DataMember] public int Topic { get; set; }
        [DataMember] public int? Style { get; set; }
        [DataMember] public int Weekdays { get; set; }
        [DataMember] public string Time { get; set; }
        [DataMember(EmitDefaultValue = false)] public Dictionary<int, string> DayTimes { get; set; }
        [DataMember] public string From { get; set; }
        [DataMember] public string Until { get; set; }
        [DataMember] public string Brand { get; set; }
        [DataMember] public string Background { get; set; }
        [DataMember] public string Banner { get; set; }
        [DataMember] public string RatingTitle { get; set; }
        [DataMember] public string TasksTitle { get; set; }
        [DataMember] public string FontId { get; set; }
        [DataMember(EmitDefaultValue = false)] public string CustomTopic { get; set; }
        [DataMember(EmitDefaultValue = false)] public string TopicPicture { get; set; }
        [DataMember(EmitDefaultValue = false)] public string CustomStyle { get; set; }
        [DataMember(EmitDefaultValue = false)] public string StyleBanner { get; set; }

        public int StyleIndex { get { return Style ?? Topic; } }
        public string TopicName { get { return CustomTopic ?? Topics[Topic]; } }
        public string StyleName { get { return CustomStyle ?? (Style == null && CustomTopic != null ? CustomTopic : Styles[StyleIndex]); } }
        public bool HasCustomAppearance { get { return CustomStyle != null || (Style == null && CustomTopic != null); } }
        public bool UsesOceanBackdrop { get { return !HasCustomAppearance && StyleIndex == 0; } }
        public string DisplayName { get { return Name == LegacyName ? L.T(LegacyName, "Thursday group") : Name; } }
        public DateTime Start { get { return ParseDate(From); } }
        public DateTime End { get { return ParseDate(Until); } }
        public string TimeFor(DayOfWeek day)
        {
            string value;
            return DayTimes != null && DayTimes.TryGetValue((int)day, out value) ? value : Time;
        }

        public string ScheduleLabel
        {
            get
            {
                var days = Enumerable.Range(1, 7).Select(index => index % 7)
                    .Where(index => (Weekdays & (1 << index)) != 0);
                var dayNames = Days;
                if (DayTimes == null || DayTimes.Count == 0)
                    return string.Join(", ", days.Select(index => dayNames[index])) + (string.IsNullOrEmpty(Time) ? "" : " · " + Time);
                return string.Join(", ", days.Select(index =>
                {
                    string hours = TimeFor((DayOfWeek)index);
                    return dayNames[index] + (string.IsNullOrEmpty(hours) ? "" : " " + hours);
                }));
            }
        }

        public static GroupProfile Legacy()
        {
            return new GroupProfile { Name = LegacyName, Weekdays = 1 << (int)DayOfWeek.Thursday,
                From = ClassSchedule.Key(ClassSchedule.Start), Until = ClassSchedule.Key(ClassSchedule.End) };
        }

        public static DateTime ParseDate(string value)
        {
            return DateTime.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        public static FontFamily LoadFont(string dataFolder, string fontId)
        {
            Guid id;
            if (!Guid.TryParseExact(fontId, "N", out id))
                return null;
            string folder = Path.Combine(dataFolder, "fonts", id.ToString("N"));
            if (!Directory.Exists(folder))
                return null;
            var uri = new Uri(folder + Path.DirectorySeparatorChar);
            var family = Fonts.GetFontFamilies(uri).FirstOrDefault();
            return family == null ? null : new FontFamily(uri, family.Source + ", Gilroy, Segoe UI");
        }

        public static FontFamily PreviewFont(string path)
        {
            var glyph = new GlyphTypeface(new Uri(path));
            var folder = new Uri(Path.GetDirectoryName(path) + Path.DirectorySeparatorChar);
            string family = "./" + Uri.EscapeDataString(Path.GetFileName(path)) + "#" + glyph.FamilyNames.Values.First();
            return new FontFamily(folder, family + ", Gilroy, Segoe UI");
        }
    }
}
