using System;
using System.IO;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;

namespace TeacherPowerToys
{
    internal static class Program
    {
        internal static ResourceDictionary ControlTheme { get; private set; }
        [STAThread]
        public static int Main(string[] args)
        {
#if STUDENT
            var studentApp = new Application();
            LoadTheme(studentApp);
            return studentApp.Run(new StudentWindow());
#else
            string directory = AppDomain.CurrentDomain.BaseDirectory;
            string dataFolder = Installation.DataFolder(directory,
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
            if (args.Length == 2 && args[0] == "--import-legacy" && File.Exists(Path.Combine(directory, "installed.mode")))
            {
                try { Installation.ImportLegacy(args[1], dataFolder); }
                catch (IOException) { return 1; }
                catch (UnauthorizedAccessException) { return 1; }
                return 0;
            }

            var app = new Application();
            LoadTheme(app);
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            try
            {
                Directory.CreateDirectory(dataFolder);
                L.Load(dataFolder);
                using (FileStream lockFile = OpenSession(dataFolder))
                {
                    if (lockFile == null)
                        return 0;

                    HolidayCalendar.Initialize(dataFolder);
                    app.Dispatcher.BeginInvoke(new Action(() => SelectGroup(app, dataFolder)));
                    return app.Run();
                }
            }
            catch (Exception error)
            {
                if (!(error is IOException || error is UnauthorizedAccessException || error is SerializationException))
                    throw;
                MessageBox.Show(L.T("Не удалось открыть данные клуба. Проверьте доступ к папке:\n", "Could not open club data. Check access to this folder:\n") + dataFolder
                    + "\n\n" + error.Message, Ui.AppName, MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
#endif
        }

        private static void SelectGroup(Application app, string folder)
        {
            Ui.ApplyProfile(null);
            var picker = new GroupsWindow(folder);
            app.MainWindow = picker;
            if (picker.ShowDialog() != true)
            {
                app.Shutdown();
                return;
            }
            Ui.ApplyProfile(picker.Selected);
            var teacher = new TeacherWindow(picker.Selected, true);
            app.MainWindow = teacher;
            teacher.Closed += delegate
            {
                if (teacher.ReturnToGroups)
                    app.Dispatcher.BeginInvoke(new Action(() => SelectGroup(app, folder)));
                else
                    app.Shutdown();
            };
            teacher.Show();
        }

        internal static void LoadTheme(Application app)
        {
            string fontsFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Microsoft", "Windows", "Fonts");
            const string family = "Gilroy, Segoe UI";
            app.Resources["InterfaceFont"] = Directory.Exists(fontsFolder)
                ? new FontFamily(new Uri(fontsFolder + Path.DirectorySeparatorChar), "./#Gilroy, " + family)
                : new FontFamily(family);
            Ui.SetThemeResources(app.Resources);

            using (var stream = typeof(Program).Assembly.GetManifestResourceStream("TeacherPowerToys.Theme.xaml"))
                ControlTheme = (ResourceDictionary)XamlReader.Load(stream);
            app.Resources.MergedDictionaries.Add(ControlTheme);
        }

        private static FileStream OpenSession(string dataFolder)
        {
            try
            {
                return new FileStream(Path.Combine(dataFolder, "session.lock"),
                    FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException error)
            {
                if (!((error.HResult & 0xFFFF) == 32))
                    throw;
                MessageBox.Show(L.T("Приложение уже открыто. Переключитесь на запущенное окно.", "The app is already open. Switch to the existing window."), Ui.AppName,
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return null;
            }
        }
    }
}
