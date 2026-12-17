using System;
using System.Windows.Forms;

namespace ZDES.Banka.Musteri
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new AtmGirisForm());
        }
    }
}
