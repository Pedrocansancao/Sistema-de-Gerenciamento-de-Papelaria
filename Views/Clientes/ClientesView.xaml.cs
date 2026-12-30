using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Papelaria
{
    public partial class ClientesView : UserControl
    {
        private readonly ObservableCollection<Cliente> _clientesFiltrados = new ObservableCollection<Cliente>();

        public ClientesView()
        {
            InitializeComponent();

            GridClientes.ItemsSource = _clientesFiltrados;

            AtualizarLista();
        }

        private void AtualizarLista()
        {
            AplicarFiltro(TxtBusca?.Text ?? string.Empty);
            TxtTitulo.Text = $"Clientes ({ClientesRepositorioTemporario.Clientes.Count})";
        }

        private void AplicarFiltro(string termo)
        {
            _clientesFiltrados.Clear();

            IEnumerable<Cliente> lista = ClientesRepositorioTemporario.Clientes;

            if (RbFiltroEmpresa?.IsChecked == true)
                lista = lista.Where(c => c.IsEmpresa);
            else if (RbFiltroPessoaFisica?.IsChecked == true)
                lista = lista.Where(c => !c.IsEmpresa);

            if (!string.IsNullOrWhiteSpace(termo))
            {
                lista = lista.Where(c =>
                    (c.Nome != null && c.Nome.ToLower().Contains(termo.ToLower())) ||
                    (c.Codigo != null && c.Codigo.Contains(termo)) ||
                    (c.Cpf != null && c.Cpf.Contains(termo)) ||
                    (c.Cnpj != null && c.Cnpj.Contains(termo)) ||
                    (c.Rg != null && c.Rg.Contains(termo)) ||
                    (c.Telefone != null && c.Telefone.Contains(termo)) ||
                    (c.Celular != null && c.Celular.Contains(termo)));
            }

            foreach (var cliente in lista)
                _clientesFiltrados.Add(cliente);
        }

        private void FiltroTipo_Changed(object sender, RoutedEventArgs e)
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
                mainWindow.ContentArea.Content = new CadastroClienteView();
        }

        private void BtnEditarLinha_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is Cliente cliente && Window.GetWindow(this) is MainWindow mainWindow)
            {
                mainWindow.ContentArea.Content = new CadastroClienteView(cliente);
            }
        }
    }
}
