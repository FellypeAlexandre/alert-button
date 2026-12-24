using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace BotaoAlerta
{
    /// <summary>
    /// Autentica (HMAC-SHA256) e criptografa (AES-256-CBC) os alertas usando a frequência do canal.
    /// </summary>
    internal sealed class SegurancaRede
    {
        public const string VersaoProtocolo = "BotaoAlerta/2";
        private const int JanelaSegundos = 30;
        private const string CanalPadrao = "BotaoAlerta-Canal-Padrao-2026";

        private static readonly byte[] EntropiaDpapi = Encoding.UTF8.GetBytes("BotaoAlerta.Canal.v1");

        private static readonly string PastaLocal = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BotaoAlerta");

        private static readonly string ArquivoCanalProtegido = Path.Combine(PastaLocal, "canal.dat");

        private readonly byte[] _chaveAes;
        private readonly byte[] _chaveHmac;

        public SegurancaRede()
        {
            string segredo = ObterSegredoCanal();
            using (SHA256 sha = SHA256.Create())
            {
                _chaveAes = sha.ComputeHash(Encoding.UTF8.GetBytes("AES:" + segredo));
                _chaveHmac = sha.ComputeHash(Encoding.UTF8.GetBytes("HMAC:" + segredo));
            }
        }

        public byte[] Empacotar(string id, string usuario, string computador)
        {
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            string conteudo = string.Join("\n", id, timestamp.ToString(), usuario, computador);
            byte[] dadosCifrados = Cifrar(Encoding.UTF8.GetBytes(conteudo));
            string payloadBase64 = Convert.ToBase64String(dadosCifrados);

            string corpoAutenticado = VersaoProtocolo + "|" + payloadBase64;
            string assinaturaBase64 = Convert.ToBase64String(CalcularHmac(corpoAutenticado));

            return Encoding.UTF8.GetBytes(corpoAutenticado + "|" + assinaturaBase64);
        }

        public bool TentarDesempacotar(
            byte[] pacote,
            out string id,
            out string usuario,
            out string computador)
        {
            id = string.Empty;
            usuario = string.Empty;
            computador = string.Empty;

            string texto = Encoding.UTF8.GetString(pacote);
            string[] partes = texto.Split('|');
            if (partes.Length != 3 || partes[0] != VersaoProtocolo) return false;

            try
            {
                byte[] assinaturaRecebida = Convert.FromBase64String(partes[2]);
                byte[] assinaturaEsperada = CalcularHmac(partes[0] + "|" + partes[1]);
                if (!CompararTempoConstante(assinaturaRecebida, assinaturaEsperada)) return false;

                byte[] dadosCifrados = Convert.FromBase64String(partes[1]);
                byte[] dadosPlanos = Decifrar(dadosCifrados);
                if (dadosPlanos is null) return false;

                string[] campos = Encoding.UTF8.GetString(dadosPlanos).Split('\n');
                if (campos.Length != 4 || !long.TryParse(campos[1], out long timestamp)) return false;

                long diferenca = Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - timestamp);
                if (diferenca > JanelaSegundos) return false;

                id = campos[0];
                usuario = campos[2];
                computador = campos[3];
                return !string.IsNullOrEmpty(id);
            }
            catch (Exception ex) when (ex is FormatException || ex is CryptographicException)
            {
                return false;
            }
        }

        private byte[] Cifrar(byte[] dadosPlanos)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = _chaveAes;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.GenerateIV();

                using (MemoryStream saida = new MemoryStream())
                {
                    saida.Write(aes.IV, 0, aes.IV.Length);
                    using (ICryptoTransform transform = aes.CreateEncryptor())
                    using (CryptoStream crypto = new CryptoStream(saida, transform, CryptoStreamMode.Write))
                    {
                        crypto.Write(dadosPlanos, 0, dadosPlanos.Length);
                        crypto.FlushFinalBlock();
                    }
                    return saida.ToArray();
                }
            }
        }

        private byte[] Decifrar(byte[] dadosCifrados)
        {
            if (dadosCifrados.Length < 32) return null;

            byte[] iv = new byte[16];
            Buffer.BlockCopy(dadosCifrados, 0, iv, 0, 16);

            using (Aes aes = Aes.Create())
            {
                aes.Key = _chaveAes;
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                using (MemoryStream saida = new MemoryStream())
                using (ICryptoTransform transform = aes.CreateDecryptor())
                using (CryptoStream crypto = new CryptoStream(saida, transform, CryptoStreamMode.Write))
                {
                    crypto.Write(dadosCifrados, 16, dadosCifrados.Length - 16);
                    crypto.FlushFinalBlock();
                    return saida.ToArray();
                }
            }
        }

        private byte[] CalcularHmac(string mensagem)
        {
            using (HMACSHA256 hmac = new HMACSHA256(_chaveHmac))
                return hmac.ComputeHash(Encoding.UTF8.GetBytes(mensagem));
        }

        private static bool CompararTempoConstante(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;

            int diferenca = 0;
            for (int i = 0; i < a.Length; i++)
                diferenca |= a[i] ^ b[i];

            return diferenca == 0;
        }

        private static string ObterSegredoCanal()
        {
            string arquivoExterno = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "canal.key");
            string canalArquivo = LerArquivoCanal(arquivoExterno);
            if (!string.IsNullOrEmpty(canalArquivo))
            {
                SalvarCanalProtegido(canalArquivo);
                return canalArquivo;
            }

            string canalProtegido = LerCanalProtegido();
            if (!string.IsNullOrEmpty(canalProtegido)) return canalProtegido;

            return LerCanalEmbutido();
        }

        private static string LerArquivoCanal(string caminho)
        {
            try
            {
                if (!File.Exists(caminho)) return null;
                return File.ReadAllText(caminho, Encoding.UTF8).Trim();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return null;
            }
        }

        private static void SalvarCanalProtegido(string segredo)
        {
            try
            {
                Directory.CreateDirectory(PastaLocal);
                byte[] plano = Encoding.UTF8.GetBytes(segredo);
                byte[] protegido = ProtectedData.Protect(plano, EntropiaDpapi, DataProtectionScope.CurrentUser);
                File.WriteAllBytes(ArquivoCanalProtegido, protegido);
            }
            catch (Exception ex) when (
                ex is IOException || ex is UnauthorizedAccessException || ex is CryptographicException)
            {
                // Mantém em memória durante esta execução.
            }
        }

        private static string LerCanalProtegido()
        {
            try
            {
                if (!File.Exists(ArquivoCanalProtegido)) return null;

                byte[] protegido = File.ReadAllBytes(ArquivoCanalProtegido);
                byte[] plano = ProtectedData.Unprotect(protegido, EntropiaDpapi, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(plano).Trim();
            }
            catch (Exception ex) when (
                ex is IOException || ex is UnauthorizedAccessException || ex is CryptographicException)
            {
                return null;
            }
        }

        private static string LerCanalEmbutido()
        {
            AssemblyMetadataAttribute atributo = typeof(SegurancaRede).Assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(a => a.Key == "CanalSegredo");

            return string.IsNullOrWhiteSpace(atributo?.Value) ? CanalPadrao : atributo.Value.Trim();
        }
    }
}
