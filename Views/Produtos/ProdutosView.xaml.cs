using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;

namespace Papelaria
{
    /// <summary>
    /// Representa um produto do catálogo. Implementa INotifyPropertyChanged para que
    /// telas como a de Estoque atualizem os totais sozinhas quando o valor mudar.
    /// TODO: substituir por uma classe alimentada de verdade pela tabela "produtos" no MySQL.
    /// </summary>
    public class Produto : INotifyPropertyChanged
    {
        /// <summary>Chave no banco (tabela "produtos"). 0 enquanto o produto ainda não foi salvo.</summary>
        public int Id { get; set; }

        private string _nome;
        public string Nome
        {
            get => _nome;
            set { _nome = value; OnPropertyChanged(nameof(Nome)); }
        }

        public string Codigo { get; set; }
        public bool CodigoAutomatico { get; set; }
        public string CodigoExtra { get; set; }
        public string Ean { get; set; }
        public string Categoria { get; set; }
        public DateTime? Data { get; set; }

        private decimal _preco;
        public decimal Preco
        {
            get => _preco;
            set
            {
                _preco = value;
                OnPropertyChanged(nameof(Preco));
                OnPropertyChanged(nameof(PrecoTotal));
                OnPropertyChanged(nameof(LucroUnitario));
                OnPropertyChanged(nameof(MarkupPercentual));
            }
        }

        public bool PrecoAutomatico { get; set; }

        private decimal _precoCusto;
        public decimal PrecoCusto
        {
            get => _precoCusto;
            set
            {
                _precoCusto = value;
                OnPropertyChanged(nameof(PrecoCusto));
                OnPropertyChanged(nameof(CustoTotal));
                OnPropertyChanged(nameof(LucroUnitario));
                OnPropertyChanged(nameof(MarkupPercentual));
            }
        }

        public bool ControlarEstoque { get; set; }

        private int _disponivel;
        public int Disponivel
        {
            get => _disponivel;
            set
            {
                _disponivel = value;
                OnPropertyChanged(nameof(Disponivel));
                OnPropertyChanged(nameof(EstoqueBaixo));
                OnPropertyChanged(nameof(CustoTotal));
                OnPropertyChanged(nameof(PrecoTotal));
            }
        }

        /// <summary>Texto escolhido no cadastro, ex.: "Avisar com 5 unidades" ou "Sem limite definido".</summary>
        public string LimiteEstoque { get; set; }
        public string Unidade { get; set; }
        public bool PermiteFracionamento { get; set; }
        public string Observacoes { get; set; }

        // Dados fiscais (aba Tributação)
        public string Ncm { get; set; }
        public string Cest { get; set; }
        public string Tributacao { get; set; }

        private string _fornecedoresTexto = string.Empty;

        /// <summary>Nomes dos fornecedores vinculados ao produto, separados por vírgula
        /// (só para exibir na tabela de Produtos; quem grava os vínculos é o ProdutoFornecedoresRepositorio).</summary>
        public string FornecedoresTexto
        {
            get => _fornecedoresTexto;
            set { _fornecedoresTexto = value ?? string.Empty; OnPropertyChanged(nameof(FornecedoresTexto)); }
        }

        /// <summary>Quantidade a partir da qual avisar estoque baixo (o número dentro de LimiteEstoque).
        /// Null quando o produto está "Sem limite definido" ou ainda sem limite escolhido.</summary>
        public int? LimiteEstoqueNumero
        {
            get
            {
                if (string.IsNullOrWhiteSpace(LimiteEstoque))
                    return null;

                var digitos = new string(LimiteEstoque.Where(char.IsDigit).ToArray());
                return int.TryParse(digitos, out var limite) ? limite : (int?)null;
            }
        }

        /// <summary>True quando o produto tem limite definido e o estoque disponível já chegou nele (ou abaixo).</summary>
        public bool EstoqueBaixo => LimiteEstoqueNumero.HasValue && Disponivel <= LimiteEstoqueNumero.Value;

        public string DataExibicao => Data?.ToString("dd/MM/yyyy") ?? string.Empty;

        // ----- Calculados, usados na tela de Estoque -----
        /// <summary>Quanto sobra de lucro em CADA unidade vendida (preço de venda menos custo).</summary>
        public decimal LucroUnitario => Preco - PrecoCusto;
        public decimal CustoTotal => PrecoCusto * Disponivel;
        public decimal PrecoTotal => Preco * Disponivel;
        public decimal MarkupPercentual => PrecoCusto > 0 ? ((Preco - PrecoCusto) / PrecoCusto) * 100 : 0;

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string nome) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nome));
    }

    /// <summary>
    /// Guarda os produtos em memória (compartilhado entre a tela de Produtos, a de Estoque e
    /// qualquer outra que precise da lista), agora carregados de verdade da tabela "produtos"
    /// no MySQL via Entity Framework Core. O nome "Temporario" ficou do código antigo — o
    /// dado em si não é mais temporário, só a cópia em memória (ObservableCollection) que
    /// as telas usam pra fazer binding sem precisar consultar o banco toda hora.
    /// </summary>
    public static class ProdutosRepositorioTemporario
    {
        public static ObservableCollection<Produto> Produtos { get; } = new ObservableCollection<Produto>();

        /// <summary>Chamado uma vez, na inicialização do app (MainWindow), pra popular a lista.</summary>
        public static void CarregarDoBanco()
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            Produtos.Clear();

            foreach (var entidade in contexto.Produtos.Where(p => !p.Excluido).OrderBy(p => p.Nome))
                Produtos.Add(ParaUi(entidade));
        }

        /// <summary>Insere um produto novo no banco e adiciona na lista em memória.</summary>
        public static void Adicionar(Produto produto)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var entidade = new PapelariaDb.Entidades.Produto();
            CopiarParaEntidade(produto, entidade);

            contexto.Produtos.Add(entidade);
            contexto.SaveChanges();

            produto.Id = entidade.Id;
            Produtos.Add(produto);
        }

        /// <summary>Grava no banco as alterações feitas num produto já existente.</summary>
        public static void Atualizar(Produto produto)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var entidade = contexto.Produtos.Find(produto.Id);

            if (entidade == null)
                throw new InvalidOperationException($"Produto com Id {produto.Id} não foi encontrado no banco.");

            CopiarParaEntidade(produto, entidade);
            contexto.SaveChanges();
        }

        /// <summary>
        /// Faz a exclusão lógica do produto: some da lista de Produtos e não pode mais ser
        /// vendido, mas o registro continua no banco (pra não quebrar o histórico de vendas
        /// antigas — relatórios de dias/meses/anos passados continuam mostrando ele normalmente).
        ///
        /// Bloqueia (com InvalidOperationException) se o produto já tiver sido vendido HOJE —
        /// nesse caso, é melhor esperar o dia seguinte, já que a venda de hoje ainda pode ser
        /// cancelada/editada e referencia esse produto.
        /// </summary>
        public static void Excluir(Produto produto)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var entidade = contexto.Produtos.Find(produto.Id);

            if (entidade == null)
            {
                Produtos.Remove(produto);
                return;
            }

            var vendidoHoje = contexto.Vendas
                .Include(v => v.Itens)
                .Any(v => v.DataHora.Date == DateTime.Today && v.Itens.Any(i => i.ProdutoId == produto.Id));

            if (vendidoHoje)
                throw new InvalidOperationException(
                    "Esse produto já foi vendido hoje — não é possível excluí-lo no mesmo dia da venda. " +
                    "Tente novamente amanhã, ou zere o estoque enquanto isso.");

            entidade.Excluido = true;
            contexto.SaveChanges();

            Produtos.Remove(produto);
        }

        /// <summary>
        /// Preenche, em todos os produtos da lista, o texto com os nomes dos fornecedores vinculados.
        /// Faz UMA consulta só (não uma por produto). É chamado toda vez que a tela de Produtos abre,
        /// então já reflete fornecedores novos, trocados ou renomeados.
        /// </summary>
        public static void AtualizarFornecedores()
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var vinculos = contexto.ProdutosFornecedores
                .Select(pf => new { pf.ProdutoId, pf.Fornecedor.Nome })
                .ToList();

            var nomesPorProduto = vinculos
                .GroupBy(v => v.ProdutoId)
                .ToDictionary(
                    g => g.Key,
                    g => string.Join(", ", g.Select(v => v.Nome)
                                            .Where(n => !string.IsNullOrWhiteSpace(n))
                                            .Distinct()
                                            .OrderBy(n => n)));

            foreach (var produto in Produtos)
                produto.FornecedoresTexto = nomesPorProduto.TryGetValue(produto.Id, out var texto) ? texto : string.Empty;
        }

        private static Produto ParaUi(PapelariaDb.Entidades.Produto entidade) => new Produto
        {
            Id = entidade.Id,
            Codigo = entidade.Codigo,
            CodigoExtra = entidade.CodigoExtra,
            Ean = entidade.Ean,
            Nome = entidade.Nome,
            Categoria = entidade.Categoria,
            Data = entidade.Data,
            Preco = entidade.Preco,
            PrecoCusto = entidade.PrecoCusto,
            Disponivel = entidade.Disponivel,
            LimiteEstoque = entidade.LimiteEstoque,
            Unidade = entidade.Unidade,
            PermiteFracionamento = entidade.PermiteFracionamento,
            Observacoes = entidade.Observacoes,
            Ncm = entidade.Ncm,
            Cest = entidade.Cest,
            Tributacao = entidade.Tributacao
        };

        private static void CopiarParaEntidade(Produto produto, PapelariaDb.Entidades.Produto entidade)
        {
            entidade.Codigo = produto.Codigo;
            entidade.CodigoExtra = produto.CodigoExtra;
            entidade.Ean = produto.Ean;
            entidade.Nome = produto.Nome;
            entidade.Categoria = produto.Categoria;
            entidade.Data = produto.Data;
            entidade.Preco = produto.Preco;
            entidade.PrecoCusto = produto.PrecoCusto;
            entidade.Disponivel = produto.Disponivel;
            entidade.LimiteEstoque = produto.LimiteEstoque;
            entidade.Unidade = produto.Unidade;
            entidade.PermiteFracionamento = produto.PermiteFracionamento;
            entidade.Observacoes = produto.Observacoes;
            entidade.Ncm = produto.Ncm;
            entidade.Cest = produto.Cest;
            entidade.Tributacao = produto.Tributacao;
        }
    }

    public partial class ProdutosView : UserControl
    {
        private readonly ObservableCollection<Produto> _produtosFiltrados = new ObservableCollection<Produto>();

        /// <summary>Onde o usuário estava na lista antes de abrir o cadastro de um produto.</summary>
        private sealed class Posicao
        {
            public string Busca;
            public bool SoDisponiveis;
            public bool SoIndisponiveis;
            public double Vertical;
            public double Horizontal;
            public int ProdutoId;
        }

        private static Posicao _posicaoSalva;

        public ProdutosView()
        {
            InitializeComponent();

            GridProdutos.ItemsSource = _produtosFiltrados;

            try
            {
                ProdutosRepositorioTemporario.AtualizarFornecedores();
            }
            catch (Exception ex)
            {
                // Se a consulta falhar, a tela abre normalmente, só com a coluna Fornecedor vazia.
                System.Diagnostics.Debug.WriteLine("Falha ao carregar fornecedores dos produtos: " + ex);
            }

            var posicao = _posicaoSalva;
            _posicaoSalva = null;

            if (posicao != null)
            {
                // Volta a mesma busca e o mesmo filtro antes de montar a lista.
                TxtBusca.Text = posicao.Busca;
                if (posicao.SoDisponiveis) RbFiltroDisponivel.IsChecked = true;
                if (posicao.SoIndisponiveis) RbFiltroIndisponivel.IsChecked = true;
            }

            AtualizarLista();

            if (posicao != null)
            {
                // A rolagem só pode ser restaurada depois que a tabela aparecer na tela.
                Loaded += (s, e) => Dispatcher.BeginInvoke(
                    new Action(() => RestaurarPosicao(posicao)),
                    System.Windows.Threading.DispatcherPriority.ContextIdle);
            }
        }

        private void SalvarPosicao(int produtoId)
        {
            var rolagem = AcharScrollViewer(GridProdutos);

            _posicaoSalva = new Posicao
            {
                Busca = TxtBusca.Text,
                SoDisponiveis = RbFiltroDisponivel.IsChecked == true,
                SoIndisponiveis = RbFiltroIndisponivel.IsChecked == true,
                Vertical = rolagem?.VerticalOffset ?? 0,
                Horizontal = rolagem?.HorizontalOffset ?? 0,
                ProdutoId = produtoId
            };
        }

        private void RestaurarPosicao(Posicao posicao)
        {
            GridProdutos.UpdateLayout();
            GridProdutos.SelectedItem = _produtosFiltrados.FirstOrDefault(p => p.Id == posicao.ProdutoId);

            var rolagem = AcharScrollViewer(GridProdutos);
            rolagem?.ScrollToVerticalOffset(posicao.Vertical);
            rolagem?.ScrollToHorizontalOffset(posicao.Horizontal);
        }

        private static ScrollViewer AcharScrollViewer(DependencyObject elemento)
        {
            if (elemento is ScrollViewer encontrado)
                return encontrado;

            for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(elemento); i++)
            {
                var filho = AcharScrollViewer(System.Windows.Media.VisualTreeHelper.GetChild(elemento, i));
                if (filho != null)
                    return filho;
            }

            return null;
        }

        private void AtualizarLista()
        {
            AplicarFiltro(TxtBusca?.Text ?? string.Empty);
            TxtTitulo.Text = $"Produtos ({ProdutosRepositorioTemporario.Produtos.Count})";
        }

        private void AplicarFiltro(string termo)
        {
            _produtosFiltrados.Clear();

            IEnumerable<Produto> lista = ProdutosRepositorioTemporario.Produtos;

            if (RbFiltroDisponivel?.IsChecked == true)
                lista = lista.Where(p => p.Disponivel > 0);
            else if (RbFiltroIndisponivel?.IsChecked == true)
                lista = lista.Where(p => p.Disponivel <= 0);

            if (!string.IsNullOrWhiteSpace(termo))
            {
                lista = lista.Where(p =>
                    (p.Nome != null && p.Nome.ToLower().Contains(termo.ToLower())) ||
                    (p.Codigo != null && p.Codigo.Contains(termo)) ||
                    (p.CodigoExtra != null && p.CodigoExtra.Contains(termo)) ||
                    (p.Categoria != null && p.Categoria.ToLower().Contains(termo.ToLower())));
            }

            foreach (var produto in lista)
                _produtosFiltrados.Add(produto);
        }

        private void FiltroEstoque_Changed(object sender, RoutedEventArgs e)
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
            {
                SalvarPosicao(0);
                mainWindow.ContentArea.Content = new CadastroProdutoView();
            }
        }

        private void BtnEditarLinha_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is Produto produto && Window.GetWindow(this) is MainWindow mainWindow)
            {
                SalvarPosicao(produto.Id);
                mainWindow.ContentArea.Content = new CadastroProdutoView(produto);
            }
        }
        private void BtnExcluirLinha_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is not Produto produto)
                return;

            var confirmado = ConfirmacaoWindow.Perguntar(
                "Excluir Produto",
                $"Tem certeza que deseja excluir o produto \"{produto.Nome}\"?\n\nEssa ação não pode ser desfeita.",
                Window.GetWindow(this),
                "Sim, excluir");

            if (!confirmado)
                return;

            try
            {
                ProdutosRepositorioTemporario.Excluir(produto);

                // Tira só essa linha, sem remontar a tabela, pra a rolagem ficar onde está.
                _produtosFiltrados.Remove(produto);
                TxtTitulo.Text = $"Produtos ({ProdutosRepositorioTemporario.Produtos.Count})";
            }
            catch (InvalidOperationException ex)
            {
                ConfirmacaoWindow.Avisar("Não foi possível excluir", ex.Message, Window.GetWindow(this));
            }
        }
    }
}
