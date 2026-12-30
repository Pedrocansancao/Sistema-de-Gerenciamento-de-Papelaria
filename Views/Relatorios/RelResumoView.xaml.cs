using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Papelaria
{
    /// <summary>Um "grupo" do gráfico/tabela: uma hora, um dia ou um mês, conforme o tamanho do período.</summary>
    public class RelBucket
    {
        private static readonly CultureInfo PtBr = new CultureInfo("pt-BR");

        public string Rotulo { get; set; }
        public string RotuloCurto { get; set; }
        public int Vendas { get; set; }
        public decimal Faturamento { get; set; }
        public decimal Lucro { get; set; }
        public decimal Ticket => Vendas > 0 ? Faturamento / Vendas : 0m;

        public string VendasTxt => Vendas.ToString("N0", PtBr);
        public string TicketTxt => Ticket.ToString("C2", PtBr);
        public string LucroTxt => Lucro.ToString("C2", PtBr);
        public string FaturamentoTxt => Faturamento.ToString("C2", PtBr);
    }

    public partial class RelResumoView : UserControl
    {
        private static readonly CultureInfo PtBr = new CultureInfo("pt-BR");

        private static readonly string[] MesesAbrev =
            { "Jan", "Fev", "Mar", "Abr", "Mai", "Jun", "Jul", "Ago", "Set", "Out", "Nov", "Dez" };

        private static readonly string[] NomesMetrica = { "Faturamento", "Quant. de Vendas", "Ticket Médio", "Lucro Bruto" };

        private List<RelBucket> _buckets = new List<RelBucket>();
        private string _tipo = "hora";   // "hora", "dia" ou "mes"
        private int _metrica;            // 0 faturamento, 1 vendas, 2 ticket, 3 lucro

        public RelResumoView() : this(PeriodoFiltroRel.Hoje)
        {
        }

        public RelResumoView(PeriodoFiltroRel periodoInicial)
        {
            InitializeComponent();

            Filtro.Selecionar(periodoInicial);
            Filtro.PeriodoAlterado += (s, e) => Recarregar();

            AtualizarCards();
            Loaded += (s, e) => Recarregar();
        }

        // ===================== DADOS =====================

        private void Recarregar()
        {
            var (inicio, fim) = Filtro.Intervalo;

            List<RelVenda> vendas;

            try
            {
                vendas = RelDados.Vendas(inicio, fim);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Relatório Resumo: falha ao ler vendas: " + ex);
                MessageBox.Show("Não foi possível ler as vendas do banco de dados.\n\n" + ex.Message,
                    "Erro no relatório", MessageBoxButton.OK, MessageBoxImage.Warning);
                vendas = new List<RelVenda>();
            }

            _buckets = MontarBuckets(vendas, inicio, fim);

            var faturamento = vendas.Sum(v => v.Total);
            var lucro = vendas.Sum(v => v.Lucro);

            TxtFaturamento.Text = faturamento.ToString("C2", PtBr);
            TxtQtdVendas.Text = vendas.Count.ToString("N0", PtBr);
            TxtTicketMedio.Text = (vendas.Count > 0 ? faturamento / vendas.Count : 0m).ToString("C2", PtBr);
            TxtLucroBruto.Text = lucro.ToString("C2", PtBr);

            ColRotulo.Header = _tipo == "hora" ? "Hora" : _tipo == "dia" ? "Dia" : "Mês";
            GridResumo.ItemsSource = _buckets.Where(b => b.Vendas > 0).ToList();

            AtualizarTituloGrafico();
            DesenharGrafico();
        }

        /// <summary>Divide o período em horas (1 dia), dias (até ~3 meses) ou meses (períodos maiores).</summary>
        private List<RelBucket> MontarBuckets(List<RelVenda> vendas, DateTime? inicioSel, DateTime? fimSel)
        {
            var hoje = DateTime.Today;

            var inicio = inicioSel ?? (vendas.Count > 0 ? vendas.Min(v => v.DataHora.Date) : hoje);
            var fim = fimSel ?? (vendas.Count > 0 ? vendas.Max(v => v.DataHora.Date) : hoje);
            if (fim < inicio) fim = inicio;

            var dias = (fim.Date - inicio.Date).Days + 1;
            var lista = new List<RelBucket>();

            if (dias <= 1)
            {
                _tipo = "hora";

                var horaMin = 8;
                var horaMax = 18;

                if (vendas.Count > 0)
                {
                    horaMin = Math.Min(horaMin, vendas.Min(v => v.DataHora.Hour));
                    horaMax = Math.Max(horaMax, vendas.Max(v => v.DataHora.Hour));
                }

                for (var h = horaMin; h <= horaMax; h++)
                {
                    var doGrupo = vendas.Where(v => v.DataHora.Hour == h).ToList();
                    lista.Add(Novo($"{h:00}:00", $"{h:00}h", doGrupo));
                }
            }
            else if (dias <= 92)
            {
                _tipo = "dia";

                for (var d = inicio.Date; d <= fim.Date; d = d.AddDays(1))
                {
                    var doGrupo = vendas.Where(v => v.DataHora.Date == d).ToList();
                    lista.Add(Novo($"{d:dd/MM/yyyy}", $"{d:dd/MM}", doGrupo));
                }
            }
            else
            {
                _tipo = "mes";

                var primeiro = new DateTime(inicio.Year, inicio.Month, 1);
                var ultimo = new DateTime(fim.Year, fim.Month, 1);

                for (var m = primeiro; m <= ultimo; m = m.AddMonths(1))
                {
                    var doGrupo = vendas.Where(v => v.DataHora.Year == m.Year && v.DataHora.Month == m.Month).ToList();
                    lista.Add(Novo($"{m:MM/yyyy}", $"{MesesAbrev[m.Month - 1]}/{m:yy}", doGrupo));
                }
            }

            return lista;
        }

        private static RelBucket Novo(string rotulo, string curto, List<RelVenda> vendas) => new RelBucket
        {
            Rotulo = rotulo,
            RotuloCurto = curto,
            Vendas = vendas.Count,
            Faturamento = vendas.Sum(v => v.Total),
            Lucro = vendas.Sum(v => v.Lucro)
        };

        // ===================== INDICADORES (cartões) =====================

        private void Card_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement el && int.TryParse(el.Tag as string, out var indice))
            {
                _metrica = indice;
                AtualizarCards();
                AtualizarTituloGrafico();
                DesenharGrafico();
            }
        }

        private void AtualizarCards()
        {
            var cards = new[] { CardFaturamento, CardVendas, CardTicket, CardLucro };
            var azul = new SolidColorBrush(Color.FromRgb(0x12, 0x96, 0xF3));
            var cinza = new SolidColorBrush(Color.FromRgb(0xCB, 0xD2, 0xDB));

            for (var i = 0; i < cards.Length; i++)
            {
                var selecionado = i == _metrica;
                cards[i].BorderBrush = selecionado ? azul : cinza;
                cards[i].BorderThickness = new Thickness(selecionado ? 2.5 : 1);
            }
        }

        private void AtualizarTituloGrafico()
        {
            var por = _tipo == "hora" ? "hora" : _tipo == "dia" ? "dia" : "mês";
            TxtTituloGrafico.Text = $"{NomesMetrica[_metrica]} por {por}";
        }

        // ===================== GRÁFICO =====================

        private void CanvasGrafico_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            DesenharGrafico();
        }

        private double ValorDaMetrica(RelBucket b) => _metrica switch
        {
            0 => (double)b.Faturamento,
            1 => b.Vendas,
            2 => (double)b.Ticket,
            _ => (double)b.Lucro
        };

        private string Formatar(double valor, bool eixo = false, double passo = 1)
        {
            if (_metrica == 1)
                return valor.ToString("N0", PtBr);

            if (eixo && passo >= 1)
                return valor.ToString("C0", PtBr);

            return valor.ToString("C2", PtBr);
        }

        /// <summary>Escolhe um topo "redondo" pro eixo (4 divisões), pra os números do eixo ficarem limpos.</summary>
        private static (double Topo, double Passo) EscalaBonita(double maximo, bool inteiro)
        {
            if (maximo <= 0)
                return (4, 1);

            var bruto = maximo / 4.0;
            var potencia = Math.Pow(10, Math.Floor(Math.Log10(bruto)));
            var fator = bruto / potencia;
            var passo = (fator <= 1 ? 1 : fator <= 2 ? 2 : fator <= 5 ? 5 : 10) * potencia;

            if (inteiro && passo < 1)
                passo = 1;

            return (passo * 4, passo);
        }

        private static SolidColorBrush Cor(string hex) => (SolidColorBrush)new BrushConverter().ConvertFromString(hex);

        private void DesenharGrafico()
        {
            CanvasGrafico.Children.Clear();

            double w = CanvasGrafico.ActualWidth;
            double h = CanvasGrafico.ActualHeight;

            if (w < 160 || h < 120)
                return;

            const double esquerda = 96, direita = 16, topo = 22, baixo = 40;
            var largura = w - esquerda - direita;
            var altura = h - topo - baixo;

            var valores = _buckets.Select(ValorDaMetrica).ToList();
            var maximo = valores.Count > 0 ? valores.Max() : 0;
            var (topoEscala, passo) = EscalaBonita(maximo, _metrica == 1);

            // Linhas de grade e números do eixo vertical
            for (var i = 0; i <= 4; i++)
            {
                var y = Math.Round(topo + altura - (altura * i / 4.0)) + 0.5;

                CanvasGrafico.Children.Add(new Line
                {
                    X1 = esquerda, X2 = esquerda + largura, Y1 = y, Y2 = y,
                    Stroke = Cor(i == 0 ? "#94A3B8" : "#E2E8F0"),
                    StrokeThickness = 1
                });

                var rotulo = new TextBlock
                {
                    Text = Formatar(passo * i, eixo: true, passo: passo),
                    Width = esquerda - 12,
                    TextAlignment = TextAlignment.Right,
                    FontSize = 14,
                    Foreground = Cor("#475569")
                };
                Canvas.SetLeft(rotulo, 0);
                Canvas.SetTop(rotulo, y - 10);
                CanvasGrafico.Children.Add(rotulo);
            }

            var temVendas = _buckets.Any(b => b.Vendas > 0);

            if (!temVendas || _buckets.Count == 0)
            {
                var vazio = new TextBlock
                {
                    Text = "Sem vendas neste período.",
                    Width = largura,
                    TextAlignment = TextAlignment.Center,
                    FontSize = 17,
                    Foreground = Cor("#94A3B8")
                };
                Canvas.SetLeft(vazio, esquerda);
                Canvas.SetTop(vazio, topo + altura / 2 - 14);
                CanvasGrafico.Children.Add(vazio);
                return;
            }

            var n = _buckets.Count;
            var faixa = largura / n;
            var larguraBarra = Math.Min(faixa * 0.62, 64);
            var salto = (int)Math.Ceiling(n / Math.Max(1.0, largura / 72.0));
            var mostrarValores = n <= 12;

            var azul = Cor("#1296F3");
            var azulEscuro = Cor("#0B6FC2");

            for (var i = 0; i < n; i++)
            {
                var valor = valores[i];
                var alturaBarra = topoEscala > 0 ? Math.Max(valor / topoEscala * altura, valor > 0 ? 3 : 0) : 0;
                var x = esquerda + faixa * i + (faixa - larguraBarra) / 2;
                var y = topo + altura - alturaBarra;

                if (valor > 0)
                {
                    var barra = new Rectangle
                    {
                        Width = larguraBarra,
                        Height = alturaBarra,
                        Fill = azul,
                        RadiusX = 3,
                        RadiusY = 3,
                        ToolTip = $"{_buckets[i].Rotulo}\n{Formatar(valor)}"
                    };
                    barra.MouseEnter += (s, e) => ((Rectangle)s).Fill = azulEscuro;
                    barra.MouseLeave += (s, e) => ((Rectangle)s).Fill = azul;

                    Canvas.SetLeft(barra, x);
                    Canvas.SetTop(barra, y);
                    CanvasGrafico.Children.Add(barra);

                    if (mostrarValores)
                    {
                        var texto = new TextBlock
                        {
                            Text = Formatar(valor),
                            Width = faixa,
                            TextAlignment = TextAlignment.Center,
                            FontSize = 13,
                            FontWeight = FontWeights.SemiBold,
                            Foreground = Cor("#0F172A")
                        };
                        Canvas.SetLeft(texto, esquerda + faixa * i);
                        Canvas.SetTop(texto, y - 20);
                        CanvasGrafico.Children.Add(texto);
                    }
                }

                if (i % salto == 0)
                {
                    var etiqueta = new TextBlock
                    {
                        Text = _buckets[i].RotuloCurto,
                        Width = faixa * salto,
                        TextAlignment = TextAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        FontSize = 14,
                        Foreground = Cor("#475569")
                    };
                    Canvas.SetLeft(etiqueta, esquerda + faixa * i);
                    Canvas.SetTop(etiqueta, topo + altura + 8);
                    CanvasGrafico.Children.Add(etiqueta);
                }
            }
        }
    }
}
