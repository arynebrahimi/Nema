using System;
using System.Net;
using System.Windows.Forms;

namespace NemaApp
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--test")
            {
                try
                {
                    SmokeTests.Run();
                    Console.WriteLine("All offline checks passed.");
                }
                catch (Exception e)
                {
                    Console.Error.WriteLine(e);
                    Environment.ExitCode = 1;
                }
                return;
            }
            ServicePointManager.SecurityProtocol = (SecurityProtocolType) 3072;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                Preferences.Load();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
            Application.Run(new MainForm());
        }
    }
}
