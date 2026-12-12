using System;
using System.Globalization;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("AutoTalk LoL")]
[assembly: AssemblyDescription("Voice-activated push-to-talk")]
[assembly: AssemblyProduct("AutoTalk LoL")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace AutoTalkLoL
{
    internal static class Program
    {
        public const string AppName = "AutoTalk LoL";

        internal static string Text(string english, string portuguese)
        {
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt" ? portuguese : english;
        }

        [STAThread]
        private static void Main()
        {
            bool firstInstance;
            // O executável anterior usa o mesmo mutex para evitar duas instâncias enviando a tecla.
            using (Mutex instance = new Mutex(true, @"Local\VozSemTecla.Main", out firstInstance))
            {
                if (!firstInstance)
                {
                    MessageBox.Show(Text("A version of the app is already running. Look for its icon in the system tray.",
                        "Já existe uma versão do aplicativo aberta. Procure o ícone na bandeja do Windows."),
                        AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                using (MainWindow window = new MainWindow()) Application.Run(window);
            }
        }
    }
}
