using System;
using System.IO;
using System.Linq;
using System.Windows.Media;

namespace TeacherPowerToys
{
    internal sealed class GroupsPalette
    {
        public const string FileName = "groups-palette.txt";
        public static readonly GroupsPalette White = new GroupsPalette("white", "Белая", "White",
            "#FFFFFF", "#F3F4F5", "#FFFFFF", "#F7F8F9", "#E3E5E8", "#F3F4F5", "#E7E9EC",
            "#E1E3E6", "#D3D6DA", "#24272B", "#24272B", "#5F646B", "#F3F4F5");

        public static readonly GroupsPalette[] All =
        {
            new GroupsPalette("blue", "Синяя", "Blue", "#091A2A", "#102538", "#102538", "#172E42",
                "#223D51", "#113B46", "#28455C", "#59E4DE", "#72EBE7", "#052329", "#EAF5FE", "#A0BACE", "#3B82B0"),
            new GroupsPalette("pink", "Розовая", "Pink", "#F4A9CA", "#E78AB5", "#FFD1E4", "#FFC2DC",
                "#D984AD", "#F2A0C2", "#EA88B3", "#AD195D", "#93134E", "#FFFFFF", "#41182D", "#67334F", "#E78AB5"),
            new GroupsPalette("brown", "Коричневая", "Brown", "#352A26", "#493830", "#4B3B34", "#55443C",
                "#6C5549", "#644E43", "#755D50", "#BF9E87", "#D0B09A", "#2D211B", "#F7EDE5", "#D6C0B2", "#BF9E87"),
            White
        };

        private readonly string key;
        private readonly string russian;
        private readonly string english;
        public string Name { get { return L.T(russian, english); } }
        public readonly Brush Background, Card, CardHover, Line, Small, SmallHover, Create, CreateHover, CreateInk, Ink, Muted, Swatch;
        public readonly Color Caption, CaptionText;

        private GroupsPalette(string key, string russian, string english, string background, string caption, string card,
            string cardHover, string line, string small, string smallHover, string create, string createHover,
            string createInk, string ink, string muted, string swatch)
        {
            this.key = key;
            this.russian = russian;
            this.english = english;
            Background = Ui.Color(background);
            Caption = Ui.ParseColor(caption);
            CaptionText = Ui.ParseColor(ink);
            Card = Ui.Color(card);
            CardHover = Ui.Color(cardHover);
            Line = Ui.Color(line);
            Small = Ui.Color(small);
            SmallHover = Ui.Color(smallHover);
            Create = Ui.Color(create);
            CreateHover = Ui.Color(createHover);
            CreateInk = Ui.Color(createInk);
            Ink = Ui.Color(ink);
            Muted = Ui.Color(muted);
            Swatch = Ui.Color(swatch);
        }

        public static GroupsPalette Load(string folder)
        {
            try
            {
                string key = File.ReadAllText(Path.Combine(folder, FileName)).Trim();
                return All.FirstOrDefault(option => option.key == key) ?? All[0];
            }
            catch (IOException) { return All[0]; }
            catch (UnauthorizedAccessException) { return All[0]; }
        }

        public void Save(string folder)
        {
            string path = Path.Combine(folder, FileName);
            string pending = path + ".tmp";
            File.WriteAllText(pending, key);
            if (File.Exists(path))
                File.Replace(pending, path, null);
            else
                File.Move(pending, path);
        }
    }
}
