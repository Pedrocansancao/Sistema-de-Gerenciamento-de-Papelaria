using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Papelaria
{
    public partial class VendasView : UserControl
    {
        private VendaDetalhe _detalheAtual;

        public VendasView()
        {
            InitializeComponent();

            CarregarHistorico();
        }

        private bool _modoPorProduto;

        private void CarregarHistorico()
        {
            if (_modoPorProduto)
            {
                GridPorProduto.ItemsSource = VendasRepositorioTemporario.ListarPorProduto(apenasCaixaAtual: true);
                return;
            }

            GridHistorico.ItemsSource = VendasRepositorioTemporario.ListarResumo(apenasCaixaAtual: true)
                .Where(v => !v.Cancelada)
                .ToList();
        }

        /// <summary>Troca entre "Resumida" (uma linha por venda) e "Por Produto" (uma linha por item vendido).</summary>
        private void Visualizacao_Changed(object sender, RoutedEventArgs e)
        {
            // O Checked inicial dispara durante o InitializeComponent, antes de a tabela existir.
            if (GridPorProduto == null || RbPorProduto == null)
                return;

            _modoPorProduto = RbPorProduto.IsChecked == true;

            ScrollResumida.Visibility = _modoPorProduto ? Visibility.Collapsed : Visibility.Visible;
            ScrollPorProduto.Visibility = _modoPorProduto ? Visibility.Visible : Visibility.Collapsed;

            CarregarHistorico();
        }

        private void BtnAbrirItem_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is not VendaItemLinha linha)
                return;

            AbrirDetalhe(linha.VendaId);
        }

        private void GridPorProduto_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (GridPorProduto.SelectedItem is VendaItemLinha linha)
                AbrirDetalhe(linha.VendaId);
        }

        private bool ExigirCaixaAberto()
        {
            if (CaixaRepositorioTemporario.IdCaixaAberto() != null)
                return true;

            ConfirmacaoWindow.Avisar(
                "Caixa fechado",
                "Abra o caixa na tela Caixa antes de realizar vendas, trocas ou devoluções.",
                Window.GetWindow(this));
            return false;
        }

        private void BtnNovaVenda_Click(object sender, RoutedEventArgs e)
        {
            if (!ExigirCaixaAberto()) return;

            var venda = new NovaVendaWindow();
            venda.ShowDialog();

            // A venda pode ter sido concluída (ou não) — recarrega pra refletir o que mudou.
            CarregarHistorico();
        }

        private void BtnTrocaDevolucao_Click(object sender, RoutedEventArgs e)
        {
            if (!ExigirCaixaAberto()) return;

            var janela = new TrocaDevolucaoWindow();
            janela.ShowDialog();

            // A venda pode ter sido marcada como devolvida lá dentro — recarrega pra refletir isso.
            CarregarHistorico();
        }

        // ===================== PAINEL DE DETALHES =====================

        private void BtnAbrirVenda_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is not VendaResumo resumo)
                return;

            AbrirDetalhe(resumo.Id);
        }

        private void GridHistorico_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (GridHistorico.SelectedItem is not VendaResumo resumo)
                return;

            if (resumo.Cancelada || resumo.Devolvida)
            {
                // Venda cancelada ou devolvida não pode mais ser editada — abre só a visualização.
                AbrirDetalhe(resumo.Id);
                return;
            }

            var janela = new NovaVendaWindow(resumo.Id)
            {
                Owner = Window.GetWindow(this)
            };

            janela.ShowDialog();

            // A venda pode ter sido editada (ou cancelada) lá dentro — recarrega a lista.
            CarregarHistorico();
        }

        private void AbrirDetalhe(int vendaId)
        {
            _detalheAtual = VendasRepositorioTemporario.ObterDetalhe(vendaId);
            PreencherPainelDetalhe();
            PainelDetalhe.Visibility = Visibility.Visible;
        }

        private void PreencherPainelDetalhe()
        {
            var detalhe = _detalheAtual;

            TxtDetalheTotal.Text = detalhe.TotalExibicao;
            TxtDetalheNumero.Text = $"Venda #{detalhe.Numero}";
            TxtDetalheIcone.Text = detalhe.IconePagamento;
            TxtDetalheData.Text = detalhe.DataExibicao;
            TxtDetalheVendedor.Text = detalhe.Vendedor;
            ListaItensDetalhe.ItemsSource = detalhe.Itens;
            TxtDetalheTotalRodape.Text = detalhe.TotalExibicao;
            TxtDetalhePagamento.Text = detalhe.PagamentoExibicao;

            var cancelada = detalhe.Cancelada;
            var devolvida = detalhe.Devolvida;

            TxtVendaCancelada.Visibility = cancelada ? Visibility.Visible : Visibility.Collapsed;
            TxtVendaDevolvida.Visibility = devolvida ? Visibility.Visible : Visibility.Collapsed;
            BtnCancelarVenda.Visibility = (cancelada || devolvida) ? Visibility.Collapsed : Visibility.Visible;
            BtnEditarPagamento.Visibility = (cancelada || devolvida) ? Visibility.Collapsed : Visibility.Visible;
        }

        private void BtnFecharDetalhe_Click(object sender, RoutedEventArgs e)
        {
            PainelDetalhe.Visibility = Visibility.Collapsed;
            _detalheAtual = null;
        }

        private void BtnImprimirDetalhe_Click(object sender, RoutedEventArgs e)
        {
            if (_detalheAtual == null)
                return;

            // Reimprime a nota da venda aberta no painel (usa a impressora escolhida em Configurações).
            NotaVendaImpressao.Imprimir(_detalheAtual.Id, Window.GetWindow(this));
        }

        private void BtnSalvarPdf_Click(object sender, RoutedEventArgs e)
        {
            if (_detalheAtual == null)
                return;

            NotaVendaImpressao.SalvarPdf(_detalheAtual.Id, Window.GetWindow(this));
        }

        // ===================== CANCELAR VENDA =====================

        private void BtnCancelarVenda_Click(object sender, RoutedEventArgs e)
        {
            if (_detalheAtual == null)
                return;

            var confirmado = ConfirmacaoWindow.Perguntar(
                "Cancelar Venda",
                $"Tem certeza que deseja cancelar a Venda #{_detalheAtual.Numero}?\n\n" +
                "O estoque dos produtos vendidos será devolvido, e o valor será removido do caixa " +
                "(ou do boleto pendente, se for o caso). Essa ação não pode ser desfeita.",
                Window.GetWindow(this),
                "Sim, cancelar venda");

            if (!confirmado)
                return;

            try
            {
                VendasRepositorioTemporario.CancelarVenda(_detalheAtual.Id);
            }
            catch (System.InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "Não foi possível cancelar", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            PainelDetalhe.Visibility = Visibility.Collapsed;
            _detalheAtual = null;
            CarregarHistorico();
        }

        // ===================== EDITAR VENDA =====================

        /// <summary>Botão azul do painel ("EDITAR VENDA"): reabre a tela de venda com os itens dessa venda,
        /// pra poder trocar produtos/quantidades e, ao concluir, passar de novo pela forma de pagamento.</summary>
        private void BtnEditarPagamento_Click(object sender, RoutedEventArgs e)
        {
            if (_detalheAtual == null)
                return;

            var vendaId = _detalheAtual.Id;

            var janela = new NovaVendaWindow(vendaId)
            {
                Owner = Window.GetWindow(this)
            };

            janela.ShowDialog();

            // A venda pode ter sido alterada: atualiza a lista e o painel com os valores novos.
            CarregarHistorico();

            try
            {
                AbrirDetalhe(vendaId);
            }
            catch (System.InvalidOperationException)
            {
                PainelDetalhe.Visibility = Visibility.Collapsed;
                _detalheAtual = null;
            }
        }
    }
}
