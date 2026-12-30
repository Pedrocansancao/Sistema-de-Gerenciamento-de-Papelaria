using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Papelaria
{
    public partial class ResumoRelatorioView : UserControl
    {
        private const double AlturaGraficoPx = 180;

        public ResumoRelatorioView()
        {
            InitializeComponent();

            AtualizarCartoes();
            AtualizarTabela();
            AtualizarGrafico(MetricaResumo.Faturamento);
        }

        // ===================== CARTÕES / GRÁFICO =====================

        private void AtualizarCartoes()
        {
            var linhas = RelatorioResumoRepositorioTemporario.Linhas;

            var faturamento = linhas.Sum(l => l.Faturamento);
            var vendas = linhas.Sum(l => l.Vendas);
            var lucroBruto = linhas.Sum(l => l.LucroBruto);
            var ticketMedio = vendas == 0 ? 0 : faturamento / vendas;

            var cultura = new CultureInfo("pt-BR");
            TxtValorFaturamento.Text = faturamento.ToString("C2", cultura);
            TxtValorQuantVendas.Text = vendas.ToString();
            TxtValorTicketMedio.Text = ticketMedio.ToString("C2", cultura);
            TxtValorLucroBruto.Text = lucroBruto.ToString("C2", cultura);
        }

        private void AtualizarTabela()
        {
            GridResumo.ItemsSource = RelatorioResumoRepositorioTemporario.Linhas;
        }

        private void CartaoMetrica_Checked(object sender, RoutedEventArgs e)
        {
            if ((sender as RadioButton)?.Tag is string tag && Enum.TryParse<MetricaResumo>(tag, out var metrica))
            {
                AtualizarGrafico(metrica);
            }
        }

        private void AtualizarGrafico(MetricaResumo metrica)
        {
            var linhas = RelatorioResumoRepositorioTemporario.Linhas;

            var maxValor = linhas.Count == 0 ? 0 : linhas.Max(l => l.ValorDaMetrica(metrica));
            if (maxValor <= 0) maxValor = 1;

            // Barras
            var azul = new SolidColorBrush(Color.FromRgb(0x12, 0x96, 0xF3));

            ListaBarras.Items.Clear();
            foreach (var linha in linhas)
            {
                var valor = linha.ValorDaMetrica(metrica);
                var alturaBarra = (double)(valor / maxValor) * AlturaGraficoPx;
                if (alturaBarra < 2) alturaBarra = 2;

                var barra = new Border
                {
                    Width = 28,
                    Height = alturaBarra,
                    Background = azul,
                    CornerRadius = new CornerRadius(3, 3, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    ToolTip = FormatarValor(valor, metrica)
                };

                ListaBarras.Items.Add(barra);
            }

            // Rótulos do eixo X (horas)
            ListaRotulosHora.ItemsSource = linhas.Select(l => l.Hora).ToList();

            // Eixo Y (5 marcações, de cima para baixo)
            PainelEixoY.Children.Clear();
            for (var i = 4; i >= 0; i--)
            {
                var valorMarcacao = maxValor * i / 4m;

                var texto = new TextBlock
                {
                    Text = FormatarValorEixo(valorMarcacao, metrica),
                    FontSize = 11,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88)),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Height = AlturaGraficoPx / 4
                };

                PainelEixoY.Children.Add(texto);
            }
        }

        private static string FormatarValor(decimal valor, MetricaResumo metrica)
        {
            return metrica == MetricaResumo.QuantVendas
                ? valor.ToString("0")
                : valor.ToString("C2", new CultureInfo("pt-BR"));
        }

        private static string FormatarValorEixo(decimal valor, MetricaResumo metrica)
        {
            return metrica == MetricaResumo.QuantVendas
                ? Math.Round(valor).ToString("0")
                : valor.ToString("N0", new CultureInfo("pt-BR"));
        }

        // ===================== FILTROS DO TOPO =====================

        // ===================== FILTRO DE PERÍODO =====================

        /// <summary>
        /// Seleciona um período programaticamente (usado quando se chega aqui pelo
        /// Dashboard, clicando em um card como "Vendas da Semana").
        /// </summary>
        public void SelecionarPeriodo(string tag)
        {
            var texto = tag switch
            {
                "Hoje" => "Hoje",
                "Semana" => "Últimos 7 dias",
                "Mes" => "Últimos 30 dias",
                _ => null
            };

            if (texto != null)
            {
                TxtPeriodoSelecionado.Text = texto;

                // TODO: assim que existir venda real gravada, refazer a consulta no MySQL
                // filtrando pelo período e recarregar RelatorioResumoRepositorioTemporario.Linhas.
            }
        }

        private void BtnFiltroPeriodo_Click(object sender, RoutedEventArgs e)
        {
            MenuPeriodo.PlacementTarget = BtnFiltroPeriodo;
            MenuPeriodo.IsOpen = true;
        }

        private void FiltroPeriodo_Click(object sender, RoutedEventArgs e)
        {
            var item = sender as MenuItem;
            var tag = item?.Tag as string;

            if (tag == "Escolher")
            {
                var janela = new EscolherPeriodoWindow
                {
                    Owner = Window.GetWindow(this)
                };

                var resultado = janela.ShowDialog();

                if (resultado == true && janela.DataInicio.HasValue && janela.DataFim.HasValue)
                {
                    var cultura = new CultureInfo("pt-BR");
                    TxtPeriodoSelecionado.Text = $"{janela.DataInicio.Value:dd/MM/yyyy} - {janela.DataFim.Value:dd/MM/yyyy}";

                    // TODO: refazer a consulta no MySQL filtrando pelo período escolhido
                    // e recarregar RelatorioResumoRepositorioTemporario.Linhas de acordo.
                }

                return;
            }

            var texto = (item?.Header as string)?.Replace("✓ ", "");
            TxtPeriodoSelecionado.Text = texto;

            // TODO: refazer a consulta no MySQL filtrando pelo período escolhido
            // e recarregar RelatorioResumoRepositorioTemporario.Linhas de acordo.
        }
    }
}
