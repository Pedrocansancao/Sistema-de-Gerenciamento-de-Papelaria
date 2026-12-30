using System.Windows;

namespace Papelaria
{
    /// <summary>
    /// Popup pequeno que hospeda a CadastroProdutoView (a mesma tela usada no menu Produtos)
    /// dentro de uma janela normal, pra telas que precisam de uma resposta na hora — como
    /// "Controle de Validade" (Estoque) e a seleção rápida de produto — sem levar o usuário
    /// pra fora da tela onde ele estava.
    /// </summary>
    public partial class CadastroProdutoPopupWindow : Window
    {
        /// <summary>Produto criado/editado (null se o usuário cancelou ou fechou sem salvar).</summary>
        public Produto ProdutoResultado { get; private set; }

        /// <summary>Construtor usado para CADASTRAR um produto novo.</summary>
        public CadastroProdutoPopupWindow()
        {
            InitializeComponent();
            Conteudo.Concluido += OnConcluido;
        }

        /// <summary>Construtor usado para EDITAR um produto já existente.</summary>
        public CadastroProdutoPopupWindow(Produto produtoExistente)
        {
            InitializeComponent();

            // Troca o conteúdo pela versão "em edição" (CadastroProdutoView não tem como
            // receber o produto existente depois de já criada via XAML).
            var conteudoEdicao = new CadastroProdutoView(produtoExistente);
            conteudoEdicao.Concluido += OnConcluido;
            Content = conteudoEdicao;
        }

        private void OnConcluido(Produto produto)
        {
            ProdutoResultado = produto;
            DialogResult = produto != null;
            Close();
        }
    }
}
