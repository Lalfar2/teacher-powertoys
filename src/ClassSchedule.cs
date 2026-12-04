using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TeacherPowerToys
{
    internal static class ClassSchedule
    {
        public const int AttendancePoints = 5;
        public static readonly DateTime Start = new DateTime(2026, 11, 19);
        public static readonly DateTime End = new DateTime(2027, 5, 31);

        public static bool IsHoliday(DateTime date)
        {
            bool? published = HolidayCalendar.IsHoliday(date);
            if (published.HasValue)
                return published.Value;

            int day = date.Day;
            int month = date.Month;

            // Federal holidays under Article 112 of the Russian Labour Code.
            if ((month == 1 && day <= 8) ||
                (month == 2 && day == 23) ||
                (month == 3 && day == 8) ||
                (month == 5 && (day == 1 || day == 9)) ||
                (month == 6 && day == 12) ||
                (month == 11 && day == 4))
                return true;

            // The published holiday periods include adjacent weekends during the New Year break.
            // Outside the break, ordinary weekends remain available for scheduled groups.
            switch (date.Year)
            {
                case 2026:
                    return (month == 1 && day <= 11) || (month == 3 && day == 9) ||
                        (month == 5 && day == 11) || (month == 12 && day == 31);
                case 2027:
                    return (month == 1 && day <= 10) || (month == 2 && day == 22) ||
                        (month == 5 && (day == 3 || day == 10)) || (month == 6 && day == 14) ||
                        (month == 11 && day == 5) || (month == 12 && day == 31);
                default:
                    return false;
            }
        }

        public static bool IsLesson(DateTime date, GroupProfile group = null)
        {
            group = group ?? GroupProfile.Legacy();
            return date.Date >= group.Start && date.Date <= group.End && OnScheduledDay(date, group);
        }

        private static bool OnScheduledDay(DateTime day, GroupProfile group)
        {
            return (group.Weekdays & (1 << (int)day.DayOfWeek)) != 0 && !IsHoliday(day);
        }

        public static IEnumerable<DateTime> Lessons
        {
            get
            {
                return ForGroup(GroupProfile.Legacy());
            }
        }

        public static IEnumerable<DateTime> ForGroup(GroupProfile group)
        {
            var end = group.End;
            for (var day = group.Start; day <= end; day = day.AddDays(1))
                if (OnScheduledDay(day, group))
                    yield return day;
        }

        public static DateTime MoscowToday()
        {
            var moscow = TimeZoneInfo.FindSystemTimeZoneById("Russian Standard Time");
            return TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, moscow).Date;
        }

        public static DateTime InitialLesson(GroupProfile group = null)
        {
            group = group ?? GroupProfile.Legacy();
            var days = ForGroup(group).ToList();
            var today = MoscowToday();
            return days.Where(day => day >= today).DefaultIfEmpty(days.DefaultIfEmpty(group.Start).Last()).First();
        }

        public static string Key(DateTime date) { return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
    }
}
