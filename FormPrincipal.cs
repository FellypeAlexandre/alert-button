using System;
using System.Drawing;
using System.IO;
using System.Net.Sockets;
using System.Windows.Forms;

namespace BotaoAlerta
{
    internal sealed class FormPrincipal : Form
    {
        private static readonly Color Vermelho = Color.FromArgb(200, 30, 30);

        private readonly RegistroLog _log = new RegistroLog();
        private readonly SomAlerta _som = new SomAlerta();
        private readonly RedeAlerta _rede = new RedeAlerta();
        private readonly Label _status;

        public FormPrincipal()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Botão de Alerta";
            ClientSize = new Size(380, 346);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);

            var botaoAlerta = new Button
            {
                Text = "ALERTA",
                Location = new Point(20, 20),
                Size = new Size(340, 220),
                Font = new Font("Segoe UI", 34F, FontStyle.Bold),
                BackColor = Vermelho,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            botaoAlerta.FlatAppearance.BorderSize = 0;
            botaoAlerta.FlatAppearance.MouseOverBackColor = Color.FromArgb(220, 45, 45);
            botaoAlerta.FlatAppearance.MouseDownBackColor = Color.FromArgb(150, 15, 15);
            botaoAlerta.Click += AoClicarAlerta;

            _status = new Label
            {
                Text = "Pronto.",
                Location = new Point(20, 250),
                Size = new Size(340, 42),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(70, 70, 70)
            };

            var baixarLog = new Button
            {
                Text = "Baixar log",
                Location = new Point(125, 298),
                Size = new Size(130, 32),
                UseVisualStyleBackColor = true
            };
            baixarLog.Click += AoBaixarLog;

            Controls.Add(botaoAlerta);
            Controls.Add(_status);
            Controls.Add(baixarLog);
            ResumeLayout(false);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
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

        private async void AoClicarAlerta(object sender, EventArgs e)
        {
            var usuario = Environment.UserName;
            var computador = Environment.MachineName;

            _som.Tocar();
            var gravou = Registrar("Enviado", usuario, computador);
            if (gravou) MostrarStatus($"Alerta enviado às {DateTime.Now:HH:mm:ss}");

            var enviado = await _rede.EnviarAsync(usuario, computador);
            if (!enviado && gravou && !IsDisposed)
                MostrarErro("Sem rede: o alerta tocou só neste PC.");
        }

        private void AoReceberAlerta(string usuario, string computador)
        {
            try
            {
                BeginInvoke(new Action(() =>
                {
                    _som.Tocar();
                    if (Registrar("Recebido", usuario, computador))
                        MostrarStatus($"Alerta de {usuario} ({computador}) às {DateTime.Now:HH:mm:ss}");
                }));
            }
            catch (InvalidOperationException)
            {
                // A janela fechou enquanto o alerta chegava.
            }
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
            _status.ForeColor = Color.FromArgb(70, 70, 70);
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
                _rede.Dispose();
                _som.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
