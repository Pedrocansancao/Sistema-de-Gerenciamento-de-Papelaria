using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace Papelaria
{
    public partial class CadastroContaPagarWindow : Window
    {
        public ContaPagar ContaCriada { get; private set; }

        /// <summary>Contas dos meses seguintes, quando "repetir" está marcado. Quem chamou a janela é
        /// quem salva (junto com ContaCriada), pra tratar erro de banco num lugar só.</summary>
        public List<ContaPagar> ContasAdicionais { get; } = new List<ContaPagar>();

        private readonly ContaPagar _contaExistente;

        public CadastroContaPagarWindow()
        {
            InitializeComponent();
            DpVencimento.SelectedDate = DateTime.Today;

            CarregarFornecedores();

            Loaded += (s, e) => TxtValor.Focus();
        }

        // Construtor para editar uma conta já existente (aberto via duplo-clique,
        // clique em "Baixar"/"Editar" na linha, ou no menu de 3 pontinhos).
        public CadastroContaPagarWindow(ContaPagar contaExistente) : this()
        {
            _contaExistente = contaExistente;

            Title = "Editar Conta";
            TxtTitulo.Text = "Editar Conta";

            // Ao baixar/editar uma conta já cadastrada, aparecem "Pago em" e "Valor Pago",
            // e some o "repetir lançamento" (que só faz sentido ao cadastrar uma conta nova).
            PainelPagamento.Visibility = Visibility.Visible;
            PainelRepetir.Visibility = Visibility.Collapsed;

            TxtValor.Text = contaExistente.Valor.ToString("N2", new CultureInfo("pt-BR"));
            TxtNumDocumento.Text = contaExistente.NumDocumento;
            DpVencimento.SelectedDate = contaExistente.Vencimento;
            TxtReferenteA.Text = contaExistente.ReferenteA;
            CmbFornecedor.Text = contaExistente.Fornecedor;
            TxtObservacao.Text = contaExistente.Observacoes;
            DpPagoEm.SelectedDate = contaExistente.PagoEm;
            if (contaExistente.ValorPago.HasValue)
                TxtValorPago.Text = contaExistente.ValorPago.Value.ToString("N2", new CultureInfo("pt-BR"));
        }

        /// <summary>Preenche a lista do campo Fornecedor com os fornecedores cadastrados.
        /// O campo continua editável, então ainda dá pra digitar um nome que não está na lista.</summary>
        private void CarregarFornecedores()
        {
            try
            {
                using var contexto = new PapelariaDb.PapelariaContext();

                CmbFornecedor.ItemsSource = contexto.Set<PapelariaDb.Entidades.Fornecedor>()
                    .Select(f => f.Nome)
                    .Where(nome => nome != null && nome != "")
                    .OrderBy(nome => nome)
                    .ToList();
            }
            catch (Exception ex)
            {
                // Sem banco, o campo continua funcionando como texto livre.
                System.Diagnostics.Debug.WriteLine("Contas a Pagar: falha ao carregar fornecedores: " + ex);
            }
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

        private void TxtInteiro_PreviewTextInput(object sender, TextCompositionEventArgs e)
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

        private void BtnSalvar_Click(object sender, RoutedEventArgs e)
        {
            if (!decimal.TryParse(TxtValor.Text, NumberStyles.Any, new CultureInfo("pt-BR"), out var valor) || valor <= 0)
            {
                MessageBox.Show("Informe um valor válido.", "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtValor.Focus();
                return;
            }

            if (DpVencimento.SelectedDate == null)
            {
                MessageBox.Show("Informe a data de vencimento.", "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                DpVencimento.Focus();
                return;
            }

            decimal? valorPago = null;
            if (!string.IsNullOrWhiteSpace(TxtValorPago.Text))
            {
                if (!decimal.TryParse(TxtValorPago.Text, NumberStyles.Any, new CultureInfo("pt-BR"), out var vp))
                {
                    MessageBox.Show("Informe um valor pago válido.", "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                    TxtValorPago.Focus();
                    return;
                }
                valorPago = vp;
            }

            var meses = 0;
            if (ChkRepetir.IsChecked == true)
            {
                int.TryParse(TxtMesesRepetir.Text, out meses);
            }

            if (_contaExistente != null)
            {
                // Modo edição: atualiza os dados da conta selecionada.
                _contaExistente.Valor = valor;
                _contaExistente.NumDocumento = TxtNumDocumento.Text;
                _contaExistente.Vencimento = DpVencimento.SelectedDate.Value;
                _contaExistente.ReferenteA = TxtReferenteA.Text;
                _contaExistente.Fornecedor = CmbFornecedor.Text;
                _contaExistente.Observacoes = TxtObservacao.Text;
                _contaExistente.PagoEm = DpPagoEm.SelectedDate;
                _contaExistente.ValorPago = valorPago;

                DialogResult = true;
                Close();
                return;
            }

            // Modo criação: cria a primeira conta (o chamador é quem adiciona no repositório)
            ContaCriada = new ContaPagar
            {
                Valor = valor,
                NumDocumento = TxtNumDocumento.Text,
                Vencimento = DpVencimento.SelectedDate.Value,
                ReferenteA = TxtReferenteA.Text,
                Fornecedor = CmbFornecedor.Text,
                Tipo = "Outro Documento",
                Observacoes = TxtObservacao.Text,
                PagoEm = DpPagoEm.SelectedDate,
                ValorPago = valorPago
            };

            // Se marcado "repetir", prepara os lançamentos dos meses seguintes
            // (a tela que chamou esta janela salva ContaCriada e depois estas).
            for (var i = 1; i <= meses; i++)
            {
                ContasAdicionais.Add(new ContaPagar
                {
                    Valor = valor,
                    Vencimento = DpVencimento.SelectedDate.Value.AddMonths(i),
                    ReferenteA = TxtReferenteA.Text,
                    Fornecedor = CmbFornecedor.Text,
                    Tipo = "Outro Documento"
                });
            }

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
            else if (e.Key == Key.F2)
                BtnSalvar_Click(sender, e);
        }
    }
}
