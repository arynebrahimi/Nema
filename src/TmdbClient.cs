using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace NemaApp
{
    class TmdbClient
    {
        class Client : WebClient
        {
            protected override WebRequest GetWebRequest(Uri u)
            {
                WebRequest w = base.GetWebRequest(u);
                w.Timeout = 12000;
                return w;
            }
        }

        public class Hit
        {
            public int id { get; set; }
            public string title { get; set; }
            public string name { get; set; }
            public string release_date { get; set; }
            public string first_air_date { get; set; }
            public string poster_path { get; set; }
        }

        public class Results
        {
            public Hit[] results { get; set; }
        }

        Dictionary<string, Hit> hits = new Dictionary<string, Hit>();
        Dictionary<string, string> files = new Dictionary<string, string>();
        public void Clear()
        {
            foreach (string p in files.Values)
            try
            {
                File.Delete(p);
            }
            catch
            {
            }
        }

        const string Api = "https://api.themoviedb.org/3/";
        public void ResetSearch()
        {
            hits.Clear();
            shows.Clear();
        }

        // Only API requests use this client. Image downloads use a separate client.
        static string Configure(Client c, string raw)
        {
            string value = raw.Trim();
            if (Regex.IsMatch(value, @"^[a-fA-F0-9]{32}$")) return "?api_key=" + value;
            value = Regex.Replace(value, @"(?i)^(?:authorization:\s*)?bearer(?:\s+|$)", "").Trim();
            if (!Regex.IsMatch(value, @"\A[A-Za-z0-9._~+/-]+=*\z")) throw new FormatException(Preferences.T("توکن یا کلید TMDB را بررسی کنید",
            "Check the TMDB token or key"));
            c.Headers[HttpRequestHeader.Authorization] = "Bearer " + value;
            return "";
        }

        public static void CheckCredentials(string raw)
        {
            using (Client c = new Client())
            {
                string auth = Configure(c, raw);
                var reply = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(c.DownloadString(Api + "authentication" +
                auth));
                if (!reply.ContainsKey("success") || !Convert.ToBoolean(reply["success"])) throw new FormatException(Preferences.T("اعتبار توکن تأیید نشد",
                "Token validation failed"));
            }
        }

        public static void TestAuth()
        {
            foreach (string sample in new[]
            {
                "demo.payload.test", " Bearer demo.payload.test ", "Authorization: Bearer demo.payload.test"
            })
            {
                using (Client c = new Client())
                {
                    if (Configure(c, sample) != "" || c.Headers["Authorization"] != "Bearer demo.payload.test") throw new Exception("Bearer test");
                }
            }
            using (Client c = new Client())
            {
                string k = new string('a', 32);
                if (Configure(c, k) != "?api_key=" + k || c.Headers["Authorization"] != null) throw new Exception("API key test");
            }
        }

        public class SeasonInfo
        {
            public int season_number { get; set; }
            public string poster_path { get; set; }
        }

        public class Series : Hit
        {
            public SeasonInfo[] seasons { get; set; }
        }

        Dictionary<int, Series> shows = new Dictionary<int, Series>();
        public Hit[] Search(string term, string token)
        {
            using (Client c = new Client())
            {
                c.Encoding = Encoding.UTF8;
                string auth = Configure(c, token);
                string url = Api + "search/tv" + auth + (auth == "" ? "?" : "&") + "query=" + Uri.EscapeDataString(term);
                return new JavaScriptSerializer().Deserialize<Results>(c.DownloadString(url)).results ?? new Hit[0];
            }
        }

        public Series Details(int id, string token)
        {
            Series data;
            if (shows.TryGetValue(id, out data)) return data;
            using (Client c = new Client())
            {
                c.Encoding = Encoding.UTF8;
                string auth = Configure(c, token);
                data = new JavaScriptSerializer().Deserialize<Series>(c.DownloadString(Api + "tv/" + id + auth));
                if (data == null || data.id != id || data.seasons == null) throw new Exception(Preferences.T("اطلاعات فصل‌ها ناقص است",
                "Missing season data"));
                shows[id] = data;
                return data;
            }
        }

        public static List<Media> Plan(Series show, string destination, bool specials)
        {
            string year = (show.first_air_date ?? "").Split('-') [0];
            string name = Regex.Replace(show.name ?? "", @"[<>:""/\\|?*\x00-\x1f]", " ").Trim(' ', '.');
            if (name.Length == 0) name = "TMDB " + show.id;
            if (Regex.IsMatch(name, @"(?i)^(?:con|prn|aux|nul|com\d|lpt\d)(?:\.|$)")) name = "_" + name;
            if (name.Length > 110) name = name.Substring(0, 110).TrimEnd(' ', '.');
            string root = Path.Combine(destination, name + (year == "" ? "" : " (" + year + ")"));
            var list = new List<Media>
            {
                new Media
                {
                    Dir = root, Title = show.name, Year = year, Season = "", TV = true, Id = show.id
                }
            };
            foreach (int n in show.seasons.Select(x => x.season_number).Distinct().OrderBy(x => x))
            {
                if (n < 0 || (n == 0 && !specials)) continue;
                list.Add(new Media
                {
                    Title = show.name, Year = year, Season = n.ToString(), TV = true, Id = show.id, Dir = Path.Combine(root, "Season " +
                    n.ToString("00"))
                });
            }
            return list;
        }

        public void Lookup(Media m, string key)
        {
            using (Client c = new Client())
            {
                c.Encoding = Encoding.UTF8;
                string auth = Configure(c, key);
                string type = m.TV ? "tv" : "movie";
                string query = "search/" + type + "?query=" + Uri.EscapeDataString(m.Title);
                if (Regex.IsMatch(m.Year, @"^(19|20)\d\d$")) query += (m.TV ? "&first_air_date_year=" : "&year=") + m.Year;
                JavaScriptSerializer js = new JavaScriptSerializer();
                Hit hit;
                if (m.Id != 0) hit = Details(m.Id, key);
                else if (!hits.TryGetValue(query, out hit))
                {
                    hit = js.Deserialize<Results>(c.DownloadString(Api + query + (auth == "" ? "" : "&" + auth.Substring(1)))).results.FirstOrDefault();
                    if (hit == null) throw new KeyNotFoundException(Preferences.T("نتیجه‌ای نبود", "No results"));
                    hits[query] = hit;
                }
                string date = hit.release_date ?? hit.first_air_date;
                if (m.Year == "" && date != null && date.Length >= 4) m.Year = date.Substring(0, 4);
                string path = hit.poster_path;
                if (m.Season != "")
                {
                    var season = Details(hit.id, key).seasons.FirstOrDefault(x => x.season_number == int.Parse(m.Season));
                    if (season != null) path = season.poster_path ?? path;
                }
                m.Status = "TMDB • " + (hit.name ?? hit.title) + " " + date;
                if (path == null)
                {
                    m.Status += Preferences.T(" بدون تصویر", " (no image)");
                    return;
                }
                if (!Regex.IsMatch(path, @"^/[\w.-]+$")) throw new Exception(Preferences.T("مسیر نامعتبر", "Invalid path"));
                string file;
                if (!files.TryGetValue(path, out file))
                {
                    byte[] bytes;
                    using (Client images = new Client()) bytes = images.DownloadData("https://image.tmdb.org/t/p/w500" + path);
                    using (var ms = new MemoryStream(bytes)) using (Image im = Image.FromStream(ms))
                    {
                        if (im.Width < 1) throw new Exception();
                    }
                    file = Path.GetTempFileName();
                    files[path] = file;
                    File.WriteAllBytes(file, bytes);
                }
                m.Art = file;
            }
        }
    }
}
