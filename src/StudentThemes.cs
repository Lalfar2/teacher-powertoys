using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace TeacherPowerToys
{
    internal sealed class StudentTheme
    {
        public readonly string Name;
        public readonly Brush Accent;
        public readonly Brush Background;
        public readonly Brush Outline;
        public readonly Brush Badge;
        private readonly Geometry design;

        public StudentTheme(string name, string hue, string surface, string shape, Color? shadow = null)
        {
            Name = name;
            Accent = Ui.Color("#" + hue);
            Outline = Ui.Color("#4D" + hue);
            Badge = Ui.Color("#2B" + hue);
            var fill = new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#" + surface),
                shadow ?? Ui.ParseColor("#101F32"), new Point(1, 0), new Point(0, 1));
            fill.Freeze();
            Background = fill;
            design = Geometry.Parse(shape);
            design.Freeze();
        }

        public Path Illustration(double size)
        {
            return new Path
            {
                Data = design, Width = size, Height = size, Stretch = Stretch.Uniform,
                Stroke = Accent, Fill = Badge, StrokeThickness = 1.5,
                StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round, Opacity = .40,
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 8, 10, 0), IsHitTestVisible = false
            };
        }
    }

    internal static class StudentThemes
    {
        private static readonly Dictionary<string, string> EnglishNames = new Dictionary<string, string>
        {
            { "Коралловый риф", "Coral reef" }, { "Рыба-клоун", "Clownfish" },
            { "Лунная медуза", "Moon jellyfish" }, { "Морской конёк", "Seahorse" },
            { "Морская звезда", "Starfish" }, { "Морская черепаха", "Sea turtle" },
            { "Осьминог", "Octopus" }, { "Акула", "Shark" }, { "Нарвал", "Narwhal" },
            { "Синий кит", "Blue whale" }, { "Скат", "Ray" }, { "Жемчужная ракушка", "Pearl shell" },
            { "Краб", "Crab" }, { "Кальмар", "Squid" }, { "Подводный робот", "Underwater robot" },
            { "Микросхема", "Microchip" }, { "Светодиод", "LED" }, { "Резистор", "Resistor" },
            { "Осциллограф", "Oscilloscope" }, { "Макетная плата", "Breadboard" },
            { "Изометрический куб", "Isometric cube" }, { "Слои печати", "Print layers" },
            { "Катушка филамента", "Filament spool" }, { "Штангенциркуль", "Caliper" }, { "Полигональная сфера", "Low-poly sphere" },
            { "Квадрокоптер", "Quadcopter" }, { "Пропеллер", "Propeller" }, { "Ворота трассы", "Race gate" },
            { "Пульт управления", "Remote control" }, { "Посадочная площадка", "Landing pad" },
            { "Балка конструктора", "Building beam" }, { "Шестерня", "Gear" }, { "Гусеница", "Tank tread" },
            { "Манипулятор", "Robot arm" }, { "Робот-вездеход", "Rover" },
            { "Диалог", "Conversation" }, { "Книга", "Book" }, { "Глобус", "Globe" },
            { "Наушники", "Headphones" }, { "Микрофон", "Microphone" },
            { "Код", "Code" }, { "Терминал", "Terminal" }, { "Клавиатура", "Keyboard" },
            { "Ветвление", "Branching" }, { "Блок-схема", "Flowchart" },
            { "Циркуль", "Drafting compass" }, { "Призма", "Prism" }, { "График", "Graph" },
            { "Дробь", "Fraction" }, { "Калькулятор", "Calculator" },
            { "Лист", "Leaf" }, { "Лупа", "Magnifying glass" }, { "Компас", "Compass" },
            { "Горы", "Mountains" }, { "След", "Animal track" },
            { "мята", "mint" }, { "янтарь", "amber" }, { "голубой", "light blue" },
            { "сирень", "lilac" }, { "коралл", "coral" }, { "лёд", "ice" },
            { "небо", "sky" }, { "сигнальный", "signal" }, { "мёд", "honey" },
            { "лазурь", "azure" }, { "терракота", "terracotta" },
            { "роза", "rose" }, { "латунь", "brass" }, { "слива", "plum" },
            { "бирюза", "turquoise" }, { "индиго", "indigo" }, { "золото", "gold" },
            { "мел", "chalk" }, { "мох", "moss" }, { "папоротник", "fern" },
            { "фисташка", "pistachio" }, { "лаванда", "lavender" }, { "шалфей", "sage" }
        };

        public static string DisplayName(string name)
        {
            if (!L.IsEnglish) return name;
            var parts = name.Split(new[] { " · " }, StringSplitOptions.None);
            for (int i = 0; i < parts.Length; i++)
            {
                string english;
                if (EnglishNames.TryGetValue(parts[i], out english))
                    parts[i] = english;
            }
            return string.Join(" · ", parts);
        }

        private static readonly IReadOnlyList<StudentTheme> Ocean = Array.AsReadOnly(new[]
        {
            new StudentTheme("Коралловый риф", "FFB39C", "44293D", "M12,23 V9 M12,17 L6,13 L4,6 M6,13 L2,12 M12,14 L18,10 L20,4 M18,10 L23,9 M12,9 L8,5 V2 M12,9 L14,6 V2"),
            new StudentTheme("Рыба-клоун", "FFBB78", "48303A", "M4,12 C7,5 17,5 20,12 C17,19 7,19 4,12 L1,16 V8 Z M9,7 C12,10 12,14 9,17 M14,7 C16,10 16,14 14,17 M17,11 H18"),
            new StudentTheme("Лунная медуза", "CFBAFF", "342958", "M3,12 A9,9 0 0 1 21,12 Z M6,13 C4,17 9,19 6,22 M10,13 C8,17 13,18 10,24 M14,13 C12,17 17,18 14,24 M18,13 C16,17 21,19 18,22"),
            new StudentTheme("Морской конёк", "FBE096", "3D3440", "M14,3 L16,1 L18,4 L18,7 L22,9 L20,12 L15,11 C8,15 18,15 17,20 C16,24 8,24 8,20 C8,18 10,17 12,19 M9,15 L4,14 L7,11 L4,9 L8,8 C8,5 10,4 14,3 M14,7 H15"),
            new StudentTheme("Морская звезда", "FFA9BF", "462B4B", "M12,1 L15,8 L23,8 L17,14 L20,22 L12,18 L4,22 L7,14 L1,8 L9,8 Z M12,10 V16 M9,13 H15"),
            new StudentTheme("Морская черепаха", "A8E8A2", "213F3B", "M5,12 A7,6 0 1 1 19,12 A7,6 0 1 1 5,12 Z M19,10 C24,7 25,16 19,14 M6,9 C1,6 4,3 9,7 M6,15 C1,18 4,21 9,17 M15,7 C18,3 22,5 18,9 M15,17 C18,21 22,19 18,15 M9,10 L14,9 L16,12 L13,15 L9,14 Z"),
            new StudentTheme("Осьминог", "DBACFF", "392947", "M6,15 V8 C6,1 17,1 18,8 V15 M6,13 C3,11 1,15 3,18 C5,21 7,18 8,17 C8,22 12,23 12,18 C12,23 16,22 16,17 C18,21 22,21 22,17 C22,14 20,13 18,13 M9,10 H10 M14,10 H15"),
            new StudentTheme("Акула", "A9D7FC", "263752", "M2,12 L1,6 L6,10 L10,8 L12,3 L15,8 C20,8 22,10 24,12 C21,16 16,17 13,16 L9,20 L10,15 L6,14 L1,19 Z M20,11 H21 M18,12 L17,15"),
            new StudentTheme("Нарвал", "C9E7FF", "294258", "M3,14 L1,10 L6,11 C9,5 17,5 20,10 L24,5 L21,12 C20,17 14,20 7,17 L1,20 Z M16,11 H17 M12,14 L14,17"),
            new StudentTheme("Синий кит", "97BFFF", "273760", "M3,13 C7,7 15,7 18,11 L22,7 L23,12 L21,15 L23,18 L17,16 C11,20 3,19 1,16 Z M7,13 H8 M8,7 C5,5 5,3 7,2 M9,7 C10,3 13,4 14,5"),
            new StudentTheme("Скат", "91E9D3", "1B424B", "M12,4 C8,7 4,9 1,13 C5,17 10,17 12,15 C14,17 19,17 23,13 C20,9 16,7 12,4 Z M12,15 C14,20 8,20 11,24 M9,11 H10 M14,11 H15"),
            new StudentTheme("Жемчужная ракушка", "FBC3E3", "43314D", "M12,21 C6,20 1,15 2,10 C2,5 6,4 8,5 C9,2 15,2 16,5 C19,4 23,7 22,11 C22,16 17,20 12,21 Z M12,20 L6,8 M12,20 V5 M12,20 L18,8 M4,13 L12,20 L20,13"),
            new StudentTheme("Краб", "FF9E9A", "452C3B", "M6,14 A6,4 0 1 1 18,14 A6,4 0 1 1 6,14 Z M8,11 L5,8 H2 V4 L5,6 L7,4 V8 L5,9 M16,11 L19,8 H22 V4 L19,6 L17,4 V8 L19,9 M7,16 L3,17 L2,20 M10,17 L7,21 M17,16 L21,17 L22,20 M14,17 L17,21"),
            new StudentTheme("Кальмар", "DBA8E8", "3C2C55", "M12,1 C17,5 19,11 17,15 L12,17 L7,15 C5,11 7,5 12,1 Z M7,8 L3,12 L6,14 M17,8 L21,12 L18,14 M8,16 C6,18 5,20 7,23 M11,17 C9,20 10,21 11,24 M13,17 C15,20 14,21 13,24 M16,16 C18,18 19,20 17,23"),
            new StudentTheme("Подводный робот", "86E8F0", "1C404F", "M3,7 H21 V18 H3 Z M8,7 V4 H15 L17,7 M6,18 V21 H18 V18 M6,11 A2,2 0 1 1 6,15 A2,2 0 0 1 6,11 M17,11 A2,2 0 1 1 17,15 A2,2 0 0 1 17,11 M11,13 H13")
        });

        private static readonly string[,] Names =
        {
            { "Микросхема", "Светодиод", "Резистор", "Осциллограф", "Макетная плата" },
            { "Изометрический куб", "Слои печати", "Катушка филамента", "Штангенциркуль", "Полигональная сфера" },
            { "Квадрокоптер", "Пропеллер", "Ворота трассы", "Пульт управления", "Посадочная площадка" },
            { "Балка конструктора", "Шестерня", "Гусеница", "Манипулятор", "Робот-вездеход" },
            { "Диалог", "Книга", "Глобус", "Наушники", "Микрофон" },
            { "Код", "Терминал", "Клавиатура", "Ветвление", "Блок-схема" },
            { "Циркуль", "Призма", "График", "Дробь", "Калькулятор" },
            { "Лист", "Лупа", "Компас", "Горы", "След" }
        };
        private static readonly IReadOnlyList<StudentTheme>[] Collections = new IReadOnlyList<StudentTheme>[Names.GetLength(0) + 1];
        private static readonly string[,] Drawings =
        {
            { Ui.Motifs[1], "M7,15 H17 M9,15 V22 M15,15 V22 M7,14 V9 A5,5 0 0 1 17,9 V14 M17,7 L22,2 M19,2 H22 V5",
                "M1,12 H5 L7,8 L10,16 L13,8 L16,16 L19,12 H23",
                "M2,5 H22 V19 H2 Z M4,12 H7 L9,8 L12,16 L15,10 L17,12 H20",
                "M2,5 H22 V19 H2 Z M5,8 H19 M5,16 H19 M5,11 H7 M9,11 H11 M13,11 H15 M17,11 H19 M5,13 H7 M9,13 H11 M13,13 H15 M17,13 H19" },
            { Ui.Motifs[2], "M2,13 L12,8 L22,13 L12,18 Z M2,17 L12,22 L22,17 M9,2 H15 V5 L12,7 L9,5 Z",
                "M5,4 H19 V20 H5 Z M5,8 H19 M5,16 H19 M8,8 V16 M11,8 V16 M14,8 V16 M17,8 V16",
                "M3,3 V21 M3,8 H22 V11 H3 M3,18 H17 V11 M8,8 V10 M12,8 V10 M16,8 V10",
                "M12,2 L20,6 L23,14 L18,21 H6 L1,14 L4,6 Z M12,2 L7,9 H17 Z M1,14 L7,9 L12,17 L17,9 L23,14 M6,21 L12,17 L18,21" },
            { Ui.Motifs[3], "M12,12 C8,10 3,6 6,4 C9,2 11,7 12,12 C14,8 19,4 21,7 C23,10 17,11 12,12 C15,15 15,21 12,22 C9,21 8,16 12,12 Z",
                "M3,22 V4 H21 V22 M7,22 V8 H17 V22 M1,22 H8 M16,22 H23",
                "M3,9 H21 L23,20 L18,21 L15,17 H9 L6,21 L1,20 Z M7,11 V15 M5,13 H9 M16,13 H18 M20,15 H21 M10,9 L14,3",
                "M12,2 A10,10 0 1 1 11.99,2 M8,7 V17 M16,7 V17 M8,12 H16" },
            { "M2,8 H22 V16 H2 Z M6,11 A1,1 0 1 1 5.99,11 M12,11 A1,1 0 1 1 11.99,11 M18,11 A1,1 0 1 1 17.99,11",
                "M9,2 H15 L16,5 L19,5 L21,9 L20,12 L21,15 L19,19 L16,19 L15,22 H9 L8,19 H5 L3,15 L4,12 L3,9 L5,5 H8 Z M12,8 A4,4 0 1 1 11.99,8",
                "M7,6 H17 A6,6 0 0 1 17,18 H7 A6,6 0 0 1 7,6 Z M7,9 A3,3 0 1 1 6.99,9 M17,9 A3,3 0 1 1 16.99,9 M10,12 H14",
                "M3,21 H14 M5,21 V17 L12,12 L9,7 L16,3 M16,3 L19,6 L18,10 M19,6 L23,7 M12,12 L14,17 V21",
                "M4,13 H20 V19 H4 Z M7,13 V6 H17 V13 M10,9 H11 M14,9 H15 M2,19 H22 V22 H2 Z M12,6 V2 H15" },
            { Ui.Motifs[5],
                "M12,7 C9,4 6,4 2,5 V19 C6,18 9,18 12,21 C15,18 18,18 22,19 V5 C18,4 15,4 12,7 Z M12,7 V21 M5,9 L9,10 M15,10 L19,9",
                "M12,2 A8,8 0 1 1 11.99,2 M4,10 H20 M12,2 C8,5 8,15 12,18 C16,15 16,5 12,2 M12,18 V22 M7,22 H17",
                "M4,14 V11 A8,8 0 0 1 20,11 V14 M4,13 H8 V21 H6 A2,2 0 0 1 4,19 Z M20,13 H16 V21 H18 A2,2 0 0 0 20,19 Z",
                "M9,6 A3,3 0 0 1 15,6 V12 A3,3 0 0 1 9,12 Z M6,11 V12 A6,6 0 0 0 18,12 V11 M12,18 V22 M8,22 H16" },
            { Ui.Motifs[6],
                "M2,4 H22 V20 H2 Z M2,8 H22 M5,6 H6 M8,6 H9 M6,11 L9,14 L6,17 M12,17 H17",
                "M2,6 H22 V18 H2 Z M5,9 H7 M10,9 H12 M15,9 H17 M19,9 H20 M5,12 H7 M10,12 H12 M15,12 H17 M19,12 H20 M8,15 H16",
                "M6,7 V17 M8,11 H13 Q18,11 18,7 M4,4 A2,2 0 1 1 3.99,4 M4,17 A2,2 0 1 1 3.99,17 M16,4 A2,2 0 1 1 15.99,4",
                "M9,3 H15 V8 H9 Z M12,8 V10 M12,10 L17,13 L12,16 L7,13 Z M12,16 V20 M4,20 H20" },
            { Ui.Motifs[7],
                "M3,17 L8,6 L14,17 Z M8,6 L16,3 L22,14 L14,17 M3,17 L11,14 M14,17 L22,14",
                "M3,3 V21 H22 M6,16 L10,13 L14,15 L20,7 M16,7 H20 V11",
                "M10,5 L12,3 V9 M9,9 H15 M4,12 H20 M9,16 Q12,13 15,16 C15,18 11,19 9,21 H15",
                "M5,2 H19 V22 H5 Z M8,5 H16 V9 H8 Z M8,12 H9 M12,12 H13 M16,12 H17 M8,16 H9 M12,16 H13 M16,16 H17 M8,19 H9 M12,19 H16" },
            { Ui.Motifs[8],
                "M10,3 A7,7 0 1 1 9.99,3 M15,15 L21,21 M7,10 Q10,7 13,8 Q12,12 8,13",
                "M12,2 A10,10 0 1 1 11.99,2 M16,7 L14,14 L8,17 L10,10 Z M10,10 L14,14",
                "M2,20 L9,8 L13,14 L17,6 L22,20 Z M6,13 L9,15 L11,12 M14,12 L17,14 L19,11",
                "M7,19 C5,15 8,10 12,11 C16,10 19,16 17,19 C15,21 13,19 12,19 C10,19 9,21 7,19 Z M5,7 A2,2 0 1 1 4.99,7 M10,4 A2,2 0 1 1 9.99,4 M15,4 A2,2 0 1 1 14.99,4 M20,7 A2,2 0 1 1 19.99,7" }
        };
        private static readonly string[,] VariantNames =
        {
            { "мята", "янтарь", "фисташка" }, { "сирень", "слива", "лаванда" },
            { "небо", "сигнальный", "лёд" }, { "мёд", "латунь", "терракота" },
            { "роза", "коралл", "слива" }, { "мята", "бирюза", "шалфей" },
            { "индиго", "золото", "мел" }, { "мох", "папоротник", "фисташка" }
        };
        private static readonly string[,] Hues =
        {
            { "A9F48C", "FFD289", "D2EA9A" }, { "D8B8FF", "E9AFE3", "CBC3FA" },
            { "9EDAFF", "FFC792", "CAE9FA" }, { "FFD289", "E7C07C", "F6BA92" },
            { "FFB3BB", "F8B3A0", "EBC4F0" }, { "92F0CA", "8DE3DC", "BFDDB6" },
            { "AABEFF", "FFD98C", "E8E5F7" }, { "BDE783", "97E5A8", "D6E5A2" }
        };
        private static readonly string[,] Surfaces =
        {
            { "254331", "3E3B27", "37452A" }, { "3B2B51", "49304F", "35334F" },
            { "253D53", "49382D", "34475A" }, { "4C3928", "4A3C28", "52362E" },
            { "4C263C", "50312E", "482B48" }, { "24423D", "203F42", "32443C" },
            { "293766", "443844", "383C54" }, { "34412A", "234637", "3D4729" }
        };

        public static IReadOnlyList<StudentTheme> All
        {
            get
            {
                int style = Ui.StyleIndex;
                if (style == 0)
                    return Ocean;
                if (Collections[style] == null)
                {
                    var options = new StudentTheme[Ocean.Count];
                    var shadow = ((SolidColorBrush)Ui.GroupPalette(Ui.Profile, 1)).Color;
                    for (int index = 0; index < options.Length; index++)
                    {
                        int theme = style - 1;
                        int motif = index % Names.GetLength(1);
                        int variant = index / Names.GetLength(1);
                        options[index] = new StudentTheme(Names[theme, motif] + " · " + VariantNames[theme, variant],
                            Hues[theme, variant], Surfaces[theme, variant], Drawings[theme, motif], shadow);
                    }
                    Collections[style] = Array.AsReadOnly(options);
                }
                return Collections[style];
            }
        }

        public static bool IsValid(int? index) { return index >= 0 && index < All.Count; }

        public static int Next(IEnumerable<Student> students) { return LeastUsed(Usage(students)); }

        public static void FillMissing(IEnumerable<Student> students)
        {
            var usage = Usage(students);
            foreach (var student in students)
            {
                if (IsValid(student.Theme))
                    continue;
                int index = LeastUsed(usage);
                student.Theme = index;
                usage[index]++;
            }
        }

        private static int[] Usage(IEnumerable<Student> students)
        {
            var usage = new int[All.Count];
            foreach (var student in students)
                if (IsValid(student.Theme))
                    usage[student.Theme.Value]++;
            return usage;
        }

        private static int LeastUsed(int[] usage)
        {
            int result = 0;
            for (int index = 1; index < usage.Length; index++)
                if (usage[index] < usage[result])
                    result = index;
            return result;
        }
    }
}
