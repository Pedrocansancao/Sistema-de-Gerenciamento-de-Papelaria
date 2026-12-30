using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Papelaria
{
    /// <summary>Representa um lote de produto com data de validade controlada.</summary>
    public class ControleValidade
    {
        public int Id { get; set; }

        public string ProdutoNome { get; set; }
        public string Codigo { get; set; }
        public DateTime Validade { get; set; }
        public string Fornecedor { get; set; }
        public bool Baixado { get; set; }

        public string ValidadeExibicao => Validade.ToString("dd/MM/yyyy");
        public int DiasParaVencimento => (Validade.Date - DateTime.Today).Days;

        /// <summary>Com quantos dias de antecedência o sistema começa a avisar.</summary>
        public const int DiasDeAviso = 30;

        /// <summary>Ainda na prateleira (não baixado) e vencido ou perto de vencer.</summary>
        public bool PrecisaAtencao => !Baixado && DiasParaVencimento <= DiasDeAviso;

        public string Situacao =>
            Baixado ? "Baixado" :
            DiasParaVencimento < 0 ? "Vencido" :
            DiasParaVencimento <= DiasDeAviso ? "Vence em breve" : "Em dia";

        public string PrazoExibicao =>
            DiasParaVencimento == 0 ? "Vence hoje" :
            DiasParaVencimento > 0 ? (DiasParaVencimento == 1 ? "Falta 1 dia" : $"Faltam {DiasParaVencimento} dias") :
            DiasParaVencimento == -1 ? "Venceu ontem" : $"Venceu há {-DiasParaVencimento} dias";
    }

    /// <summary>Guarda os controles de validade, lendo e gravando de verdade no MySQL.</summary>
    public static class ControleValidadeRepositorioTemporario
    {
        public static ObservableCollection<ControleValidade> Itens { get; } = new ObservableCollection<ControleValidade>();

        /// <summary>Chamado uma vez, na inicialização do app (MainWindow), pra popular a lista.</summary>
        public static void CarregarDoBanco()
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            Itens.Clear();

            foreach (var entidade in contexto.ControlesValidade.OrderBy(c => c.Validade))
                Itens.Add(ParaUi(entidade));
        }

        /// <summary>Insere um controle de validade novo no banco e adiciona na lista em memória.</summary>
        public static void Adicionar(ControleValidade item)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var entidade = new PapelariaDb.Entidades.ControleValidade();
            CopiarParaEntidade(item, entidade);

            contexto.ControlesValidade.Add(entidade);
            contexto.SaveChanges();

            item.Id = entidade.Id;
            Itens.Add(item);
        }

        /// <summary>Grava no banco as alterações feitas num controle de validade já existente
        /// (usado tanto ao editar a data quanto ao dar baixa).</summary>
        public static void Atualizar(ControleValidade item)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var entidade = contexto.ControlesValidade.Find(item.Id);

            if (entidade == null)
                return;

            CopiarParaEntidade(item, entidade);
            contexto.SaveChanges();
        }

        private static ControleValidade ParaUi(PapelariaDb.Entidades.ControleValidade entidade) => new ControleValidade
        {
            Id = entidade.Id,
            ProdutoNome = entidade.ProdutoNome,
            Codigo = entidade.Codigo,
            Validade = entidade.Validade,
            Fornecedor = entidade.Fornecedor,
            Baixado = entidade.Baixado
        };

        private static void CopiarParaEntidade(ControleValidade item, PapelariaDb.Entidades.ControleValidade entidade)
        {
            entidade.ProdutoNome = item.ProdutoNome;
            entidade.Codigo = item.Codigo;
            entidade.Validade = item.Validade;
            entidade.Fornecedor = item.Fornecedor;
            entidade.Baixado = item.Baixado;
        }
    }

    public partial class EstoqueView : UserControl
    {
        private readonly ObservableCollection<Produto> _produtosFiltrados = new ObservableCollection<Produto>();
        private readonly ObservableCollection<ControleValidade> _validadesFiltradas = new ObservableCollection<ControleValidade>();

        public EstoqueView()
        {
            InitializeComponent();

            GridEstoque.ItemsSource = _produtosFiltrados;
            ListaControleValidade.ItemsSource = _validadesFiltradas;

            // As assinaturas dos eventos (que atualizam os totais) ficam presas à vida da tela:
            // assina ao aparecer e cancela ao sair. Antes elas nunca eram canceladas, e cada vez
            // que a tela de Estoque era aberta sobrava uma "cópia fantasma" trabalhando à toa.
            Loaded += (s, e) => AssinarEventos();
            Unloaded += (s, e) => CancelarEventos();

            AplicarFiltro(string.Empty);
            AplicarFiltroValidade(string.Empty);
        }

        /// <summary>Construtor usado pelo card "Estoque Baixo" do Dashboard: abre a tela e faz
        /// as linhas dos produtos com estoque baixo piscarem em vermelho (depois elas ficam
        /// vermelhas fixas, igual acontece sempre que esta tela é aberta).</summary>
        public EstoqueView(bool destacarEstoqueBaixo) : this()
        {
            if (destacarEstoqueBaixo)
            {
                Loaded += (s, e) => Dispatcher.BeginInvoke(
                    new Action(PiscarItensComEstoqueBaixo), DispatcherPriority.ContextIdle);
            }
        }

        /// <summary>Rola a tabela até o primeiro produto com estoque baixo e faz as linhas
        /// dele(s) piscarem 3 vezes. Ao terminar, voltam ao vermelho fixo do estilo da linha.</summary>
        private void PiscarItensComEstoqueBaixo()
        {
            var baixos = _produtosFiltrados.Where(p => p.EstoqueBaixo).ToList();

            if (baixos.Count == 0)
                return;

            GridEstoque.ScrollIntoView(baixos[0]);
            GridEstoque.UpdateLayout();

            var vermelhoForte = (Color)ColorConverter.ConvertFromString("#F87171");

            foreach (var produto in baixos)
            {
                if (GridEstoque.ItemContainerGenerator.ContainerFromItem(produto) is not DataGridRow linha)
                    continue;

                var pincel = new SolidColorBrush(Colors.White);
                linha.Background = pincel;

                var animacao = new ColorAnimation(Colors.White, vermelhoForte, TimeSpan.FromMilliseconds(450))
                {
                    AutoReverse = true,
                    RepeatBehavior = new RepeatBehavior(3)
                };

                // Terminou de piscar: solta a animação e a linha volta ao vermelho do estilo.
                animacao.Completed += (s, e) => linha.ClearValue(DataGridRow.BackgroundProperty);

                pincel.BeginAnimation(SolidColorBrush.ColorProperty, animacao);
            }
        }

        private bool _eventosAssinados;

        private void AssinarEventos()
        {
            if (_eventosAssinados)
                return;

            _eventosAssinados = true;

            foreach (var produto in ProdutosRepositorioTemporario.Produtos)
                produto.PropertyChanged += Produto_PropertyChanged;

            ProdutosRepositorioTemporario.Produtos.CollectionChanged += Produtos_CollectionChanged;
            ControleValidadeRepositorioTemporario.Itens.CollectionChanged += Validades_CollectionChanged;

            // As listas podem ter mudado enquanto esta tela não estava ativa.
            AplicarFiltro(TxtBusca?.Text ?? string.Empty);
            AplicarFiltroValidade(TxtBuscaValidade?.Text ?? string.Empty);
        }

        private void CancelarEventos()
        {
            if (!_eventosAssinados)
                return;

            _eventosAssinados = false;

            foreach (var produto in ProdutosRepositorioTemporario.Produtos)
                produto.PropertyChanged -= Produto_PropertyChanged;

            ProdutosRepositorioTemporario.Produtos.CollectionChanged -= Produtos_CollectionChanged;
            ControleValidadeRepositorioTemporario.Itens.CollectionChanged -= Validades_CollectionChanged;
        }

        private void Produto_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            AtualizarTotais();
        }

        private void Produtos_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems != null)
            {
                foreach (Produto produto in e.OldItems)
                    produto.PropertyChanged -= Produto_PropertyChanged;
            }

            if (e.NewItems != null)
            {
                foreach (Produto produto in e.NewItems)
                {
                    produto.PropertyChanged -= Produto_PropertyChanged;
                    produto.PropertyChanged += Produto_PropertyChanged;
                }
            }

            AplicarFiltro(TxtBusca?.Text ?? string.Empty);
        }

        private void Validades_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            AplicarFiltroValidade(TxtBuscaValidade?.Text ?? string.Empty);
        }

        private void AplicarFiltro(string termo)
        {
            _produtosFiltrados.Clear();

            IEnumerable<Produto> lista = ProdutosRepositorioTemporario.Produtos;

            if (RbFiltroEmEstoque?.IsChecked == true)
            {
                lista = lista.Where(p => p.Disponivel > 0);
            }
            else if (RbFiltroForaEstoque?.IsChecked == true)
            {
                lista = lista.Where(p => p.Disponivel <= 0);
            }
            else if (RbFiltroAbaixoMinimo?.IsChecked == true)
            {
                // Mesma regra do Dashboard: estoque no limite definido no produto, ou abaixo dele.
                lista = lista.Where(p => p.EstoqueBaixo);
            }

            if (!string.IsNullOrWhiteSpace(termo))
            {
                lista = lista.Where(p =>
                    p.Nome != null && p.Nome.ToLower().Contains(termo.ToLower()));
            }

            foreach (var produto in lista)
                _produtosFiltrados.Add(produto);

            AtualizarTotais();
        }

        /// <summary>Extrai o número do texto do "Limites estoque" (ex: "Avisar com 5 unidades" → 5).</summary>
        private static int? ExtrairMinimoEstoque(string limiteEstoque)
        {
            if (string.IsNullOrWhiteSpace(limiteEstoque))
                return null;

            var digitos = new string(limiteEstoque.Where(char.IsDigit).ToArray());
            return int.TryParse(digitos, out var valor) ? valor : (int?)null;
        }

        private void Filtro_Changed(object sender, RoutedEventArgs e)
        {
            AplicarFiltro(TxtBusca?.Text ?? string.Empty);
            BtnFiltro.IsChecked = false;
        }

        private void AtualizarTotais()
        {
            if (TxtTotalEstoque == null)
                return;

            var totalEstoque = _produtosFiltrados.Sum(p => p.Disponivel);
            var totalCusto = _produtosFiltrados.Sum(p => p.CustoTotal);
            var totalPreco = _produtosFiltrados.Sum(p => p.PrecoTotal);

            TxtTotalEstoque.Text = totalEstoque.ToString();
            TxtTotalCusto.Text = totalCusto.ToString("C2");
            TxtTotalPreco.Text = totalPreco.ToString("C2");
            TxtTotalLucro.Text = (totalPreco - totalCusto).ToString("C2");
        }

        private void TxtBusca_TextChanged(object sender, TextChangedEventArgs e)
        {
            AplicarFiltro(TxtBusca.Text);
        }

        private void TxtEstoqueAtual_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }

        // Valor do estoque quando o usuário entrou no campo (pra só gravar se realmente mudou).
        private int _estoqueAoEntrar;

        private void TxtEstoqueAtual_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if ((sender as TextBox)?.DataContext is Produto produto)
                _estoqueAoEntrar = produto.Disponivel;
        }

        /// <summary>Ao sair do campo "Estoque Atual", grava o novo valor no banco.
        /// Antes o número só mudava na memória e voltava ao antigo quando o programa era fechado.</summary>
        private void TxtEstoqueAtual_LostFocus(object sender, RoutedEventArgs e)
        {
            if ((sender as TextBox)?.DataContext is not Produto produto)
                return;

            if (produto.Disponivel == _estoqueAoEntrar)
                return;

            try
            {
                ProdutosRepositorioTemporario.Atualizar(produto);
                _estoqueAoEntrar = produto.Disponivel;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Não foi possível salvar o novo estoque:\n" + (ex.InnerException?.Message ?? ex.Message),
                    "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnAbrirProduto_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is Produto produto)
            {
                var janela = new CadastroProdutoPopupWindow(produto)
                {
                    Owner = Window.GetWindow(this)
                };

                janela.ShowDialog();
                AtualizarTotais();
            }
        }

        // ===================== CONTROLE DE VALIDADE =====================

        private void AplicarFiltroValidade(string termo)
        {
            _validadesFiltradas.Clear();

            IEnumerable<ControleValidade> lista = ControleValidadeRepositorioTemporario.Itens;

            if (RbValidadeNaoBaixados == null || RbValidadeNaoBaixados.IsChecked == true)
                lista = lista.Where(v => !v.Baixado);

            if (!string.IsNullOrWhiteSpace(termo))
            {
                lista = lista.Where(v =>
                    v.ProdutoNome != null && v.ProdutoNome.ToLower().Contains(termo.ToLower()));
            }

            foreach (var item in lista.OrderBy(v => v.Validade))
                _validadesFiltradas.Add(item);

            if (TxtTotalEmDia != null)
            {
                var todos = ControleValidadeRepositorioTemporario.Itens;
                TxtTotalVencidos.Text = todos.Count(v => v.Situacao == "Vencido").ToString();
                TxtTotalVencendo.Text = todos.Count(v => v.Situacao == "Vence em breve").ToString();
                TxtTotalEmDia.Text = todos.Count(v => v.Situacao == "Em dia").ToString();
            }

            if (TxtSemControleValidade != null)
                TxtSemControleValidade.Visibility = _validadesFiltradas.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void FiltroValidade_Changed(object sender, RoutedEventArgs e)
        {
            AplicarFiltroValidade(TxtBuscaValidade?.Text ?? string.Empty);
            BtnSetaFiltroValidade.IsChecked = false;
        }

        private void TxtBuscaValidade_TextChanged(object sender, TextChangedEventArgs e)
        {
            AplicarFiltroValidade(TxtBuscaValidade.Text);
        }

        private void BtnAdicionarValidade_Click(object sender, RoutedEventArgs e)
        {
            var janelaProduto = new ProdutoSelecaoWindow
            {
                Owner = Window.GetWindow(this)
            };

            var resultadoProduto = janelaProduto.ShowDialog();

            if (resultadoProduto != true || janelaProduto.ProdutoSelecionado == null)
                return;

            var janelaValidade = new CadastroControleValidadeWindow(janelaProduto.ProdutoSelecionado)
            {
                Owner = Window.GetWindow(this)
            };

            var resultado = janelaValidade.ShowDialog();

            if (resultado == true && janelaValidade.ItemCriado != null)
            {
                ControleValidadeRepositorioTemporario.Adicionar(janelaValidade.ItemCriado);
            }
        }

        private void BtnEditarValidade_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is not ControleValidade item)
                return;

            var janela = new CadastroControleValidadeWindow(item)
            {
                Owner = Window.GetWindow(this)
            };

            var resultado = janela.ShowDialog();

            if (resultado == true && janela.ItemCriado != null)
            {
                ControleValidadeRepositorioTemporario.Atualizar(item);
                AplicarFiltroValidade(TxtBuscaValidade?.Text ?? string.Empty);
            }
        }

        private void BtnBaixarValidade_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is ControleValidade item)
            {
                if (!ConfirmacaoWindow.Perguntar("Dar baixa",
                        $"Dar baixa em \"{item.ProdutoNome}\" com validade {item.ValidadeExibicao}?",
                        Window.GetWindow(this), "Sim, baixar", perigo: false))
                    return;

                item.Baixado = true;
                ControleValidadeRepositorioTemporario.Atualizar(item);
                AplicarFiltroValidade(TxtBuscaValidade?.Text ?? string.Empty);
            }
        }

        /// <summary>Usado pelo card "Próximos do Vencimento" do Dashboard.</summary>
        public void MostrarControleValidade() => Aba_Click(TabControleValidade, null);

        // ===================== ABAS =====================

        private void Aba_Click(object sender, RoutedEventArgs e)
        {
            var azul = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x12, 0x96, 0xF3));
            var transparente = System.Windows.Media.Brushes.Transparent;
            var preto = System.Windows.Media.Brushes.Black;
            var cinza = System.Windows.Media.Brushes.Gray;

            PainelEstoquePorProduto.Visibility = Visibility.Collapsed;
            PainelControleValidade.Visibility = Visibility.Collapsed;

            IndicadorEstoquePorProduto.Background = transparente;
            IndicadorControleValidade.Background = transparente;

            TabEstoquePorProduto.Foreground = cinza;
            TabControleValidade.Foreground = cinza;

            if (sender == TabEstoquePorProduto)
            {
                BarraBuscaEstoquePorProduto.Visibility = Visibility.Visible;
                PainelEstoquePorProduto.Visibility = Visibility.Visible;
                IndicadorEstoquePorProduto.Background = azul;
                TabEstoquePorProduto.Foreground = preto;
            }
            else
            {
                BarraBuscaEstoquePorProduto.Visibility = Visibility.Collapsed;
                PainelControleValidade.Visibility = Visibility.Visible;
                IndicadorControleValidade.Background = azul;
                TabControleValidade.Foreground = preto;
            }
        }
    }
}
