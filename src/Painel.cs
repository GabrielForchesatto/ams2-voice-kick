using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AMS2VozExpulsar
{
    sealed class Painel : Form
    {
        readonly Aplicativo app;
        readonly Label lEscuta = new Label(), lServidor = new Label(), lFrase = new Label(), lSituacao = new Label(), lAvisos = new Label();
        readonly ProgressBar nivel = new ProgressBar { Maximum = 100, Height = 12 };
        readonly ComboBox mics = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
        readonly ListView pilotos = new ListView { View = View.Details, FullRowSelect = true, HeaderStyle = ColumnHeaderStyle.Nonclickable };
        readonly TextBox log = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 9f) };
        readonly TextBox simular = new TextBox { Width = 330 };
        readonly Timer t = new Timer { Interval = 200 };
        readonly Button bPausa = new Button { Text = "Pausar escuta", AutoSize = true };
        int versaoLog = -1;
        string assinaturaPilotos = "";
        public bool Fechando;

        static readonly Color Fundo = Color.FromArgb(24, 26, 30), Texto = Color.FromArgb(225, 228, 232), Suave = Color.FromArgb(150, 156, 165), Caixa = Color.FromArgb(36, 39, 45);

        public Painel(Aplicativo a)
        {
            app = a;
            Text = "AMS2 Voz Expulsar";
            Width = 820; Height = 720;
            MinimumSize = new Size(640, 560);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Fundo; ForeColor = Texto;
            Font = new Font("Segoe UI", 9.5f);

            var raiz = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(14), AutoSize = false };
            raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(raiz);

            // Situação
            var topo = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top };
            topo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            topo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Linha(topo, "Escuta", lEscuta);
            var micLinha = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            var bUsar = new Button { Text = "Usar este", AutoSize = true };
            bUsar.Click += (s, e) => { string v = mics.SelectedIndex <= 0 ? "" : (string)mics.SelectedItem; app.TrocarMicrofone(v); };
            micLinha.Controls.Add(mics); micLinha.Controls.Add(bUsar);
            Linha(topo, "Microfone", micLinha);
            nivel.Width = 300;
            Linha(topo, "Nível", nivel);
            Linha(topo, "Servidor", lServidor);
            Linha(topo, "Última frase", lFrase);
            Linha(topo, "Situação", lSituacao);
            raiz.Controls.Add(topo);

            var dica = new Label { AutoSize = true, ForeColor = Suave, Margin = new Padding(0, 8, 0, 4), Text = "Diga: \"Claude, expulsar <nome>\". O piloto sai na hora, sem confirmação. Nome que o programa não conhece: clique em \"Gravar minha voz\"." };
            raiz.Controls.Add(dica);
            lAvisos.AutoSize = true; lAvisos.ForeColor = Color.FromArgb(240, 180, 80); lAvisos.MaximumSize = new Size(700, 0);
            raiz.Controls.Add(lAvisos);

            pilotos.Dock = DockStyle.Fill; pilotos.BackColor = Caixa; pilotos.ForeColor = Texto; pilotos.BorderStyle = BorderStyle.None;
            pilotos.Columns.Add("Piloto no jogo", 220);
            pilotos.Columns.Add("Como falar", 240);
            pilotos.Columns.Add("Aviso", 190);
            pilotos.Columns.Add("Sua voz", 140);
            pilotos.MouseClick += (s, e) => CliqueNaLista(e);
            pilotos.MouseMove += (s, e) => { var h = pilotos.HitTest(e.Location); pilotos.Cursor = h.Item != null && h.SubItem != null && h.Item.SubItems.IndexOf(h.SubItem) == 3 && h.SubItem.Text.Length > 0 ? Cursors.Hand : Cursors.Default; };
            raiz.Controls.Add(pilotos);

            var botoes = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, Margin = new Padding(0, 8, 0, 8) };
            var bConfig = new Button { Text = "Abrir configuração", AutoSize = true };
            bConfig.Click += (s, e) => Process.Start("notepad.exe", "\"" + app.ArqConfig + "\"");
            var bRecarregar = new Button { Text = "Recarregar configuração", AutoSize = true };
            bRecarregar.Click += (s, e) => app.CarregarConfig();
            var bVoz = new Button { Text = "Testar voz", AutoSize = true };
            bVoz.Click += (s, e) => app.Falar("Teste de voz. Se você está ouvindo, está tudo certo.");
            bPausa.Click += (s, e) => app.AlternarPausa();
            foreach (var b in new[] { bConfig, bRecarregar, bVoz, bPausa }) { Estilo(b); botoes.Controls.Add(b); }
            raiz.Controls.Add(botoes);

            log.Dock = DockStyle.Fill; log.BackColor = Caixa; log.ForeColor = Texto; log.BorderStyle = BorderStyle.None;
            raiz.Controls.Add(log);

            var sim = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, Margin = new Padding(0, 8, 0, 0), WrapContents = false };
            var lSim = new Label { Text = "Simular frase (não expulsa):", AutoSize = true, ForeColor = Suave, Margin = new Padding(0, 6, 6, 0) };
            simular.BackColor = Caixa; simular.ForeColor = Texto; simular.BorderStyle = BorderStyle.FixedSingle;
            var bSim = new Button { Text = "Simular", AutoSize = true };
            Estilo(bSim); Estilo(bUsar);
            EventHandler fazer = (s, e) =>
            {
                string f = Nomes.Minusculo(simular.Text.Trim()).Replace(",", "").Replace("?", "").Replace(".", "");
                if (f.Length == 0) return;
                Registro.Escrever("Simulação: \"" + f + "\"");
                app.Motor.Simular(f, DateTime.Now);
                simular.Clear();
            };
            bSim.Click += fazer;
            simular.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; fazer(s, e); } };
            sim.Controls.Add(lSim); sim.Controls.Add(simular); sim.Controls.Add(bSim);
            raiz.Controls.Add(sim);

            mics.Items.Add("Padrão do Windows");
            foreach (var d in Microfone.Dispositivos()) mics.Items.Add(d);
            int idx = string.IsNullOrWhiteSpace(app.Cfg.Microfone) ? 0 : mics.Items.Cast<string>().ToList().FindIndex(x => x.IndexOf(app.Cfg.Microfone, StringComparison.OrdinalIgnoreCase) >= 0);
            mics.SelectedIndex = idx < 0 ? 0 : idx;

            t.Tick += (s, e) => Atualizar();
            t.Start();
            Atualizar();
        }

        static void Estilo(Button b)
        {
            b.FlatStyle = FlatStyle.Flat; b.BackColor = Color.FromArgb(48, 52, 60); b.ForeColor = Texto;
            b.FlatAppearance.BorderColor = Color.FromArgb(70, 75, 85); b.Margin = new Padding(0, 0, 8, 0); b.Padding = new Padding(6, 2, 6, 2);
        }

        void Linha(TableLayoutPanel p, string titulo, Control c)
        {
            p.Controls.Add(new Label { Text = titulo, AutoSize = true, ForeColor = Suave, Margin = new Padding(0, 5, 0, 5) });
            if (c is Label) { ((Label)c).AutoSize = true; c.Margin = new Padding(0, 5, 0, 5); }
            p.Controls.Add(c);
        }

        void Atualizar()
        {
            lEscuta.Text = app.Pausado ? "Pausada" : app.EstadoEscuta;
            lEscuta.ForeColor = app.Pausado ? Color.FromArgb(240, 180, 80) : app.EstadoEscuta == "Ouvindo" ? Color.FromArgb(110, 210, 140) : Color.FromArgb(240, 110, 110);
            bPausa.Text = app.Pausado ? "Retomar escuta" : "Pausar escuta";
            nivel.Value = Math.Min(100, (int)(app.Nivel * 100));
            bool ativo = app.Srv.AddonAtivo;
            lServidor.Text = ativo ? "Addon ativo, " + app.Membros.Count + " no lobby" : "Sem sinal do addon (servidor desligado ou addon não carregado)";
            lServidor.ForeColor = ativo ? Color.FromArgb(110, 210, 140) : Color.FromArgb(240, 110, 110);
            lFrase.Text = app.Motor.UltimaFrase.Length > 0 ? app.Motor.UltimaFrase : "—";
            lSituacao.Text = app.Motor.Situacao;
            lAvisos.Text = string.Join(Environment.NewLine, app.Voc.Avisos);

            string ass = string.Join("|", app.Voc.Pilotos.Select(f => f.M.Nome + "/" + string.Join(",", f.Frases) + "/" + f.Aviso + "/" + app.Vozes.Tem(f.M.Nome)));
            if (ass != assinaturaPilotos)
            {
                assinaturaPilotos = ass;
                pilotos.BeginUpdate();
                pilotos.Items.Clear();
                foreach (var f in app.Voc.Pilotos.OrderBy(x => x.M.Nome))
                {
                    var it = new ListViewItem(f.M.Nome);
                    bool gravada = app.Vozes.Tem(f.M.Nome), protegido = f.Aviso == "protegido";
                    var formas = f.Frases.ToList();
                    if (gravada) formas.Add("sua voz");
                    it.SubItems.Add(formas.Count > 0 ? string.Join("  ou  ", formas) : "—");
                    it.SubItems.Add(f.Aviso == "precisa de apelido" ? (gravada ? "" : "grave sua voz ou use apelido") : f.Aviso);
                    it.SubItems.Add(protegido ? "" : gravada ? "Gravar de novo" : "Gravar minha voz");
                    it.UseItemStyleForSubItems = false;
                    if (formas.Count == 0 && !protegido) { it.ForeColor = Color.FromArgb(240, 180, 80); it.SubItems[1].ForeColor = it.ForeColor; it.SubItems[2].ForeColor = it.ForeColor; }
                    it.SubItems[3].ForeColor = Color.FromArgb(120, 170, 240);
                    it.Tag = f.M.Nome;
                    pilotos.Items.Add(it);
                }
                pilotos.EndUpdate();
            }

            if (Registro.Versao != versaoLog)
            {
                versaoLog = Registro.Versao;
                log.Lines = Registro.Ultimas().Reverse().ToArray();
            }
        }

        void CliqueNaLista(MouseEventArgs e)
        {
            var h = pilotos.HitTest(e.Location);
            if (h.Item == null || h.SubItem == null) return;
            string nick = h.Item.Tag as string;
            if (nick == null) return;
            if (e.Button == MouseButtons.Right && app.Vozes.Tem(nick))
            {
                var m = new ContextMenuStrip();
                m.Items.Add("Apagar a gravação de " + nick, null, (s, a) => { app.Vozes.Apagar(nick); Registro.Escrever("Gravação apagada: " + nick); });
                m.Show(pilotos, e.Location);
                return;
            }
            if (e.Button != MouseButtons.Left || h.Item.SubItems.IndexOf(h.SubItem) != 3 || h.SubItem.Text.Length == 0) return;
            using (var g = new Gravacao(app, nick)) g.ShowDialog(this);
            assinaturaPilotos = "";
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!Fechando && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
            t.Stop();
            base.OnFormClosing(e);
        }
    }
}
