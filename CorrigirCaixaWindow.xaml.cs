using System;
using System.Globalization;
using System.Windows;
using System.Windows.Input;

namespace Papelaria
{
    public partial class CorrigirCaixaWindow : Window
    {
        private readonly CaixaFechado _caixa;

        public bool Salvo { get; private set; }

        public CorrigirCaixaWindow(CaixaFechado caixa)
        {
            InitializeComponent();

            _caixa = caixa ?? throw new ArgumentNullException(nameof(caixa));

            TxtAbertura.Text = _caixa.Abertura.ToString("dd/MM/yyyy HH:mm:ss");
            TxtFechamento.Text = _caixa.Fechamento.ToString("dd/MM/yyyy HH:mm:ss");
            TxtSaldoInicial.Text = _caixa.SaldoInicial.ToString("N2", new CultureInfo("pt-BR"));
            TxtSaldoFinal.Text = _caixa.SaldoFinal.ToString("N2", new CultureInfo("pt-BR"));
            TxtIdentificacaoExtra.Text = _caixa.IdentificacaoExtra;
            TxtObservacoes.Text = _caixa.Observacoes;
        }

        private void TxtValor_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            var textBox = sender as System.Windows.Controls.TextBox;
            var textoAtual = textBox?.Text ?? string.Empty;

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

        private void BtnSalvar_Click(object sender, RoutedEventArgs e)
        {
            if (!DateTime.TryParse(TxtAbertura.Text, new CultureInfo("pt-BR"), DateTimeStyles.None, out var abertura))
            {
                MessageBox.Show("Informe uma data/hora de abertura válida.", "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtAbertura.Focus();
                return;
            }

            if (!DateTime.TryParse(TxtFechamento.Text, new CultureInfo("pt-BR"), DateTimeStyles.None, out var fechamento))
            {
                MessageBox.Show("Informe uma data/hora de fechamento válida.", "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtFechamento.Focus();
                return;
            }

            if (fechamento <= abertura)
            {
                MessageBox.Show("O fechamento deve ser depois da abertura.", "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtFechamento.Focus();
                return;
            }

            if (!decimal.TryParse(TxtSaldoInicial.Text, NumberStyles.Any, new CultureInfo("pt-BR"), out var saldoInicial) || saldoInicial < 0)
            {
                MessageBox.Show("Informe um saldo inicial válido.", "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtSaldoInicial.Focus();
                return;
            }

            if (!decimal.TryParse(TxtSaldoFinal.Text, NumberStyles.Any, new CultureInfo("pt-BR"), out var saldoFinal) || saldoFinal < 0)
            {
                MessageBox.Show("Informe um saldo final válido.", "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtSaldoFinal.Focus();
                return;
            }

            // Atualiza o registro selecionado com os novos dados.
            // O saldo final "oficial" (SaldoFinal) e o "informado pelo operador" (SaldoFinalInformado)
            // são recalculados juntos aqui; ajuste se no seu fluxo eles puderem divergir.
            _caixa.Abertura = abertura;
            _caixa.Fechamento = fechamento;
            _caixa.SaldoInicial = saldoInicial;
            _caixa.SaldoFinal = saldoFinal;
            _caixa.SaldoFinalInformado = saldoFinal;
            _caixa.QuebraCaixa = saldoFinal - (saldoInicial + _caixa.Total + _caixa.ValorAdicionado - _caixa.ValorRetirado);
            _caixa.IdentificacaoExtra = TxtIdentificacaoExtra.Text;
            _caixa.Observacoes = TxtObservacoes.Text;

            // TODO: persistir a correção no MySQL (UPDATE na tabela de caixas usando _caixa.Numero).

            Salvo = true;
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
