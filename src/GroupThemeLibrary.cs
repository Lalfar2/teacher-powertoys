using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace TeacherPowerToys
{
    [DataContract]
    internal sealed class SavedVisualStyle
    {
        [DataMember] public string Name { get; set; }
        [DataMember(EmitDefaultValue = false)] public string Banner { get; set; }
    }

    [DataContract]
    internal sealed class GroupThemeLibrary
    {
        public const string FileName = "theme-library.json";
        private static readonly DataContractJsonSerializer Serializer = new DataContractJsonSerializer(typeof(GroupThemeLibrary));
        private static readonly StringComparer NameComparer = StringComparer.OrdinalIgnoreCase;

        [DataMember] public List<string> Topics { get; private set; }
        [DataMember] public List<SavedVisualStyle> Styles { get; private set; }

        private string path;
        private bool changed;

        public static GroupThemeLibrary Load(string folder)
        {
            string path = Path.Combine(folder, FileName);
            if (File.Exists(path))
            {
                using (var stream = File.OpenRead(path))
                {
                    var saved = (GroupThemeLibrary)Serializer.ReadObject(stream);
                    if (saved == null || saved.Topics == null || saved.Styles == null)
                        throw new SerializationException(L.T("Не удалось прочитать список тем.", "Could not read the theme list."));
                    saved.path = path;
                    return saved;
                }
            }

            var library = new GroupThemeLibrary { path = path, Topics = new List<string>(), Styles = new List<SavedVisualStyle>() };
            // Bring forward themes saved in individual groups before the shared list existed.
            var groups = Directory.GetFiles(folder, "group-*.json").Concat(new[] { Path.Combine(folder, "classroom.json") });
            foreach (var file in groups.Where(File.Exists))
            {
                try { library.Include(new ClassroomStore(file).Group, false); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                catch (SerializationException) { }
            }
            return library;
        }

        public void Include(GroupProfile group, bool updateBanner)
        {
            if (!string.IsNullOrWhiteSpace(group.CustomTopic) && !Topics.Contains(group.CustomTopic, NameComparer))
            {
                Topics.Add(group.CustomTopic);
                changed = true;
            }
            if (string.IsNullOrWhiteSpace(group.CustomStyle))
                return;
            var saved = Styles.FirstOrDefault(style => NameComparer.Equals(style.Name, group.CustomStyle));
            if (saved == null)
            {
                Styles.Add(new SavedVisualStyle { Name = group.CustomStyle, Banner = group.StyleBanner });
                changed = true;
            }
            else if (updateBanner && saved.Banner != group.StyleBanner)
            {
                saved.Banner = group.StyleBanner;
                changed = true;
            }
        }

        public void Save()
        {
            if (!changed)
                return;
            string pending = path + ".tmp";
            try
            {
                using (var stream = File.Create(pending))
                {
                    Serializer.WriteObject(stream, this);
                    stream.Flush(true);
                }
                if (File.Exists(path))
                    File.Replace(pending, path, null);
                else
                    File.Move(pending, path);
                changed = false;
            }
            finally
            {
                try { File.Delete(pending); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
