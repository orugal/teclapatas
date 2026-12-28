using System;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Teclapatas")]
[assembly: AssemblyProduct("Teclapatas")]
[assembly: AssemblyDescription("Mascota de escritorio que teclea contigo")]
[assembly: AssemblyCompany("Farez Prieto")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace Teclapatas
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool first;
            using (new Mutex(true, "Teclapatas.SingleInstance", out first))
            {
                if (!first) return;
                Native.EnableDpiAwareness();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new PetWindow());
            }
        }
    }
}
