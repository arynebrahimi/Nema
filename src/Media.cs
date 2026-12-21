using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace NemaApp
{
    class Media
    {
        public int Id;
        public string Dir, Title, Year, Season, Art, Status;
        public bool TV;
        public static string Digits(string s)
        {
            return Regex.Replace(s, @"[۰-۹٠-٩]", m => ((int) char.GetNumericValue(m.Value[0])).ToString());
        }

        static Regex season = new Regex(@"(?i)(?<![\p{L}\d])(?:seasons?|s|فصل)\s*0*(\d{1,3})(?=e\d|\b)");
        static Regex year = new Regex(@"(?<!\d)(19\d\d|20[0-3]\d|13[0-9]\d|14[0-2]\d)(?!\d)");
        static string Clean(string s)
        {
            return Regex.Replace(Digits(s), @"[._\s\[\]\(\){}]+", " ").Trim(' ', '-');
        }

        public static Media Parse(string name)
        {
            string s = Regex.Replace(Clean(name), @"(?i)\b(?:season|s|فصل)[- ]+(?=\d)", "Season ");
            Match sm = season.Match(s);
            string[] ord =
            {
                "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve"
            };
            Match word = Regex.Match(s, @"(?i)\bseason\s+(" + string.Join("|", ord) + @")\b");
            if (word.Success)
            {
                s = s.Substring(0, word.Index) + "Season " + Array.IndexOf(ord, word.Groups[1].Value.ToLowerInvariant()) + s.Substring(word.Index +
                word.Length);
                sm = season.Match(s);
            }
            string sn = sm.Success ? int.Parse(sm.Groups[1].Value).ToString() : "";
            if (Regex.IsMatch(s, @"(?i)^(specials?|ویژه)$")) sn = "0";
            string[] fa =
            {
                "صفر", "اول", "دوم", "سوم", "چهارم", "پنجم", "ششم", "هفتم", "هشتم", "نهم", "دهم"
            };
            Match fm = Regex.Match(s, @"فصل\s*(" + string.Join("|", fa) + @")\b");
            if (fm.Success) sn = Array.IndexOf(fa, fm.Groups[1].Value).ToString();
            int end = s.Length;
            if (sm.Success) end = sm.Index;
            if (fm.Success) end = fm.Index;
            Match q = Regex.Match(s, @"(?i)\b(?:2160p?|1080p?|720p?|480p?|4k|uhd|hdr10?|bluray|blu ray|web[- ]?(?:dl|rip)|hdtv|brrip|dvdrip|x26[45]|hevc|remux|complete|dubbed|دوبله)\b");
            if (q.Success && q.Index > 0) end = Math.Min(end, q.Index);
            string y = "";
            foreach (Match m in year.Matches(s)) if (m.Index > 0 && m.Index < end && !Regex.IsMatch(s.Substring(m.Index),
            @"^1920[xX]1080"))
            {
                y = m.Value;
                end = m.Index;
                break;
            }
            string title = s.Substring(0, end).Trim(' ', '-');
            return new Media
            {
                Title = title.Length == 0 ? s : title, Year = y, Season = sn, TV = sn != ""
            };
        }

        public static List<Media> Scan(string path)
        {
            DirectoryInfo d = new DirectoryInfo(path);
            if (!d.Exists || d.Parent == null || (d.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException(Preferences.T("پوشهٔ عادی انتخاب کنید",
            "Select a standard folder"));
            Media root = Parse(d.Name);
            root.Dir = d.FullName;
            List<Media> list = new List<Media>
            {
                root
            };
            foreach (DirectoryInfo sub in d.GetDirectories().OrderBy(x => x.Name))
            {
                if ((sub.Attributes & (FileAttributes.Hidden | FileAttributes.ReparsePoint | FileAttributes.System)) != 0) continue;
                Media child = Parse(sub.Name);
                if (child.Season == "" && Regex.IsMatch(Digits(sub.Name), @"^\d{1,2}$")) child.Season = int.Parse(Digits(sub.Name)).ToString();
                if (child.Season == "") continue;
                child.Dir = sub.FullName;
                child.TV = true;
                root.TV = true;
                list.Add(child);
            }
            if (list.Count > 1) root.Season = "";
            else if (root.Season != "" && Regex.IsMatch(Clean(d.Name), @"(?i)^(?:seasons?[- ]*\d|s[- ]*\d|فصل|specials?\b|ویژه)"))
            {
                Media parent = Parse(d.Parent.Name);
                root.Title = parent.Title;
                root.Year = parent.Year;
            }
            foreach (FileInfo f in d.EnumerateFiles().Where(x => Regex.IsMatch(x.Extension, @"(?i)^\.(mkv|mp4|avi|mov|m4v|wmv|ts)$")).Take(20))
            {
                Media v = Parse(Path.GetFileNameWithoutExtension(f.Name));
                if (v.TV) root.TV = true;
                if (root.Year == "" && string.Equals(root.Title, v.Title, StringComparison.OrdinalIgnoreCase)) root.Year = v.Year;
            }
            foreach (Media c in list.Skip(1))
            {
                c.Title = root.Title;
                c.Year = root.Year;
            }
            foreach (Media c in list)
            {
                foreach (string file in new[]
                {
                    "poster.jpg", "poster.png", "folder.jpg", "cover.jpg"
                })
                {
                    string p = Path.Combine(c.Dir, file);
                    if (File.Exists(p))
                    {
                        c.Art = p;
                        break;
                    }
                }
                if (c.Art == null) c.Art = root.Art;
                c.Status = c.Art != null ? "تصویر محلی" : c.Year == "" ? "سال نامشخص" : Preferences.T("طرح خودکار", "Generated");
            }
            return list;
        }
    }
}
