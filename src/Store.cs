using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace TeacherPowerToys
{
    internal enum TaskOrder { NewestFirst, OldestFirst, TitleAscending, TitleDescending, PointsDescending, PointsAscending }

    [DataContract]
    internal sealed class Student
    {
        [DataMember] public Guid Id { get; set; }
        [DataMember] public string Name { get; set; }
        [DataMember] public long Points { get; set; }
        [DataMember(EmitDefaultValue = false)] public string Avatar { get; set; }
        [DataMember(EmitDefaultValue = false)] public int? Theme { get; set; }
        [DataMember(EmitDefaultValue = false)] public List<PointChange> PointHistory { get; set; }

        public Student WithPoints(long value, string reason)
        {
            if (value == Points)
                return this;
            var copy = (Student)MemberwiseClone();
            copy.PointHistory = PointHistory == null ? new List<PointChange>() : new List<PointChange>(PointHistory);
            copy.PointHistory.Add(new PointChange { Delta = value - Points, Reason = reason, RecordedUtc = DateTime.UtcNow });
            copy.Points = value;
            return copy;
        }
    }

    [DataContract]
    internal sealed class PointChange
    {
        [DataMember] public long Delta { get; set; }
        [DataMember] public string Reason { get; set; }
        [DataMember] public DateTime RecordedUtc { get; set; }
    }

    [DataContract]
    internal sealed class LessonTask
    {
        [DataMember] public Guid Id { get; set; }
        [DataMember] public string Title { get; set; }
        [DataMember] public string Description { get; set; }
        [DataMember] public int Points { get; set; }
        [DataMember(EmitDefaultValue = false)] public string Picture { get; set; }
        [DataMember(EmitDefaultValue = false)] public bool IsArchived { get; private set; }

        public LessonTask WithArchived(bool archived)
        {
            var copy = (LessonTask)MemberwiseClone();
            copy.IsArchived = archived;
            return copy;
        }
    }

    [DataContract]
    internal sealed class AttendanceMark
    {
        [DataMember] public Guid StudentId { get; set; }
        [DataMember] public string Day { get; set; }
    }

    [DataContract]
    internal sealed class Classroom
    {
        [DataMember] public List<Student> Students { get; set; }
        [DataMember] public List<LessonTask> Tasks { get; set; }
        [DataMember(EmitDefaultValue = false)] public List<AttendanceMark> Attendance { get; set; }
        [DataMember(EmitDefaultValue = false)] public int TeacherTaskColumns { get; set; }
        [DataMember(EmitDefaultValue = false)] public int PresentationTaskColumns { get; set; }
        [DataMember(EmitDefaultValue = false)] public TaskOrder TeacherTaskOrder { get; set; }
        [DataMember(EmitDefaultValue = false)] public TaskOrder PresentationTaskOrder { get; set; }
        [DataMember(EmitDefaultValue = false)] public DateTime? LastSavedUtc { get; set; }
        [DataMember(EmitDefaultValue = false)] public string LastSaveAction { get; set; }
        [DataMember(EmitDefaultValue = false)] public GroupProfile Group { get; set; }
    }

    internal sealed class ClassroomStore
    {
        public const int MaxAward = 999999;
        public const int MaxNameLength = 80;
        public const int MaxTitleLength = 100;
        public const int MaxDescriptionLength = 1800;
        public const int MaxPointNoteLength = 160;
        public const int MaxTaskColumns = 6;

        private static readonly DataContractJsonSerializer Serializer = new DataContractJsonSerializer(typeof(Classroom));
        private static readonly StringComparer TitleComparer = StringComparer.Create(CultureInfo.GetCultureInfo("ru-RU"), true);
        private readonly string path;

        public ClassroomStore(string path)
        {
            this.path = path;
            try
            {
                using (var file = File.OpenRead(path))
                {
                    Data = Read(file);
                    if (!Data.LastSavedUtc.HasValue)
                    {
                        Data.LastSavedUtc = File.GetLastWriteTimeUtc(path);
                        Data.LastSaveAction = "Ранее сохранённые данные";
                    }
                }
            }
            catch (FileNotFoundException)
            {
                Data = new Classroom { Students = new List<Student>(), Tasks = new List<LessonTask>(), Attendance = new List<AttendanceMark>() };
            }
            if (Data.Group == null)
                Data.Group = GroupProfile.Legacy();
        }

        public string DataFolder { get { return Path.GetDirectoryName(path); } }
        public GroupProfile Group { get { return Data.Group; } }
        public Classroom Data { get; private set; }
        public int ActiveTaskCount { get { return Data.Tasks.Count(task => !task.IsArchived); } }
        public event Action<ClassroomTab> Changed;
        public event Action Saved;

        public void SaveStudent(Guid? id, string name, long points, string avatar, int? theme = null)
        {
            name = RequiredText(name, MaxNameLength, L.T("Укажите имя ученика.", "Enter a student name."));
            if (points < 0)
                throw new ArgumentException(L.T("Общее количество баллов должно быть не меньше нуля.", "Total points must be zero or more."));
            if (theme.HasValue && !StudentThemes.IsValid(theme))
                throw new ArgumentException(L.T("Выберите оформление карточки.", "Select a card theme."));
            var existing = id.HasValue ? Data.Students.Single(item => item.Id == id.Value) : null;
            var student = new Student
            {
                Id = id ?? Guid.NewGuid(), Name = name, Points = existing == null ? 0 : existing.Points, Avatar = avatar,
                Theme = theme ?? (existing == null ? null : existing.Theme) ?? StudentThemes.Next(Data.Students),
                PointHistory = existing == null ? null : existing.PointHistory
            }.WithPoints(points, existing == null ? "Начальные баллы" : "Корректировка общего количества баллов");
            Update(ClassroomTab.Rating, (id.HasValue ? "Изменена карточка · " : "Добавлен ученик · ") + name, data =>
            {
                if (id.HasValue)
                    data.Students[data.Students.FindIndex(item => item.Id == id.Value)] = student;
                else
                    data.Students.Add(student);
            });
        }

        public void DeleteStudent(Guid id)
        {
            var student = Data.Students.Single(item => item.Id == id);
            Update(ClassroomTab.Rating, "Удалён ученик · " + student.Name, data =>
            {
                data.Students.Remove(student);
                data.Attendance.RemoveAll(mark => mark.StudentId == id);
            });
        }

        public void Award(Guid id, int points, Guid? taskId = null, string note = null)
        {
            if (points == 0 || points < -MaxAward || points > MaxAward)
                throw new ArgumentException(L.T("Введите целое число от −999 999 до 999 999, кроме нуля.", "Enter a nonzero whole number between −999,999 and 999,999."));

            var student = Data.Students.Single(item => item.Id == id);
            long newTotal = checked(student.Points + points);
            if (newTotal < 0)
                throw new ArgumentException(L.T("После списания у ученика должно остаться хотя бы 0 баллов.", "The student must have at least zero points after the deduction."));
            note = (note ?? "").Trim();
            if (note.Length > MaxPointNoteLength)
                throw new ArgumentException(L.T("Сократите комментарий до 160 символов.", "Keep the note to 160 characters or fewer."));
            string reason = points > 0 ? "Ручное начисление" : "Ручное списание";
            if (taskId.HasValue)
            {
                var task = Data.Tasks.FirstOrDefault(item => item.Id == taskId.Value && !item.IsArchived);
                if (task == null)
                    throw new ArgumentException(L.T("Выберите задание из активных.", "Select an active task."));
                reason = "Задание «" + task.Title + "»";
            }
            if (note.Length > 0)
                reason += " · " + note;
            Update(ClassroomTab.Rating, (points > 0 ? "Начислены баллы · " : "Списаны баллы · ") + student.Name,
                data => data.Students[data.Students.FindIndex(item => item.Id == id)] = student.WithPoints(newTotal, reason));
        }

        public void SetAttendance(DateTime date, Guid studentId, bool present)
        {
            string day = ClassSchedule.Key(date);
            var mark = Data.Attendance.SingleOrDefault(item => item.Day == day && item.StudentId == studentId);
            if (!ClassSchedule.IsLesson(date, Group) && (present || mark == null))
                throw new ArgumentException(L.T("Выберите дату занятия.", "Select a lesson date."));
            if ((mark != null) == present)
                return;
            var student = Data.Students.Single(item => item.Id == studentId);
            long total = present ? checked(student.Points + ClassSchedule.AttendancePoints)
                : Math.Max(0, student.Points - ClassSchedule.AttendancePoints);
            Update(ClassroomTab.Attendance, (present ? "Отмечено присутствие · " : "Снята отметка · ") + student.Name, data =>
            {
                if (present)
                    data.Attendance.Add(new AttendanceMark { StudentId = studentId, Day = day });
                else
                    data.Attendance.Remove(mark);
                string reason = (present ? "Посещение занятия · " : "Снята отметка о посещении · ")
                    + date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
                data.Students[data.Students.FindIndex(item => item.Id == studentId)] = student.WithPoints(total, reason);
            });
        }

        public void SaveTask(Guid? id, string title, string description, int points, string picture)
        {
            if (id.HasValue && Data.Tasks.Single(item => item.Id == id.Value).IsArchived)
                throw new ArgumentException(L.T("Чтобы изменить задание, сначала восстановите его из архива.", "Restore the task from the archive before editing it."));
            title = RequiredText(title, MaxTitleLength, L.T("Укажите название задания.", "Enter a task title."));
            description = (description ?? "").Trim();
            if (description.Length > MaxDescriptionLength)
                throw new ArgumentException(L.T("Сократите описание задания до 1 800 символов.", "Keep the task description to 1,800 characters or fewer."));
            if (points < 1 || points > MaxAward)
                throw new ArgumentException(L.T("Введите целое число баллов от 1 до 999 999.", "Enter a whole number between 1 and 999,999."));

            var task = new LessonTask
            {
                Id = id ?? Guid.NewGuid(), Title = title, Description = description, Points = points, Picture = picture
            };
            Update(ClassroomTab.Tasks, (id.HasValue ? "Изменено задание · " : "Добавлено задание · ") + title, data =>
            {
                if (id.HasValue)
                    data.Tasks[data.Tasks.FindIndex(item => item.Id == id.Value)] = task;
                else
                    data.Tasks.Add(task);
            });
        }

        public void SetTaskArchived(Guid id, bool archived)
        {
            int index = Data.Tasks.FindIndex(item => item.Id == id);
            if (index < 0 || Data.Tasks[index].IsArchived == archived)
                return;
            var task = Data.Tasks[index].WithArchived(archived);
            Update(ClassroomTab.Tasks, (archived ? "Задание в архиве · " : "Задание восстановлено · ") + task.Title,
                data => data.Tasks[index] = task);
        }

        public void DeleteArchivedTask(Guid id)
        {
            var task = Data.Tasks.FirstOrDefault(item => item.Id == id && item.IsArchived);
            if (task != null)
                Update(ClassroomTab.Tasks, "Задание удалено навсегда · " + task.Title, data => data.Tasks.Remove(task));
        }

        public void SaveGroup(GroupProfile profile)
        {
            Update(ClassroomTab.Style, "Настройки группы · " + profile.Name, data => data.Group = profile);
        }

        internal static void SaveImportedGroup(string path, Classroom data)
        {
            data.LastSavedUtc = DateTime.UtcNow;
            data.LastSaveAction = "Импорт группы · " + data.Group.Name;
            WriteFile(path, stream => Serializer.WriteObject(stream, data), replace: false);
        }

        internal int ImportTasks(IEnumerable<LessonTask> tasks)
        {
            var existing = new HashSet<Guid>(Data.Tasks.Select(task => task.Id));
            var added = tasks.Where(task => existing.Add(task.Id)).ToList();
            if (added.Count > 0)
                Update(ClassroomTab.Tasks, "Импорт заданий · " + added.Count, data => data.Tasks.AddRange(added));
            return added.Count;
        }

        public void DeleteGroup()
        {
            string pending = path + "." + Guid.NewGuid().ToString("N") + ".deleted";
            File.Move(path, pending);
            try
            {
                File.Delete(path + ".bak");
                File.Delete(pending);
            }
            catch (IOException)
            {
                File.Move(pending, path);
                throw;
            }
            catch (UnauthorizedAccessException)
            {
                File.Move(pending, path);
                throw;
            }
        }

        public int TaskColumns(bool presentation)
        {
            int count = presentation ? Data.PresentationTaskColumns : Data.TeacherTaskColumns;
            return count >= 0 && count <= MaxTaskColumns ? count : 0;
        }

        public void SetTaskColumns(bool presentation, int count)
        {
            if (count < 0 || count > MaxTaskColumns)
                throw new ArgumentOutOfRangeException("count");
            if (count == TaskColumns(presentation))
                return;
            Update(null, presentation ? "Раскладка на экране показа" : "Раскладка заданий в панели", data =>
            {
                if (presentation)
                    data.PresentationTaskColumns = count;
                else
                    data.TeacherTaskColumns = count;
            });
        }

        public TaskOrder GetTaskOrder(bool presentation)
        {
            var order = presentation ? Data.PresentationTaskOrder : Data.TeacherTaskOrder;
            return Enum.IsDefined(typeof(TaskOrder), order) ? order : TaskOrder.NewestFirst;
        }

        public void SetTaskOrder(bool presentation, TaskOrder order)
        {
            if (!Enum.IsDefined(typeof(TaskOrder), order))
                throw new ArgumentOutOfRangeException("order");
            if (order == GetTaskOrder(presentation))
                return;
            Update(null, presentation ? "Порядок заданий на экране показа" : "Порядок заданий в панели", data =>
            {
                if (presentation)
                    data.PresentationTaskOrder = order;
                else
                    data.TeacherTaskOrder = order;
            });
        }

        public IEnumerable<LessonTask> OrderedTasks(bool presentation, bool archived = false)
        {
            var tasks = Data.Tasks.Where(task => task.IsArchived == archived);
            var newestFirst = tasks.Reverse();
            switch (GetTaskOrder(presentation))
            {
                case TaskOrder.OldestFirst: return tasks;
                case TaskOrder.TitleAscending: return newestFirst.OrderBy(task => task.Title, TitleComparer);
                case TaskOrder.TitleDescending: return newestFirst.OrderByDescending(task => task.Title, TitleComparer);
                case TaskOrder.PointsDescending: return newestFirst.OrderByDescending(task => task.Points);
                case TaskOrder.PointsAscending: return newestFirst.OrderBy(task => task.Points);
                default: return newestFirst;
            }
        }

        private void Update(ClassroomTab? tab, string action, Action<Classroom> mutate)
        {
            var next = new Classroom
            {
                Students = new List<Student>(Data.Students),
                Tasks = new List<LessonTask>(Data.Tasks),
                Attendance = new List<AttendanceMark>(Data.Attendance),
                Group = Data.Group,
                TeacherTaskColumns = Data.TeacherTaskColumns,
                PresentationTaskColumns = Data.PresentationTaskColumns,
                TeacherTaskOrder = Data.TeacherTaskOrder,
                PresentationTaskOrder = Data.PresentationTaskOrder
            };
            mutate(next);
            next.LastSavedUtc = DateTime.UtcNow;
            next.LastSaveAction = action;
            Save(next);
            Data = next;
            var saved = Saved;
            if (saved != null)
                saved();
            var changed = Changed;
            if (tab.HasValue && changed != null)
                changed(tab.Value);
        }

        private void Save(Classroom next)
        {
            WriteFile(path, output => Serializer.WriteObject(output, next), path + ".bak");
        }

        internal static void WriteFile(string path, Action<Stream> write, string backup = null, bool replace = true)
        {
            string pending = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var output = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    write(output);
                    output.Flush(true);
                }

                if (replace && File.Exists(path))
                    File.Replace(pending, path, backup);
                else
                    File.Move(pending, path);
            }
            finally
            {
                try { File.Delete(pending); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private static Classroom Read(Stream file)
        {
            var data = (Classroom)Serializer.ReadObject(file);
            if (data == null || data.Students == null || data.Tasks == null)
                throw new SerializationException(L.T("Неверный формат файла данных.", "Invalid data file format."));
            if (data.Attendance == null)
                data.Attendance = new List<AttendanceMark>();
            StudentThemes.FillMissing(data.Students);
            return data;
        }

        private static string RequiredText(string value, int maxLength, string message)
        {
            value = (value ?? "").Trim();
            if (value.Length == 0)
                throw new ArgumentException(message);
            if (value.Length > maxLength)
                throw new ArgumentException(L.T("Максимальная длина поля — ", "Maximum field length is ") + maxLength + L.T(" символов.", " characters."));
            return value;
        }
    }
}
