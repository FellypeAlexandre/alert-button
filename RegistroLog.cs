using System;
using System.IO;
using System.Text;

namespace BotaoAlerta
{
    /// <summary>
    /// Grava os alertas em um CSV (separado por ";", abre direto no Excel em português).
    /// </summary>
    internal sealed class RegistroLog
    {
        private const string Cabecalho = "DataHora;Tipo;Usuario;Computador";

        // Com BOM, para o Excel reconhecer os acentos.
        private static readonly Encoding Codificacao = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);

        private readonly object _trava = new object();

        public string Caminho { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BotaoAlerta", "log.csv");

        public void Registrar(string tipo, string usuario, string computador)
        {
            var linha = string.Join(";",
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                Campo(tipo), Campo(usuario), Campo(computador));

            lock (_trava)
            {
                CriarSeNaoExistir();
                File.AppendAllText(Caminho, linha + Environment.NewLine, Codificacao);
            }
        }

        public void ExportarPara(string destino)
        {
            lock (_trava)
            {
                CriarSeNaoExistir();
                File.Copy(Caminho, destino, overwrite: true);
            }
        }

        private void CriarSeNaoExistir()
        {
            if (File.Exists(Caminho)) return;

            Directory.CreateDirectory(Path.GetDirectoryName(Caminho));
            File.WriteAllText(Caminho, Cabecalho + Environment.NewLine, Codificacao);
        }

        private static string Campo(string valor)
        {
            // Os nomes vêm da rede: evita que o Excel interprete algum como fórmula.
            if (valor.Length > 0 && "=+-@".IndexOf(valor[0]) >= 0)
                valor = "'" + valor;

            return valor.IndexOfAny(new[] { ';', '"', '\r', '\n' }) >= 0
                ? "\"" + valor.Replace("\"", "\"\"") + "\""
                : valor;
        }
    }
}
