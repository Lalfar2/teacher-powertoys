using System;
using System.IO;
using System.Linq;

namespace TeacherPowerToys
{
    internal static class Installation
    {
        public static string DataFolder(string applicationDirectory, string localApplicationData)
        {
            return File.Exists(Path.Combine(applicationDirectory, "installed.mode"))
                ? Path.Combine(localApplicationData, "TeacherPowerToys", "Data")
                : Path.Combine(applicationDirectory, "TeacherPowerToys.data");
        }

        public static void ImportLegacy(string source, string destination)
        {
            if (Directory.Exists(destination))
                throw new IOException("An installed database already exists.");

            using (var sourceLock = new FileStream(Path.Combine(source, "session.lock"),
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                var groups = Directory.GetFiles(source, "group-*.json").ToList();
                string original = Path.Combine(source, "classroom.json");
                if (File.Exists(original))
                    groups.Add(original);
                if (groups.Count == 0)
                    throw new IOException("No legacy groups were found.");

                string staged = destination + ".import-" + Guid.NewGuid().ToString("N");
                try
                {
                    Directory.CreateDirectory(staged);
                    foreach (var group in groups)
                        File.Copy(group, Path.Combine(staged, Path.GetFileName(group)));
                    string themeLibrary = Path.Combine(source, GroupThemeLibrary.FileName);
                    if (File.Exists(themeLibrary))
                        File.Copy(themeLibrary, Path.Combine(staged, GroupThemeLibrary.FileName));

                    string fonts = Path.Combine(source, "fonts");
                    if (Directory.Exists(fonts))
                    {
                        foreach (var folder in Directory.GetDirectories(fonts))
                        {
                            string name = Path.GetFileName(folder);
                            Guid id;
                            if (!Guid.TryParseExact(name, "N", out id))
                                continue;
                            foreach (var font in Directory.GetFiles(folder))
                            {
                                string extension = Path.GetExtension(font).ToLowerInvariant();
                                if (extension != ".ttf" && extension != ".otf")
                                    continue;
                                string target = Path.Combine(staged, "fonts", name);
                                Directory.CreateDirectory(target);
                                File.Copy(font, Path.Combine(target, Path.GetFileName(font)));
                            }
                        }
                    }

                    Directory.Move(staged, destination);
                }
                finally
                {
                    if (Directory.Exists(staged))
                        Directory.Delete(staged, true);
                }
            }
        }
    }
}
