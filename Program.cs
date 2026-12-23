using System;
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

            // Só uma janela por usuário: duas abertas duplicariam o som e o log.
            using (new Mutex(true, "BotaoAlerta.InstanciaUnica", out var primeira))
            {
                if (!primeira)
                {
                    MessageBox.Show("O Botão de Alerta já está aberto.", "Botão de Alerta",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Application.Run(new FormPrincipal());
            }
        }
    }
}
