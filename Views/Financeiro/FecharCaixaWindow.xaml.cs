using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Papelaria
{
    public partial class FecharCaixaWindow : Window
    {
        private static readonly CultureInfo PtBr = new CultureInfo("pt-BR");
        private readonly decimal _totalSistema;

        public FecharCaixaWindow()
        {
            InitializeComponent();

            _totalSistema = CaixaRepositorioTemporario.SaldoAtual;
            TxtTotalizacaoSistema.Text = _totalSistema.ToString("C2", PtBr);

            TxtSaldoFinalInformado.TextChanged += (s, e) => AtualizarDiferenca();
            AtualizarDiferenca();

            Loaded += (s, e) =>
            {
                TxtSaldoFinalInformado.Focus();
                TxtSaldoFinalInformado.SelectAll();
            };
        }

        /// <summary>Mostra, enquanto o usuário digita, se o caixa confere, sobra ou falta.</summary>
        private void AtualizarDiferenca()
        {
            if (!decimal.TryParse(TxtSaldoFinalInformado.Text, NumberStyles.Any, PtBr, out var informado))
            {
                Pintar("Informe o valor contado", "—", "#F1F5F9", "#475569");
                return;
            }

            var diferenca = informado - _totalSistema;
            var valor = System.Math.Abs(diferenca).ToString("C2", PtBr);

            if (diferenca == 0)
                Pintar("✔  Caixa conferido", valor, "#ECFDF3", "#067647");
            else if (diferenca > 0)
                Pintar("▲  Sobra no caixa", valor, "#FFF7E6", "#B45309");
            else
                Pintar("▼  Falta no caixa", valor, "#FEF2F2", "#B91C1C");
        }

        private void Pintar(string rotulo, string valor, string fundo, string cor)
        {
            var conversor = new BrushConverter();
            var pincel = (Brush)conversor.ConvertFromString(cor);

            PainelDiferenca.Background = (Brush)conversor.ConvertFromString(fundo);
            TxtDiferencaRotulo.Text = rotulo;
            TxtDiferencaValor.Text = valor;
            TxtDiferencaRotulo.Foreground = pincel;
            TxtDiferencaValor.Foreground = pincel;
        }

        private void TxtSaldoFinalInformado_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            var textoAtual = TxtSaldoFinalInformado.Text;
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

        private void BtnAdicionarObservacao_Click(object sender, RoutedEventArgs e)
        {
            TxtObservacao.Visibility = Visibility.Visible;
            BtnAdicionarObservacao.Visibility = Visibility.Collapsed;
            TxtObservacao.Focus();
        }

        private void BtnFecharCaixaConfirmar_Click(object sender, RoutedEventArgs e)
        {
            if (!decimal.TryParse(TxtSaldoFinalInformado.Text, NumberStyles.Any, new CultureInfo("pt-BR"), out var saldoInformado) || saldoInformado < 0)
            {
                MessageBox.Show("Informe um saldo final válido.", "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtSaldoFinalInformado.Focus();
                return;
            }

            var resultado = CaixaRepositorioTemporario.FecharCaixaAtual(saldoInformado);

            ConfirmacaoWindow.Avisar(
                "Caixa fechado",
                $"Saldo calculado pelo sistema: {resultado.SaldoFinal:C2}\nQuebra de caixa: {resultado.QuebraCaixa:C2}",
                this,
                "OK",
                perigo: false);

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
            if (e.Key == Key.Escape)
                BtnCancelar_Click(sender, e);
        }
    }
}
