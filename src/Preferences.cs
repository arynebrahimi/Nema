using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace NemaApp
{
    class Preferences
    {
        static string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Nema");
        static string Token = Path.Combine(Home, "token.bin"), Lang = Path.Combine(Home, "language.txt");
        public static bool English;
        public static string T(string fa, string en)
        {
            return English ? en : fa;
        }

        public static void Language(bool en)
        {
            Directory.CreateDirectory(Home);
            File.WriteAllText(Lang, en ? "en" : "fa");
            English = en;
        }

        public static void Load()
        {
            English = File.Exists(Lang) && File.ReadAllText(Lang) == "en";
        }

        public static byte[] Protect(string s)
        {
            return ProtectedData.Protect(Encoding.UTF8.GetBytes(s), null, DataProtectionScope.CurrentUser);
        }

        public static string Decode(byte[] b)
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(b, null, DataProtectionScope.CurrentUser));
        }

        public static string Read()
        {
            return File.Exists(Token) ? Decode(File.ReadAllBytes(Token)) : "";
        }

        public static void Save(string value)
        {
            Directory.CreateDirectory(Home);
            if (value == "")
            {
                File.Delete(Token);
                return;
            }
            string tmp = Path.Combine(Home, Guid.NewGuid().ToString("N"));
            try
            {
                File.WriteAllBytes(tmp, Protect(value));
                if (File.Exists(Token)) File.Replace(tmp, Token, null);
                else File.Move(tmp, Token);
            }
            finally
            {
                File.Delete(tmp);
            }
        }
    }
}
