using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace BotaoAlerta
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Só uma instância por usuário: duas abertas duplicariam o som e o log.
            using (var abrir = new EventWaitHandle(false, EventResetMode.AutoReset, "BotaoAlerta.Abrir"))
            using (new Mutex(true, "BotaoAlerta.InstanciaUnica", out var primeira))
            {
                if (!primeira)
                {
                    // Já está rodando (talvez escondido na bandeja): pede para mostrar a janela.
                    AllowSetForegroundWindow(-1);
                    abrir.Set();
                    return;
                }

                Application.Run(new FormPrincipal(abrir));
            }
        }

        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(int idProcesso);
    }
}
