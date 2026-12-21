using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace NemaApp
{
    static class SmokeTests
    {
        public static void Run()
        {
            TmdbClient.TestAuth();
            if (Preferences.Decode(Preferences.Protect("test")) != "test") throw new Exception("DPAPI test");
            string dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            try
            {
                string root = Path.Combine(dir, "Example.Show.2021.1080p.WEB-DL");
                Directory.CreateDirectory(Path.Combine(root, "فصل دوم"));
                Directory.CreateDirectory(Path.Combine(root, "Season ۰۱"));
                var items = Media.Scan(root);
                Directory.CreateDirectory(Path.Combine(dir, "Drama", "Show B", "1080p", "S03"));
                Directory.CreateDirectory(Path.Combine(dir, "Drama", "Show B", "1080p", "04"));
                Directory.CreateDirectory(Path.Combine(dir, "Drama", "Show B", "1080p", "Dub", "Season Five"));
                Directory.CreateDirectory(Path.Combine(dir, "Drama", "Show B", "Subs"));
                var scan = new LibraryScanner();
                scan.Collection(dir);
                if (scan.Rows.Count != 7 || scan.Rows.Count(x => x.Title == "Show B") != 4 || !scan.Rows.Any(x => x.Season == "4")) throw new Exception("Recursive scan test");
                var tv = new JavaScriptSerializer().Deserialize<TmdbClient.Series>(@"{""id"":42,""name"":""A:B"",""first_air_date"":""2022-05-01"",""seasons"":[{""season_number"":0},{""season_number"":1},{""season_number"":3}]}");
                var plan = TmdbClient.Plan(tv, dir, false);
                if (plan.Count != 3 || plan[2].Id != 42 || !plan[2].Dir.EndsWith(@"A B (2022)\Season 03") || TmdbClient.Plan(tv,
                dir, true).Count != 4) throw new Exception("Series plan test");
                if (items.Count != 3 || items[0].Title != "Example Show" || items[0].Year != "2021" || !items[0].TV || !items.Any(x =>
                x.Season == "1") || !items.Any(x => x.Season == "2")) throw new Exception("Season test");
                if (Media.Parse("1917 (2019)").Year != "2019" || Media.Parse("My.Show.S03E12").Season != "3") throw new Exception("Parsing test");
                string ini = Path.Combine(root, "desktop.ini");
                File.WriteAllText(ini, "[.ShellClassInfo]\r\nInfoTip=NemaTest", Encoding.Unicode);
                byte[] original = File.ReadAllBytes(ini);
                using (Bitmap poster = PosterRenderer.Draw(items[1]))
                {
                    FolderIcon.Change(root, poster);
                    if ((File.GetAttributes(Directory.GetFiles(root, "*.png").Single()) & FileAttributes.Hidden) != 0) throw new Exception("Poster visibility");
                    byte[] ico = File.ReadAllBytes(Directory.GetFiles(root, "*.ico").Single());
                    if (BitConverter.ToInt16(ico, 4) != 6) throw new Exception("ICO test");
                    for (int j = 0; j < 6; j++)
                    {
                        int offset = BitConverter.ToInt32(ico, 18 + j * 16), length = BitConverter.ToInt32(ico, 14 + j * 16);
                        using (var chunk = new MemoryStream(ico, offset, length)) using (Image frame = Image.FromStream(chunk)) if (frame.Width != (j == 0 ? 256 : ico[6 +
                        j * 16])) throw new Exception("ICO frame test");
                    }
                    FolderIcon.Change(root, null);
                    if (!File.ReadAllBytes(ini).SequenceEqual(original) || Directory.GetFiles(root).Length != 1) throw new Exception("Restore test");
                    File.Delete(ini);
                    FolderIcon.Change(root, poster);
                    FolderIcon.Change(root, null);
                    if (Directory.GetFiles(root).Length != 0) throw new Exception("Cleanup test");
                }
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }
    }
}
