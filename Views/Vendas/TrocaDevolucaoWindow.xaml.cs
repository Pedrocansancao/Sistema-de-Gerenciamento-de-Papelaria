using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Papelaria
{
    /// <summary>
    /// Representa um item da venda encontrada, com a quantidade que o cliente
    /// está devolvendo/trocando.
    /// </summary>
    public class ItemTroca : INotifyPropertyChanged
    {
        public int ProdutoId { get; set; }
        public string Codigo { get; set; }
        public string Nome { get; set; }
        public int QuantidadeVendida { get; set; }
        public decimal ValorUnitario { get; set; }

        private int _quantidadeDevolver;
        public int QuantidadeDevolver
        {
            get => _quantidadeDevolver;
            set
            {
                var novoValor = value;

                if (novoValor < 0) novoValor = 0;
                if (novoValor > QuantidadeVendida) novoValor = QuantidadeVendida;

                _quantidadeDevolver = novoValor;
                OnPropertyChanged(nameof(QuantidadeDevolver));
                OnPropertyChanged(nameof(ValorDevolver));
            }
        }

        /// <summary>Fração do valor que o cliente realmente pagou (1 = a venda não teve desconto).</summary>
        public decimal FatorDesconto { get; set; } = 1m;

        public decimal ValorDevolver =>
            Math.Round(QuantidadeDevolver * ValorUnitario * FatorDesconto, 2, MidpointRounding.AwayFromZero);

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged(string nome) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nome));
    }

    public partial class TrocaDevolucaoWindow : Window
    {
        private const string PlaceholderBusca = "Número da venda ou código do produto";

        private readonly ObservableCollection<ItemTroca> _itens = new ObservableCollection<ItemTroca>();

        private int _numeroVendaAtual;
        private int _vendaIdAtual;

        public TrocaDevolucaoWindow()
        {
            InitializeComponent();

            GridItens.ItemsSource = _itens;

            CarregarVendasDeHoje();
            AtualizarTotal();

            Loaded += (s, e) => TxtNumeroVenda.Focus();
        }

        // ===================== VENDAS DE HOJE =====================

        private void CarregarVendasDeHoje()
        {
            var vendasHoje = VendasRepositorioTemporario.ListarResumo()
                .Where(v => v.DataHora.Date == DateTime.Today && !v.Cancelada && !v.Devolvida)
                .ToList();

            GridVendasHoje.ItemsSource = vendasHoje;

            TxtSemVendasHoje.Visibility = vendasHoje.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            GridVendasHoje.Visibility = vendasHoje.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        private void BtnSelecionarVendaHoje_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is not VendaResumo resumo)
                return;

            CarregarVenda(resumo.Id, resumo.Numero);
        }

        // ===================== BUSCA DA VENDA =====================

        private void TxtNumeroVenda_GotFocus(object sender, RoutedEventArgs e)
        {
            if (TxtNumeroVenda.Text == PlaceholderBusca)
            {
                TxtNumeroVenda.Text = string.Empty;
                TxtNumeroVenda.Foreground = Brushes.Black;
            }
        }

        private void TxtNumeroVenda_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtNumeroVenda.Text))
            {
                TxtNumeroVenda.Text = PlaceholderBusca;
                TxtNumeroVenda.Foreground = Brushes.Gray;
            }
        }

        private void TxtNumeroVenda_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                BuscarVenda();
        }

        private void BtnBuscar_Click(object sender, RoutedEventArgs e)
        {
            BuscarVenda();
        }

        /// <summary>Busca a venda pelo número informado no campo de texto.</summary>
        private void BuscarVenda()
        {
            var termo = TxtNumeroVenda.Text?.Trim();

            if (string.IsNullOrWhiteSpace(termo) || termo == PlaceholderBusca)
            {
                MessageBox.Show("Informe o número da venda ou o código do produto.", "Atenção",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            VendaResumo encontrada;

            if (int.TryParse(termo, out var numeroDigitado))
            {
                // Primeiro tenta como número da venda.
                encontrada = VendasRepositorioTemporario.ListarResumo()
                    .FirstOrDefault(v => v.Numero == numeroDigitado && !v.Cancelada && !v.Devolvida);
            }
            else
            {
                encontrada = null;
            }

            if (encontrada == null)
            {
                // Senão, tenta como código de produto (pega a venda mais recente que contém esse código).
                encontrada = VendasRepositorioTemporario.ListarResumo()
                    .Where(v => !v.Cancelada && !v.Devolvida)
                    .FirstOrDefault(v => VendasRepositorioTemporario.ObterDetalhe(v.Id)
                        .Itens.Any(i => string.Equals(i.Codigo, termo, StringComparison.OrdinalIgnoreCase)));
            }

            if (encontrada == null)
            {
                MessageBox.Show($"Nenhuma venda encontrada para \"{termo}\".", "Atenção",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            CarregarVenda(encontrada.Id, encontrada.Numero);
        }

        /// <summary>Carrega os itens de uma venda (vinda da busca ou da lista de vendas de hoje).</summary>
        private void CarregarVenda(int vendaId, int numeroVenda)
        {
            _numeroVendaAtual = numeroVenda;
            _vendaIdAtual = vendaId;

            var detalhe = VendasRepositorioTemporario.ObterDetalhe(vendaId);

            var fatorDesconto = VendasRepositorioTemporario.FatorDesconto(detalhe.ValorProdutos, detalhe.Desconto);

            if (fatorDesconto < 1m)
            {
                TxtAvisoDesconto.Text =
                    $"Esta venda teve desconto de {detalhe.Desconto:C2}. O valor devolvido já considera " +
                    "o desconto, proporcional a cada produto.";
                TxtAvisoDesconto.Visibility = Visibility.Visible;
            }
            else
            {
                TxtAvisoDesconto.Visibility = Visibility.Collapsed;
            }

            _itens.Clear();

            foreach (var item in detalhe.Itens)
            {
                var itemTroca = new ItemTroca
                {
                    ProdutoId = item.ProdutoId,
                    Codigo = item.Codigo,
                    Nome = item.Nome,
                    QuantidadeVendida = item.Quantidade,
                    ValorUnitario = item.ValorUnitario,
                    FatorDesconto = fatorDesconto
                };

                itemTroca.PropertyChanged += (s, e) => AtualizarTotal();
                _itens.Add(itemTroca);
            }

            TxtVendaEncontrada.Text = $"Venda nº {numeroVenda} encontrada — selecione as quantidades a devolver abaixo.";
            TxtVendaEncontrada.Visibility = Visibility.Visible;

            // Esconde a lista de "vendas de hoje" pra abrir espaço pros itens selecionados.
            PainelVendasHoje.Visibility = Visibility.Collapsed;

            // Mostra os passos 2 (quantidades) e 3 (motivo).
            PainelItens.Visibility = Visibility.Visible;
            PainelMotivo.Visibility = Visibility.Visible;

            AtualizarTotal();
        }

        private void TxtQuantidadeDevolver_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            foreach (var c in e.Text)
            {
                if (!char.IsDigit(c))
                {
                    e.Handled = true;
                    return;
                }
            }
        }

        /// <summary>Bloqueia colar texto que tenha letras ou símbolos no campo de quantidade.</summary>
        private void TxtQuantidadeDevolver_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            if (e.DataObject.GetDataPresent(typeof(string)))
            {
                var texto = (string)e.DataObject.GetData(typeof(string));

                if (!texto.All(char.IsDigit))
                    e.CancelCommand();
            }
            else
            {
                e.CancelCommand();
            }
        }

        /// <summary>Um clique na caixa já coloca o cursor nela (dentro da tabela o primeiro
        /// clique às vezes só selecionava a linha e o usuário achava que não dava pra digitar).</summary>
        private void TxtQuantidadeDevolver_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var caixa = (TextBox)sender;

            if (!caixa.IsKeyboardFocusWithin)
            {
                e.Handled = true;
                caixa.Focus();
            }
        }

        /// <summary>Ao entrar na caixa, seleciona o "0" pra o que for digitado substituir ele.</summary>
        private void TxtQuantidadeDevolver_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            ((TextBox)sender).SelectAll();
        }

        /// <summary>Ao sair da caixa, mostra o valor que o sistema realmente aceitou
        /// (ex.: digitou 15 mas só foram vendidas 10 → mostra 10; deixou vazio → volta o valor anterior).</summary>
        private void TxtQuantidadeDevolver_LostFocus(object sender, RoutedEventArgs e)
        {
            ((TextBox)sender).GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();
        }

        /// <summary>Preenche a quantidade de todos os itens com o total que foi vendido.</summary>
        private void BtnDevolverTudo_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in _itens)
                item.QuantidadeDevolver = item.QuantidadeVendida;
        }

        // ===================== EDIÇÃO DA TABELA =====================

        private void GridItens_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            // O valor digitado só é aplicado à propriedade depois que a edição
            // termina de verdade, então adiamos o recálculo com Dispatcher.
            Dispatcher.BeginInvoke(new Action(AtualizarTotal));
        }

        private void AtualizarTotal()
        {
            decimal total = 0m;

            foreach (var item in _itens)
                total += item.ValorDevolver;

            TxtTotalDevolver.Text = total.ToString("C2");

            // O botão fica liberado assim que uma venda é escolhida. O que falta preencher é
            // explicado na mensagem abaixo do total (antes o botão ficava apagado sem dizer o motivo).
            BtnConfirmar.IsEnabled = _itens.Count > 0;

            if (_itens.Count == 0)
                TxtAjuda.Text = "Escolha uma venda para começar.";
            else if (!_itens.Any(i => i.QuantidadeDevolver > 0))
                TxtAjuda.Text = "Falta informar quantas unidades estão voltando (coluna \"Qtd. a Devolver\").";
            else
                TxtAjuda.Text = string.Empty;
        }

        // ===================== CONFIRMAR / CANCELAR =====================

        private void BtnConfirmar_Click(object sender, RoutedEventArgs e)
        {
            var itensDevolvidos = _itens.Where(i => i.QuantidadeDevolver > 0).ToList();

            if (!itensDevolvidos.Any())
            {
                MessageBox.Show(
                    "Digite, na coluna \"Qtd. a Devolver\", quantas unidades estão voltando " +
                    "(ou use o botão \"Devolver tudo\").",
                    "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Só dá pra registrar UMA devolução por venda. Se for parcial, avisa antes de confirmar.
            if (_itens.Any(i => i.QuantidadeDevolver < i.QuantidadeVendida))
            {
                var continuar = MessageBox.Show(
                    "Você está devolvendo só uma parte desta venda.\n\n" +
                    "Depois de confirmar, a venda fica marcada como devolvida e não será possível " +
                    "devolver o restante dela depois.\n\nDeseja continuar?",
                    "Devolução parcial", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (continuar != MessageBoxResult.Yes)
                    return;
            }

            decimal total;

            try
            {
                // Devolve as unidades ao estoque, lança a saída no caixa e marca a venda como devolvida.
                total = VendasRepositorioTemporario.RegistrarDevolucao(
                    _vendaIdAtual,
                    itensDevolvidos.Select(i => (ProdutoId: i.ProdutoId, Quantidade: i.QuantidadeDevolver)),
                    TxtMotivo.Text);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "Não foi possível registrar a devolução",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Não foi possível registrar a devolução:\n" + (ex.InnerException?.Message ?? ex.Message),
                    "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var janelaConfirmacao = new TrocaConfirmadaWindow(_numeroVendaAtual, itensDevolvidos.Count, TxtMotivo.Text, total)
            {
                Owner = this
            };
            janelaConfirmacao.ShowDialog();

            Close();
        }

        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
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
