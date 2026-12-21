using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace NemaApp
{
    class LibraryScanner
    {
        public List<Media> Rows = new List<Media>();
        public int Skipped;
        static bool Wrapper(string name)
        {
            return Regex.IsMatch(name, @"(?i)^(?:\d{3,4}p|4k|uhd|hd|full[ ._-]?hd|web[- .]?dl|bluray|seasons?|all seasons|episodes|فصل‌ها|فصل ها|دوبله|زیرنویس|x26[45])(?:\b|_)");
        }

        static void Local(Media m, string fallback)
        {
            m.Art = fallback;
            foreach (string n in new[]
            {
                "poster.jpg", "poster.png", "cover.jpg", "folder.jpg"
            })
            {
                string p = Path.Combine(m.Dir, n);
                if (File.Exists(p))
                {
                    m.Art = p;
                    break;
                }
            }
            m.Status = m.Art != null ? Preferences.T("تصویر محلی", "Local art") : m.Year == "" ? Preferences.T("سال نامشخص",
            "Unknown year") : Preferences.T("طرح خودکار", "Generated");
        }

        public static string SeasonOf(string name)
        {
            string n = Media.Digits(name).Trim();
            if (Regex.IsMatch(n, @"^\d{1,2}$")) return int.Parse(n).ToString();
            return Media.Parse(n).Season;
        }

        public void Collection(string path)
        {
            var d = new DirectoryInfo(path);
            if ((d.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException(Preferences.T("پیوند قابل تغییر نیست",
            "Links are skipped"));
            foreach (var child in d.GetDirectories().OrderBy(x => x.Name)) Visit(child, null, false);
        }

        public void Single(string path)
        {
            Visit(new DirectoryInfo(path), null, true);
        }

        // Once a title owns a subtree, intermediate quality folders inherit that title.
        void Visit(DirectoryInfo d, Media owner, bool force)
        {
            try
            {
                if (!d.Exists || d.Parent == null || (d.Attributes & (FileAttributes.Hidden | FileAttributes.ReparsePoint | FileAttributes.System)) != 0)
                {
                    Skipped++;
                    return;
                }
                if (!force && Regex.IsMatch(d.Name, @"(?i)^(subs?|subtitles?|trailers?|artwork|extrafanart|extras|sample|fonts|زیرنویس ها|@eaDir)$")) return;
                string sn = SeasonOf(d.Name);
                if (owner != null && sn != "")
                {
                    Media season = new Media
                    {
                        Title = owner.Title, Year = owner.Year, TV = true, Season = sn, Dir = d.FullName
                    };
                    Local(season, owner.Art);
                    Rows.Add(season);
                    foreach (var next in d.GetDirectories()) if (SeasonOf(next.Name) != "") Visit(next, owner, false);
                    return;
                }
                var children = d.GetDirectories().Where(x => (x.Attributes & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint)) == 0).OrderBy(x =>
                x.Name).ToArray();
                if (owner != null)
                {
                    foreach (var sub in children) Visit(sub, owner, false);
                    return;
                }
                bool video = false;
                Media m = Media.Parse(d.Name);
                m.Dir = d.FullName;
                m.TV = true;
                foreach (var f in d.EnumerateFiles().Where(x => Regex.IsMatch(x.Extension, @"(?i)^\.(mkv|mp4|avi|mov|m4v|wmv|ts)$")).Take(20))
                {
                    video = true;
                    Media v = Media.Parse(Path.GetFileNameWithoutExtension(f.Name));
                    if (m.Year == "" && string.Equals(m.Title, v.Title, StringComparison.OrdinalIgnoreCase)) m.Year = v.Year;
                }
                bool seasons = children.Any(x => SeasonOf(x.Name) != "");
                bool wrappers = children.Any(x => Wrapper(x.Name));
                bool groupYear = Regex.IsMatch(Media.Digits(d.Name), @"^(19|20|13|14)\d\d$") && !video && !seasons;
                if (!force && !video && !seasons && !wrappers && (m.Year == "" || groupYear) && children.Length > 0 && children.Any(x =>
                !Regex.IsMatch(x.Name, @"(?i)^(subs?|subtitles?|extras|sample|artwork|trailers?)$")))
                {
                    foreach (var sub in children) Visit(sub, null, false);
                    return;
                }
                if (force && sn != "" && !seasons && Regex.IsMatch(Media.Digits(d.Name), @"(?i)^(?:s(?:eason)?[ ._-]*\d|فصل|specials?$|ویژه$|\d{1,2}$)"))
                {
                    var parent = Media.Parse(d.Parent.Name);
                    m.Title = parent.Title;
                    m.Year = parent.Year;
                    m.Season = sn;
                }
                if (seasons) m.Season = "";
                if (force && !seasons && !wrappers && m.Season == "") m.TV = Media.Scan(d.FullName) [0].TV;
                int before = Rows.Count;
                Local(m, null);
                Rows.Add(m);
                foreach (var sub in children)
                {
                    Visit(sub, m, false);
                }
                if (Rows.Count > before + 1) m.TV = true;
            }
            catch (IOException)
            {
                Skipped++;
            }
            catch (UnauthorizedAccessException)
            {
                Skipped++;
            }
        }
    }
}
