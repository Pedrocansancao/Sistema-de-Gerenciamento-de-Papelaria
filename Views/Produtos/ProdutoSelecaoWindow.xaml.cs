using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Papelaria
{
    public partial class ProdutoSelecaoWindow : Window
    {
        private const string PlaceholderBusca = "Localize o produto por código ou descrição";

        private readonly ObservableCollection<Produto> _produtosFiltrados = new ObservableCollection<Produto>();

        /// <summary>Produto escolhido pelo usuário (null se a janela fechar sem seleção).</summary>
        public Produto ProdutoSelecionado { get; private set; }

        public ProdutoSelecaoWindow()
        {
            InitializeComponent();

            GridProdutos.ItemsSource = _produtosFiltrados;

            AplicarFiltro(string.Empty);

            Loaded += (s, e) => TxtBusca.Focus();
        }

        private void AplicarFiltro(string termo)
        {
            _produtosFiltrados.Clear();

            var lista = string.IsNullOrWhiteSpace(termo)
                ? ProdutosRepositorioTemporario.Produtos.AsEnumerable()
                : ProdutosRepositorioTemporario.Produtos.Where(p =>
                    (p.Nome != null && p.Nome.ToLower().Contains(termo.ToLower())) ||
                    (p.Codigo != null && p.Codigo.Contains(termo)));

            foreach (var produto in lista)
                _produtosFiltrados.Add(produto);
        }

        // ===================== BUSCA =====================

        private void TxtBusca_GotFocus(object sender, RoutedEventArgs e)
        {
            if (TxtBusca.Text == PlaceholderBusca)
            {
                TxtBusca.Text = string.Empty;
                TxtBusca.Foreground = Brushes.Black;
            }
        }

        private void TxtBusca_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtBusca.Text))
            {
                TxtBusca.Text = PlaceholderBusca;
                TxtBusca.Foreground = Brushes.Gray;
            }
        }

        private void TxtBusca_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TxtBusca.Text == PlaceholderBusca)
                return;

            AplicarFiltro(TxtBusca.Text);
        }

        private void TxtBusca_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && _produtosFiltrados.Count > 0)
            {
                GridProdutos.SelectedIndex = 0;
                ConfirmarSelecao();
            }
            else if (e.Key == Key.F5)
            {
                BtnNovo_Click(sender, e);
            }
        }

        // ===================== SELEÇÃO =====================

        private void GridProdutos_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            BtnEditar.IsEnabled = GridProdutos.SelectedItem != null;
        }

        private void GridProdutos_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            ConfirmarSelecao();
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            ConfirmarSelecao();
        }

        private void ConfirmarSelecao()
        {
            if (GridProdutos.SelectedItem is Produto produto)
            {
                ProdutoSelecionado = produto;
                DialogResult = true;
                Close();
            }
            else
            {
                MessageBox.Show("Selecione um produto na lista.", "Atenção",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnNovo_Click(object sender, RoutedEventArgs e)
        {
            var janela = new CadastroProdutoPopupWindow { Owner = this };
            var resultado = janela.ShowDialog();

            if (resultado == true && janela.ProdutoResultado != null)
            {
                // O produto já foi salvo no banco e adicionado à lista pela própria tela de
                // cadastro — aqui só precisa atualizar o filtro local e selecioná-lo.
                AplicarFiltro(string.Empty);
                GridProdutos.SelectedItem = janela.ProdutoResultado;
            }
        }

        private void BtnEditar_Click(object sender, RoutedEventArgs e)
        {
            if (GridProdutos.SelectedItem is Produto produto)
            {
                var janela = new CadastroProdutoPopupWindow(produto) { Owner = this };
                janela.ShowDialog();
                GridProdutos.Items.Refresh();
            }
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
                BtnFechar_Click(sender, e);
        }
    }
}
