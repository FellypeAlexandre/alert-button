using System;
using System.IO;
using System.Media;
using System.Text;

namespace BotaoAlerta
{
    /// <summary>
    /// Sirene de dois tons gerada em memória, sem depender de arquivo de áudio.
    /// </summary>
    internal sealed class SomAlerta : IDisposable
    {
        private const int TaxaAmostragem = 44100;
        private const double DuracaoTom = 0.25;
        private const int Repeticoes = 5;
        private static readonly double[] Tons = { 960, 720 }; // Hz

        private readonly SoundPlayer _player;

        public SomAlerta()
        {
            _player = new SoundPlayer(GerarWav());
            _player.Load();
        }

        /// <summary>Toca sem travar a tela. Se já estiver tocando, recomeça.</summary>
        public void Tocar() => _player.Play();

        public void Dispose() => _player.Dispose();

        internal static MemoryStream GerarWav()
        {
            var amostrasPorTom = (int)(TaxaAmostragem * DuracaoTom);
            var bytesDados = amostrasPorTom * Tons.Length * Repeticoes * sizeof(short);

            var stream = new MemoryStream();
            var w = new BinaryWriter(stream);

            // Cabeçalho WAV: PCM, mono, 16 bits.
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + bytesDados);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(TaxaAmostragem);
            w.Write(TaxaAmostragem * sizeof(short));
            w.Write((short)sizeof(short));
            w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(bytesDados);

            const int rampa = TaxaAmostragem / 200; // 5 ms, evita estalos entre os tons
            for (var r = 0; r < Repeticoes; r++)
            {
                foreach (var tom in Tons)
                {
                    for (var i = 0; i < amostrasPorTom; i++)
                    {
                        var fase = 2 * Math.PI * tom * i / TaxaAmostragem;
                        // O terceiro harmônico deixa o som mais áspero e fácil de notar.
                        var onda = 0.75 * Math.Sin(fase) + 0.25 * Math.Sin(3 * fase);
                        // Pico da onda é 0,71; com o ganho de 1,3 fica alto sem distorcer.
                        var volume = Math.Min(1.0, Math.Min(i, amostrasPorTom - 1 - i) / (double)rampa);
                        w.Write((short)(onda * volume * 1.3 * short.MaxValue));
                    }
                }
            }

            w.Flush();
            stream.Position = 0;
            return stream;
        }
    }
}
