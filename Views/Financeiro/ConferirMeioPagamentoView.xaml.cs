using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace Papelaria
{
    /// <summary>Uma linha da tabela "Conferir Meio de Pagamento".</summary>
    public class LinhaConferirMeio
    {
        public string Nome { get; set; }
        public decimal Vendas { get; set; }
        public decimal Devolucoes { get; set; }
        public decimal PagtoCp { get; set; }
        public decimal Sangria { get; set; }
        public decimal Suprimento { get; set; }

        /// <summary>Preenchida só no Dinheiro, quando houve troco.</summary>
        public string Nota { get; set; }

        public decimal Total => Vendas + Devolucoes + PagtoCp + Sangria + Suprimento;

        public string NomeExibicao => string.IsNullOrEmpty(Nota) ? Nome : "* " + Nome;
        public Visibility NotaVisibilidade => string.IsNullOrEmpty(Nota) ? Visibility.Collapsed : Visibility.Visible;

        public string VendasTxt => ConferirMeioPagamentoView.Moeda(Vendas);
        public string DevolucoesTxt => ConferirMeioPagamentoView.Moeda(Devolucoes);
        public string PagtoCpTxt => ConferirMeioPagamentoView.Moeda(PagtoCp);
        public string SangriaTxt => ConferirMeioPagamentoView.Moeda(Sangria);
        public string SuprimentoTxt => ConferirMeioPagamentoView.Moeda(Suprimento);
        public string TotalTxt => ConferirMeioPagamentoView.Moeda(Total, mostrarZero: true);
    }

    public partial class ConferirMeioPagamentoView : UserControl
    {
        private enum Periodo { Todo, Hoje, Ontem, Ultimos7, Ultimos30, Ultimos90, EsteAno, Personalizado }

        private static readonly CultureInfo PtBr = new CultureInfo("pt-BR");
        private static readonly string[] MesesAbrev = { "Jan", "Fev", "Mar", "Abr", "Mai", "Jun", "Jul", "Ago", "Set", "Out", "Nov", "Dez" };

        // Ordem em que os meios aparecem; qualquer meio fora desta lista vem depois, em ordem alfabética.
        private static readonly string[] OrdemMeios = { "Dinheiro", "Cartão de Crédito", "Cartão de Débito", "Cheque", "PIX" };

        private Periodo _periodo = Periodo.Ultimos7;
        private DateTime _inicioPersonalizado = DateTime.Today;
        private DateTime _fimPersonalizado = DateTime.Today;

        public ConferirMeioPagamentoView()
        {
            InitializeComponent();
            ConstruirMenu();
            AtualizarRotulo();
        }

        // ===================== FORMATAÇÃO =====================

        /// <summary>"R$ 1.535,10" / "-R$ 42,00". Zero vira vazio (como no modelo), exceto se mostrarZero.</summary>
        public static string Moeda(decimal valor, bool mostrarZero = false)
        {
            if (valor == 0m && !mostrarZero) return "";
            return (valor < 0 ? "-" : "") + Math.Abs(valor).ToString("C2", PtBr);
        }

        // ===================== FILTRO DE PERÍODO =====================

        private (DateTime? Inicio, DateTime? Fim) CalcularIntervalo()
        {
            var hoje = DateTime.Today;

            return _periodo switch
            {
                Periodo.Todo => Par(null, null),
                Periodo.Hoje => Par(hoje, hoje),
                Periodo.Ontem => Par(hoje.AddDays(-1), hoje.AddDays(-1)),
                Periodo.Ultimos7 => Par(hoje.AddDays(-7), hoje),
                Periodo.Ultimos30 => Par(hoje.AddDays(-30), hoje),
                Periodo.Ultimos90 => Par(hoje.AddDays(-90), hoje),
                Periodo.EsteAno => Par(new DateTime(hoje.Year, 1, 1), hoje),
                _ => Par(_inicioPersonalizado.Date, _fimPersonalizado.Date)
            };
        }

        private static (DateTime? Inicio, DateTime? Fim) Par(DateTime? inicio, DateTime? fim) => (inicio, fim);

        private static string DataCurta(DateTime d) => $"{d:dd} {MesesAbrev[d.Month - 1]} {d:yyyy}";

        private void AtualizarRotulo()
        {
            switch (_periodo)
            {
                case Periodo.Todo: TxtPeriodo.Text = "Todo Período"; break;
                case Periodo.Hoje: TxtPeriodo.Text = "Hoje"; break;
                case Periodo.Ontem: TxtPeriodo.Text = "Ontem"; break;
                default:
                    var (ini, fim) = CalcularIntervalo();
                    if (ini.Value.Date == fim.Value.Date)
                        TxtPeriodo.Text = DataCurta(ini.Value);
                    else if (ini.Value.Month == fim.Value.Month && ini.Value.Year == fim.Value.Year)
                        TxtPeriodo.Text = $"{ini:dd} à {DataCurta(fim.Value)}";
                    else
                        TxtPeriodo.Text = $"{DataCurta(ini.Value)} à {DataCurta(fim.Value)}";
                    break;
            }
        }

        private void ConstruirMenu()
        {
            MenuPeriodo.Children.Clear();

            AdicionarItemMenu("Todo Período", Periodo.Todo);
            MenuPeriodo.Children.Add(new System.Windows.Controls.Border
            {
                Height = 1,
                Background = System.Windows.Media.Brushes.Gainsboro,
                Margin = new Thickness(0, 4, 0, 4)
            });
            AdicionarItemMenu("Hoje", Periodo.Hoje);
            AdicionarItemMenu("Ontem", Periodo.Ontem);
            AdicionarItemMenu("Últimos 7 dias", Periodo.Ultimos7);
            AdicionarItemMenu("Últimos 30 dias", Periodo.Ultimos30);
            AdicionarItemMenu("Últimos 90 dias", Periodo.Ultimos90);
            AdicionarItemMenu("Este Ano", Periodo.EsteAno);
            MenuPeriodo.Children.Add(new System.Windows.Controls.Border
            {
                Height = 1,
                Background = System.Windows.Media.Brushes.Gainsboro,
                Margin = new Thickness(0, 4, 0, 4)
            });
            AdicionarItemMenu("Escolher Período", Periodo.Personalizado);
        }

        private void AdicionarItemMenu(string texto, Periodo periodo)
        {
            var marca = new TextBlock
            {
                Text = periodo == _periodo ? "✓" : "",
                Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x12, 0x96, 0xF3)),
                FontWeight = FontWeights.Bold,
                Width = 22
            };

            var linha = new StackPanel { Orientation = Orientation.Horizontal };
            linha.Children.Add(marca);
            linha.Children.Add(new TextBlock { Text = texto, FontSize = 14 });

            var botao = new Button
            {
                Content = linha,
                Tag = periodo,
                Style = (Style)FindResource("ItemMenuStyle")
            };
            botao.Click += ItemMenuPeriodo_Click;

            MenuPeriodo.Children.Add(botao);
        }

        private void BtnPeriodo_Click(object sender, RoutedEventArgs e)
        {
            ConstruirMenu(); // atualiza o ✓ do período atual
            PopupPeriodo.IsOpen = true;
        }

        private void ItemMenuPeriodo_Click(object sender, RoutedEventArgs e)
        {
            PopupPeriodo.IsOpen = false;

            if ((sender as Button)?.Tag is not Periodo escolhido)
                return;

            if (escolhido == Periodo.Personalizado)
            {
                var janela = new EscolherPeriodoMeiosWindow(_inicioPersonalizado, _fimPersonalizado)
                {
                    Owner = Window.GetWindow(this)
                };

                if (janela.ShowDialog() != true)
                    return;

                _inicioPersonalizado = janela.DataInicial;
                _fimPersonalizado = janela.DataFinal;
            }

            _periodo = escolhido;
            AtualizarRotulo();
            Recarregar();
        }

        // ===================== DADOS =====================

        // O meio de pagamento da venda pode vir gravado com o valor junto, ex.: "Dinheiro (R$ 1,00)".
        // O valor já aparece na coluna "Vendas", então aqui o nome fica só "Dinheiro" — assim também
        // "Dinheiro" e "Dinheiro (R$ 1,00)" caem na mesma linha da tabela.
        private static readonly Regex PadraoParteMeio =
            new Regex(@"(?<nome>[^,+;]+?)\s*\(R\$\s*(?<valor>[\d\.]*\d,\d{2})\)", RegexOptions.Compiled);

        private static readonly Regex PadraoValorNoNome = new Regex(@"\s*\(R\$[^)]*\)", RegexOptions.Compiled);

        private static IEnumerable<(string Tipo, string Meio, decimal Total, decimal Pago)> ExpandirMeio(
            string tipo, string meioBruto, decimal total, decimal pago)
        {
            var meio = (meioBruto ?? string.Empty).Trim();

            if (meio.Length == 0)
            {
                yield return (tipo, "Não informado", total, pago);
                yield break;
            }

            // Venda paga com mais de um meio (ex.: "Dinheiro (R$ 10,00) + Pix (R$ 5,00)"):
            // cada meio fica com o valor que ele mesmo pagou.
            var partes = PadraoParteMeio.Matches(meio);

            if (tipo == "Venda" && partes.Count >= 2)
            {
                foreach (Match parte in partes)
                {
                    var valor = decimal.Parse(parte.Groups["valor"].Value, NumberStyles.Number, PtBr);
                    yield return (tipo, parte.Groups["nome"].Value.Trim(), valor, valor);
                }

                yield break;
            }

            var nome = PadraoValorNoNome.Replace(meio, string.Empty).Trim();
            yield return (tipo, nome.Length > 0 ? nome : "Não informado", total, pago);
        }

        /// <summary>Lê as transações do período no banco e remonta a tabela.
        /// Chamado pelo CaixaView sempre que a aba é aberta.</summary>
        public void Recarregar()
        {
            var (inicio, fim) = CalcularIntervalo();

            List<(string Tipo, string Meio, decimal Total, decimal Pago)> transacoes;

            using (var contexto = new PapelariaDb.PapelariaContext())
            {
                var consulta = contexto.CaixaTransacoes.AsQueryable();

                if (inicio.HasValue)
                {
                    var ini = inicio.Value.Date;
                    consulta = consulta.Where(t => t.DataHora >= ini);
                }

                if (fim.HasValue)
                {
                    var limite = fim.Value.Date.AddDays(1);
                    consulta = consulta.Where(t => t.DataHora < limite);
                }

                transacoes = consulta
                    .Select(t => new { t.Tipo, t.MeioPagamento, t.TotalFinal, t.ValorPago })
                    .ToList()
                    .SelectMany(t => ExpandirMeio(t.Tipo ?? "", t.MeioPagamento, t.TotalFinal, t.ValorPago))
                    .ToList();
            }

            var linhas = new List<LinhaConferirMeio>();

            foreach (var grupo in transacoes.GroupBy(t => t.Meio, StringComparer.OrdinalIgnoreCase))
            {
                var vendas = grupo.Where(t => t.Tipo == "Venda").ToList();

                var linha = new LinhaConferirMeio
                {
                    Nome = grupo.Key,
                    Vendas = vendas.Sum(t => t.Total),
                    Sangria = grupo.Where(t => t.Tipo == "Sangria de Caixa").Sum(t => t.Total),
                    Suprimento = grupo.Where(t => t.Tipo == "Suprimento de Caixa").Sum(t => t.Total),

                    // TODO: confirmar como Troca/Devolução é gravada no caixa e ligar aqui.
                    Devolucoes = -Math.Abs(grupo
                        .Where(t => t.Tipo.StartsWith("Devolu", StringComparison.OrdinalIgnoreCase)
                                 || t.Tipo.StartsWith("Troca", StringComparison.OrdinalIgnoreCase))
                        .Sum(t => t.Total)),

                    // TODO: ligar aos pagamentos de Contas a Pagar feitos com dinheiro do caixa.
                    PagtoCp = 0m
                };

                // Troco: só no dinheiro. Recebido (ValorPago) menos o valor da venda (TotalFinal).
                if (string.Equals(grupo.Key, "Dinheiro", StringComparison.OrdinalIgnoreCase))
                {
                    var recebido = vendas.Sum(t => t.Pago);
                    var troco = vendas.Sum(t => Math.Max(t.Pago - t.Total, 0m));

                    if (troco > 0m)
                        linha.Nota = $"* Total recebido com vendas foi de {recebido.ToString("C2", PtBr)} mas houve troco de {troco.ToString("C2", PtBr)}.";
                }

                linhas.Add(linha);
            }

            linhas = linhas
                .OrderBy(l =>
                {
                    var i = Array.FindIndex(OrdemMeios, m => string.Equals(m, l.Nome, StringComparison.OrdinalIgnoreCase));
                    return i < 0 ? int.MaxValue : i;
                })
                .ThenBy(l => l.Nome)
                .ToList();

            ListaMeios.ItemsSource = linhas;

            var temDados = linhas.Count > 0;
            LinhaTotal.Visibility = temDados ? Visibility.Visible : Visibility.Collapsed;
            TxtSemDados.Visibility = temDados ? Visibility.Collapsed : Visibility.Visible;

            TxtTotalVendas.Text = Moeda(linhas.Sum(l => l.Vendas), true);
            TxtTotalDevolucoes.Text = Moeda(linhas.Sum(l => l.Devolucoes), true);
            TxtTotalPagtoCp.Text = Moeda(linhas.Sum(l => l.PagtoCp), true);
            TxtTotalSangria.Text = Moeda(linhas.Sum(l => l.Sangria), true);
            TxtTotalSuprimento.Text = Moeda(linhas.Sum(l => l.Suprimento), true);
            TxtTotalGeral.Text = Moeda(linhas.Sum(l => l.Total), true);
        }
    }
}
