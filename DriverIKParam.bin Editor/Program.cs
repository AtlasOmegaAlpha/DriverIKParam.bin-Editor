using System;
using System.Windows.Forms;

namespace DriverIKParam.bin_Editor
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (args.Length >= 1)
            {
                Form1 b = new Form1();
                b.OpenFile(args[0]);
                Application.Run(b);
            }
            else
                Application.Run(new Form1());
        }
    }
}
