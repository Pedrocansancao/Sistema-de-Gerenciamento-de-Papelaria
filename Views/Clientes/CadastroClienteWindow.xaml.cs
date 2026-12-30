using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Papelaria
{
    public partial class CadastroClienteWindow : Window
    {
        /// <summary>
        /// Preenchido quando a janela é usada para CRIAR um cliente novo.
        /// A tela de Clientes lê essa propriedade depois de chamar ShowDialog().
        /// </summary>
        public Cliente ClienteCriado { get; private set; }

        /// <summary>
        /// Cliente que está sendo editado (null quando é um cadastro novo).
        /// </summary>
        private readonly Cliente _clienteEditando;

        /// <summary>Construtor usado para CADASTRAR um cliente novo.</summary>
        public CadastroClienteWindow()
        {
            InitializeComponent();

            ChkEmpresa.IsChecked = false;
            AtualizarPaineis();

            Loaded += (s, e) => TxtNome.Focus();
        }

        /// <summary>Construtor usado para EDITAR um cliente já existente.</summary>
        public CadastroClienteWindow(Cliente clienteExistente) : this()
        {
            _clienteEditando = clienteExistente;
            PreencherFormulario(clienteExistente);
        }

        private void PreencherFormulario(Cliente cliente)
        {
            ChkEmpresa.IsChecked = cliente.IsEmpresa;
            AtualizarPaineis();

            TxtNome.Text = cliente.Nome;
            TxtTelefone.Text = cliente.Telefone;
            TxtCelular.Text = cliente.Celular;
            TxtEndereco.Text = cliente.Endereco;
            TxtEmail.Text = cliente.Email;
            TxtObservacoes.Text = cliente.Observacoes;
            TxtInfoExtra1.Text = cliente.InfoExtra1;
            TxtInfoExtra2.Text = cliente.InfoExtra2;

            if (cliente.IsEmpresa)
            {
                TxtIe.Text = cliente.Ie;
                ChkIsentoIe.IsChecked = cliente.IsentoIe;
                TxtCnpj.Text = cliente.Cnpj;
                ChkNaoContribuinteIcms.IsChecked = cliente.NaoContribuinteIcms;
            }
            else
            {
                DpDataNascimento.SelectedDate = cliente.DataNascimento;

                foreach (ComboBoxItem item in CboGenero.Items)
                {
                    if ((string)item.Content == cliente.Genero)
                    {
                        CboGenero.SelectedItem = item;
                        break;
                    }
                }

                TxtRg.Text = cliente.Rg;
                ChkProdutorRuralPessoa.IsChecked = cliente.ProdutorRural;
                TxtCpf.Text = cliente.Cpf;
                TxtPai.Text = cliente.Pai;
                TxtMae.Text = cliente.Mae;
            }
        }

        // ===================== ALTERNÂNCIA EMPRESA / PESSOA FÍSICA =====================

        // ===================== CAMPOS SOMENTE NÚMEROS =====================

        /// <summary>Bloqueia a digitação de qualquer caractere que não seja número.</summary>
        private void TxtNumerico_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }

        /// <summary>Bloqueia colar (Ctrl+V) texto que contenha letras ou símbolos.</summary>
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

        private void ChkEmpresa_CheckedChanged(object sender, RoutedEventArgs e)
        {
            AtualizarPaineis();
        }

        private void AtualizarPaineis()
        {
            bool ehEmpresa = ChkEmpresa.IsChecked == true;

            PainelEmpresa.Visibility = ehEmpresa ? Visibility.Visible : Visibility.Collapsed;

            var visibilidadePessoaFisica = ehEmpresa ? Visibility.Collapsed : Visibility.Visible;
            PainelPessoaFisica.Visibility = visibilidadePessoaFisica;
            PainelPessoaFisica2.Visibility = visibilidadePessoaFisica;
            PainelPaiMae.Visibility = visibilidadePessoaFisica;
        }

        // ===================== SALVAR / CANCELAR =====================

        private void BtnSalvar_Click(object sender, RoutedEventArgs e)
        {
            bool ehEmpresa = ChkEmpresa.IsChecked == true;

            if (string.IsNullOrWhiteSpace(TxtNome.Text))
            {
                MessageBox.Show("Informe o nome do cliente.", "Atenção",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtNome.Focus();
                return;
            }

            if (ehEmpresa)
            {
                if (string.IsNullOrWhiteSpace(TxtIe.Text))
                {
                    MessageBox.Show("Informe a I.E. da empresa.", "Atenção",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    TxtIe.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(TxtCnpj.Text))
                {
                    MessageBox.Show("Informe o CNPJ da empresa.", "Atenção",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    TxtCnpj.Focus();
                    return;
                }
            }
            else
            {
                if (string.IsNullOrWhiteSpace(TxtCpf.Text))
                {
                    MessageBox.Show("Informe o CPF do cliente.", "Atenção",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    TxtCpf.Focus();
                    return;
                }
            }

            // Se já existe um cliente sendo editado, atualiza ele mesmo (mesma referência).
            // Se não, cria um cliente novo. TODO: trocar por INSERT/UPDATE real no MySQL.
            var cliente = _clienteEditando ?? new Cliente();

            cliente.IsEmpresa = ehEmpresa;
            cliente.Nome = TxtNome.Text.Trim();
            cliente.Telefone = TxtTelefone.Text.Trim();
            cliente.Celular = TxtCelular.Text.Trim();
            cliente.Endereco = TxtEndereco.Text.Trim();
            cliente.Email = TxtEmail.Text.Trim();
            cliente.Observacoes = TxtObservacoes.Text.Trim();
            cliente.InfoExtra1 = TxtInfoExtra1.Text.Trim();
            cliente.InfoExtra2 = TxtInfoExtra2.Text.Trim();

            if (ehEmpresa)
            {
                cliente.Ie = TxtIe.Text.Trim();
                cliente.IsentoIe = ChkIsentoIe.IsChecked == true;
                cliente.Cnpj = TxtCnpj.Text.Trim();
                cliente.NaoContribuinteIcms = ChkNaoContribuinteIcms.IsChecked == true;
            }
            else
            {
                cliente.DataNascimento = DpDataNascimento.SelectedDate;
                cliente.Genero = (CboGenero.SelectedItem as ComboBoxItem)?.Content?.ToString();
                cliente.Rg = TxtRg.Text.Trim();
                cliente.ProdutorRural = ChkProdutorRuralPessoa.IsChecked == true;
                cliente.Cpf = TxtCpf.Text.Trim();
                cliente.Pai = TxtPai.Text.Trim();
                cliente.Mae = TxtMae.Text.Trim();
            }

            cliente.NotificarAtualizacaoCompleta();

            if (_clienteEditando == null)
                ClienteCriado = cliente;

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
