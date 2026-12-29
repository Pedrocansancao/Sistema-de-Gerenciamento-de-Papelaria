using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Papelaria
{
    /// <summary>Uma linha da tabela de Meios de Pagamento.</summary>
    public class LinhaMeioPagamento
    {
        public string Meio { get; set; }
        public decimal SaldoInicial { get; set; }
        public decimal Vendas { get; set; }
        public decimal Devolucoes { get; set; }
        public decimal PagtoCp { get; set; }
        public decimal Sangria { get; set; }
        public decimal Suprimento { get; set; }
        public decimal Total => SaldoInicial + Vendas - Devolucoes - PagtoCp + Sangria + Suprimento;
    }

    /// <summary>Uma linha da tabela "Valores recebidos" (quanto entrou em cada forma de pagamento nas vendas).</summary>
    public class LinhaRecebidoPorMeio
    {
        public string Meio { get; set; }
        public decimal Valor { get; set; }
    }

    /// <summary>Uma linha da tabela de Movimentação de Estoque (um produto).</summary>
    public class LinhaMovimentacaoEstoque
    {
        public string Codigo { get; set; }
        public string Produto { get; set; }

        /// <summary>Unidades que saíram do estoque nas vendas deste caixa.</summary>
        public int Vendido { get; set; }

        /// <summary>Unidades que voltaram ao estoque por devolução neste caixa.</summary>
        public int Devolvido { get; set; }

        /// <summary>Variação líquida no estoque: positivo = entrou mais do que saiu.</summary>
        public int Saldo => Devolvido - Vendido;
    }

    public partial class CaixaRelatorioWindow : Window
    {
        private static readonly CultureInfo Pt = new CultureInfo("pt-BR");
        private static readonly string[] OrdemMeios = { "Dinheiro", "Cartão de Crédito", "Cartão de Débito", "Pix" };

        private readonly CaixaFechado _caixaFechado;

        /// <summary>Uma linha do extrato do caixa (venda, devolução, sangria ou suprimento).</summary>
        private sealed class Lancamento
        {
            public string Tipo { get; set; }
            public int? VendaId { get; set; }
            public string Descricao { get; set; }
            public string MeioPagamento { get; set; }
            public decimal TotalFinal { get; set; }
            public decimal Desconto { get; set; }
        }

        private List<Lancamento> _lancamentos = new List<Lancamento>();
        private decimal _saldoInicial;
        private int? _numeroCaixa;
        private DateTime? _abertura;
        private string _erroCarga;

        /// <summary>Uso atual: relatório do caixa que está aberto agora ("Ver Total").</summary>
        public CaixaRelatorioWindow() : this(null)
        {
        }

        /// <summary>Uso novo: relatório de um caixa já fechado do histórico ("Ver Detalhes").
        /// Passe null para continuar mostrando o caixa atual.</summary>
        public CaixaRelatorioWindow(CaixaFechado caixaFechado)
        {
            InitializeComponent();

            _caixaFechado = caixaFechado;

            CarregarLancamentos();
            MontarCabecalho();
            CalcularResumoFinanceiro();
            CalcularMeiosPagamento();
            CalcularMovimentacaoEstoque();
        }

        // ===================== DADOS DO CAIXA =====================

        private static SolidColorBrush Cor(string hex) => (SolidColorBrush)new BrushConverter().ConvertFromString(hex);

        private static string NomeMeio(string meio) => string.IsNullOrWhiteSpace(meio) ? "Não informado" : meio.Trim();

        private static int PosicaoMeio(string meio)
        {
            var i = Array.IndexOf(OrdemMeios, meio);
            return i < 0 ? 99 : i;
        }

        /// <summary>Carrega o extrato do caixa: do caixa aberto vem da memória; de um caixa já fechado, do banco.</summary>
        private void CarregarLancamentos()
        {
            try
            {
                if (_caixaFechado != null)
                {
                    _numeroCaixa = _caixaFechado.Numero;
                    _abertura = _caixaFechado.Abertura;
                    _saldoInicial = _caixaFechado.SaldoInicial;

                    using var contexto = new PapelariaDb.PapelariaContext();

                    var caixa = contexto.Caixas.FirstOrDefault(c => c.Numero == _caixaFechado.Numero);

                    if (caixa != null)
                    {
                        _lancamentos = contexto.CaixaTransacoes
                            .Where(t => t.CaixaId == caixa.Id)
                            .Select(t => new { t.Tipo, t.VendaId, t.Descricao, t.MeioPagamento, t.TotalFinal, t.Desconto })
                            .ToList()
                            .Select(t => new Lancamento
                            {
                                Tipo = t.Tipo,
                                VendaId = (int?)t.VendaId,
                                Descricao = t.Descricao,
                                MeioPagamento = t.MeioPagamento,
                                TotalFinal = t.TotalFinal,
                                Desconto = t.Desconto
                            })
                            .ToList();
                    }
                }
                else
                {
                    // O saldo inicial é o que foi informado em "Abrir Caixa" (antes aparecia sempre zerado).
                    var aberto = CaixaRepositorioTemporario.DadosCaixaAberto();

                    _numeroCaixa = aberto?.Numero;
                    _abertura = aberto?.Abertura;
                    _saldoInicial = aberto?.SaldoInicial ?? 0m;

                    _lancamentos = CaixaRepositorioTemporario.Transacoes
                        .Select(t => new Lancamento
                        {
                            Tipo = t.Tipo,
                            VendaId = (int?)t.VendaId,
                            Descricao = t.Descricao,
                            MeioPagamento = t.MeioPagamento,
                            TotalFinal = t.TotalFinal,
                            Desconto = t.Desconto
                        })
                        .ToList();
                }
            }
            catch (Exception ex)
            {
                _lancamentos = new List<Lancamento>();
                _erroCarga = "Não foi possível ler todos os dados do caixa: " + (ex.InnerException?.Message ?? ex.Message);
            }
        }

        private void MontarCabecalho()
        {
            if (_caixaFechado != null)
            {
                TxtTituloJanela.Text = $"Caixa nº {_caixaFechado.Numero}";
                TxtSubtituloJanela.Text =
                    $"Aberto em {_caixaFechado.Abertura.ToString("dd/MM/yyyy 'às' HH:mm", Pt)}   •   " +
                    $"Fechado em {_caixaFechado.Fechamento.ToString("dd/MM/yyyy 'às' HH:mm", Pt)}";

                TxtStatusCaixa.Text = "FECHADO";
                TxtStatusCaixa.Foreground = Cor("#475569");
                BadgeStatus.Background = Cor("#E2E8F0");

                PainelFechamento.Visibility = Visibility.Visible;
                TxtRodapeInfo.Text = "Valores consolidados no fechamento deste caixa.";
            }
            else
            {
                TxtTituloJanela.Text = _numeroCaixa.HasValue ? $"Caixa nº {_numeroCaixa.Value}" : "Caixa";

                TxtSubtituloJanela.Text = _abertura.HasValue
                    ? $"Aberto em {_abertura.Value.ToString("dd/MM/yyyy 'às' HH:mm", Pt)}   •   em andamento"
                    : $"Caixa de {DateTime.Now.ToString("dd/MM/yyyy", Pt)}";

                TxtStatusCaixa.Text = "ABERTO";
                TxtStatusCaixa.Foreground = Cor("#047857");
                BadgeStatus.Background = Cor("#D1FAE5");

                PainelFechamento.Visibility = Visibility.Collapsed;
                TxtRodapeInfo.Text = "Os valores mudam conforme vendas, devoluções e movimentações são lançadas no caixa.";
            }

            if (_erroCarga != null)
            {
                TxtRodapeInfo.Text = _erroCarga;
                TxtRodapeInfo.Foreground = Cor("#B91C1C");
            }
        }

        // ===================== RESUMO FINANCEIRO =====================

        private void CalcularResumoFinanceiro()
        {
            decimal vendas, dinheiroAdicionado, dinheiroRetirado, descontos, devolucoes, saldoInicial, saldoFinal;

            if (_caixaFechado != null)
            {
                // Caixa já fechado: usa os valores consolidados salvos no fechamento.
                vendas = _caixaFechado.Total;
                dinheiroAdicionado = _caixaFechado.ValorAdicionado;
                dinheiroRetirado = _caixaFechado.ValorRetirado;
                descontos = _caixaFechado.DescontosConcedidos;
                saldoInicial = _caixaFechado.SaldoInicial;
                saldoFinal = _caixaFechado.SaldoFinal;

                // O histórico guarda só o saldo final (que já desconta as devoluções). Então o que
                // foi devolvido é o que "sumiu" entre as somas e o saldo final.
                devolucoes = Math.Max(0m, saldoInicial + vendas + dinheiroAdicionado - dinheiroRetirado - saldoFinal);

                TxtSaldoInformado.Text = _caixaFechado.SaldoFinalInformado.ToString("C2", Pt);
                MontarQuebraDeCaixa(_caixaFechado.QuebraCaixa);
            }
            else
            {
                // Caixa aberto: mesma conta que o fechamento do caixa faz, a partir do extrato.
                vendas = _lancamentos.Where(l => l.Tipo == "Venda").Sum(l => l.TotalFinal);
                dinheiroAdicionado = _lancamentos.Where(l => l.Tipo == "Suprimento de Caixa").Sum(l => l.TotalFinal);
                dinheiroRetirado = _lancamentos.Where(l => l.Tipo == "Sangria de Caixa").Sum(l => -l.TotalFinal);
                devolucoes = _lancamentos.Where(l => l.Tipo == "Devolução").Sum(l => -l.TotalFinal);
                descontos = _lancamentos.Where(l => l.Tipo == "Venda").Sum(l => l.Desconto);

                saldoInicial = _saldoInicial;
                saldoFinal = saldoInicial + vendas + dinheiroAdicionado - dinheiroRetirado - devolucoes;
            }

            // Cartões do topo
            TxtCardVendas.Text = vendas.ToString("C2", Pt);
            TxtCardDescontos.Text = descontos.ToString("C2", Pt);
            TxtCardDevolucoes.Text = devolucoes.ToString("C2", Pt);
            TxtCardSaldoFinal.Text = saldoFinal.ToString("C2", Pt);

            // Valores recebidos por forma de pagamento
            GridRecebidosPorMeio.ItemsSource = _lancamentos
                .Where(l => l.Tipo == "Venda")
                .GroupBy(l => NomeMeio(l.MeioPagamento))
                .Select(g => new LinhaRecebidoPorMeio { Meio = g.Key, Valor = g.Sum(l => l.TotalFinal) })
                .OrderBy(l => PosicaoMeio(l.Meio))
                .ThenBy(l => l.Meio)
                .ToList();

            TxtTotalRecebido.Text = vendas.ToString("C2", Pt);

            // A conta, passo a passo
            TxtSaldoInicial.Text = saldoInicial.ToString("C2", Pt);
            TxtSaldoValoresRecebidos.Text = vendas.ToString("C2", Pt);
            TxtDinheiroAdicionado.Text = dinheiroAdicionado.ToString("C2", Pt);
            TxtDinheiroRetirado.Text = dinheiroRetirado.ToString("C2", Pt);
            TxtSaldoDevolucoes.Text = devolucoes.ToString("C2", Pt);
            TxtSaldoFinal.Text = saldoFinal.ToString("C2", Pt);
        }

        /// <summary>Quebra de caixa = valor informado no fechamento menos o que o sistema calculou.
        /// Positivo = sobrou dinheiro; negativo = faltou dinheiro; zero = bateu certinho.</summary>
        private void MontarQuebraDeCaixa(decimal quebra)
        {
            TxtQuebraCaixa.Text = quebra.ToString("C2", Pt);

            if (quebra == 0m)
            {
                TxtRotuloQuebra.Text = "Quebra de caixa (conferiu certinho)";
                BoxQuebra.Background = Cor("#ECFDF5");
                BoxQuebra.BorderBrush = Cor("#A7F3D0");
                TxtRotuloQuebra.Foreground = Cor("#047857");
                TxtQuebraCaixa.Foreground = Cor("#047857");
            }
            else
            {
                TxtRotuloQuebra.Text = quebra > 0m ? "Quebra de caixa (sobrou dinheiro)" : "Quebra de caixa (faltou dinheiro)";
                BoxQuebra.Background = Cor("#FDEDEE");
                BoxQuebra.BorderBrush = Cor("#F5B5B9");
                TxtRotuloQuebra.Foreground = Cor("#B91C1C");
                TxtQuebraCaixa.Foreground = Cor("#B91C1C");
            }
        }

        // ===================== MEIOS DE PAGAMENTO =====================

        private void CalcularMeiosPagamento()
        {
            var meios = _lancamentos
                .Select(l => NomeMeio(l.MeioPagamento))
                .Distinct()
                .ToList();

            // O saldo inicial é dinheiro: se existir, a linha "Dinheiro" precisa aparecer.
            if (!meios.Contains("Dinheiro") && (_saldoInicial != 0m || meios.Count == 0))
                meios.Add("Dinheiro");

            meios = meios.OrderBy(PosicaoMeio).ThenBy(m => m).ToList();

            var linhas = new List<LinhaMeioPagamento>();

            foreach (var meio in meios)
            {
                var doMeio = _lancamentos.Where(l => NomeMeio(l.MeioPagamento) == meio).ToList();

                linhas.Add(new LinhaMeioPagamento
                {
                    Meio = meio,
                    SaldoInicial = meio == "Dinheiro" ? _saldoInicial : 0m,
                    Vendas = doMeio.Where(l => l.Tipo == "Venda").Sum(l => l.TotalFinal),
                    Devolucoes = doMeio.Where(l => l.Tipo == "Devolução").Sum(l => -l.TotalFinal),
                    Sangria = doMeio.Where(l => l.Tipo == "Sangria de Caixa").Sum(l => l.TotalFinal),
                    Suprimento = doMeio.Where(l => l.Tipo == "Suprimento de Caixa").Sum(l => l.TotalFinal)
                });
            }

            linhas.Add(new LinhaMeioPagamento
            {
                Meio = "TOTAL",
                SaldoInicial = linhas.Sum(l => l.SaldoInicial),
                Vendas = linhas.Sum(l => l.Vendas),
                Devolucoes = linhas.Sum(l => l.Devolucoes),
                PagtoCp = linhas.Sum(l => l.PagtoCp),
                Sangria = linhas.Sum(l => l.Sangria),
                Suprimento = linhas.Sum(l => l.Suprimento)
            });

            GridMeiosPagamento.ItemsSource = new ObservableCollection<LinhaMeioPagamento>(linhas);

            TxtObsTroco.Text =
                "* O saldo inicial do caixa é considerado em Dinheiro. A coluna \"Pagto CP\" (pagamento de contas) " +
                "ainda não é preenchida pelo sistema. Sangria aparece negativa porque é dinheiro que saiu do caixa.";
        }

        // ===================== MOVIMENTAÇÃO DE ESTOQUE =====================

        private void CalcularMovimentacaoEstoque()
        {
            try
            {
                using var contexto = new PapelariaDb.PapelariaContext();

                var linhas = new Dictionary<string, LinhaMovimentacaoEstoque>(StringComparer.OrdinalIgnoreCase);

                LinhaMovimentacaoEstoque Obter(string nome, string codigo)
                {
                    nome = string.IsNullOrWhiteSpace(nome) ? "(sem nome)" : nome.Trim();

                    if (!linhas.TryGetValue(nome, out var linha))
                    {
                        linha = new LinhaMovimentacaoEstoque { Produto = nome, Codigo = codigo };
                        linhas[nome] = linha;
                    }
                    else if (string.IsNullOrWhiteSpace(linha.Codigo))
                    {
                        linha.Codigo = codigo;
                    }

                    return linha;
                }

                // ---- Saídas: itens das vendas lançadas neste caixa ----
                var vendaIds = _lancamentos
                    .Where(l => l.Tipo == "Venda" && l.VendaId.GetValueOrDefault() > 0)
                    .Select(l => l.VendaId.Value)
                    .Distinct()
                    .ToList();

                var vendidos = contexto.ItensVenda
                    .Where(i => vendaIds.Contains(i.VendaId))
                    .Select(i => new { i.Produto.Codigo, i.Produto.Nome, i.Quantidade })
                    .ToList();

                foreach (var item in vendidos)
                    Obter(item.Nome, item.Codigo).Vendido += item.Quantidade;

                // ---- Entradas: produtos devolvidos (vem na descrição da saída "Devolução" do caixa) ----
                var codigosPorNome = contexto.Produtos
                    .Select(p => new { p.Nome, p.Codigo })
                    .ToList();

                var devolucoesSemDetalhe = 0;

                foreach (var devolucao in _lancamentos.Where(l => l.Tipo == "Devolução"))
                {
                    if (!TentarLerItensDevolucao(devolucao.Descricao, out var itensDevolvidos))
                    {
                        devolucoesSemDetalhe++;
                        continue;
                    }

                    foreach (var (quantidade, nome) in itensDevolvidos)
                    {
                        var codigo = codigosPorNome
                            .FirstOrDefault(p => string.Equals(p.Nome, nome, StringComparison.OrdinalIgnoreCase))?.Codigo;

                        Obter(nome, codigo).Devolvido += quantidade;
                    }
                }

                // ---- Monta a tabela (ordem alfabética + linha de total) ----
                var lista = linhas.Values.OrderBy(l => l.Produto).ToList();

                if (lista.Count > 0)
                {
                    lista.Add(new LinhaMovimentacaoEstoque
                    {
                        Produto = "TOTAL",
                        Vendido = lista.Sum(l => l.Vendido),
                        Devolvido = lista.Sum(l => l.Devolvido)
                    });
                }

                GridMovimentacaoEstoque.ItemsSource = new ObservableCollection<LinhaMovimentacaoEstoque>(lista);

                var obs = lista.Count == 0
                    ? "Nenhuma venda ou devolução com produtos neste caixa."
                    : "Mostra, produto a produto, quanto saiu do estoque nas vendas e quanto voltou nas devoluções durante " +
                      "este caixa. Vendas canceladas não aparecem (o estoque delas já voltou). Ajustes feitos direto no campo " +
                      "\"Estoque Atual\" da tela de Estoque não entram aqui.";

                if (devolucoesSemDetalhe > 0)
                {
                    obs += $" {devolucoesSemDetalhe} devolução(ões) antiga(s) foram registradas sem o detalhe dos produtos " +
                           "e por isso não aparecem na tabela.";
                }

                TxtObsMovimentacaoEstoque.Text = obs;
            }
            catch (Exception ex)
            {
                GridMovimentacaoEstoque.ItemsSource = null;
                TxtObsMovimentacaoEstoque.Text =
                    "Não foi possível calcular a movimentação de estoque: " + (ex.InnerException?.Message ?? ex.Message);
            }
        }

        /// <summary>
        /// Lê os produtos devolvidos da descrição da saída "Devolução" do caixa.
        /// Formato: "Devolução da venda #16 | 1x TESTE; 2x CANETA | motivo: ..." (o motivo é opcional).
        /// Devolve false para devoluções antigas, que não tinham esse detalhe.
        /// </summary>
        private static bool TentarLerItensDevolucao(string descricao, out List<(int Quantidade, string Nome)> itens)
        {
            itens = new List<(int Quantidade, string Nome)>();

            if (string.IsNullOrWhiteSpace(descricao))
                return false;

            var partes = descricao.Split(new[] { " | " }, 3, StringSplitOptions.None);

            if (partes.Length < 2)
                return false;

            foreach (var texto in partes[1].Split(new[] { "; " }, StringSplitOptions.RemoveEmptyEntries))
            {
                var m = Regex.Match(texto.Trim(), @"^(\d+)x (.+)$");

                if (!m.Success)
                {
                    itens.Clear();
                    return false;
                }

                itens.Add((int.Parse(m.Groups[1].Value), m.Groups[2].Value.Trim()));
            }

            return itens.Count > 0;
        }

        // ===================== ABAS / FECHAR =====================

        private void Aba_Click(object sender, RoutedEventArgs e)
        {
            var azul = Cor("#1296F3");
            var transparente = Brushes.Transparent;
            var escuro = Cor("#0F172A");
            var cinza = Cor("#64748B");

            PainelResumoFinanceiro.Visibility = Visibility.Collapsed;
            PainelMeiosPagamento.Visibility = Visibility.Collapsed;
            PainelMovimentacaoEstoque.Visibility = Visibility.Collapsed;

            IndicadorResumoFinanceiro.Background = transparente;
            IndicadorMeiosPagamento.Background = transparente;
            IndicadorMovimentacaoEstoque.Background = transparente;

            TabResumoFinanceiro.Foreground = cinza;
            TabMeiosPagamento.Foreground = cinza;
            TabMovimentacaoEstoque.Foreground = cinza;

            TabResumoFinanceiro.FontWeight = FontWeights.SemiBold;
            TabMeiosPagamento.FontWeight = FontWeights.SemiBold;
            TabMovimentacaoEstoque.FontWeight = FontWeights.SemiBold;

            if (sender == TabResumoFinanceiro)
            {
                PainelResumoFinanceiro.Visibility = Visibility.Visible;
                IndicadorResumoFinanceiro.Background = azul;
                TabResumoFinanceiro.Foreground = escuro;
                TabResumoFinanceiro.FontWeight = FontWeights.Bold;
            }
            else if (sender == TabMeiosPagamento)
            {
                PainelMeiosPagamento.Visibility = Visibility.Visible;
                IndicadorMeiosPagamento.Background = azul;
                TabMeiosPagamento.Foreground = escuro;
                TabMeiosPagamento.FontWeight = FontWeights.Bold;
            }
            else
            {
                PainelMovimentacaoEstoque.Visibility = Visibility.Visible;
                IndicadorMovimentacaoEstoque.Background = azul;
                TabMovimentacaoEstoque.Foreground = escuro;
                TabMovimentacaoEstoque.FontWeight = FontWeights.Bold;
            }
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
                Close();
        }
    }
}
