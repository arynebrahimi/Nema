using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text.RegularExpressions;

namespace NemaApp
{
    class PosterRenderer
    {
        static void Label(Graphics g, string s, RectangleF box, int size, Color color)
        {
            using (StringFormat fmt = new StringFormat())
            {
                fmt.Alignment = StringAlignment.Center;
                fmt.LineAlignment = StringAlignment.Center;
                fmt.Trimming = StringTrimming.EllipsisCharacter;
                if (Regex.IsMatch(s, @"[\u0600-\u06ff]")) fmt.FormatFlags = StringFormatFlags.DirectionRightToLeft;
                using (SolidBrush b = new SolidBrush(color)) for (int n = size; n >= 24; n -= 2) using (Font font = new Font("Segoe UI",
                n, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    if (n > 24 && g.MeasureString(s, font, (int) box.Width).Height > box.Height) continue;
                    g.DrawString(s, font, b, box, fmt);
                    break;
                }
            }
        }

        public static Bitmap Draw(Media m)
        {
            Bitmap bmp = new Bitmap(600, 900);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                if (!string.IsNullOrEmpty(m.Art))
                {
                    using (Image img = Image.FromFile(m.Art))
                    {
                        float scale = Math.Max(600f / img.Width, 900f / img.Height);
                        g.DrawImage(img, (600 - img.Width * scale) / 2, (900 - img.Height * scale) / 2, img.Width * scale, img.Height * scale);
                    }
                }
                else
                {
                    Random r = new Random((m.Title + "|" + m.Season).GetHashCode());
                    int k = r.Next(5);
                    Color sky = ColorTranslator.FromHtml(new[]
                    {
                        "#ff815e", "#43dbc1", "#b995fc", "#f5ba64", "#69baff"
                    }[k]);
                    Color dark = Color.FromArgb(11, 17, 34);
                    using (var brush = new LinearGradientBrush(new Rectangle(0, 0, 600, 740), dark, sky, 90f)) g.FillRectangle(brush,
                    0, 0, 600, 900);
                    for (int i = 0; i < 105; i++) g.FillEllipse(Brushes.White, r.Next(600), r.Next(350), 2, 2);
                    g.FillEllipse(Brushes.LemonChiffon, 130 + r.Next(100), 155, 260, 260);
                    for (int j = 0; j < 5; j++)
                    {
                        List<Point> pts = new List<Point>
                        {
                            new Point(0, 900)
                        };
                        for (int x = 0; x <= 600; x += 30) pts.Add(new Point(x, 370 + j * 57 + r.Next(46) + (int) (49 * Math.Sin(x / 90.0 +
                        j))));
                        pts.Add(new Point(600, 900));
                        using (var b = new SolidBrush(Color.FromArgb(105 + j * 37, dark))) g.FillPolygon(b, pts.ToArray());
                    }
                    Label(g, m.Title, new RectangleF(20, 565, 560, 218), 82, Color.White);
                    Label(g, (m.TV ? "S E R I E S" : "F I L M") + (m.Year == "" ? "" : "   /   " + m.Year), new RectangleF(0, 790,
                    600, 70), 34, sky);
                }
                if (m.Season != "")
                {
                    g.FillRectangle(Brushes.Gold, 0, 32, 220, 104);
                    Label(g, "S" + m.Season.PadLeft(2, '0'), new RectangleF(0, 30, 220, 102), 78, Color.Black);
                }
            }
            return bmp;
        }

        public static byte[] IconBytes(Bitmap src)
        {
            int[] sizes =
            {
                256, 128, 64, 48, 32, 16
            };
            using (MemoryStream output = new MemoryStream()) using (BinaryWriter w = new BinaryWriter(output))
            {
                w.Write((short) 0);
                w.Write((short) 1);
                w.Write((short) sizes.Length);
                int pos = 6 + 16 * sizes.Length;
                foreach (int n in sizes) using (Bitmap b = new Bitmap(n, n)) using (MemoryStream png = new MemoryStream())
                {
                    using (Graphics g = Graphics.FromImage(b))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        int width = (int) Math.Round(n * 0.72);
                        g.DrawImage(src, new Rectangle((n - width) / 2, 0, width, n));
                    }
                    b.Save(png, ImageFormat.Png);
                    w.Write((byte) (n % 256));
                    w.Write((byte) (n % 256));
                    w.Write((short) 0);
                    w.Write((short) 1);
                    w.Write((short) 32);
                    w.Write((int) png.Length);
                    w.Write(pos);
                    long back = output.Position;
                    output.Position = pos;
                    w.Write(png.ToArray());
                    pos = (int) output.Position;
                    output.Position = back;
                }
                return output.ToArray();
            }
        }
    }
}
