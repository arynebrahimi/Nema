using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace NemaApp
{
    class FolderIcon
    {
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern void SHChangeNotify(int ev, uint flags, string path, IntPtr other);
        static void Notify(string path)
        {
            SHChangeNotify(0 x2000, 5, path, IntPtr.Zero);
            SHChangeNotify(0 x1000, 5, Path.GetDirectoryName(path), IntPtr.Zero);
        }

        static void Write(string file, byte[] bytes)
        {
            using (FileStream f = new FileStream(file, FileMode.CreateNew, FileAccess.Write)) f.Write(bytes, 0, bytes.Length);
            File.SetAttributes(file, FileAttributes.Hidden);
        }

        static void Check(string p)
        {
            if ((File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0) throw new IOException(Preferences.T("پیوند قابل تغییر نیست",
            "Cannot modify a link"));
        }

        static string Config(string id)
        {
            return "[.ShellClassInfo]\r\nIconResource=.nema-" + id + ".ico,0\r\n; Nema 1\r\n";
        }

        // A null bitmap restores the previous desktop.ini and directory flags.
        public static void Change(string dir, Bitmap bmp)
        {
            Check(dir);
            string ini = Path.Combine(dir, "desktop.ini"), state = Path.Combine(dir, ".nema-state");
            if (File.Exists(state))
            {
                Check(state);
                string data = File.ReadAllText(state);
                if (!Regex.IsMatch(data, @"\A[0-9a-f]{32}\|[01]\|[01]\z")) throw new IOException(Preferences.T("وضعیت نامعتبر",
                "Invalid state"));
                string[] parts = data.Split('|');
                string old = parts[0];
                string stem = Path.Combine(dir, ".nema-" + old);
                Check(ini);
                if (File.ReadAllText(ini) != Config(old)) throw new IOException(Preferences.T("تنظیمات پوشه تغییر کرده است",
                "Folder settings have changed"));
                if (parts[2] == "1") Check(stem + ".bak");
                File.SetAttributes(ini, FileAttributes.Normal);
                if (parts[2] == "1")
                {
                    File.Move(ini, stem + ".tmp");
                    try
                    {
                        File.Move(stem + ".bak", ini);
                    }
                    catch
                    {
                        File.Move(stem + ".tmp", ini);
                        throw;
                    }
                    File.Delete(stem + ".tmp");
                }
                else File.Delete(ini);
                if (parts[1] == "0") File.SetAttributes(dir, File.GetAttributes(dir) & ~FileAttributes.ReadOnly);
                File.Delete(state);
                Notify(dir);
                File.Delete(stem + ".ico");
                File.Delete(stem + ".png");
                if (bmp == null) return;
            }
            if (bmp == null) throw new IOException(Preferences.T("آیکون ساخته‌شده پیدا نشد", "No Nema icon found"));
            string id = Guid.NewGuid().ToString("N"), p = Path.Combine(dir, ".nema-" + id);
            FileAttributes original = File.GetAttributes(dir);
            bool had = File.Exists(ini), moved = false, created = false, saved = false;
            if (had) Check(ini);
            try
            {
                Write(p + ".ico", PosterRenderer.IconBytes(bmp));
                using (MemoryStream ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    Write(p + ".png", ms.ToArray());
                    File.SetAttributes(p + ".png", FileAttributes.Normal);
                }
                Write(state, Encoding.ASCII.GetBytes(id + ((original & FileAttributes.ReadOnly) != 0 ? "|1" : "|0") + (had ? "|1" : "|0")));
                saved = true;
                if (had)
                {
                    File.Move(ini, p + ".bak");
                    moved = true;
                }
                using (var f = new FileStream(ini, FileMode.CreateNew, FileAccess.Write))
                {
                    created = true;
                    using (var sw = new StreamWriter(f, Encoding.Unicode)) sw.Write(Config(id));
                }
                File.SetAttributes(ini, FileAttributes.System | FileAttributes.Hidden);
                File.SetAttributes(dir, original | FileAttributes.ReadOnly);
                Notify(dir);
            }
            catch
            {
                if (created) File.Delete(ini);
                if (moved) File.Move(p + ".bak", ini);
                if (saved) File.Delete(state);
                File.Delete(p + ".ico");
                File.Delete(p + ".png");
                throw;
            }
        }
    }
}
