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
        public static readonly string[] Topics = { "Робототехника", "Схемотехника", "3D-моделирование", "Управление дронами", "Робототехника на основе наборов" };
        public static readonly string[] Styles = { "Подводная лаборатория", "Электронная мастерская", "3D-студия", "Лётная станция", "Конструкторское бюро" };
        public static readonly string[] Days = { "Вс", "Пн", "Вт", "Ср", "Чт", "Пт", "Сб" };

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

        public int StyleIndex { get { return Style ?? Topic; } }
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
                if (DayTimes == null || DayTimes.Count == 0)
                    return string.Join(", ", days.Select(index => Days[index])) + (string.IsNullOrEmpty(Time) ? "" : " · " + Time);
                return string.Join(", ", days.Select(index =>
                {
                    string hours = TimeFor((DayOfWeek)index);
                    return Days[index] + (string.IsNullOrEmpty(hours) ? "" : " " + hours);
                }));
            }
        }

        public static GroupProfile Legacy()
        {
            return new GroupProfile { Name = "Группа по четвергам", Weekdays = 1 << (int)DayOfWeek.Thursday,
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
    }
}
