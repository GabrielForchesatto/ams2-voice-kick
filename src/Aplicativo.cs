using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Speech.Synthesis;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace AMS2VozExpulsar
{
    static class Registro
    {
        static readonly object trava = new object();
        static readonly Queue<string> ultimas = new Queue<string>();
        public static string Arquivo;
        public static int Versao;

        public static void Escrever(string s)
        {
            string l = DateTime.Now.ToString("dd/MM HH:mm:ss") + "  " + s;
            lock (trava)
            {
                ultimas.Enqueue(l);
                while (ultimas.Count > 300) ultimas.Dequeue();
                Versao++;
                try { if (Arquivo != null) File.AppendAllText(Arquivo, l + Environment.NewLine, Encoding.UTF8); } catch { }
            }
        }

        public static string[] Ultimas() { lock (trava) return ultimas.ToArray(); }
    }

    sealed class Aplicativo : ApplicationContext
    {
        public readonly string Pasta, ArqConfig;
        public Config Cfg;
        public Servidor Srv;
        public Motor Motor = new Motor();
        public Vocabulario Voc = new Vocabulario();
        public List<Membro> Membros = new List<Membro>();
        public string NomeMicrofone = "";
        public string EstadoEscuta = "Iniciando";
        public volatile float Nivel;
        public volatile bool Pausado;

        Reconhecedor rec;
        Escuta escuta;
        public Vozes Vozes;
        /// Enquanto a janela de gravação está aberta, o som vai para ela e não para o reconhecedor.
        public volatile Action<byte[], int> Captura;
        readonly NotifyIcon icone;
        readonly Control sync;
        readonly System.Windows.Forms.Timer timer;
        readonly SpeechSynthesizer voz = new SpeechSynthesizer();
        Painel painel;
        Thread audio;
        volatile bool sair, falando, reiniciarMic;
        string gramaticaNova, gramaticaAtual;
        DateTime gramaticaPedida;
        Prompt falaAtual;
        long mudoAte;

        public Aplicativo()
        {
            Pasta = AppDomain.CurrentDomain.BaseDirectory;
            ArqConfig = Path.Combine(Pasta, "config.ini");
            Registro.Arquivo = Path.Combine(Pasta, "voz.log");
            sync = new Control();
            var _ = sync.Handle;

            icone = new NotifyIcon { Icon = CriarIcone(), Text = "AMS2 Voz Expulsar", Visible = true };
            var menu = new ContextMenuStrip();
            menu.Items.Add("Abrir painel", null, (s, e) => AbrirPainel());
            menu.Items.Add("Pausar / retomar escuta", null, (s, e) => AlternarPausa());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Sair", null, (s, e) => Sair());
            icone.ContextMenuStrip = menu;
            icone.DoubleClick += (s, e) => AbrirPainel();

            voz.SpeakCompleted += (s, e) => sync.BeginInvoke((Action)(() =>
            {
                if (e.Prompt != falaAtual) return; // uma fala nova já começou
                Interlocked.Exchange(ref mudoAte, DateTime.Now.AddMilliseconds(300).Ticks);
                falando = false;
            }));

            Motor.Log = Registro.Escrever;
            Motor.Falar = Falar;
            Motor.ServidorAtivo = () => Srv.AddonAtivo;
            Motor.PedirExpulsao = m => Srv.PedirExpulsao(m);
            Motor.LerResposta = id => Srv.LerResposta(id);
            Motor.DescartarPedido = () => Srv.DescartarPedido();

            Registro.Escrever("Programa iniciado.");
            Vozes = new Vozes(Path.Combine(Pasta, "vozes"));
            Motor.Vozes = Vozes;
            if (Vozes.Total > 0) Registro.Escrever("Gravações de voz: " + Vozes.Total + " nick(s).");
            CarregarConfig();

            try
            {
                rec = new Reconhecedor(Path.Combine(Pasta, "modelo"));
                escuta = new Escuta(rec);
                Reconstruir();
            }
            catch (Exception e)
            {
                EstadoEscuta = "Erro no modelo de voz";
                Registro.Escrever("ERRO: " + e.Message);
                MessageBox.Show(e.Message, "AMS2 Voz Expulsar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            if (rec != null)
            {
                audio = new Thread(LacoAudio) { IsBackground = true, Name = "audio" };
                audio.Start();
            }

            timer = new System.Windows.Forms.Timer { Interval = 250 };
            timer.Tick += (s, e) => Tick();
            timer.Start();
        }

        public void CarregarConfig()
        {
            Cfg = Config.Carregar(ArqConfig);
            Srv = new Servidor(Cfg.PastaTroca);
            try { voz.SelectVoice("Microsoft Maria Desktop"); } catch { }
            voz.Volume = Cfg.VolumeVoz;
            voz.Rate = Cfg.VelocidadeVoz;
            reiniciarMic = true;
            if (rec != null) Reconstruir();
            Registro.Escrever("Configuração carregada. Pasta de troca: " + Cfg.PastaTroca);
        }

        void Reconstruir()
        {
            Voc = Nomes.Montar(Membros, Cfg, rec.TemPalavra);
            Motor.Atualizar(Voc, Cfg);
            if (Voc.Gramatica != gramaticaAtual)
            {
                gramaticaAtual = Voc.Gramatica;
                gramaticaPedida = DateTime.Now;
                Interlocked.Exchange(ref gramaticaNova, Voc.Gramatica);
            }
            foreach (var a in Voc.Avisos) Registro.Escrever("Aviso: " + a);
        }

        void Tick()
        {
            var lista = Srv.LerMembrosSeMudou();
            if (lista != null)
            {
                string antes = string.Join("|", Membros.Select(m => m.RefId + m.Nome));
                string depois = string.Join("|", lista.Select(m => m.RefId + m.Nome));
                Membros = lista;
                if (antes != depois)
                {
                    Registro.Escrever("Lobby: " + lista.Count + " piloto(s): " + string.Join(", ", lista.Select(m => m.Nome)));
                    if (rec != null) Reconstruir();
                }
            }
            Motor.Tick(DateTime.Now);
            string dica = "Voz Expulsar: " + (Pausado ? "pausado" : EstadoEscuta) + " | " + (Srv.AddonAtivo ? Membros.Count + " no lobby" : "servidor sem sinal");
            icone.Text = dica.Length > 63 ? dica.Substring(0, 63) : dica;
        }

        public void Falar(string texto)
        {
            Registro.Escrever("Voz: " + texto);
            falando = true;
            voz.SpeakAsyncCancelAll();
            falaAtual = voz.SpeakAsync(texto);
        }

        public void AlternarPausa()
        {
            Pausado = !Pausado;
            Registro.Escrever(Pausado ? "Escuta pausada." : "Escuta retomada.");
        }

        public void TrocarMicrofone(string parte)
        {
            Config.SalvarMicrofone(ArqConfig, parte);
            Cfg.Microfone = parte;
            reiniciarMic = true;
        }

        void LacoAudio()
        {
            Thread.CurrentThread.Priority = ThreadPriority.AboveNormal;
            while (!sair)
            {
                Microfone mic = null;
                try
                {
                    reiniciarMic = false;
                    string nome;
                    IntPtr dev = Microfone.Achar(Cfg.Microfone, out nome);
                    mic = new Microfone(dev, nome);
                    NomeMicrofone = nome;
                    EstadoEscuta = "Ouvindo";
                    Registro.Escrever("Microfone aberto: " + nome);
                    bool estavaMudo = false, semSom = false;
                    DateTime ultimoSom = DateTime.Now;
                    mic.Ler((buf, n) =>
                    {
                        Nivel = Pico(buf, n);
                        // Zero absoluto só acontece com o microfone mudo (no headset ou no Windows).
                        if (Nivel > 0.0001f)
                        {
                            ultimoSom = DateTime.Now;
                            if (semSom) { semSom = false; EstadoEscuta = "Ouvindo"; Registro.Escrever("O som do microfone voltou."); }
                        }
                        else if (!semSom && (DateTime.Now - ultimoSom).TotalSeconds > 2)
                        {
                            semSom = true; EstadoEscuta = "Microfone mudo";
                            Registro.Escrever("Microfone mudo: chega só silêncio total (mudo no headset ou no Windows).");
                        }
                        // Troca a lista de nomes entre uma frase e outra (no máximo 4 s de espera).
                        if (gramaticaNova != null && (!escuta.NoMeioDaFrase || (DateTime.Now - gramaticaPedida).TotalSeconds > 4))
                            escuta.DefinirGramatica(Interlocked.Exchange(ref gramaticaNova, null));
                        var cap = Captura;
                        if (cap != null) { cap(buf, n); estavaMudo = true; return; }
                        bool mudo = Pausado || falando || DateTime.Now.Ticks < Interlocked.Read(ref mudoAte);
                        if (mudo) { estavaMudo = true; return; }
                        if (estavaMudo) { escuta.Reiniciar(); estavaMudo = false; }
                        var ouvido = escuta.Alimentar(buf, n);
                        if (ouvido != null) sync.BeginInvoke((Action)(() => Motor.Resultado(ouvido, DateTime.Now)));
                    }, () => sair || reiniciarMic);
                }
                catch (Exception e)
                {
                    EstadoEscuta = "Sem microfone";
                    Registro.Escrever("Microfone: " + e.Message + " (tentando de novo em 1 s)");
                    for (int i = 0; i < 10 && !sair && !reiniciarMic; i++) Thread.Sleep(100);
                }
                finally { if (mic != null) mic.Dispose(); }
            }
        }

        static float Pico(byte[] b, int n)
        {
            int max = 0;
            for (int i = 0; i + 1 < n; i += 2)
            {
                int s = Math.Abs((int)(short)(b[i] | (b[i + 1] << 8)));
                if (s > max) max = s;
            }
            return max / 32768f;
        }

        public void AbrirPainel()
        {
            if (painel == null || painel.IsDisposed) painel = new Painel(this);
            painel.Show();
            if (painel.WindowState == FormWindowState.Minimized) painel.WindowState = FormWindowState.Normal;
            painel.Activate();
        }

        void Sair()
        {
            sair = true;
            timer.Stop();
            icone.Visible = false;
            if (audio != null) audio.Join(1500);
            if (painel != null && !painel.IsDisposed) { painel.Fechando = true; painel.Close(); }
            voz.Dispose();
            Registro.Escrever("Programa encerrado.");
            ExitThread();
        }

        static Icon CriarIcone()
        {
            var bmp = new Bitmap(32, 32);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var b = new SolidBrush(Color.FromArgb(200, 40, 40))) g.FillEllipse(b, 1, 1, 30, 30);
                using (var w = new SolidBrush(Color.White))
                {
                    g.FillRectangle(w, 12, 6, 8, 13);
                    g.FillEllipse(w, 12, 3, 8, 7);
                    g.FillEllipse(w, 12, 15, 8, 7);
                }
                using (var p = new Pen(Color.White, 2.2f))
                {
                    g.DrawArc(p, 8, 9, 16, 15, 0, 180);
                    g.DrawLine(p, 16, 24, 16, 28);
                }
            }
            return Icon.FromHandle(bmp.GetHicon());
        }
    }
}
