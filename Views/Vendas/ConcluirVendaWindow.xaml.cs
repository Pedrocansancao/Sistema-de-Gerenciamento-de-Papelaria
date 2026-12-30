using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Papelaria
{
    public partial class ConcluirVendaWindow : Window
    {
        private static readonly CultureInfo CulturaPtBr = new CultureInfo("pt-BR");

        private readonly decimal _total;
        private readonly Cliente _clienteSelecionado;

        /// <summary>"Dinheiro", "Cartão de Crédito", "Cartão de Débito", "Pix" ou "Boleto".</summary>
        public string MeioPagamento { get; private set; }

        /// <summary>Valor efetivamente recebido (igual ao total, exceto trocos em dinheiro).</summary>
        public decimal ValorRecebido { get; private set; }

        public bool Imprimir { get; private set; }

        public ConcluirVendaWindow(decimal total, Cliente clienteSelecionado)
        {
            InitializeComponent();

            _total = total;
            _clienteSelecionado = clienteSelecionado;

            // As setas ↑ ↓ já funcionavam nos campos de valor. Faltava nas próprias opções (principalmente
            // no Boleto, que não tem campo de valor): o foco ficava preso nela. Agora todas navegam igual.
            foreach (var opcao in OpcoesEmOrdem())
                opcao.PreviewKeyDown += TxtValor_PreviewKeyDown;

            TxtTotal.Text = total.ToString("C2");

            Loaded += (s, e) =>
            {
                // Foca o campo da opção que está marcada (Dinheiro por padrão; ou a que veio preenchida
                // quando a venda está sendo editada).
                var campo = CampoValorSelecionado();

                if (campo != null)
                {
                    campo.Focus();
                    campo.SelectAll();
                }
                else
                {
                    OpBoleto.Focus();
                }

                AtualizarTroco();
            };
        }

        // ===================== PREENCHER COM O PAGAMENTO ANTIGO (edição de venda) =====================

        private static readonly Regex PadraoParte =
            new Regex(@"(?<nome>[^,+;]+?)\s*\(R\$\s*(?<valor>[\d\.]*\d,\d{2})\)", RegexOptions.Compiled);

        /// <summary>
        /// Deixa a tela já preenchida como a venda foi paga antes. O texto vem no formato gravado na venda:
        /// "Dinheiro (R$ 10,00)", "Dinheiro (R$ 10,00) + Pix (R$ 5,00)" ou só "Boleto".
        /// Chamar antes do ShowDialog().
        /// </summary>
        public void PreencherPagamento(string meioPagamento)
        {
            var meio = (meioPagamento ?? string.Empty).Trim();

            if (meio.Length == 0)
                return;

            if (meio.Equals("Boleto", StringComparison.OrdinalIgnoreCase))
            {
                OpBoleto.IsChecked = true;
                return;
            }

            RadioButton primeiraOpcao = null;

            foreach (Match parte in PadraoParte.Matches(meio))
            {
                if (!decimal.TryParse(parte.Groups["valor"].Value, NumberStyles.Number, CulturaPtBr, out var valor))
                    continue;

                TextBox campo = null;
                RadioButton opcao = null;

                switch (parte.Groups["nome"].Value.Trim().ToLowerInvariant())
                {
                    case "dinheiro": campo = TxtValorDinheiro; opcao = OpDinheiro; break;
                    case "cartão de crédito": campo = TxtValorCredito; opcao = OpCredito; break;
                    case "cartão de débito": campo = TxtValorDebito; opcao = OpDebito; break;
                    case "pix": campo = TxtValorPix; opcao = OpPix; break;
                }

                if (campo == null)
                    continue;

                campo.Text = valor.ToString("F2", CulturaPtBr);
                primeiraOpcao ??= opcao;
            }

            // Marca (em azul) a primeira forma de pagamento que tinha valor.
            if (primeiraOpcao != null)
                primeiraOpcao.IsChecked = true;
        }

        // ===================== SELEÇÃO DO MEIO DE PAGAMENTO =====================

        private void OpcaoPagamento_Checked(object sender, RoutedEventArgs e)
        {
            // Ainda está carregando a tela (InitializeComponent dispara Checked do IsChecked="True" inicial).
            if (TxtTroco == null)
                return;

            TxtAvisoBoleto.Visibility = Visibility.Collapsed;

            AtualizarTroco();
        }

        /// <summary>Devolve o campo de valor correspondente ao meio de pagamento selecionado (null se for Boleto).</summary>
        private TextBox CampoValorSelecionado()
        {
            if (OpDinheiro.IsChecked == true) return TxtValorDinheiro;
            if (OpCredito.IsChecked == true) return TxtValorCredito;
            if (OpDebito.IsChecked == true) return TxtValorDebito;
            if (OpPix.IsChecked == true) return TxtValorPix;
            return null; // Boleto
        }

        // ===================== NAVEGAÇÃO POR SETAS ↑ ↓ =====================

        /// <summary>Ordem visual das opções, usada pra saber qual é "a de cima" e "a de baixo".</summary>
        private RadioButton[] OpcoesEmOrdem() => new[] { OpDinheiro, OpCredito, OpDebito, OpPix, OpBoleto };

        private void TxtValor_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Up && e.Key != Key.Down)
                return;

            e.Handled = true;

            var opcoes = OpcoesEmOrdem();
            var indiceAtual = System.Array.FindIndex(opcoes, o => o.IsChecked == true);
            var direcao = e.Key == Key.Down ? 1 : -1;
            var novoIndice = (indiceAtual + direcao + opcoes.Length) % opcoes.Length;

            SelecionarOpcao(opcoes[novoIndice]);
        }

        /// <summary>Marca a opção e leva o foco pro campo de valor dela (ou pra própria opção, no caso do Boleto).</summary>
        private void SelecionarOpcao(RadioButton opcao)
        {
            opcao.IsChecked = true;

            var campo = CampoValorSelecionado();
            if (campo != null)
            {
                campo.Focus();
                campo.SelectAll();
            }
            else
            {
                opcao.Focus();
            }
        }

        // ===================== VALOR RECEBIDO / TROCO =====================

        /// <summary>Clicar direto no campo de valor de uma opção também seleciona essa opção
        /// (senão o azul de "selecionado" e o troco ficam presos na opção antiga).</summary>
        private void TxtValor_GotFocus(object sender, RoutedEventArgs e)
        {
            var campo = (TextBox)sender;

            if (campo == TxtValorDinheiro) OpDinheiro.IsChecked = true;
            else if (campo == TxtValorCredito) OpCredito.IsChecked = true;
            else if (campo == TxtValorDebito) OpDebito.IsChecked = true;
            else if (campo == TxtValorPix) OpPix.IsChecked = true;
        }

        private void TxtValor_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            var caixa = (TextBox)sender;
            var textoAtual = caixa.Text;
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
            AtualizarTroco();
        }

        private void AtualizarTroco()
        {
            if (TxtTroco == null)
                return;

            if (OpBoleto.IsChecked == true)
            {
                TxtTroco.Visibility = Visibility.Collapsed;
                return;
            }

            TxtTroco.Visibility = Visibility.Visible;

            // Soma o que foi digitado em TODOS os campos — permite pagar parte no Dinheiro,
            // parte no Cartão, etc., em vez de considerar só a opção marcada em azul.
            var totalRecebido =
                ValorDoCampo(TxtValorDinheiro) +
                ValorDoCampo(TxtValorCredito) +
                ValorDoCampo(TxtValorDebito) +
                ValorDoCampo(TxtValorPix);

            var diferenca = totalRecebido - _total;

            if (diferenca < 0)
            {
                TxtTroco.Text = $"Falta: {Math.Abs(diferenca):C2}";
                TxtTroco.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E11D2E"));
            }
            else
            {
                TxtTroco.Text = $"Troco: {diferenca:C2}";
                TxtTroco.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1296F3"));
            }
        }

        /// <summary>Lê o valor digitado num campo de pagamento (0 se estiver vazio/inválido).</summary>
        private decimal ValorDoCampo(TextBox campo)
        {
            decimal.TryParse(campo.Text, NumberStyles.Any, CulturaPtBr, out var valor);
            return valor;
        }

        // ===================== CONCLUIR =====================

        private void BtnConcluirVenda_Click(object sender, RoutedEventArgs e)
        {
            if (OpBoleto.IsChecked == true)
            {
                // Boleto vale pra qualquer cliente cadastrado (pessoa física ou empresa);
                // só precisa ter um cliente escolhido, pra saber de quem cobrar.
                if (_clienteSelecionado == null)
                {
                    TxtAvisoBoleto.Visibility = Visibility.Visible;
                    MessageBox.Show(
                        "Pra vender no Boleto, a venda precisa ter um cliente. Selecione um em \"Cliente (F5)\" antes de concluir.",
                        "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                MeioPagamento = "Boleto";
                ValorRecebido = _total;
            }
            else
            {
                var valorDinheiro = ValorDoCampo(TxtValorDinheiro);
                var valorCredito = ValorDoCampo(TxtValorCredito);
                var valorDebito = ValorDoCampo(TxtValorDebito);
                var valorPix = ValorDoCampo(TxtValorPix);

                var totalRecebido = valorDinheiro + valorCredito + valorDebito + valorPix;

                if (totalRecebido < _total)
                {
                    MessageBox.Show(
                        $"Ainda falta receber {(_total - totalRecebido):C2} pra concluir a venda.",
                        "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Monta a descrição juntando só as formas que realmente tiveram valor lançado
                // (permite vender dividido em mais de uma forma de pagamento).
                var partes = new List<string>();
                if (valorDinheiro > 0) partes.Add($"Dinheiro ({valorDinheiro:C2})");
                if (valorCredito > 0) partes.Add($"Cartão de Crédito ({valorCredito:C2})");
                if (valorDebito > 0) partes.Add($"Cartão de Débito ({valorDebito:C2})");
                if (valorPix > 0) partes.Add($"Pix ({valorPix:C2})");

                MeioPagamento = string.Join(" + ", partes);
                ValorRecebido = totalRecebido;
            }

            Imprimir = ChkImprimir.IsChecked == true;

            DialogResult = true;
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
                BtnConcluirVenda_Click(sender, e);
            else if (e.Key == Key.Escape)
                BtnFechar_Click(sender, e);
        }
    }
}
