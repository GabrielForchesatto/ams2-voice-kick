using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Speech.AudioFormat;
using System.Speech.Synthesis;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace AMS2VozExpulsar
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            string pasta = AppDomain.CurrentDomain.BaseDirectory;
            if (args.Length > 0 && args[0] == "--teste")
            {
                Teste.Rodar(pasta, args.Length > 1 ? args[1] : Path.Combine(pasta, "teste"));
                return 0;
            }

            bool novo;
            using (var m = new Mutex(true, "AMS2VozExpulsar_unico", out novo))
            {
                if (!novo) { MessageBox.Show("O AMS2 Voz Expulsar já está aberto (ícone perto do relógio).", "AMS2 Voz Expulsar"); return 1; }
                try { System.Diagnostics.Process.GetCurrentProcess().PriorityClass = System.Diagnostics.ProcessPriorityClass.BelowNormal; } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                var app = new Aplicativo();
                if (args.Contains("--painel")) app.AbrirPainel();
                Application.Run(app);
            }
            return 0;
        }
    }

    /// Teste sem microfone: a voz Microsoft Maria fala as frases, o reconhecedor ouve e o motor decide. Nada vai ao servidor.
    static class Teste
    {
        static SpeechSynthesizer tts;
        static string saidaDir;
        static int contador;

        static short[] Falar(string texto, int velocidade)
        {
            string wav = Path.Combine(saidaDir, "fala" + (++contador) + ".wav");
            tts.Rate = velocidade;
            tts.SetOutputToWaveFile(wav, new SpeechAudioFormatInfo(16000, AudioBitsPerSample.Sixteen, AudioChannel.Mono));
            tts.Speak(texto);
            tts.SetOutputToNull();
            return Wav.Ler(wav);
        }

        public static void Rodar(string pasta, string saida)
        {
            Directory.CreateDirectory(saida);
            saidaDir = saida;
            var log = new List<string>();
            Action<string> L = s => log.Add(s);
            try
            {
                var cfg = new Config();
                cfg.Protegidos.Add("Organizador");
                foreach (var ap in new[] { "turbina=Turbinagem", "cruz=Krüger" })
                    cfg.Apelidos.Add(new KeyValuePair<string, string>(ap.Split('=')[0], ap.Split('=')[1]));
                string[] nicks = { "Vicky Medeiros", "Valentin", "BrunoMoreira", "XYZ | CaioMartins", "Felipe A Lima", "iBeto01", "ReiHenrique008", "qzsteam2001",
                    "Jefferson Wagner Da Silva Ramos", "Ω.PixelK1NG.Ω", "Cardoso", "Hugo", "ZORVAX_GG", "Marcos Prado", "Youtube/CanalInventado04", "heitorc208",
                    "Kurotani", "tiagomar", "Samuel Vieira", "vaifubeca", "Resenha do Grandão", "qwrtika82", "Kpzinn", "Bellotto",
                    "gomesrochapiloto", "Turbinagem", "R. Krüger", "Phelipe798", "phernando_azevedo", "trovik" };
                var todos = nicks.Select((n, i) => new Membro { RefId = 100 + i, Nome = n }).ToList();
                todos.Add(new Membro { RefId = 99, Nome = "Organizador" });
                todos.Add(new Membro { RefId = 98, Nome = "Gatto", Host = true });

                // nick -> como a voz fala ao gravar
                var gravar = new Dictionary<string, string> { { "Turbinagem", "Turbinagem" }, { "trovik", "Trovik" }, { "R. Krüger", "Krüger" },
                    { "Kurotani", "Kurotani" }, { "Bellotto", "Bellotto" }, { "vaifubeca", "vai fubeca" }, { "tiagomar", "Tiagomar" } };

                // frase falada ("|" = pausa de 1,5 s) -> quem deve sair ("" = ninguém)
                var roteiro = new List<string[]> {
                    new[] { "Claude, expulsar Felipe.", "" }, new[] { "Claude, expulsar Marcos Prado.", "Marcos Prado" },
                    new[] { "Claude, expulsar Hugo.", "Hugo" }, new[] { "Claude, expulsar Cardoso.", "Cardoso" }, new[] { "Claude, expulsar Gatto.", "Gatto" },
                    new[] { "Claude, expulsar Valentin.", "Valentin" }, new[] { "Claude, expulsar Caio Martins.", "XYZ | CaioMartins" },
                    new[] { "Claude, expulsar Bruno Moreira.", "BrunoMoreira" }, new[] { "Claude, expulsar Rei Henrique.", "ReiHenrique008" },
                    new[] { "Claude, expulsar Beto.", "iBeto01" }, new[] { "Claude, expulsar Heitor.", "heitorc208" }, new[] { "Claude, expulsar Jefferson.", "Jefferson Wagner Da Silva Ramos" },
                    new[] { "Claude, expulsar Vicky Medeiros.", "Vicky Medeiros" }, new[] { "Claude, expulsar Samuel.", "Samuel Vieira" },
                    new[] { "Claude, expulsar Gomes.", "gomesrochapiloto" }, new[] { "Claude, expulsar Fernando Azevedo.", "phernando_azevedo" },
                    new[] { "Claude, expulsar Turbinagem.", "Turbinagem" }, new[] { "Claude, expulsar Cruz.", "R. Krüger" },
                    new[] { "Claude, expulsar Krüger.", "R. Krüger" }, new[] { "Claude, expulsar Trovik.", "trovik" }, new[] { "Claude, expulsar Kurotani.", "Kurotani" },
                    new[] { "Claude, expulsar Bellotto.", "Bellotto" }, new[] { "Claude, expulsar vai fubeca.", "vaifubeca" }, new[] { "Claude, expulsar Tiagomar.", "tiagomar" },
                    new[] { "Claude, expulsar.|Kurotani.", "Kurotani" }, new[] { "Claude, expulsar.|Trovik.", "trovik" }, new[] { "Claude, expulsar.|Ronaldo.", "" },
                    new[] { "Claude, expulsar Organizador.", "" }, new[] { "Claude, expulsar Ronaldo.", "" }, new[] { "Claude, expulsar Marcelo.", "" }, new[] { "Claude, expulsar Roberto.", "" },
                    new[] { "Claude, expulsar Gustavo.", "" }, new[] { "Claude, expulsar Felipe Pereira.", "" }, new[] { "Claude, expulsar Rafael.", "" }, new[] { "Claude, expulsar Zorvax.", "" },
                    new[] { "Claude, expulsar Tika.", "" }, new[] { "Claude, expulsar Steam.", "" }, new[] { "Claude, expulsar esse cara.", "" }, new[] { "Claude, expulsar Bianca.", "" },
                    new[] { "Claude, expulsar Maicon.", "" }, new[] { "Claude, expulsar Aline.", "" }, new[] { "Claude, expulsar Bastos.", "" }, new[] { "Claude, expulsar Mariana.", "" },
                    new[] { "Claude, expulsar Shirley.", "" }, new[] { "Claude, expulsar Mizuno.", "" }, new[] { "Claude, expulsar Plástico.", "" },
                    new[] { "O Claude falou que o Felipe vai correr hoje.", "" }, new[] { "Vou expulsar o Hugo se ele bater de novo.", "" },
                    new[] { "Claude, me ajuda a expulsar o Cardoso depois.", "" }, new[] { "Marcos Prado, cuidado na curva.", "" },
                    new[] { "Vamos embora pessoal, a próxima curva é perigosa.", "" },
                };
                using (var rec = new Reconhecedor(Path.Combine(pasta, "modelo")))
                using (tts = new SpeechSynthesizer())
                {
                    try { tts.SelectVoice("Microsoft Maria Desktop"); } catch { }
                    var escuta = new Escuta(rec);
                    escuta.DefinirGramatica(Nomes.Montar(todos, cfg, rec.TemPalavra).Gramatica);

                    // Os tempos das palavras batem com a fita? (frase em 3 posições: depois de outra frase e depois de reiniciar)
                    var frase = Falar("Claude, expulsar Gatto.", 0);
                    for (int r = 0; r < 3; r++)
                    {
                        if (r == 2) escuta.Reiniciar();
                        long antes = -1;
                        foreach (var o in Ouvir(escuta, frase, 0))
                        {
                            var p = Motor.Interpretar(o.Json);
                            if (p.Count == 0) continue;
                            antes = o.Posicao(p[0].Ini);
                            var trecho = o.Trecho(antes, o.Posicao(p[p.Count - 1].Fim));
                            var e = Acustica.Energia(trecho);
                            L("TEMPOS " + r + ": " + string.Join(" ", p.Select(x => x.T + "@" + x.Ini.ToString("0.00"))) + " | trecho " + trecho.Length / 16 + " ms, energia início/fim " +
                              (e.Length > 0 ? e.Take(5).Average().ToString("0") + "/" + e.Skip(Math.Max(0, e.Length - 5)).Average().ToString("0") : "-"));
                        }
                    }

                    var vozes = new Vozes(Path.Combine(saida, "vozes"));
                    foreach (var g in gravar)
                    {
                        var falas = new[] { -2, -1, 2 }.Select(v => Falar(g.Value + ".", v)).ToList();
                        vozes.Salvar(g.Key, falas);
                    }
                    L("GRAVAÇÕES: " + vozes.Total + " nicks");

                    // Janela de gravação: o separador acha as 3 falas no som contínuo do microfone (com ruído leve)?
                    {
                        var sep = new Separador();
                        var achadas = new List<short[]>(); var problemas = new List<string>();
                        sep.Pronta = x => achadas.Add(x); sep.Problema = x => problemas.Add(x);
                        var fluxo = new List<short>(new short[16000]);
                        foreach (int v in new[] { 0, 1, -1 }) { fluxo.AddRange(Falar("Trovik.", v)); fluxo.AddRange(new short[24000]); }
                        var sorte = new Random(3);
                        var arr = fluxo.Select(x => (short)Math.Max(-32768, Math.Min(32767, x + (int)((sorte.NextDouble() * 2 - 1) * 0.005 * 32767)))).ToArray();
                        var b = new byte[3200];
                        for (int o = 0; o + 1600 <= arr.Length; o += 1600) { Buffer.BlockCopy(arr, o * 2, b, 0, 3200); sep.Alimentar(b, 3200); }
                        L("SEPARADOR: " + achadas.Count + " falas (" + string.Join(", ", achadas.Select(x => x.Length / 16 + " ms")) + ")" + (problemas.Count > 0 ? " problemas: " + string.Join("; ", problemas) : ""));
                        var v2 = new Vozes(Path.Combine(saida, "vozes2"));
                        v2.Salvar("trovik", achadas);
                        string det;
                        var alvo = v2.Comparar(Falar("Trovik.", 0), new[] { "trovik" }, out det);
                        L("SEPARADOR → comparação: " + (alvo ?? "nenhum") + " (" + det + ")");
                    }

                    foreach (string a in Nomes.Montar(todos, cfg, rec.TemPalavra).Avisos) L("AVISO " + a);
                    foreach (var f in Nomes.Montar(todos, cfg, rec.TemPalavra).Pilotos) L("PILOTO " + f.M.Nome + " -> [" + string.Join(" | ", f.Frases) + "] " + f.Aviso + (vozes.Tem(f.M.Nome) ? " +voz" : ""));
                    foreach (double ruido in new[] { 0.0, 0.01 })
                    {
                        int certos = 0, total = 0, errados = 0, n = 0;
                        L("");
                        L("===== ruído " + ruido.ToString("0.00"));
                        foreach (var passo in roteiro)
                        {
                            var agora = todos.Where((m, i) => i != n % todos.Count || m.Nome == passo[1]).ToList();
                            n++;
                            var voc = Nomes.Montar(agora, cfg, rec.TemPalavra);
                            escuta.DefinirGramatica(voc.Gramatica);

                            string saiu = "", falas = "", logs = "";
                            var ouvido = new List<string>();
                            var motor = new Motor { Vozes = vozes };
                            motor.Atualizar(voc, cfg);
                            motor.Falar = s => falas += " | voz: " + s;
                            motor.Log = s => { if (s.StartsWith("Compara") || s.Contains("parece a grava")) logs += " | " + s; };
                            motor.PedirExpulsao = m => { saiu = m.Nome; return "t"; };
                            var partes = passo[0].Split('|');
                            var som = new List<short>();
                            foreach (string parte in partes)
                            {
                                if (som.Count > 0) som.AddRange(new short[24000]);
                                som.AddRange(Falar(parte, 0));
                            }
                            var t0 = DateTime.Now;
                            foreach (var o in Ouvir(escuta, som.ToArray(), ruido))
                            {
                                ouvido.Add(string.Join(" ", Motor.Interpretar(o.Json).Select(x => x.T + ":" + x.Conf.ToString("0.00"))));
                                motor.Resultado(o, DateTime.Now);
                            }
                            total++;
                            bool ok = saiu == passo[1];
                            if (ok) certos++; else if (saiu != "") errados++;
                            L((ok ? "ok    " : saiu != "" ? "ERRADO" : "faltou") + " " + passo[0] + " -> " + (saiu == "" ? "ninguém" : saiu) + "   {" + string.Join(" / ", ouvido) + "}" + falas + logs);
                        }
                        L("RESULTADO: " + certos + " de " + total + " certos; pessoa errada expulsa: " + errados);
                    }
                }
            }
            catch (Exception e) { L("ERRO " + e); }
            File.WriteAllLines(Path.Combine(saida, "resultado.txt"), log, Encoding.UTF8);
        }

        static IEnumerable<Ouvido> Ouvir(Escuta escuta, short[] fala, double ruido)
        {
            var tudo = new short[16000].Concat(fala).Concat(new short[32000]).ToArray();
            var sorte = new Random(7);
            if (ruido > 0)
                for (int i = 0; i < tudo.Length; i++)
                    tudo[i] = (short)Math.Max(-32768, Math.Min(32767, tudo[i] + (int)((sorte.NextDouble() * 2 - 1) * ruido * 32767)));
            var buf = new byte[3200];
            for (int o = 0; o < tudo.Length; o += 1600)
            {
                int n = Math.Min(1600, tudo.Length - o);
                Buffer.BlockCopy(tudo, o * 2, buf, 0, n * 2);
                var r = escuta.Alimentar(buf, n * 2);
                if (r != null) yield return r;
            }
        }
    }
}