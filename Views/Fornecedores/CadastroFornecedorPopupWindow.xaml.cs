using System.Windows;

namespace Papelaria
{
    /// <summary>
    /// Popup pequeno que hospeda a CadastroFornecedorView (a mesma tela usada no menu
    /// Fornecedores) dentro de uma janela normal, pra telas que precisam de resposta na
    /// hora — como a seleção de fornecedor dentro do Cadastro de Produto.
    /// </summary>
    public partial class CadastroFornecedorPopupWindow : Window
    {
        /// <summary>Fornecedor criado/editado (null se o usuário cancelou ou fechou sem salvar).</summary>
        public FornecedorCadastro FornecedorResultado { get; private set; }

        /// <summary>Construtor usado para CADASTRAR um fornecedor novo.</summary>
        public CadastroFornecedorPopupWindow()
        {
            InitializeComponent();
            Conteudo.Concluido += OnConcluido;
        }

        /// <summary>Construtor usado para EDITAR um fornecedor já existente.</summary>
        public CadastroFornecedorPopupWindow(FornecedorCadastro fornecedorExistente)
        {
            InitializeComponent();

            var conteudoEdicao = new CadastroFornecedorView(fornecedorExistente);
            conteudoEdicao.Concluido += OnConcluido;
            Content = conteudoEdicao;
        }

        private void OnConcluido(FornecedorCadastro fornecedor)
        {
            FornecedorResultado = fornecedor;
            DialogResult = fornecedor != null;
            Close();
        }
    }
}
