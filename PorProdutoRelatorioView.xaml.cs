using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Papelaria
{
    public partial class PorProdutoRelatorioView : UserControl
    {
        private readonly ObservableCollection<ProdutoVendido> _produtosFiltrados = new ObservableCollection<ProdutoVendido>();

        public PorProdutoRelatorioView()
        {
            InitializeComponent();

            GridProdutos.ItemsSource = _produtosFiltrados;

            AtualizarLista();
        }

        private void AtualizarLista()
        {
            AplicarFiltro(TxtBusca?.Text ?? string.Empty);
        }

        private void AplicarFiltro(string termo)
        {
            _produtosFiltrados.Clear();

            // TODO: os dados de RelatorioPorProdutoRepositorioTemporario são fixos
            // (exemplo). Quando o módulo de Vendas gravar de verdade no MySQL, essa
            // consulta deve trazer só os produtos vendidos dentro do período escolhido
            // no filtro acima (agrupando por dia quando o período for "Hoje"/"Ontem",
            // ou por mês quando o período for maior, como "Este Ano").
            IEnumerable<ProdutoVendido> lista = RelatorioPorProdutoRepositorioTemporario.Linhas
                .OrderByDescending(p => p.Faturamento);

            if (!string.IsNullOrWhiteSpace(termo))
            {
                lista = lista.Where(p =>
                    (p.Produto != null && p.Produto.ToLower().Contains(termo.ToLower())) ||
                    (p.Categoria != null && p.Categoria.ToLower().Contains(termo.ToLower())));
            }

            foreach (var produto in lista)
                _produtosFiltrados.Add(produto);

            var cultura = new CultureInfo("pt-BR");
            TxtQtdProdutos.Text = _produtosFiltrados.Count.ToString();
            TxtQtdUnidades.Text = _produtosFiltrados.Sum(p => p.QtdVendida).ToString();
            TxtFaturamentoTotal.Text = _produtosFiltrados.Sum(p => p.Faturamento).ToString("C2", cultura);
            TxtLucroTotal.Text = _produtosFiltrados.Sum(p => p.LucroBruto).ToString("C2", cultura);
        }

        private void TxtBusca_TextChanged(object sender, TextChangedEventArgs e)
        {
            AplicarFiltro(TxtBusca.Text);
        }

        // ===================== FILTRO DE PERÍODO =====================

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
                    TxtPeriodoSelecionado.Text = $"{janela.DataInicio.Value:dd/MM/yyyy} - {janela.DataFim.Value:dd/MM/yyyy}";
                    AtualizarLista();
                }

                return;
            }

            TxtPeriodoSelecionado.Text = item?.Header as string;

            // TODO: quando existir venda real gravada, trocar a granularidade da consulta
            // aqui: períodos de 1 dia (Hoje/Ontem) agrupam por dia, períodos maiores
            // (Últimos 30 dias, Este Ano etc.) agrupam por mês.
            AtualizarLista();
        }
    }
}
