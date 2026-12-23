using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace BotaoAlerta
{
    internal static class Icones
    {
        /// <summary>Círculo vermelho com "!", usado na janela e na bandeja do Windows.</summary>
        public static Icon Criar()
        {
            using (var imagem = new Bitmap(32, 32))
            {
                using (var g = Graphics.FromImage(imagem))
                using (var fundo = new SolidBrush(Color.FromArgb(200, 30, 30)))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.FillEllipse(fundo, 0, 0, 31, 31);
                    g.FillRectangle(Brushes.White, 13, 6, 6, 13);
                    g.FillEllipse(Brushes.White, 13, 21, 6, 6);
                }

                var handle = imagem.GetHicon();
                try
                {
                    using (var temporario = Icon.FromHandle(handle))
                        return (Icon)temporario.Clone();
                }
                finally
                {
                    DestroyIcon(handle);
                }
            }
        }

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);
    }
}
