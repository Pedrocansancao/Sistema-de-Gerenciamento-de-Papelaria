using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;

namespace Papelaria
{
    public partial class DashboardView : UserControl
    {
        private static readonly CultureInfo Cultura = new CultureInfo("pt-BR");

        /// <summary>Disparado quando o usuário clica em um cartão, com a Tag do destino (ex.: "Vendas", "Caixa").</summary>
        public event Action<string> NavegarSolicitado;

        public DashboardView()
        {
            InitializeComponent();

            // Recarrega os números toda vez que o Dashboard é exibido, assim ele reflete
            // o que foi cadastrado/vendido nas outras telas.
            Loaded += (s, e) => Atualizar();
        }

        /// <summary>Recalcula todos os cartões. Pode ser chamado de fora também.</summary>
        public void Atualizar()
        {
            TxtDataHoje.Text = DateTime.Today.ToString("dddd, dd 'de' MMMM 'de' yyyy", Cultura);

            CarregarVendas();
            CarregarCaixa();
            CarregarContasAPagar();
            CarregarProdutosDestaque();
            CarregarContadoresGerais();
            CarregarValidades();
        }

        private void CarregarValidades()
        {
            var atencao = ControleValidadeRepositorioTemporario.Itens.Where(v => v.PrecisaAtencao).ToList();
            var vencidos = atencao.Count(v => v.DiasParaVencimento < 0);

            TxtQtdValidade.Text = atencao.Count.ToString();
            TxtDetalheValidade.Text = vencidos > 0
                ? $"{vencidos} já vencido(s) • {atencao.Count - vencidos} a vencer em {ControleValidade.DiasDeAviso} dias"
                : $"vencem em até {ControleValidade.DiasDeAviso} dias";
        }

        private void Cartao_Click(object sender, MouseButtonEventArgs e)
        {
            if ((sender as Border)?.Tag is string destino)
            {
                // Abre o Estoque direto na aba Controle de Validade.
                if (destino == "Validade" && System.Windows.Window.GetWindow(this) is MainWindow principal)
                {
                    var estoque = new EstoqueView();
                    estoque.MostrarControleValidade();
                    principal.ContentArea.Content = estoque;
                    return;
                }

                NavegarSolicitado?.Invoke(destino);
            }
        }

        // ===================== VENDAS (Hoje / Semana / Mês) =====================

        private void CarregarVendas()
        {
            var hoje = DateTime.Today;
            var inicioSemana = hoje.AddDays(-7);
            var inicioMes = hoje.AddDays(-30);

            decimal totalHoje = 0m, totalSemana = 0m, totalMes = 0m;
            int qtdHoje = 0;

            try
            {
                // Lê direto do banco as vendas de TODOS os caixas (abertos ou fechados) dos últimos
                // 30 dias. Antes só olhava o caixa aberto agora, então vendas feitas num caixa já
                // fechado sumiam de "Hoje" e "Semana".
                using var contexto = new PapelariaDb.PapelariaContext();

                var vendas = contexto.CaixaTransacoes
                    .Where(t => (t.Tipo == "Venda" || t.Tipo == "Devolução") && t.DataHora >= inicioMes)
                    .Select(t => new { t.Tipo, t.DataHora, t.TotalFinal })
                    .ToList();

                var vendasHoje = vendas.Where(v => v.DataHora.Date == hoje).ToList();

                totalHoje = vendasHoje.Sum(v => v.TotalFinal);
                // As devoluções têm valor negativo, então já descontam dos totais acima;
                // mas só as vendas contam para o ticket médio.
                qtdHoje = vendasHoje.Count(v => v.Tipo == "Venda");
                totalSemana = vendas.Where(v => v.DataHora.Date >= inicioSemana).Sum(v => v.TotalFinal);
                totalMes = vendas.Sum(v => v.TotalFinal);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Dashboard: falha ao ler as vendas: " + ex);
            }

            TxtVendasHoje.Text = totalHoje.ToString("C2", Cultura);
            TxtVendasSemana.Text = totalSemana.ToString("C2", Cultura);
            TxtVendasMes.Text = totalMes.ToString("C2", Cultura);
            TxtTicketMedioHoje.Text = qtdHoje == 0
                ? 0m.ToString("C2", Cultura)
                : (totalHoje / qtdHoje).ToString("C2", Cultura);
        }

        // ===================== CAIXA =====================

        private void CarregarCaixa()
        {
            var saldo = CaixaRepositorioTemporario.SaldoAtual; // inclui o saldo inicial
            TxtSaldoCaixa.Text = saldo.ToString("C2", Cultura);
        }

        // ===================== CONTAS A PAGAR =====================

        private void CarregarContasAPagar()
        {
            var contas = ContasPagarRepositorioTemporario.Contas;

            var vencidas = contas.Where(c => c.Status == StatusContaPagar.Vencida).Sum(c => c.Valor);
            var aVencer = contas.Where(c => c.Status == StatusContaPagar.AVencer).Sum(c => c.Valor);

            TxtContasVencidas.Text = vencidas.ToString("C2", Cultura);
            TxtContasAVencer.Text = aVencer.ToString("C2", Cultura);
        }

        // ===================== PRODUTOS EM DESTAQUE =====================

        /// <summary>Mais vendido e mais lucrativo dos últimos 30 dias (mesmo período do card "Vendas do Mês"),
        /// lendo os itens das vendas concluídas direto do banco. Vendas canceladas ou devolvidas não contam.</summary>
        private void CarregarProdutosDestaque()
        {
            TxtProdutoMaisVendido.Text = "—";
            TxtProdutoMaisVendidoQtd.Text = string.Empty;
            TxtProdutoMaisLucrativo.Text = "—";
            TxtProdutoMaisLucrativoValor.Text = string.Empty;

            try
            {
                var inicio = DateTime.Today.AddDays(-30);

                using var contexto = new PapelariaDb.PapelariaContext();

                var itens = contexto.Vendas
                    .Where(v => v.Status == "Concluida" && v.DataHora >= inicio)
                    .SelectMany(v => v.Itens)
                    .Select(i => new
                    {
                        i.ProdutoId,
                        Nome = i.Produto.Nome,
                        i.Quantidade,
                        i.ValorUnitario,
                        i.Desconto,
                        Custo = i.Produto.PrecoCusto
                    })
                    .ToList();

                var produtos = itens
                    .GroupBy(i => i.ProdutoId)
                    .Select(g => new
                    {
                        Nome = g.First().Nome,
                        Custo = g.First().Custo,
                        QtdVendida = g.Sum(i => i.Quantidade),
                        // Lucro bruto = o que entrou (já sem o desconto do item) menos o custo das unidades vendidas.
                        Lucro = g.Sum(i => (i.ValorUnitario * i.Quantidade) - i.Desconto - (i.Custo * i.Quantidade))
                    })
                    .ToList();

                var maisVendido = produtos
                    .OrderByDescending(p => p.QtdVendida)
                    .ThenBy(p => p.Nome)
                    .FirstOrDefault();

                if (maisVendido != null)
                {
                    TxtProdutoMaisVendido.Text = maisVendido.Nome;
                    TxtProdutoMaisVendidoQtd.Text = $"{maisVendido.QtdVendida} unidades vendidas";
                }

                // Só entra na disputa do lucro quem tem preço de custo cadastrado; sem custo, o "lucro"
                // seria o valor inteiro da venda e enganaria.
                var maisLucrativo = produtos
                    .Where(p => p.Custo > 0)
                    .OrderByDescending(p => p.Lucro)
                    .ThenBy(p => p.Nome)
                    .FirstOrDefault();

                if (maisLucrativo != null)
                {
                    TxtProdutoMaisLucrativo.Text = maisLucrativo.Nome;
                    TxtProdutoMaisLucrativoValor.Text = $"{maisLucrativo.Lucro.ToString("C2", Cultura)} de lucro";
                }
                else if (produtos.Count > 0)
                {
                    TxtProdutoMaisLucrativoValor.Text = "cadastre o preço de custo dos produtos vendidos";
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Dashboard: falha ao calcular produtos em destaque: " + ex);
            }
        }

        // ===================== CONTADORES GERAIS =====================

        private void CarregarContadoresGerais()
        {
            // Produtos: usa a mesma lista já carregada do banco que a Estoque e a Venda usam.
            var produtos = ProdutosRepositorioTemporario.Produtos;

            TxtTotalProdutos.Text = produtos.Count(p => p.Disponivel > 0).ToString();
            // Cada produto tem o próprio limite (campo "Limites estoque" do cadastro).
            // Produto "Sem limite definido" nunca entra na contagem.
            TxtQtdEstoqueBaixo.Text = produtos.Count(p => p.EstoqueBaixo).ToString();

            // Clientes e fornecedores: contagem direta no banco.
            try
            {
                using var contexto = new PapelariaDb.PapelariaContext();

                TxtTotalClientes.Text = contexto.Set<PapelariaDb.Entidades.Cliente>().Count().ToString();
                TxtTotalFornecedores.Text = contexto.Set<PapelariaDb.Entidades.Fornecedor>().Count().ToString();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Dashboard: falha ao contar clientes/fornecedores: " + ex);
                TxtTotalClientes.Text = "—";
                TxtTotalFornecedores.Text = "—";
            }
        }
    }
}
