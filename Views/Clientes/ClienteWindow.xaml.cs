using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Papelaria
{
    /// <summary>
    /// Representa um cliente (Pessoa Física ou Empresa).
    /// Implementa INotifyPropertyChanged para que a tabela (DataGrid) atualize
    /// sozinha quando os dados forem editados na tela de Cadastro.
    /// </summary>
    public class Cliente : INotifyPropertyChanged
    {
        /// <summary>Chave no banco (tabela "clientes"). 0 enquanto o cliente ainda não foi salvo.</summary>
        public int Id { get; set; }

        private string _nome;
        private string _codigo;
        private string _credito;

        public string Codigo
        {
            get => _codigo;
            set { _codigo = value; OnPropertyChanged(nameof(Codigo)); }
        }

        public string Nome
        {
            get => _nome;
            set { _nome = value; OnPropertyChanged(nameof(Nome)); }
        }

        public bool IsEmpresa { get; set; }

        public string Credito
        {
            get => _credito;
            set { _credito = value; OnPropertyChanged(nameof(Credito)); }
        }

        // Comuns
        public string Telefone { get; set; }
        public string Celular { get; set; }
        public string Endereco { get; set; }
        public string Email { get; set; }
        public string Observacoes { get; set; }
        public string InfoExtra1 { get; set; }
        public string InfoExtra2 { get; set; }

        // Pessoa Física
        public DateTime? DataNascimento { get; set; }
        public string Genero { get; set; }
        public string Rg { get; set; }
        public string Cpf { get; set; }
        public bool ProdutorRural { get; set; }
        public string Pai { get; set; }
        public string Mae { get; set; }

        // Empresa
        public string Ie { get; set; }
        public bool IsentoIe { get; set; }
        public string Cnpj { get; set; }
        public bool NaoContribuinteIcms { get; set; }

        // ----- Propriedades calculadas, usadas na tabela (DataGrid) -----

        public string CpfCnpjExibicao => IsEmpresa ? Cnpj : Cpf;

        public string RgExibicao => IsEmpresa ? Ie : Rg;

        public string DataNascimentoExibicao => DataNascimento?.ToString("dd/MM/yyyy") ?? string.Empty;

        public string Iniciais
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Nome))
                    return "?";

                var partes = Nome.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);

                if (partes.Length == 0)
                    return "?";

                if (partes.Length == 1)
                    return partes[0].Substring(0, Math.Min(2, partes[0].Length)).ToUpper();

                return (partes[0][0].ToString() + partes[partes.Length - 1][0]).ToUpper();
            }
        }

        private static readonly Brush[] PaletaCores =
        {
            new SolidColorBrush(Color.FromRgb(0xF6, 0xC6, 0xC6)), // rosa
            new SolidColorBrush(Color.FromRgb(0xC6, 0xE6, 0xF6)), // azul
            new SolidColorBrush(Color.FromRgb(0xD4, 0xEB, 0xC7)), // verde
            new SolidColorBrush(Color.FromRgb(0xF6, 0xE6, 0xC6)), // amarelo
            new SolidColorBrush(Color.FromRgb(0xE0, 0xC6, 0xF6)), // roxo
            new SolidColorBrush(Color.FromRgb(0xC6, 0xF6, 0xEC)), // ciano
        };

        public Brush CorAvatar
        {
            get
            {
                var chave = string.IsNullOrWhiteSpace(Nome) ? Codigo ?? "" : Nome;
                var indice = Math.Abs(chave.GetHashCode()) % PaletaCores.Length;
                return PaletaCores[indice];
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged(string nome) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nome));

        /// <summary>Notifica a tabela que os campos calculados/derivados também mudaram.</summary>
        public void NotificarAtualizacaoCompleta()
        {
            OnPropertyChanged(nameof(Codigo));
            OnPropertyChanged(nameof(Nome));
            OnPropertyChanged(nameof(Credito));
            OnPropertyChanged(nameof(CpfCnpjExibicao));
            OnPropertyChanged(nameof(RgExibicao));
            OnPropertyChanged(nameof(DataNascimentoExibicao));
            OnPropertyChanged(nameof(Iniciais));
            OnPropertyChanged(nameof(CorAvatar));
        }
    }

    /// <summary>
    /// Guarda os clientes em memória (compartilhado entre a tela de Clientes e a janela de
    /// seleção de cliente da venda — "Cliente (F5)"), agora carregados de verdade da tabela
    /// "clientes" no MySQL via Entity Framework Core.
    /// </summary>
    public static class ClientesRepositorioTemporario
    {
        public static ObservableCollection<Cliente> Clientes { get; } = new ObservableCollection<Cliente>();

        /// <summary>Chamado uma vez, na inicialização do app (MainWindow), pra popular a lista.</summary>
        public static void CarregarDoBanco()
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            Clientes.Clear();

            foreach (var entidade in contexto.Clientes.OrderBy(c => c.Nome))
                Clientes.Add(ParaUi(entidade));
        }

        /// <summary>Insere um cliente novo no banco e adiciona na lista em memória.</summary>
        public static void Adicionar(Cliente cliente)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var entidade = new PapelariaDb.Entidades.Cliente();
            CopiarParaEntidade(cliente, entidade);

            contexto.Clientes.Add(entidade);
            contexto.SaveChanges();

            // A tela de cadastro não tem campo de "Código" pro usuário preencher, então o
            // código do cliente vira o próprio Id do banco — garante ser único sem esforço.
            entidade.Codigo = entidade.Id.ToString();
            contexto.SaveChanges();

            cliente.Id = entidade.Id;
            cliente.Codigo = entidade.Codigo;
            cliente.NotificarAtualizacaoCompleta();

            Clientes.Add(cliente);
        }

        /// <summary>Grava no banco as alterações feitas num cliente já existente.</summary>
        public static void Atualizar(Cliente cliente)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var entidade = contexto.Clientes.Find(cliente.Id);

            if (entidade == null)
                throw new InvalidOperationException($"Cliente com Id {cliente.Id} não foi encontrado no banco.");

            CopiarParaEntidade(cliente, entidade);
            contexto.SaveChanges();
        }

        private static Cliente ParaUi(PapelariaDb.Entidades.Cliente entidade) => new Cliente
        {
            Id = entidade.Id,
            Codigo = entidade.Codigo,
            Nome = entidade.Nome,
            IsEmpresa = entidade.IsEmpresa,
            Credito = entidade.Credito.ToString("F2"),
            Telefone = entidade.Telefone,
            Celular = entidade.Celular,
            Endereco = entidade.Endereco,
            Email = entidade.Email,
            Observacoes = entidade.Observacoes,
            InfoExtra1 = entidade.InfoExtra1,
            InfoExtra2 = entidade.InfoExtra2,
            DataNascimento = entidade.DataNascimento,
            Genero = entidade.Genero,
            Rg = entidade.Rg,
            Cpf = entidade.Cpf,
            ProdutorRural = entidade.ProdutorRural,
            Pai = entidade.Pai,
            Mae = entidade.Mae,
            Ie = entidade.Ie,
            IsentoIe = entidade.IsentoIe,
            Cnpj = entidade.Cnpj,
            NaoContribuinteIcms = entidade.NaoContribuinteIcms
        };

        private static void CopiarParaEntidade(Cliente cliente, PapelariaDb.Entidades.Cliente entidade)
        {
            entidade.Codigo = cliente.Codigo;
            entidade.Nome = cliente.Nome;
            entidade.IsEmpresa = cliente.IsEmpresa;
            decimal.TryParse(cliente.Credito, out var credito);
            entidade.Credito = credito;
            entidade.Telefone = cliente.Telefone;
            entidade.Celular = cliente.Celular;
            entidade.Endereco = cliente.Endereco;
            entidade.Email = cliente.Email;
            entidade.Observacoes = cliente.Observacoes;
            entidade.InfoExtra1 = cliente.InfoExtra1;
            entidade.InfoExtra2 = cliente.InfoExtra2;
            entidade.DataNascimento = cliente.DataNascimento;
            entidade.Genero = cliente.Genero;
            entidade.Rg = cliente.Rg;
            entidade.Cpf = cliente.Cpf;
            entidade.ProdutorRural = cliente.ProdutorRural;
            entidade.Pai = cliente.Pai;
            entidade.Mae = cliente.Mae;
            entidade.Ie = cliente.Ie;
            entidade.IsentoIe = cliente.IsentoIe;
            entidade.Cnpj = cliente.Cnpj;
            entidade.NaoContribuinteIcms = cliente.NaoContribuinteIcms;
        }
    }

    public partial class ClienteWindow : Window
    {
        private const string PlaceholderBusca = "Localize por nome, código, rg, cpf, telefone ou celular";

        private readonly ObservableCollection<Cliente> _clientesFiltrados = new ObservableCollection<Cliente>();

        /// <summary>
        /// Cliente escolhido pelo usuário. Fica null se a janela for fechada sem seleção.
        /// A tela de Venda lê essa propriedade depois de chamar ShowDialog().
        /// </summary>
        public Cliente ClienteSelecionado { get; private set; }

        public ClienteWindow()
        {
            InitializeComponent();

            GridClientes.ItemsSource = _clientesFiltrados;

            AplicarFiltro(string.Empty);

            Loaded += (s, e) => TxtBusca.Focus();
        }

        private void AplicarFiltro(string termo)
        {
            _clientesFiltrados.Clear();

            var lista = string.IsNullOrWhiteSpace(termo)
                ? ClientesRepositorioTemporario.Clientes
                : new ObservableCollection<Cliente>(ClientesRepositorioTemporario.Clientes.Where(c =>
                    (c.Nome != null && c.Nome.ToLower().Contains(termo.ToLower())) ||
                    (c.Codigo != null && c.Codigo.Contains(termo)) ||
                    (c.Rg != null && c.Rg.Contains(termo)) ||
                    (c.Cnpj != null && c.Cnpj.Contains(termo)) ||
                    (c.Cpf != null && c.Cpf.Contains(termo)) ||
                    (c.Telefone != null && c.Telefone.Contains(termo)) ||
                    (c.Celular != null && c.Celular.Contains(termo))));

            foreach (var cliente in lista)
                _clientesFiltrados.Add(cliente);
        }

        // ===================== BUSCA =====================

        private void TxtBusca_GotFocus(object sender, RoutedEventArgs e)
        {
            if (TxtBusca.Text == PlaceholderBusca)
            {
                TxtBusca.Text = string.Empty;
                TxtBusca.Foreground = Brushes.Black;
            }
        }

        private void TxtBusca_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtBusca.Text))
            {
                TxtBusca.Text = PlaceholderBusca;
                TxtBusca.Foreground = Brushes.Gray;
            }
        }

        private void TxtBusca_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TxtBusca.Text == PlaceholderBusca)
                return;

            AplicarFiltro(TxtBusca.Text);
        }

        private void TxtBusca_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (_clientesFiltrados.Count > 0)
                {
                    GridClientes.SelectedIndex = 0;
                    ConfirmarSelecao();
                }
            }
        }

        // ===================== SELEÇÃO =====================

        private void GridClientes_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            ConfirmarSelecao();
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            ConfirmarSelecao();
        }

        private void ConfirmarSelecao()
        {
            if (GridClientes.SelectedItem is Cliente cliente)
            {
                ClienteSelecionado = cliente;
                DialogResult = true;
                Close();
            }
            else
            {
                MessageBox.Show("Selecione um cliente na lista.", "Atenção",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnNovo_Click(object sender, RoutedEventArgs e)
        {
            var janela = new CadastroClienteWindow
            {
                Owner = this
            };

            var resultado = janela.ShowDialog();

            if (resultado == true && janela.ClienteCriado != null)
            {
                ClientesRepositorioTemporario.Adicionar(janela.ClienteCriado);
                AplicarFiltro(string.Empty);

                // Já deixa o cliente recém-criado selecionado na tabela
                GridClientes.SelectedItem = janela.ClienteCriado;
                GridClientes.ScrollIntoView(janela.ClienteCriado);
            }
        }

        private void BtnEditar_Click(object sender, RoutedEventArgs e)
        {
            if (GridClientes.SelectedItem is Cliente clienteSelecionado)
            {
                var janela = new CadastroClienteWindow(clienteSelecionado)
                {
                    Owner = this
                };

                var resultado = janela.ShowDialog();

                if (resultado == true)
                {
                    ClientesRepositorioTemporario.Atualizar(clienteSelecionado);

                    // Como o Cliente implementa INotifyPropertyChanged, a tabela
                    // já se atualiza sozinha, mas o Refresh garante o reordenamento visual.
                    GridClientes.Items.Refresh();
                }
            }
            else
            {
                MessageBox.Show("Selecione um cliente para editar.", "Atenção",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F5)
                BtnNovo_Click(sender, e);
            else if (e.Key == Key.Escape)
                Close();
        }
    }
}
