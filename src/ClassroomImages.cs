using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DrawingImage = System.Drawing.Image;

namespace TeacherPowerToys
{
    internal static class ClassroomImages
    {
        private static readonly ConditionalWeakTable<string, BitmapSource> Decoded = new ConditionalWeakTable<string, BitmapSource>();

        public static string Import(string path, bool avatar, int maxSide = 1080)
        {
            using (var source = File.OpenRead(path))
            {
                if (source.Length > 40L * 1024 * 1024)
                    throw new ArgumentException(L.T("Выберите изображение размером до 40 МБ.", "Choose an image no larger than 40 MB."));

                using (var image = DrawingImage.FromStream(source, true, false))
                {
                    if ((long)image.Width * image.Height > 70000000)
                        throw new ArgumentException(L.T("Выберите изображение разрешением до 70 мегапикселей.", "Choose an image with a resolution of up to 70 megapixels."));

                    int side = Math.Min(image.Width, image.Height);
                    var area = avatar
                        ? new Rectangle((image.Width - side) / 2, (image.Height - side) / 2, side, side)
                        : new Rectangle(0, 0, image.Width, image.Height);
                    double scale = Math.Min(1, (avatar ? 192.0 : maxSide) / Math.Max(area.Width, area.Height));
                    int width = Math.Max(1, (int)Math.Round(area.Width * scale));
                    int height = Math.Max(1, (int)Math.Round(area.Height * scale));

                    using (var resized = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                    {
                        using (var graphics = Graphics.FromImage(resized))
                        {
                            graphics.Clear(System.Drawing.Color.FromArgb(16, 37, 56));
                            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            using (var edges = new ImageAttributes())
                            {
                                edges.SetWrapMode(WrapMode.TileFlipXY);
                                graphics.DrawImage(image, new Rectangle(0, 0, width, height),
                                    area.X, area.Y, area.Width, area.Height, GraphicsUnit.Pixel, edges);
                            }
                        }
                        resized.RotateFlip(Orientation(image));
                        using (var encoded = new MemoryStream())
                        {
                            resized.Save(encoded, ImageFormat.Jpeg);
                            return Convert.ToBase64String(encoded.ToArray());
                        }
                    }
                }
            }
        }

        public static BitmapSource Decode(string encoded)
        {
            if (string.IsNullOrEmpty(encoded))
                return null;
            try { return Decoded.GetValue(encoded, ReadBitmap); }
            catch (FormatException) { return null; }
            catch (NotSupportedException) { return null; }
        }

        public static Border Avatar(string name, string encoded, double size, StudentTheme theme = null)
        {
            var photo = Decode(encoded);
            var avatar = Ui.Box(photo == null ? (theme == null ? Ui.AccentPanel : theme.Badge)
                : new ImageBrush(photo) { Stretch = Stretch.UniformToFill },
                theme != null ? theme.Outline : Ui.UsesGroupPalette(Ui.Profile) ? Ui.Line : Ui.Color("#2C5967"), size / 2);
            avatar.Width = avatar.Height = size;
            if (photo == null)
            {
                var text = Ui.Text(string.IsNullOrWhiteSpace(name) ? "?" : Ui.Initials(name), size * .31,
                      theme == null ? Ui.Accent : theme.Accent, true);
                text.TextAlignment = TextAlignment.Center;
                avatar.Child = text;
            }
            return avatar;
        }

        private static BitmapSource ReadBitmap(string encoded)
        {
            using (var stream = new MemoryStream(Convert.FromBase64String(encoded)))
            {
                var result = new BitmapImage();
                result.BeginInit();
                result.CacheOption = BitmapCacheOption.OnLoad;
                result.StreamSource = stream;
                result.EndInit();
                result.Freeze();
                return result;
            }
        }

        private static RotateFlipType Orientation(DrawingImage image)
        {
            const int orientationTag = 0x0112;
            if (Array.IndexOf(image.PropertyIdList, orientationTag) < 0)
                return RotateFlipType.RotateNoneFlipNone;
            var value = image.GetPropertyItem(orientationTag).Value;
            if (value.Length == 0)
                return RotateFlipType.RotateNoneFlipNone;
            switch (value[0])
            {
                case 2: return RotateFlipType.RotateNoneFlipX;
                case 3: return RotateFlipType.Rotate180FlipNone;
                case 4: return RotateFlipType.Rotate180FlipX;
                case 5: return RotateFlipType.Rotate90FlipX;
                case 6: return RotateFlipType.Rotate90FlipNone;
                case 7: return RotateFlipType.Rotate270FlipX;
                case 8: return RotateFlipType.Rotate270FlipNone;
                default: return RotateFlipType.RotateNoneFlipNone;
            }
        }
    }
}
