using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AMS2VozExpulsar
{
    /// Separa cada fala do som do microfone (pedaços de ~100 ms), pelo volume.
    sealed class Separador
    {
        const int Taxa = 16000;
        readonly List<short> fala = new List<short>();
        readonly Queue<short[]> antes = new Queue<short[]>();
        double ruido = -1;
        int calibrando = 5, silencio;
        bool falando;
        public Action<short[]> Pronta = s => { };
        public Action<string> Problema = s => { };

        public void Alimentar(byte[] b, int n)
        {
            var s = new short[n / 2];
            Buffer.BlockCopy(b, 0, s, 0, s.Length * 2);
            double media = s.Length == 0 ? 0 : s.Average(x => Math.Abs((int)x));
            if (calibrando > 0) { ruido = ruido < 0 ? media : Math.Min(ruido, media); calibrando--; Guardar(s); return; }
            double lim = Math.Max(ruido * 4, 250);
            if (!falando)
            {
                if (media > lim)
                {
                    falando = true; silencio = 0; fala.Clear();
                    foreach (var a in antes) fala.AddRange(a);
                    fala.AddRange(s);
                }
                else { ruido = media < ruido ? media : Math.Min(ruido * 1.01 + 1, media); Guardar(s); }
                return;
            }
            fala.AddRange(s);
            silencio = media > lim ? 0 : silencio + s.Length;
            if (fala.Count > Taxa * 4) { falando = false; antes.Clear(); Problema("Fala longa demais. Diga só o nome."); return; }
            if (silencio < Taxa * 6 / 10) return; // 0,6 s de silêncio fecha a fala
            falando = false; antes.Clear();
            var r = fala.ToArray();
            var voz = Acustica.CortarSilencio(r);
            if (voz == null || voz.Length < Taxa / 4) { Problema("Curto demais ou baixo demais. Fale de novo."); return; }
            Pronta(r);
        }

        void Guardar(short[] s)
        {
            antes.Enqueue(s);
            while (antes.Count > 3) antes.Dequeue();
        }
    }

    /// Janela "Gravar <nick>": 3 vezes o nome falado.
    sealed class Gravacao : Form
    {
        static readonly Color Fundo = Color.FromArgb(24, 26, 30), Texto = Color.FromArgb(225, 228, 232), Suave = Color.FromArgb(150, 156, 165),
            Verde = Color.FromArgb(110, 210, 140), Azul = Color.FromArgb(120, 170, 240), Borda = Color.FromArgb(70, 75, 85), Erro = Color.FromArgb(240, 110, 110);

        readonly Aplicativo app;
        readonly string nick;
        readonly List<short[]> falas = new List<short[]>();
        readonly Label[] etapas = new Label[Vozes.Vezes];
        readonly Label lSituacao = new Label { AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
        readonly ProgressBar nivel = new ProgressBar { Maximum = 100, Height = 10, Width = 340, Margin = new Padding(0, 10, 0, 0) };
        readonly Button bCancelar = new Button { Text = "Cancelar", AutoSize = true };
        readonly Timer t = new Timer { Interval = 100 };
        bool terminou;

        public Gravacao(Aplicativo a, string nickDoJogo)
        {
            app = a; nick = nickDoJogo;
            Text = "Gravar voz";
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Fundo; ForeColor = Texto; Font = new Font("Segoe UI", 9.5f);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink; Padding = new Padding(18);

            var raiz = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
            raiz.Controls.Add(new Label { Text = "Gravar \"" + nick + "\"", AutoSize = true, Font = new Font("Segoe UI", 12f, FontStyle.Bold) });
            raiz.Controls.Add(new Label { Text = "Fale só o nome, do jeito que vai falar na corrida. São " + Vozes.Vezes + " vezes.", AutoSize = true, ForeColor = Suave, Margin = new Padding(0, 4, 0, 12) });

            var linha = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            for (int i = 0; i < etapas.Length; i++)
            {
                etapas[i] = new Label { AutoSize = false, Width = 108, Height = 28, TextAlign = ContentAlignment.MiddleCenter, Margin = new Padding(0, 0, 8, 0), BorderStyle = BorderStyle.FixedSingle };
                linha.Controls.Add(etapas[i]);
            }
            raiz.Controls.Add(linha);
            raiz.Controls.Add(nivel);
            raiz.Controls.Add(lSituacao);

            bCancelar.FlatStyle = FlatStyle.Flat; bCancelar.BackColor = Color.FromArgb(48, 52, 60); bCancelar.ForeColor = Texto;
            bCancelar.FlatAppearance.BorderColor = Borda; bCancelar.Padding = new Padding(6, 2, 6, 2); bCancelar.Margin = new Padding(0, 14, 0, 0);
            bCancelar.Click += (s, e) => Close();
            raiz.Controls.Add(bCancelar);
            Controls.Add(raiz);
            CancelButton = bCancelar;

            Mostrar("Fale o nome agora.", Texto);
            var sep = new Separador();
            sep.Pronta = som => BeginInvoke((Action)(() => Recebida(som)));
            sep.Problema = msg => BeginInvoke((Action)(() => Mostrar(msg, Erro)));
            app.Captura = sep.Alimentar;
            t.Tick += (s, e) => nivel.Value = Math.Min(100, (int)(app.Nivel * 100));
            t.Start();
        }

        void Mostrar(string msg, Color cor)
        {
            lSituacao.Text = msg; lSituacao.ForeColor = cor;
            for (int i = 0; i < etapas.Length; i++)
            {
                bool feita = i < falas.Count, agora = i == falas.Count && !terminou;
                etapas[i].Text = feita ? (i + 1) + "  gravada" : agora ? (i + 1) + "  ouvindo…" : (i + 1).ToString();
                etapas[i].ForeColor = feita ? Verde : agora ? Azul : Suave;
            }
        }

        void Recebida(short[] som)
        {
            if (terminou || IsDisposed) return;
            falas.Add(som);
            if (falas.Count < Vozes.Vezes) { Mostrar("Agora de novo.", Texto); return; }
            terminou = true;
            app.Captura = null;
            try
            {
                app.Vozes.Salvar(nick, falas);
                Registro.Escrever("Voz gravada para " + nick + " (" + falas.Count + " vezes).");
                Mostrar("Pronto. Diga \"Claude, expulsar\" e o nome. Se não sair de primeira, faça uma pausa antes do nome.", Verde);
            }
            catch (Exception e) { Mostrar("Não consegui salvar: " + e.Message, Erro); }
            bCancelar.Text = "Fechar";
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            t.Stop();
            app.Captura = null;
            base.OnFormClosed(e);
        }
    }
}
