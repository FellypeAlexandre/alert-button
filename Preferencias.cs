using System;
using System.IO;

namespace BotaoAlerta
{
    /// <summary>
    /// Guarda o volume escolhido para a próxima vez que o aplicativo abrir.
    /// </summary>
    internal static class Preferencias
    {
        private static readonly string Arquivo = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BotaoAlerta", "volume.txt");

        public static int LerVolume()
        {
            try
            {
                if (File.Exists(Arquivo) && int.TryParse(File.ReadAllText(Arquivo), out var volume))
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
                Directory.CreateDirectory(Path.GetDirectoryName(Arquivo));
                File.WriteAllText(Arquivo, volume.ToString());
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // O volume continua valendo até o aplicativo ser fechado.
            }
        }
    }
}
