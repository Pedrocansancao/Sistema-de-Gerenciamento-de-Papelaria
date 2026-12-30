using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Papelaria
{
    /// <summary>Representa um fornecedor vinculado ao produto, com o código de referência dele.</summary>
    public class FornecedorVinculado : INotifyPropertyChanged
    {
        private string _fornecedor;
        public string Fornecedor
        {
            get => _fornecedor;
            set { _fornecedor = value; OnPropertyChanged(nameof(Fornecedor)); }
        }

        private string _codigoRef;
        public string CodigoRef
        {
            get => _codigoRef;
            set { _codigoRef = value; OnPropertyChanged(nameof(CodigoRef)); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string nome) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nome));
    }

    public partial class CadastroProdutoView : UserControl
    {
        /// <summary>
        /// Disparado quando o cadastro termina — com o produto salvo, ou com null se foi
        /// cancelado. Usado por quem hospeda essa tela dentro de um popup (ex:
        /// CadastroProdutoPopupWindow) pra saber a hora de fechar e pegar o resultado.
        /// Quem usa essa tela navegando pelo menu (dentro do MainWindow) pode ignorar.
        /// </summary>
        public event Action<Produto> Concluido;

        private readonly Produto _produtoEditando;

        private readonly ObservableCollection<FornecedorVinculado> _fornecedores = new ObservableCollection<FornecedorVinculado>();

        public CadastroProdutoView()
        {
            InitializeComponent();

            // Começa com uma linha em branco, igual ao print
            _fornecedores.Add(new FornecedorVinculado());
            ListaFornecedores.ItemsSource = _fornecedores;

            // Produto novo começa em "Sem limite definido".
            CboLimiteEstoque.SelectedIndex = 0;

            Loaded += (s, e) => TxtNome.Focus();
        }

        public CadastroProdutoView(Produto produtoExistente) : this()
        {
            _produtoEditando = produtoExistente;
            PreencherFormulario(produtoExistente);
            CarregarFornecedoresDoProduto(produtoExistente);
        }

        /// <summary>Mostra na aba Fornecedores os fornecedores que já estavam vinculados a esse produto no banco.</summary>
        private void CarregarFornecedoresDoProduto(Produto produto)
        {
            try
            {
                var vinculados = ProdutoFornecedoresRepositorio.Carregar(produto.Id);
                if (vinculados.Count == 0)
                    return;

                _fornecedores.Clear();
                foreach (var vinculado in vinculados)
                    _fornecedores.Add(vinculado);

                // Linha em branco no fim, pra adicionar mais um fornecedor.
                _fornecedores.Add(new FornecedorVinculado());
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Falha ao carregar fornecedores do produto: " + ex);
            }
        }

        private void PreencherFormulario(Produto produto)
        {
            TxtCodigo.Text = produto.Codigo;
            TxtCodigoExtra.Text = produto.CodigoExtra;
            TxtEan.Text = produto.Ean;
            TxtNome.Text = produto.Nome;
            if (produto.Data.HasValue)
            {
                TxtData.Text = produto.Data.Value.ToString("dd/MM/yyyy");
                TxtData.Foreground = System.Windows.Media.Brushes.Black;
            }
            TxtPreco.Text = produto.Preco.ToString("F2", new CultureInfo("pt-BR"));
            TxtPrecoCusto.Text = produto.PrecoCusto.ToString("F2", new CultureInfo("pt-BR"));
            TxtDisponivel.Text = produto.Disponivel.ToString();
            ChkPermiteFracionamento.IsChecked = produto.PermiteFracionamento;

            foreach (ComboBoxItem item in CboUnidade.Items)
            {
                if ((string)item.Content == produto.Unidade)
                {
                    CboUnidade.SelectedItem = item;
                    break;
                }
            }

            // Restaura o limite de estoque que foi salvo (antes ele sempre voltava ao padrão ao editar).
            foreach (ComboBoxItem item in CboLimiteEstoque.Items)
            {
                if ((string)item.Content == produto.LimiteEstoque)
                {
                    CboLimiteEstoque.SelectedItem = item;
                    break;
                }
            }

            // Dados fiscais (aba Tributação).
            if (!string.IsNullOrEmpty(produto.Ncm))
            {
                TxtNcm.Foreground = System.Windows.Media.Brushes.Black;
                TxtNcm.Text = produto.Ncm;
            }
            TxtCest.Text = produto.Cest ?? "";
            TxtCest.IsEnabled = !string.IsNullOrEmpty(produto.Ncm) || !string.IsNullOrEmpty(produto.Cest);
            TxtTributacaoFiscal.Text = produto.Tributacao ?? "";
        }

        // ===================== MÁSCARAS DE DIGITAÇÃO =====================

        private static string SomenteDigitos(string texto) =>
            new string((texto ?? string.Empty).Where(char.IsDigit).ToArray());

        /// <summary>Agrupa os dígitos em blocos (ex: NCM 4-2-2, Data 2-2-4) com um separador entre eles.</summary>
        private static string AgruparComSeparador(string digitos, int[] tamanhosGrupos, char separador)
        {
            var maxDigitos = tamanhosGrupos.Sum();
            if (digitos.Length > maxDigitos)
                digitos = digitos.Substring(0, maxDigitos);

            var sb = new StringBuilder();
            var pos = 0;

            for (var i = 0; i < tamanhosGrupos.Length && pos < digitos.Length; i++)
            {
                var tamanho = Math.Min(tamanhosGrupos[i], digitos.Length - pos);

                if (i > 0)
                    sb.Append(separador);

                sb.Append(digitos.Substring(pos, tamanho));
                pos += tamanho;
            }

            return sb.ToString();
        }

        /// <summary>Formata os dígitos como dinheiro (os 2 últimos dígitos viram os centavos).</summary>
        private static string FormatarMoeda(string digitos)
        {
            if (!long.TryParse(string.IsNullOrEmpty(digitos) ? "0" : digitos, out var centavos))
                centavos = 0;

            var valor = centavos / 100m;
            return valor.ToString("N2", new CultureInfo("pt-BR"));
        }

        /// <summary>Aplica a máscara ao campo, evitando loop infinito de TextChanged.</summary>
        private static void AplicarMascara(TextBox caixa, Func<string, string> formatar)
        {
            var digitosAtuais = SomenteDigitos(caixa.Text);
            var textoFormatado = formatar(digitosAtuais);

            if (caixa.Text != textoFormatado)
            {
                caixa.Text = textoFormatado;
                caixa.CaretIndex = caixa.Text.Length;
            }
        }

        // ===================== CAMPOS DE DINHEIRO (Preço de Venda / Preço de Custo) =====================
        // Digitação normal: aceita 0, vírgula e até 2 casas decimais (ex.: 0,55 ou 1250,90).
        // Antes a máscara empurrava os dígitos da direita pra esquerda e ignorava o "0" inicial.

        private static readonly Regex PadraoMoeda = new Regex(@"^\d{0,9}(,\d{0,2})?$", RegexOptions.Compiled);

        private void TxtMoeda_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            var caixa = (TextBox)sender;

            // O ponto do teclado numérico vira vírgula.
            var entrada = e.Text.Replace('.', ',');

            var novoTexto = caixa.Text
                .Remove(caixa.SelectionStart, caixa.SelectionLength)
                .Insert(caixa.SelectionStart, entrada);

            if (!PadraoMoeda.IsMatch(novoTexto))
            {
                e.Handled = true;
                return;
            }

            if (entrada != e.Text)
            {
                e.Handled = true;
                var posicao = caixa.SelectionStart + entrada.Length;
                caixa.Text = novoTexto;
                caixa.CaretIndex = posicao;
            }
        }

        private void TxtMoeda_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            if (!e.DataObject.GetDataPresent(typeof(string)))
            {
                e.CancelCommand();
                return;
            }

            var caixa = (TextBox)sender;
            var colado = ((string)e.DataObject.GetData(typeof(string))).Trim().Replace('.', ',');

            var novoTexto = caixa.Text
                .Remove(caixa.SelectionStart, caixa.SelectionLength)
                .Insert(caixa.SelectionStart, colado);

            if (!PadraoMoeda.IsMatch(novoTexto))
                e.CancelCommand();
        }

        /// <summary>Clicar no campo seleciona tudo, pra já digitar por cima do valor antigo.</summary>
        private void TxtMoeda_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var caixa = (TextBox)sender;

            if (!caixa.IsKeyboardFocusWithin)
            {
                e.Handled = true;
                caixa.Focus();
            }
        }

        private void TxtMoeda_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            ((TextBox)sender).SelectAll();
        }

        /// <summary>Ao sair do campo, completa os centavos: "5" vira "5,00" e "0,5" vira "0,50".</summary>
        private void TxtMoeda_LostFocus(object sender, RoutedEventArgs e)
        {
            var caixa = (TextBox)sender;

            if (decimal.TryParse(caixa.Text, NumberStyles.Number, new CultureInfo("pt-BR"), out var valor))
                caixa.Text = valor.ToString("F2", new CultureInfo("pt-BR"));
            else
                caixa.Text = "0,00";
        }

        /// <summary>Mostra o lucro e a margem na hora, conforme o usuário digita venda e custo.</summary>
        private void TxtPrecos_TextChanged(object sender, TextChangedEventArgs e)
        {
            // Os campos são criados em ordem; no começo o TxtMargem ainda pode ser nulo.
            if (TxtMargem == null || TxtPreco == null || TxtPrecoCusto == null)
                return;

            var pt = new CultureInfo("pt-BR");
            decimal.TryParse(TxtPreco.Text, NumberStyles.Number, pt, out var venda);
            decimal.TryParse(TxtPrecoCusto.Text, NumberStyles.Number, pt, out var custo);

            if (venda <= 0 || custo <= 0)
            {
                TxtMargem.Text = "Informe venda e custo para ver o lucro";
                TxtMargem.Foreground = System.Windows.Media.Brushes.Gray;
                return;
            }

            var lucro = venda - custo;
            var margem = lucro / venda * 100m;

            TxtMargem.Text = $"Lucro de {lucro.ToString("C2", pt)} por unidade  •  Margem de {margem.ToString("N1", pt)}%";
            TxtMargem.Foreground = lucro >= 0
                ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x05, 0x96, 0x69))
                : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xDC, 0x26, 0x26));
        }

        private void TxtCest_TextChanged(object sender, TextChangedEventArgs e)
        {
            AplicarMascara(TxtCest, digitos => AgruparComSeparador(digitos, new[] { 2, 3, 2 }, '.'));
        }

        // ===================== DATA =====================

        private const string PlaceholderData = "__/__/____";

        private void TxtData_GotFocus(object sender, RoutedEventArgs e)
        {
            if (TxtData.Text == PlaceholderData)
            {
                TxtData.Text = string.Empty;
                TxtData.Foreground = System.Windows.Media.Brushes.Black;
            }
        }

        private void TxtData_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtData.Text))
            {
                TxtData.Text = PlaceholderData;
                TxtData.Foreground = System.Windows.Media.Brushes.Gray;
            }
        }

        private void TxtData_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TxtData.Text == PlaceholderData)
                return;

            AplicarMascara(TxtData, digitos => AgruparComSeparador(digitos, new[] { 2, 2, 4 }, '/'));
        }

        // ===================== TRIBUTAÇÃO =====================

        private const string PlaceholderNcm = "Digite o NCM ou F5 para pesquisar";

        private void TxtNcm_GotFocus(object sender, RoutedEventArgs e)
        {
            if (TxtNcm.Text == PlaceholderNcm)
            {
                TxtNcm.Text = string.Empty;
                TxtNcm.Foreground = System.Windows.Media.Brushes.Black;
            }
        }

        private void TxtNcm_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtNcm.Text))
            {
                TxtNcm.Text = PlaceholderNcm;
                TxtNcm.Foreground = System.Windows.Media.Brushes.Gray;
            }
        }

        private void TxtNcm_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TxtCest == null || TxtNcm.Text == PlaceholderNcm)
                return;

            AplicarMascara(TxtNcm, digitos => AgruparComSeparador(digitos, new[] { 4, 2, 2 }, '.'));

            // O CEST só faz sentido depois que o NCM foi informado.
            var temNcm = !string.IsNullOrWhiteSpace(TxtNcm.Text);
            TxtCest.IsEnabled = temNcm;
        }

        // ===================== FORNECEDORES =====================

        /// <summary>Abre a janela de seleção e coloca o fornecedor escolhido NA LINHA informada.</summary>
        private void SelecionarFornecedorNaLinha(FornecedorVinculado linha)
        {
            var janela = new FornecedorSelecaoWindow { Owner = Window.GetWindow(this) };
            var resultado = janela.ShowDialog();

            if (resultado != true || janela.FornecedorSelecionado == null)
                return;

            var nome = janela.FornecedorSelecionado.Nome?.Trim();

            var jaExiste = _fornecedores.Any(f => !ReferenceEquals(f, linha) &&
                string.Equals(f.Fornecedor?.Trim(), nome, StringComparison.OrdinalIgnoreCase));

            if (jaExiste)
            {
                MessageBox.Show("Esse fornecedor já está na lista do produto.", "Atenção",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            linha.Fornecedor = nome;

            // Mantém sempre uma linha em branco no fim, pra adicionar outro fornecedor
            // sem precisar de botão extra.
            if (!_fornecedores.Any(f => string.IsNullOrWhiteSpace(f.Fornecedor)))
                _fornecedores.Add(new FornecedorVinculado());
        }

        private void BtnAdicionarFornecedor_Click(object sender, RoutedEventArgs e)
        {
            // Se já existe uma linha em branco, usa ela. Antes o botão sempre criava uma linha
            // nova e deixava a em branco para trás (por isso o campo "duplicava").
            var linha = _fornecedores.FirstOrDefault(f => string.IsNullOrWhiteSpace(f.Fornecedor));
            var criouLinha = false;

            if (linha == null)
            {
                linha = new FornecedorVinculado();
                _fornecedores.Add(linha);
                criouLinha = true;
            }

            SelecionarFornecedorNaLinha(linha);

            // Cancelou a seleção: não deixa uma linha em branco sobrando.
            if (criouLinha && string.IsNullOrWhiteSpace(linha.Fornecedor))
                _fornecedores.Remove(linha);
        }

        /// <summary>Lupa ao lado do campo: escolhe o fornecedor daquela linha.</summary>
        private void BtnBuscarFornecedor_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is FornecedorVinculado linha)
                SelecionarFornecedorNaLinha(linha);
        }

        /// <summary>Clicar no campo também abre a seleção.</summary>
        private void LinhaFornecedor_Click(object sender, MouseButtonEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is FornecedorVinculado linha)
            {
                e.Handled = true;
                SelecionarFornecedorNaLinha(linha);
            }
        }

        /// <summary>F5 no campo (como diz o rótulo "Fornecedor (F5)") abre a seleção.</summary>
        private void LinhaFornecedor_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F5 && (sender as FrameworkElement)?.DataContext is FornecedorVinculado linha)
            {
                e.Handled = true;
                SelecionarFornecedorNaLinha(linha);
            }
        }

        private void BtnRemoverFornecedor_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is FornecedorVinculado item)
            {
                _fornecedores.Remove(item);

                // Sempre deixa pelo menos uma linha em branco disponível
                if (_fornecedores.Count == 0)
                    _fornecedores.Add(new FornecedorVinculado());
            }
        }

        // ===================== ABAS =====================

        private void Aba_Click(object sender, RoutedEventArgs e)
        {
            PainelCadastro.Visibility = Visibility.Collapsed;
            PainelTributacao.Visibility = Visibility.Collapsed;
            PainelFornecedores.Visibility = Visibility.Collapsed;

            IndicadorCadastro.Background = System.Windows.Media.Brushes.Transparent;
            IndicadorTributacao.Background = System.Windows.Media.Brushes.Transparent;
            IndicadorFornecedores.Background = System.Windows.Media.Brushes.Transparent;

            TabCadastro.Foreground = System.Windows.Media.Brushes.Gray;
            TabTributacao.Foreground = System.Windows.Media.Brushes.Gray;
            TabFornecedores.Foreground = System.Windows.Media.Brushes.Gray;

            var azul = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x12, 0x96, 0xF3));
            var preto = System.Windows.Media.Brushes.Black;

            if (sender == TabCadastro)
            {
                PainelCadastro.Visibility = Visibility.Visible;
                IndicadorCadastro.Background = azul;
                TabCadastro.Foreground = preto;
            }
            else if (sender == TabTributacao)
            {
                PainelTributacao.Visibility = Visibility.Visible;
                IndicadorTributacao.Background = azul;
                TabTributacao.Foreground = preto;
            }
            else if (sender == TabFornecedores)
            {
                PainelFornecedores.Visibility = Visibility.Visible;
                IndicadorFornecedores.Background = azul;
                TabFornecedores.Foreground = preto;
            }
        }

        // ===================== GERAR CÓDIGO DE BARRAS =====================

        private static readonly Random _random = new Random();

        private void BtnGerarCodigoBarras_Click(object sender, RoutedEventArgs e)
        {
            var codigoBarras = GerarEan13();

            TxtCodigo.Text = codigoBarras;
            TxtEan.Text = codigoBarras;
        }

        /// <summary>Gera um EAN-13 com os 12 primeiros dígitos aleatórios e o 13º
        /// (dígito verificador) calculado de verdade, para o código ser válido.</summary>
        private static string GerarEan13()
        {
            var digitos = new int[13];

            for (var i = 0; i < 12; i++)
                digitos[i] = _random.Next(0, 10);

            var soma = 0;
            for (var i = 0; i < 12; i++)
                soma += digitos[i] * (i % 2 == 0 ? 1 : 3);

            var digitoVerificador = (10 - (soma % 10)) % 10;
            digitos[12] = digitoVerificador;

            return string.Concat(digitos);
        }

        // ===================== CAMPOS SOMENTE NÚMEROS =====================

        private void TxtNumerico_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            // Só dígitos — a formatação (pontuação/vírgula/barra) é adicionada
            // automaticamente pela máscara de cada campo.
            e.Handled = !e.Text.All(char.IsDigit);
        }

        private void TxtNumerico_Pasting(object sender, DataObjectPastingEventArgs e)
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

        // ===================== SALVAR / CANCELAR =====================

        private void BtnSalvar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtNome.Text))
            {
                MessageBox.Show("Informe o nome do produto.", "Atenção",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtNome.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(TxtCodigo.Text))
            {
                MessageBox.Show("Informe o código do produto.", "Atenção",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtCodigo.Focus();
                return;
            }

            if (!decimal.TryParse(TxtPreco.Text, NumberStyles.Any, new CultureInfo("pt-BR"), out var preco))
            {
                MessageBox.Show("Informe um preço de venda válido.", "Atenção",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtPreco.Focus();
                return;
            }

            // Preço de custo é obrigatório só em produto novo (os importados do sistema antigo vieram sem custo).
            if (!decimal.TryParse(TxtPrecoCusto.Text, NumberStyles.Any, new CultureInfo("pt-BR"), out var precoCusto)
                || (precoCusto <= 0 && _produtoEditando == null))
            {
                MessageBox.Show("Informe o preço de custo do produto (maior que zero). " +
                                "Ele é necessário para calcular o lucro.", "Atenção",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtPrecoCusto.Focus();
                return;
            }

            int.TryParse(TxtDisponivel.Text, out var disponivel);

            var produto = _produtoEditando ?? new Produto();

            produto.Codigo = TxtCodigo.Text.Trim();
            produto.CodigoExtra = TxtCodigoExtra.Text.Trim();
            produto.Ean = TxtEan.Text.Trim();
            produto.Nome = TxtNome.Text.Trim();
            produto.Data = DateTime.TryParseExact(TxtData.Text, "dd/MM/yyyy", CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var dataConvertida) ? dataConvertida : (DateTime?)null;
            produto.Preco = preco;
            produto.PrecoCusto = precoCusto;
            produto.ControlarEstoque = true;
            produto.Disponivel = disponivel;
            produto.LimiteEstoque = (CboLimiteEstoque.SelectedItem as ComboBoxItem)?.Content?.ToString();
            produto.Unidade = (CboUnidade.SelectedItem as ComboBoxItem)?.Content?.ToString();
            produto.PermiteFracionamento = ChkPermiteFracionamento.IsChecked == true;
            produto.Ncm = TxtNcm.Text == PlaceholderNcm ? "" : TxtNcm.Text.Trim();
            produto.Cest = TxtCest.Text.Trim();
            produto.Tributacao = TxtTributacaoFiscal.Text.Trim();

            try
            {
                if (_produtoEditando == null)
                    ProdutosRepositorioTemporario.Adicionar(produto);
                else
                    ProdutosRepositorioTemporario.Atualizar(produto);
            }
            catch (Exception ex)
            {
                var detalhe = ex.InnerException?.Message ?? ex.Message;
                var mensagem = detalhe.Contains("Duplicate entry")
                    ? "Já existe um produto com esse código. Use outro código ou gere um novo."
                    : "Não foi possível salvar o produto:\n" + detalhe;

                MessageBox.Show(mensagem, "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Grava os fornecedores da aba "Fornecedores" (antes eles nunca iam para o banco).
            try
            {
                var naoEncontrados = ProdutoFornecedoresRepositorio.Salvar(produto.Id, _fornecedores);

                if (naoEncontrados.Count > 0)
                {
                    MessageBox.Show(
                        "O produto foi salvo, mas estes fornecedores não existem mais no cadastro e não foram vinculados:\n\n" +
                        string.Join("\n", naoEncontrados),
                        "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "O produto foi salvo, mas não foi possível salvar os fornecedores:\n" + (ex.InnerException?.Message ?? ex.Message),
                    "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            Concluido?.Invoke(produto);
            VoltarParaProdutos();
        }

        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            Concluido?.Invoke(null);
            VoltarParaProdutos();
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            Concluido?.Invoke(null);
            VoltarParaProdutos();
        }

        /// <summary>Sempre volta pra lista de Produtos, tanto ao salvar quanto ao cancelar.</summary>
        private void VoltarParaProdutos()
        {
            if (Window.GetWindow(this) is MainWindow mainWindow)
                mainWindow.ContentArea.Content = new ProdutosView();
        }

        private void UserControl_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F2)
                BtnSalvar_Click(sender, e);
            else if (e.Key == Key.Escape)
                BtnCancelar_Click(sender, e);
        }
    }
}
