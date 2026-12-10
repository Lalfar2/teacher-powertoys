using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;

namespace TeacherPowerToys
{
    [DataContract]
    internal sealed class ClassroomTransfer
    {
        private static readonly DataContractJsonSerializer Serializer =
            new DataContractJsonSerializer(typeof(ClassroomTransfer));

        [DataMember] private int Version = 1;
        [DataMember(EmitDefaultValue = false)] private Classroom Group;
        [DataMember(EmitDefaultValue = false)] private List<LessonTask> Tasks;
        [DataMember(EmitDefaultValue = false)] private string Font;

        public static void ExportGroup(ClassroomStore store, string path)
        {
            var transfer = new ClassroomTransfer { Group = store.Data };
            Guid fontId;
            if (Guid.TryParseExact(store.Group.FontId, "N", out fontId))
            {
                var directory = Path.Combine(store.DataFolder, "fonts", fontId.ToString("N"));
                var font = new[] { "font.ttf", "font.otf" }.Select(name => Path.Combine(directory, name)).FirstOrDefault(File.Exists);
                if (font != null)
                    transfer.Font = Convert.ToBase64String(File.ReadAllBytes(font));
            }
            transfer.Save(path);
        }

        public static void ExportTasks(ClassroomStore store, string path)
        {
            new ClassroomTransfer { Tasks = store.Data.Tasks }.Save(path);
        }

        public static void ImportGroup(string folder, string path)
        {
            var transfer = Read(path);
            if (transfer.Group == null || transfer.Tasks != null)
                throw new SerializationException(L.T("Выберите файл экспорта группы.", "Choose an exported group file."));
            ValidateGroup(transfer.Group);

            var profile = transfer.Group.Group;
            profile.FontId = null;
            string fontFolder = null;
            string fontPath = null;
            byte[] font = null;
            if (transfer.Font != null)
            {
                font = Convert.FromBase64String(transfer.Font);
                string extension = FontExtension(font);
                profile.FontId = Guid.NewGuid().ToString("N");
                fontFolder = Path.Combine(folder, "fonts", profile.FontId);
                fontPath = Path.Combine(fontFolder, "font" + extension);
            }

            string destination = Path.Combine(folder, "group-" + Guid.NewGuid().ToString("N") + ".json");
            bool saved = false;
            try
            {
                if (fontPath != null)
                {
                    Directory.CreateDirectory(fontFolder);
                    File.WriteAllBytes(fontPath, font);
                }
                ClassroomStore.SaveImportedGroup(destination, transfer.Group);
                saved = true;
            }
            finally
            {
                if (!saved && fontPath != null)
                {
                    try
                    {
                        File.Delete(fontPath);
                        if (Directory.Exists(fontFolder)) Directory.Delete(fontFolder);
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        public static int ImportTasks(ClassroomStore store, string path)
        {
            var transfer = Read(path);
            if (transfer.Tasks == null || transfer.Group != null || transfer.Font != null)
                throw new SerializationException(L.T("Выберите файл экспорта заданий.", "Choose an exported task file."));
            ValidateTasks(transfer.Tasks);
            return store.ImportTasks(transfer.Tasks);
        }

        private void Save(string path)
        {
            ClassroomStore.WriteFile(path, stream => Serializer.WriteObject(stream, this));
        }

        private static ClassroomTransfer Read(string path)
        {
            using (var stream = File.OpenRead(path))
            {
                var transfer = (ClassroomTransfer)Serializer.ReadObject(stream);
                if (transfer == null || transfer.Version != 1)
                    throw new SerializationException(L.T("Формат файла переноса не поддерживается.", "This transfer file format is not supported."));
                return transfer;
            }
        }

        private static void ValidateGroup(Classroom data)
        {
            var profile = data.Group;
            if (profile == null || string.IsNullOrWhiteSpace(profile.Name) ||
                profile.Topic < 0 || profile.Topic >= GroupProfile.Topics.Length ||
                profile.StyleIndex < 0 || profile.StyleIndex >= GroupProfile.Styles.Length ||
                profile.Weekdays < 1 || profile.Weekdays > 127 ||
                !ValidDay(profile.From) || !ValidDay(profile.Until) ||
                string.CompareOrdinal(profile.From, profile.Until) > 0 ||
                (!string.IsNullOrEmpty(profile.Background) && !Regex.IsMatch(profile.Background, @"\A#[0-9A-Fa-f]{6}\z")))
                throw InvalidData();

            if (data.Students == null || data.Students.Any(student => student == null || student.Id == Guid.Empty ||
                string.IsNullOrWhiteSpace(student.Name) || student.Points < 0 ||
                (student.PointHistory != null && student.PointHistory.Any(change => change == null))))
                throw InvalidData();
            var students = new HashSet<Guid>(data.Students.Select(student => student.Id));
            if (students.Count != data.Students.Count ||
                (data.Attendance != null && (data.Attendance.Any(mark => mark == null ||
                    !students.Contains(mark.StudentId) || !ValidDay(mark.Day)) ||
                    data.Attendance.GroupBy(mark => new { mark.StudentId, mark.Day }).Any(marks => marks.Count() > 1))))
                throw InvalidData();
            ValidateTasks(data.Tasks);
        }

        private static bool ValidDay(string text)
        {
            DateTime day;
            return DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day)
                && day.Year >= 2000 && day.Year <= 2100;
        }

        private static void ValidateTasks(List<LessonTask> tasks)
        {
            if (tasks == null || tasks.Any(task => task == null || task.Id == Guid.Empty ||
                string.IsNullOrWhiteSpace(task.Title) || task.Points < 1 || task.Points > ClassroomStore.MaxAward) ||
                tasks.Select(task => task.Id).Distinct().Count() != tasks.Count)
                throw InvalidData();
        }

        private static string FontExtension(byte[] font)
        {
            if (font.Length >= 12)
            {
                string signature = System.Text.Encoding.ASCII.GetString(font, 0, 4);
                if (signature == "OTTO") return ".otf";
                if (signature == "true" || signature == "\0\u0001\0\0") return ".ttf";
            }
            throw new SerializationException(L.T("Файл переноса содержит неподдерживаемый шрифт.", "The transfer file contains an unsupported font."));
        }

        private static SerializationException InvalidData()
        {
            return new SerializationException(L.T("Файл переноса содержит некорректные данные.", "The transfer file contains invalid data."));
        }
    }
}
