using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Papelaria
{
    public partial class RelPorProdutoView : UserControl
    {
        private static readonly CultureInfo PtBr = new CultureInfo("pt-BR");

        private List<RelProdutoLinha> _linhas = new List<RelProdutoLinha>();

        public RelPorProdutoView()
        {
            InitializeComponent();

            Filtro.Selecionar(PeriodoFiltroRel.Ultimos30);
            Filtro.PeriodoAlterado += (s, e) => Recarregar();

            Loaded += (s, e) => Recarregar();
        }

        private void Recarregar()
        {
            var (inicio, fim) = Filtro.Intervalo;

            try
            {
                _linhas = RelDados.PorProduto(inicio, fim);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Relatório por Produto: falha ao ler vendas: " + ex);
                MessageBox.Show("Não foi possível ler as vendas do banco de dados.\n\n" + ex.Message,
                    "Erro no relatório", MessageBoxButton.OK, MessageBoxImage.Warning);
                _linhas = new List<RelProdutoLinha>();
            }

            AplicarBusca();
        }

        private void TxtBusca_TextChanged(object sender, TextChangedEventArgs e)
        {
            AplicarBusca();
        }

        private void AplicarBusca()
        {
            var termo = TxtBusca?.Text?.Trim() ?? string.Empty;

            IEnumerable<RelProdutoLinha> lista = _linhas;

            if (termo.Length > 0)
            {
                lista = lista.Where(l =>
                    (l.Nome != null && l.Nome.IndexOf(termo, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (l.Codigo != null && l.Codigo.IndexOf(termo, StringComparison.OrdinalIgnoreCase) >= 0));
            }

            var exibidas = lista.ToList();
            GridProdutos.ItemsSource = exibidas;

            TxtTotalQtd.Text = exibidas.Sum(l => l.Quantidade).ToString("N0", PtBr);
            TxtTotalFaturamento.Text = exibidas.Sum(l => l.Faturamento).ToString("C2", PtBr);

            // Produto sem custo cadastrado não entra no lucro total (senão a venda inteira viraria "lucro").
            TxtTotalLucro.Text = exibidas.Where(l => !l.SemCusto).Sum(l => l.Lucro).ToString("C2", PtBr);
        }
    }
}
