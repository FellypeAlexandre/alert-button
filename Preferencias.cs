using System;
using System.Drawing;
using System.IO;

namespace BotaoAlerta
{
    /// <summary>
    /// Guarda o volume e a geometria do modo sobreposto para a próxima execução.
    /// </summary>
    internal static class Preferencias
    {
        private static readonly string Pasta = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BotaoAlerta");

        private static readonly string ArquivoVolume = Path.Combine(Pasta, "volume.txt");
        private static readonly string ArquivoSobreposto = Path.Combine(Pasta, "sobreposto.txt");

        public static int LerVolume()
        {
            try
            {
                if (File.Exists(ArquivoVolume) && int.TryParse(File.ReadAllText(ArquivoVolume), out int volume))
                    return Math.Max(0, Math.Min(100, volume));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Sem acesso ao arquivo: usa o volume padrão.
            }

            return 100;
        }

        public static void SalvarVolume(int volume)
        {
            try
            {
                Directory.CreateDirectory(Pasta);
                File.WriteAllText(ArquivoVolume, volume.ToString());
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // O volume continua valendo até o aplicativo ser fechado.
            }
        }

        public static (Point? Posicao, int Tamanho) LerSobreposto(int tamanhoPadrao, int minimo, int maximo)
        {
            try
            {
                if (!File.Exists(ArquivoSobreposto)) return (null, tamanhoPadrao);

                string[] partes = File.ReadAllText(ArquivoSobreposto).Split(';');
                if (partes.Length == 3
                    && int.TryParse(partes[0], out int x)
                    && int.TryParse(partes[1], out int y)
                    && int.TryParse(partes[2], out int tamanho))
                {
                    int tamanhoAjustado = Math.Max(minimo, Math.Min(maximo, tamanho));
                    return (new Point(x, y), tamanhoAjustado);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Sem acesso ao arquivo: usa posição e tamanho padrão.
            }

            return (null, tamanhoPadrao);
        }

        public static void SalvarSobreposto(Point posicao, int tamanho)
        {
            try
            {
                Directory.CreateDirectory(Pasta);
                File.WriteAllText(ArquivoSobreposto, $"{posicao.X};{posicao.Y};{tamanho}");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Mantém apenas em memória durante a sessão atual.
            }
        }
    }
}
