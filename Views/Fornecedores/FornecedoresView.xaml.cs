using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Papelaria
{
    public partial class FornecedoresView : UserControl
    {
        private readonly ObservableCollection<FornecedorCadastro> _fornecedoresFiltrados = new ObservableCollection<FornecedorCadastro>();

        public FornecedoresView()
        {
            InitializeComponent();

            GridFornecedores.ItemsSource = _fornecedoresFiltrados;

            AtualizarLista();
        }

        private void AtualizarLista()
        {
            AplicarFiltro(TxtBusca?.Text ?? string.Empty);
            TxtTitulo.Text = $"Fornecedores ({FornecedoresRepositorioTemporario.Fornecedores.Count})";
        }

        private void AplicarFiltro(string termo)
        {
            _fornecedoresFiltrados.Clear();

            IEnumerable<FornecedorCadastro> lista = FornecedoresRepositorioTemporario.Fornecedores;

            if (RbFiltroComCnpj?.IsChecked == true)
                lista = lista.Where(f => !string.IsNullOrWhiteSpace(f.Cnpj));
            else if (RbFiltroIsentoIe?.IsChecked == true)
                lista = lista.Where(f => f.IsentoIe);

            if (!string.IsNullOrWhiteSpace(termo))
            {
                lista = lista.Where(f =>
                    (f.Nome != null && f.Nome.ToLower().Contains(termo.ToLower())) ||
                    (f.Cnpj != null && f.Cnpj.Contains(termo)) ||
                    (f.Telefone != null && f.Telefone.Contains(termo)) ||
                    (f.Email != null && f.Email.ToLower().Contains(termo.ToLower())));
            }

            foreach (var fornecedor in lista)
                _fornecedoresFiltrados.Add(fornecedor);
        }

        private void Filtro_Changed(object sender, RoutedEventArgs e)
        {
            AplicarFiltro(TxtBusca?.Text ?? string.Empty);
            BtnFiltro.IsChecked = false;
        }

        private void TxtBusca_TextChanged(object sender, TextChangedEventArgs e)
        {
            AplicarFiltro(TxtBusca.Text);
        }

        private void BtnAdicionar_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow mainWindow)
                mainWindow.ContentArea.Content = new CadastroFornecedorView();
        }

        private void BtnEditarLinha_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is FornecedorCadastro fornecedor && Window.GetWindow(this) is MainWindow mainWindow)
            {
                mainWindow.ContentArea.Content = new CadastroFornecedorView(fornecedor);
            }
        }

        private void BtnExcluirLinha_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is not FornecedorCadastro fornecedor)
                return;

            var janela = Window.GetWindow(this);

            // Regra: só exclui se nenhum produto dele ainda tiver estoque. Confere ANTES de perguntar.
            List<string> comEstoque;

            try
            {
                comEstoque = FornecedoresRepositorioTemporario.ProdutosComEstoque(fornecedor.Id);
            }
            catch (Exception ex)
            {
                ConfirmacaoWindow.Avisar("Não foi possível excluir",
                    "Não foi possível verificar os produtos deste fornecedor:\n" + (ex.InnerException?.Message ?? ex.Message),
                    janela);
                return;
            }

            if (comEstoque.Count > 0)
            {
                ConfirmacaoWindow.Avisar("Não é possível excluir",
                    FornecedoresRepositorioTemporario.MensagemBloqueio(fornecedor.Nome, comEstoque),
                    janela);
                return;
            }

            var confirmado = ConfirmacaoWindow.Perguntar(
                "Excluir Fornecedor",
                $"Tem certeza que deseja excluir o fornecedor \"{fornecedor.Nome}\"?\n\n" +
                "Os produtos dele continuam cadastrados, só deixam de ter esse fornecedor. " +
                "Essa ação não pode ser desfeita.",
                janela,
                "Sim, excluir");

            if (!confirmado)
                return;

            try
            {
                FornecedoresRepositorioTemporario.Excluir(fornecedor);
                AtualizarLista();
            }
            catch (InvalidOperationException ex)
            {
                ConfirmacaoWindow.Avisar("Não foi possível excluir", ex.Message, janela);
            }
            catch (Exception ex)
            {
                ConfirmacaoWindow.Avisar("Não foi possível excluir",
                    "Não foi possível excluir o fornecedor:\n" + (ex.InnerException?.Message ?? ex.Message),
                    janela);
            }
        }
    }
}
