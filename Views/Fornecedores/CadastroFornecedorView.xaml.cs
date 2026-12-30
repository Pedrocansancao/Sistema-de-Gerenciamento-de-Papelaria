using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Papelaria
{
    /// <summary>
    /// Representa um fornecedor cadastrado.
    /// TODO: substituir por uma classe alimentada de verdade pela tabela "fornecedores" no MySQL.
    /// </summary>
    public class FornecedorCadastro
    {
        public int Id { get; set; }

        public string Nome { get; set; }
        public string Telefone { get; set; }
        public string Cnpj { get; set; }
        public bool NaoContribuinteIcms { get; set; }
        public string Ie { get; set; }
        public bool IsentoIe { get; set; }
        public bool RegimeEspecialIcms { get; set; }
        public string Endereco { get; set; }
        public string Email { get; set; }
        public string Observacoes { get; set; }
    }

    public partial class CadastroFornecedorView : UserControl
    {
        /// <summary>
        /// Disparado quando o cadastro termina — com o fornecedor salvo, ou com null se foi
        /// cancelado. Usado por quem hospeda essa tela dentro de um popup (ex:
        /// CadastroFornecedorPopupWindow) pra saber a hora de fechar e pegar o resultado.
        /// </summary>
        public event System.Action<FornecedorCadastro> Concluido;

        private readonly FornecedorCadastro _fornecedorEditando;

        public CadastroFornecedorView()
        {
            InitializeComponent();

            Loaded += (s, e) => TxtNome.Focus();
        }

        public CadastroFornecedorView(FornecedorCadastro fornecedorExistente) : this()
        {
            _fornecedorEditando = fornecedorExistente;
            PreencherFormulario(fornecedorExistente);
        }

        private void PreencherFormulario(FornecedorCadastro fornecedor)
        {
            TxtNome.Text = fornecedor.Nome;
            TxtTelefone.Text = fornecedor.Telefone;
            TxtCnpj.Text = fornecedor.Cnpj;
            ChkNaoContribuinteIcms.IsChecked = fornecedor.NaoContribuinteIcms;
            ChkIsentoIe.IsChecked = fornecedor.IsentoIe;
            TxtIe.Text = fornecedor.Ie;
            ChkRegimeEspecialIcms.IsChecked = fornecedor.RegimeEspecialIcms;
            TxtEndereco.Text = fornecedor.Endereco;
            TxtEmail.Text = fornecedor.Email;
            TxtObservacoes.Text = fornecedor.Observacoes;
        }

        // ===================== CAMPOS SOMENTE NÚMEROS =====================

        private void TxtNumerico_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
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

        // ===================== MÁSCARAS =====================

        private static string SomenteDigitos(string texto) =>
            new string((texto ?? string.Empty).Where(char.IsDigit).ToArray());

        /// <summary>Aplica um padrão tipo "##.###.###/####-##", onde # é dígito e o resto é literal.</summary>
        private static string AplicarPadrao(string digitos, string padrao)
        {
            var sb = new StringBuilder();
            var di = 0;

            foreach (var c in padrao)
            {
                if (di >= digitos.Length)
                    break;

                if (c == '#')
                {
                    sb.Append(digitos[di]);
                    di++;
                }
                else
                {
                    sb.Append(c);
                }
            }

            return sb.ToString();
        }

        private static void AplicarMascara(TextBox caixa, string padrao)
        {
            var digitos = SomenteDigitos(caixa.Text);
            var maxDigitos = padrao.Count(c => c == '#');

            if (digitos.Length > maxDigitos)
                digitos = digitos.Substring(0, maxDigitos);

            var textoFormatado = AplicarPadrao(digitos, padrao);

            if (caixa.Text != textoFormatado)
            {
                caixa.Text = textoFormatado;
                caixa.CaretIndex = caixa.Text.Length;
            }
        }

        private void TxtCnpj_TextChanged(object sender, TextChangedEventArgs e)
        {
            AplicarMascara(TxtCnpj, "##.###.###/####-##");
        }

        private void TxtTelefone_TextChanged(object sender, TextChangedEventArgs e)
        {
            AplicarMascara(TxtTelefone, "(##) #####-####");
        }

        // ===================== TRAVAR I.E. =====================

        private void AtualizarTravaIe(object sender, RoutedEventArgs e)
        {
            if (TxtIe == null)
                return;

            var deveTravar = ChkNaoContribuinteIcms.IsChecked == true || ChkIsentoIe.IsChecked == true;

            TxtIe.IsEnabled = !deveTravar;

            if (deveTravar)
                TxtIe.Text = string.Empty;
        }

        // ===================== SALVAR / CANCELAR =====================

        private void BtnSalvar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtNome.Text))
            {
                MessageBox.Show("Informe o nome do fornecedor.", "Atenção",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtNome.Focus();
                return;
            }

            var fornecedor = _fornecedorEditando ?? new FornecedorCadastro();

            fornecedor.Nome = TxtNome.Text.Trim();
            fornecedor.Telefone = TxtTelefone.Text.Trim();
            fornecedor.Cnpj = TxtCnpj.Text.Trim();
            fornecedor.NaoContribuinteIcms = ChkNaoContribuinteIcms.IsChecked == true;
            fornecedor.Ie = TxtIe.Text.Trim();
            fornecedor.IsentoIe = ChkIsentoIe.IsChecked == true;
            fornecedor.RegimeEspecialIcms = ChkRegimeEspecialIcms.IsChecked == true;
            fornecedor.Endereco = TxtEndereco.Text.Trim();
            fornecedor.Email = TxtEmail.Text.Trim();
            fornecedor.Observacoes = TxtObservacoes.Text.Trim();

            if (_fornecedorEditando == null)
                FornecedoresRepositorioTemporario.Adicionar(fornecedor);
            else
                FornecedoresRepositorioTemporario.Atualizar(fornecedor);

            Concluido?.Invoke(fornecedor);
            VoltarParaFornecedores();
        }

        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            Concluido?.Invoke(null);
            VoltarParaFornecedores();
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            Concluido?.Invoke(null);
            VoltarParaFornecedores();
        }

        /// <summary>Sempre volta pra lista de Fornecedores, tanto ao salvar quanto ao cancelar
        /// (quando essa tela estiver navegando dentro do MainWindow — dentro de um popup, não
        /// faz nada aqui, e quem abriu o popup é que decide o que fazer com o Concluido).</summary>
        private void VoltarParaFornecedores()
        {
            if (Window.GetWindow(this) is MainWindow mainWindow)
                mainWindow.ContentArea.Content = new FornecedoresView();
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
