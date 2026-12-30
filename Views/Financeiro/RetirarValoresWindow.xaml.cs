using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace Papelaria
{
    /// <summary>Representa uma retirada confirmada de um meio de pagamento específico.</summary>
    public class RetiradaMeioPagamento
    {
        public string MeioPagamento { get; set; }
        public decimal Valor { get; set; }
    }

    /// <summary>Devolve true quando o valor é maior que zero (usado no XAML pra destacar o saldo
    /// e mostrar o botão "Tudo" só nas formas de pagamento que têm dinheiro em caixa).</summary>
    public class MaiorQueZeroConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is decimal valor && valor > 0m;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }

    public partial class RetirarValoresWindow : Window
    {
        private static readonly CultureInfo CulturaPtBr = new CultureInfo("pt-BR");

        // Meios de pagamento fixos exibidos na tabela, na ordem da referência visual.
        private static readonly (string Icone, string Nome)[] MeiosPagamento = new[]
        {
            ("💵", "Dinheiro"),
            ("💳", "Cartão de Crédito"),
            ("💳", "Cartão de Débito"),
            ("📱", "Pix"),
        };

        public ObservableCollection<SaldoMeioPagamento> Linhas { get; } = new ObservableCollection<SaldoMeioPagamento>();

        /// <summary>Preenchido após o usuário clicar em Salvar: uma entrada para cada meio de pagamento com valor de retirada > 0.</summary>
        public List<RetiradaMeioPagamento> Retiradas { get; } = new List<RetiradaMeioPagamento>();

        public string Observacao { get; private set; }

        /// <param name="saldoInicialDinheiro">Saldo inicial do caixa (informado em "Abrir Caixa"):
        /// conta como dinheiro em caixa, então entra no saldo da forma "Dinheiro".</param>
        public RetirarValoresWindow(IEnumerable<TransacaoCaixa> transacoesDoCaixaAtual, decimal saldoInicialDinheiro = 0m)
        {
            InitializeComponent();

            foreach (var (icone, nome) in MeiosPagamento)
            {
                var saldo = transacoesDoCaixaAtual
                    .Where(t => t.MeioPagamento == nome)
                    .Sum(t => t.TotalFinal);

                if (nome == "Dinheiro")
                    saldo += saldoInicialDinheiro;

                var linha = new SaldoMeioPagamento
                {
                    Icone = icone,
                    MeioPagamento = nome,
                    ValorEmCaixa = saldo
                };

                linha.PropertyChanged += Linha_PropertyChanged;
                Linhas.Add(linha);
            }

            GridSaldos.ItemsSource = Linhas;

            AtualizarTotal();
        }

        private void Linha_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(SaldoMeioPagamento.ValorRetirada))
                AtualizarTotal();
        }

        private void AtualizarTotal()
        {
            var total = Linhas.Sum(l => l.ValorRetirada);
            TxtTotalRetirada.Text = total.ToString("C2", CulturaPtBr);

            // Avisa na hora (sem esperar o Salvar) se alguma retirada passa do que existe em caixa.
            var excedida = Linhas.FirstOrDefault(l => l.ValorRetirada > l.ValorEmCaixa);

            if (excedida != null)
            {
                TxtAvisoRetirada.Text =
                    $"A retirada de \"{excedida.MeioPagamento}\" é maior do que o valor que está no caixa nessa forma de " +
                    $"pagamento ({excedida.ValorEmCaixa.ToString("C2", CulturaPtBr)}). Diminua o valor para continuar.";
                PainelAviso.Visibility = Visibility.Visible;
            }
            else
            {
                PainelAviso.Visibility = Visibility.Collapsed;
            }
        }

        private void TxtRetirada_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            var caixa = (TextBox)sender;
            // Texto que vai sobrar depois de apagar a parte selecionada (que a digitação substitui).
            var textoAtual = caixa.Text.Remove(caixa.SelectionStart, caixa.SelectionLength);
            foreach (var c in e.Text)
            {
                var ehDecimalValido = c == ',' && !textoAtual.Contains(",");
                if (!char.IsDigit(c) && !ehDecimalValido)
                {
                    e.Handled = true;
                    return;
                }
            }
        }

        /// <summary>Um clique na caixa já coloca o cursor nela (dentro da tabela o primeiro clique
        /// às vezes só selecionava a linha e parecia que não dava pra digitar).</summary>
        private void TxtRetirada_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var caixa = (TextBox)sender;

            if (!caixa.IsKeyboardFocusWithin)
            {
                e.Handled = true;
                caixa.Focus();
            }
        }

        private void TxtRetirada_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            ((TextBox)sender).SelectAll();
        }

        /// <summary>Botão "Tudo": preenche o campo da mesma linha com todo o valor que está em caixa.</summary>
        private void BtnRetirarTudo_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is not SaldoMeioPagamento linha)
                return;

            // Escreve no campo de texto da própria linha (assim passa pelo mesmo caminho da digitação).
            var campo = ((sender as Button)?.Parent as Grid)?
                .Children.OfType<Grid>()
                .SelectMany(g => g.Children.OfType<TextBox>())
                .FirstOrDefault();

            if (campo != null)
            {
                campo.Text = linha.ValorEmCaixa.ToString("F2", CulturaPtBr);
                campo.CaretIndex = campo.Text.Length;
            }
        }

        private void BtnAdicionarObservacao_Click(object sender, RoutedEventArgs e)
        {
            PainelObservacao.Visibility = Visibility.Visible;
            BtnAdicionarObservacao.Visibility = Visibility.Collapsed;
            TxtObservacao.Focus();
        }

        private void BtnSalvar_Click(object sender, RoutedEventArgs e)
        {
            Retiradas.Clear();

            foreach (var linha in Linhas)
            {
                if (linha.ValorRetirada <= 0)
                    continue;

                if (linha.ValorRetirada > linha.ValorEmCaixa)
                {
                    MessageBox.Show(
                        $"O valor de retirada de \"{linha.MeioPagamento}\" não pode ser maior que o valor em caixa ({linha.ValorEmCaixa.ToString("C2", CulturaPtBr)}).",
                        "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                Retiradas.Add(new RetiradaMeioPagamento
                {
                    MeioPagamento = linha.MeioPagamento,
                    Valor = linha.ValorRetirada
                });
            }

            if (Retiradas.Count == 0)
            {
                MessageBox.Show(
                    "Informe ao menos um valor de retirada maior que zero.",
                    "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Observacao = TxtObservacao.Text.Trim();
            DialogResult = true;
            Close();
        }

        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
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
            if (e.Key == Key.F2)
                BtnSalvar_Click(sender, e);
            else if (e.Key == Key.Escape)
                BtnCancelar_Click(sender, e);
        }
    }
}
