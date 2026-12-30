using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Papelaria
{
    public partial class MovimentoCaixaWindow : Window
    {
        public decimal Valor { get; private set; }
        public string Descricao { get; private set; }

        /// <summary>Forma de pagamento escolhida (Dinheiro, Cartão de Crédito, Cartão de Débito ou Pix).
        /// Quando a janela não mostra a escolha (ex.: "Abrir caixa"), é sempre "Dinheiro".</summary>
        public string MeioPagamento { get; private set; } = "Dinheiro";

        /// <summary>Uso simples (ex.: "Abrir caixa"): só pede o valor, que entra em dinheiro.</summary>
        public MovimentoCaixaWindow(string titulo) : this(titulo, false)
        {
        }

        /// <summary>Com escolherFormaPagamento = true, mostra as opções Dinheiro / Cartões / Pix.</summary>
        public MovimentoCaixaWindow(string titulo, bool escolherFormaPagamento)
        {
            InitializeComponent();

            TxtTitulo.Text = titulo;

            if (escolherFormaPagamento)
            {
                PainelFormaPagamento.Visibility = Visibility.Visible;
                TxtSubtitulo.Text = "Informe o valor e em qual forma de pagamento ele entrou no caixa.";
                TxtSubtitulo.Visibility = Visibility.Visible;
            }

            Loaded += (s, e) =>
            {
                TxtValor.Focus();
                TxtValor.SelectAll();
            };
        }

        private void TxtValor_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            var textoAtual = TxtValor.Text;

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

        private void TxtValor_TextChanged(object sender, TextChangedEventArgs e)
        {
            // Só reorganiza a vírgula se o usuário digitou algo estranho; mantém simples.
        }

        private void BtnSalvar_Click(object sender, RoutedEventArgs e)
        {
            if (!decimal.TryParse(TxtValor.Text, NumberStyles.Any, new CultureInfo("pt-BR"), out var valor) || valor <= 0)
            {
                MessageBox.Show("Informe um valor maior que zero.", "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtValor.Focus();
                return;
            }

            Valor = valor;
            Descricao = TxtDescricao.Text.Trim();

            MeioPagamento = new[] { RbDinheiro, RbCredito, RbDebito, RbPix }
                .FirstOrDefault(r => r.IsChecked == true)?.Tag as string ?? "Dinheiro";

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
