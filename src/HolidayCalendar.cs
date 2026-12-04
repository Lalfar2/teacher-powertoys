using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace TeacherPowerToys
{
    internal static class HolidayCalendar
    {
        private const int MaxCalendarSize = 64 * 1024;
        private static readonly HttpClient Client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(8),
            MaxResponseContentBufferSize = MaxCalendarSize
        };
        private static readonly Dictionary<int, YearCalendar> Years = new Dictionary<int, YearCalendar>();
        private static string folder;

        private sealed class YearCalendar
        {
            public HashSet<DateTime> Holidays;
            public DateTime NextCheckUtc;
        }

        public static void Initialize(string dataFolder)
        {
            // The standalone compiler otherwise gives .NET Framework legacy SSL/TLS defaults.
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            folder = Path.Combine(dataFolder, "holidays");
        }

        public static bool? IsHoliday(DateTime date)
        {
            var holidays = GetYear(date.Year).Holidays;
            return holidays == null ? (bool?)null : holidays.Contains(date.Date);
        }

        public static bool HasPublishedYear(int year) { return GetYear(year).Holidays != null; }

        public static async Task<bool> UpdateAsync(int year)
        {
            var entry = GetYear(year);
            var now = DateTime.UtcNow;
            if (folder == null || now < entry.NextCheckUtc)
                return false;

            entry.NextCheckUtc = now.AddMinutes(5);
            try
            {
                string url = "https://xmlcalendar.ru/data/ru/" + year.ToString(CultureInfo.InvariantCulture) + "/calendar.xml";
                byte[] bytes = await Client.GetByteArrayAsync(url);
                using (var stream = new MemoryStream(bytes, false))
                    entry.Holidays = ReadHolidays(stream, year);
                entry.NextCheckUtc = DateTime.UtcNow.AddDays(1);
                await Task.Run(() => SaveCache(year, bytes));
                return true;
            }
            catch (HttpRequestException) { return false; }
            catch (OperationCanceledException) { return false; }
            catch (XmlException) { return false; }
            catch (InvalidDataException) { return false; }
        }

        private static YearCalendar GetYear(int year)
        {
            YearCalendar entry;
            if (Years.TryGetValue(year, out entry))
                return entry;
            entry = new YearCalendar();
            Years.Add(year, entry);
            if (folder == null)
                return entry;
            string path = CachePath(year);
            try
            {
                using (var stream = File.OpenRead(path))
                    entry.Holidays = ReadHolidays(stream, year);
                entry.NextCheckUtc = File.GetLastWriteTimeUtc(path).AddDays(1);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (XmlException) { }
            catch (InvalidDataException) { }
            return entry;
        }

        private static string CachePath(int year)
        {
            return Path.Combine(folder, year.ToString(CultureInfo.InvariantCulture) + ".xml");
        }

        private static void SaveCache(int year, byte[] bytes)
        {
            string path = CachePath(year);
            string temp = path + ".tmp";
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(temp, bytes);
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        internal static HashSet<DateTime> ReadHolidays(Stream stream, int year)
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = MaxCalendarSize };
            XElement calendar;
            using (var reader = XmlReader.Create(stream, settings))
                calendar = XDocument.Load(reader).Root;
            var days = calendar == null ? null : calendar.Element("days");
            string yearText = year.ToString("0000", CultureInfo.InvariantCulture);
            if (days == null || calendar.Name != "calendar" ||
                (string)calendar.Attribute("year") != yearText || (string)calendar.Attribute("country") != "ru")
                throw new InvalidDataException("Unexpected production calendar.");

            var holidays = new HashSet<DateTime>();
            var workingDays = new HashSet<DateTime>();
            foreach (var day in days.Elements())
            {
                DateTime date;
                string type = (string)day.Attribute("t");
                if (day.Name != "day" || (type != "1" && type != "2" && type != "3") ||
                    !DateTime.TryParseExact(yearText + "." + (string)day.Attribute("d"), "yyyy.MM.dd",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                    throw new InvalidDataException("Invalid production calendar day.");
                if (type == "1") holidays.Add(date);
                else workingDays.Add(date);
            }
            if (holidays.Count < 8 || holidays.Overlaps(workingDays))
                throw new InvalidDataException("Incomplete production calendar.");

            // Ordinary weekends aren't included in the feed. Keep only those adjoining the New Year break.
            for (var date = new DateTime(year, 1, 1); date.Month == 1; date = date.AddDays(1))
            {
                if (holidays.Contains(date))
                    continue;
                if (workingDays.Contains(date) ||
                    (date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday))
                    break;
                holidays.Add(date);
            }
            return holidays;
        }
    }
}
