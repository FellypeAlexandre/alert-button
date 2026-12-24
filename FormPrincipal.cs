using System;
using System.Drawing;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Windows.Forms;

namespace BotaoAlerta
{
    internal sealed class FormPrincipal : Form
    {
        private static readonly Color Vermelho = Color.FromArgb(200, 30, 30);
        private static readonly Color Fundo = Color.FromArgb(245, 246, 248);
        private static readonly Color Texto = Color.FromArgb(35, 38, 45);
        private static readonly Color TextoSuave = Color.FromArgb(105, 110, 120);

        private readonly RegistroLog _log = new RegistroLog();
        private readonly SomAlerta _som = new SomAlerta { Volume = Preferencias.LerVolume() };
        private readonly RedeAlerta _rede = new RedeAlerta();
        private readonly EventWaitHandle _pedidoParaAbrir;
        private RegisteredWaitHandle _esperaParaAbrir;

        private readonly Label _status;
        private readonly Label _valorVolume;
        private readonly TrackBar _volume;
        private readonly NotifyIcon _bandeja;
        private FormSobreposto _sobreposto;

        private bool _sair;
        private bool _avisouBandeja;
        private int _volumeTestado;

        public FormPrincipal(EventWaitHandle pedidoParaAbrir)
        {
            _pedidoParaAbrir = pedidoParaAbrir;

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Botão de Alerta";
            ClientSize = new Size(340, 456);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Fundo;
            ForeColor = Texto;
            Font = new Font("Segoe UI", 10F);
            Icon = Icones.Criar();

            var titulo = new Label
            {
                Text = "Botão de Alerta",
                Font = new Font("Segoe UI Semibold", 15F),
                Location = new Point(20, 16),
                Size = new Size(300, 30),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var subtitulo = new Label
            {
                Text = "Toca a sirene em todos os PCs da rede",
                Font = new Font("Segoe UI", 9F),
                ForeColor = TextoSuave,
                Location = new Point(20, 46),
                Size = new Size(300, 20),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var botaoAlerta = new BotaoRedondo
            {
                Text = "ALERTA",
                Location = new Point(77, 78),
                Size = new Size(186, 186),
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                BackColor = Vermelho,
                ForeColor = Color.White
            };
            botaoAlerta.Click += AoClicarAlerta;

            _status = new Label
            {
                Text = "Pronto.",
                Location = new Point(20, 272),
                Size = new Size(300, 42),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = TextoSuave
            };

            var cartaoVolume = new Panel
            {
                Location = new Point(20, 322),
                Size = new Size(300, 76),
                BackColor = Color.White
            };

            var rotuloVolume = new Label
            {
                Text = "Volume",
                Location = new Point(12, 8),
                Size = new Size(150, 20)
            };

            _valorVolume = new Label
            {
                Location = new Point(188, 8),
                Size = new Size(100, 20),
                TextAlign = ContentAlignment.TopRight,
                ForeColor = TextoSuave
            };

            _volume = new TrackBar
            {
                Minimum = 0,
                Maximum = 100,
                SmallChange = 5,
                LargeChange = 10,
                TickStyle = TickStyle.None,
                AutoSize = false,
                Location = new Point(4, 34),
                Size = new Size(292, 34),
                BackColor = Color.White,
                Value = _som.Volume,
                AccessibleName = "Volume"
            };
            _volumeTestado = _som.Volume;
            MostrarVolume();
            _volume.ValueChanged += AoMudarVolume;
            _volume.MouseUp += (s, e) => TestarVolume();
            _volume.KeyUp += (s, e) => TestarVolume();

            cartaoVolume.Controls.Add(rotuloVolume);
            cartaoVolume.Controls.Add(_valorVolume);
            cartaoVolume.Controls.Add(_volume);

            var baixarLog = new Button
            {
                Text = "Baixar log",
                Location = new Point(20, 410),
                Size = new Size(144, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                Cursor = Cursors.Hand
            };
            baixarLog.FlatAppearance.BorderColor = Color.FromArgb(210, 213, 219);
            baixarLog.FlatAppearance.MouseOverBackColor = Color.FromArgb(236, 238, 242);
            baixarLog.Click += AoBaixarLog;

            var modoFlutuante = new Button
            {
                Text = "Modo flutuante",
                Location = new Point(176, 410),
                Size = new Size(144, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                Cursor = Cursors.Hand
            };
            modoFlutuante.FlatAppearance.BorderColor = Color.FromArgb(210, 213, 219);
            modoFlutuante.FlatAppearance.MouseOverBackColor = Color.FromArgb(236, 238, 242);
            modoFlutuante.Click += (s, e) => EntrarModoSobreposto();

            Controls.Add(titulo);
            Controls.Add(subtitulo);
            Controls.Add(botaoAlerta);
            Controls.Add(_status);
            Controls.Add(cartaoVolume);
            Controls.Add(baixarLog);
            Controls.Add(modoFlutuante);
            ResumeLayout(false);

            var menu = new ContextMenuStrip();
            var tocar = menu.Items.Add("Tocar alerta", null, AoClicarAlerta);
            tocar.Font = new Font(tocar.Font, FontStyle.Bold); // negrito: é a ação do clique no ícone
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Abrir", null, (s, e) => Abrir());
            menu.Items.Add("Modo flutuante", null, (s, e) => EntrarModoSobreposto());
            menu.Items.Add("Sair", null, (s, e) => Sair());

            _bandeja = new NotifyIcon
            {
                Icon = Icon,
                Text = "Botão de Alerta: clique para tocar",
                ContextMenuStrip = menu,
                Visible = true
            };
            // Clique esquerdo toca na hora, sem abrir a janela. Clique duplo conta como um só.
            _bandeja.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) AoClicarAlerta(s, e); };
            _bandeja.BalloonTipClicked += (s, e) => Abrir();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            // Abrir o .exe de novo traz esta janela de volta.
            _esperaParaAbrir = ThreadPool.RegisterWaitForSingleObject(_pedidoParaAbrir,
                (estado, expirou) => NaTela(Abrir), null, Timeout.Infinite, executeOnlyOnce: false);

            _rede.AlertaRecebido += AoReceberAlerta;
            try
            {
                _rede.Iniciar();
            }
            catch (SocketException)
            {
                MostrarErro($"Porta {RedeAlerta.Porta} indisponível: este PC não receberá alertas.");
            }
        }

        // Fechar ou minimizar só esconde: o aplicativo continua recebendo alertas.
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_sair && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Esconder();
            }
            base.OnFormClosing(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized && _bandeja != null) Esconder();
        }

        private void Esconder()
        {
            Hide();
            if (_avisouBandeja) return;

            _avisouBandeja = true;
            _bandeja.ShowBalloonTip(5000, "Botão de Alerta",
                "Continua ativo em segundo plano. Clique no ícone perto do relógio para TOCAR o alerta; botão direito para abrir.",
                ToolTipIcon.Info);
        }

        private void Abrir()
        {
            _sobreposto?.Hide();
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void EntrarModoSobreposto()
        {
            if (_sobreposto is null || _sobreposto.IsDisposed)
            {
                _sobreposto = new FormSobreposto(
                    () => AoClicarAlerta(this, EventArgs.Empty),
                    Abrir,
                    Sair);
            }

            Hide();
            _sobreposto.Show();
        }

        private void Sair()
        {
            _sair = true;
            Close();
        }

        /// <summary>Executa na thread da tela uma ação vinda de outra thread.</summary>
        private void NaTela(Action acao)
        {
            try
            {
                BeginInvoke(acao);
            }
            catch (InvalidOperationException)
            {
                // A janela fechou enquanto o aviso chegava.
            }
        }

        private async void AoClicarAlerta(object sender, EventArgs e)
        {
            var usuario = Environment.UserName;
            var computador = Environment.MachineName;

            _som.Tocar();
            var gravou = Registrar("Enviado", usuario, computador);
            if (gravou) MostrarStatus($"Alerta enviado às {DateTime.Now:HH:mm:ss}");

            var enviado = await _rede.EnviarAsync(usuario, computador);
            if (enviado || IsDisposed) return;

            const string semRede = "Sem rede: o alerta tocou só neste PC.";
            if (gravou) MostrarErro(semRede);
            // Tocou pela bandeja: com a janela escondida, o erro só aparece em notificação.
            if (!Visible) _bandeja.ShowBalloonTip(10000, Text, semRede, ToolTipIcon.Error);
        }

        private void AoReceberAlerta(string usuario, string computador)
        {
            NaTela(() =>
            {
                _som.Tocar();
                // Notificação do Windows: aparece mesmo com a janela escondida.
                _bandeja.ShowBalloonTip(10000, "ALERTA", $"{usuario} ({computador})", ToolTipIcon.Warning);
                if (Registrar("Recebido", usuario, computador))
                    MostrarStatus($"Alerta de {usuario} ({computador}) às {DateTime.Now:HH:mm:ss}");
            });
        }

        private void AoMudarVolume(object sender, EventArgs e)
        {
            _som.Volume = _volume.Value;
            Preferencias.SalvarVolume(_volume.Value);
            MostrarVolume();
        }

        private void MostrarVolume()
        {
            _valorVolume.Text = _volume.Value == 0 ? "Mudo" : _volume.Value + "%";
        }

        private void TestarVolume()
        {
            if (_volume.Value == _volumeTestado) return;

            _volumeTestado = _volume.Value;
            _som.Testar();
        }

        private void AoBaixarLog(object sender, EventArgs e)
        {
            using (var dialogo = new SaveFileDialog
            {
                Title = "Salvar log de alertas",
                Filter = "Planilha CSV (*.csv)|*.csv",
                FileName = $"log-alertas-{DateTime.Now:yyyy-MM-dd}.csv"
            })
            {
                if (dialogo.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    _log.ExportarPara(dialogo.FileName);
                    MostrarStatus("Log salvo.");
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    MessageBox.Show(this, "Não foi possível salvar o log:\n" + ex.Message, Text,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private bool Registrar(string tipo, string usuario, string computador)
        {
            try
            {
                _log.Registrar(tipo, usuario, computador);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MostrarErro("O alerta tocou, mas não foi gravado no log: " + ex.Message);
                return false;
            }
        }

        private void MostrarStatus(string texto)
        {
            _status.ForeColor = TextoSuave;
            _status.Text = texto;
        }

        private void MostrarErro(string texto)
        {
            _status.ForeColor = Vermelho;
            _status.Text = texto;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _sobreposto?.Dispose();
                _esperaParaAbrir?.Unregister(null);
                _bandeja.Visible = false; // senão o ícone fica "fantasma" na bandeja
                _bandeja.ContextMenuStrip.Dispose();
                _bandeja.Dispose();
                _rede.Dispose();
                _som.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
