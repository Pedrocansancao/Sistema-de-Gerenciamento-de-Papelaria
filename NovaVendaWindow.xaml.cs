using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Papelaria
{
    /// <summary>Representa um item lançado na venda atual, já ligado a um Produto real do banco.
    /// Avisa a tela quando Quantidade, ValorUnitario ou Desconto mudam, pra o Sub-Total
    /// (e o total da venda) serem recalculados na hora.</summary>
    public class ItemVenda : INotifyPropertyChanged
    {
        private int _quantidade = 1;
        private decimal _valorUnitario;
        private decimal _desconto;

        public int ProdutoId { get; set; }
        public string Codigo { get; set; }
        public string Nome { get; set; }

        public int Quantidade
        {
            get => _quantidade;
            set
            {
                _quantidade = value < 1 ? 1 : value; // nunca aceita quantidade zero ou negativa
                Notificar(nameof(Quantidade));
                Notificar(nameof(SubTotal));
            }
        }

        public decimal ValorUnitario
        {
            get => _valorUnitario;
            set
            {
                _valorUnitario = value;
                Notificar(nameof(ValorUnitario));
                Notificar(nameof(SubTotal));
            }
        }

        public decimal Desconto
        {
            get => _desconto;
            set
            {
                _desconto = value;
                Notificar(nameof(Desconto));
                Notificar(nameof(SubTotal));
            }
        }

        public decimal SubTotal => (ValorUnitario * Quantidade) - Desconto;

        public event PropertyChangedEventHandler PropertyChanged;

        private void Notificar(string nome) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nome));
    }

    public partial class NovaVendaWindow : Window
    {
        private readonly ObservableCollection<ItemVenda> _itens = new ObservableCollection<ItemVenda>();

        private const string PlaceholderProduto = "Código, Nome ou use o leitor de código de barras";

        /// <summary>Preenchido quando a tela foi aberta pra EDITAR uma venda que já existe (null = venda nova).</summary>
        private int? _vendaEditandoId;

        /// <summary>Como a venda foi paga antes de ser editada (ex.: "Dinheiro (R$ 10,00) + Pix (R$ 5,00)").</summary>
        private string _meioPagamentoOriginal;

        /// <summary>Produto escolhido na busca (clique ou Enter), esperando a quantidade ser
        /// conferida. Só entra na tabela de itens quando o usuário confirma (Enter na quantidade ou Lançar).</summary>
        private Produto _produtoPendente;

        /// <summary>Evita que preencher o campo por código dispare a busca de sugestões de novo.</summary>
        private bool _atualizandoCampos;

        /// <summary>Na edição, o que a venda já tinha baixado do estoque (ProdutoId -> quantidade).</summary>
        private readonly System.Collections.Generic.Dictionary<int, int> _quantidadesOriginais =
            new System.Collections.Generic.Dictionary<int, int>();

        public NovaVendaWindow()
        {
            InitializeComponent();

            GridItensVenda.ItemsSource = _itens;

            // Se um item for removido (tecla Delete na tabela), o total da venda acompanha.
            _itens.CollectionChanged += (s, e) => AtualizarTotalVenda();

            // Campo de quantidade: recalcula o Total do item enquanto digita, Enter lança,
            // e ao entrar no campo (teclado ou clique) o número já vem selecionado.
            TxtQuantidade.TextChanged += (s, e) => AtualizarPreviaItem();
            TxtQuantidade.KeyDown += TxtQuantidade_KeyDown;
            TxtQuantidade.GotKeyboardFocus += (s, e) => TxtQuantidade.SelectAll();
            TxtQuantidade.PreviewMouseLeftButtonDown += (s, e) =>
            {
                if (!TxtQuantidade.IsKeyboardFocusWithin)
                {
                    e.Handled = true;
                    TxtQuantidade.Focus();
                }
            };

            // Foco automático no campo de busca ao abrir a tela
            Loaded += (s, e) => TxtProduto.Focus();
        }

        // Abre a tela com uma venda que já existe, pra EDITAR: dá pra mudar produtos, quantidades, cliente e
        // desconto. Ao clicar em Concluir, abre a tela de forma de pagamento e as alterações são salvas na
        // mesma venda (o estoque e o caixa são acertados pela diferença).
        public NovaVendaWindow(int vendaId) : this()
        {
            var detalhe = VendasRepositorioTemporario.ObterDetalhe(vendaId);
            if (detalhe == null) return;

            _vendaEditandoId = vendaId;
            _meioPagamentoOriginal = detalhe.MeioPagamento;
            Title = $"Editar Venda #{detalhe.Numero}";

            foreach (var item in detalhe.Itens)
            {
                var novo = new ItemVenda
                {
                    ProdutoId = item.ProdutoId,
                    Codigo = item.Codigo,
                    Nome = item.Nome,
                    Quantidade = item.Quantidade,
                    ValorUnitario = item.ValorUnitario, // mantém o preço que foi cobrado na venda
                    Desconto = 0m
                };

                novo.PropertyChanged += (s, e) => AtualizarTotalVenda();
                _itens.Add(novo);

                _quantidadesOriginais.TryGetValue(item.ProdutoId, out var jaVendida);
                _quantidadesOriginais[item.ProdutoId] = jaVendida + item.Quantidade;
            }

            _descontoVenda = detalhe.Desconto;

            if (detalhe.ClienteId.HasValue)
            {
                var cliente = ClientesRepositorioTemporario.Clientes.FirstOrDefault(c => c.Id == detalhe.ClienteId.Value);

                if (cliente != null)
                {
                    _clienteSelecionado = cliente;
                    TxtClienteSelecionado.Text = "👤  " + cliente.Nome;
                    PainelClienteSelecionado.Visibility = Visibility.Visible;
                }
            }

            AtualizarTotalVenda();
        }

        // ===================== BARRA DE BUSCA =====================

        private void TxtProduto_GotFocus(object sender, RoutedEventArgs e)
        {
            if (TxtProduto.Text == PlaceholderProduto)
            {
                TxtProduto.Text = string.Empty;
                TxtProduto.Foreground = Brushes.Black;
            }
            else if (_produtoPendente != null)
            {
                // Voltou pra busca com um produto já escolhido: seleciona o texto pra digitar por cima.
                TxtProduto.SelectAll();
            }
        }

        private void TxtProduto_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtProduto.Text) && !PopupSugestoes.IsOpen)
            {
                TxtProduto.Text = PlaceholderProduto;
                TxtProduto.Foreground = Brushes.Gray;
            }
        }

        /// <summary>Filtra os produtos já carregados do banco conforme o usuário digita.</summary>
        private void TxtProduto_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            // O TextBox já nasce com o texto do placeholder no XAML, o que dispara esse
            // evento durante o próprio InitializeComponent() — nesse momento o PopupSugestoes
            // ainda não foi conectado (vem depois na árvore visual), então protege aqui.
            if (PopupSugestoes == null)
                return;

            // Texto preenchido pelo próprio código (ao escolher um produto): não refaz a busca.
            if (_atualizandoCampos)
                return;

            // O usuário mexeu no texto: o produto escolhido antes deixa de valer.
            if (_produtoPendente != null)
            {
                _produtoPendente = null;
                AtualizarPreviaItem();
            }

            var termo = TxtProduto.Text?.Trim();

            if (string.IsNullOrWhiteSpace(termo) || termo == PlaceholderProduto)
            {
                PopupSugestoes.IsOpen = false;
                return;
            }

            var termoLower = termo.ToLower();

            var sugestoes = ProdutosRepositorioTemporario.Produtos
                .Where(p =>
                    (p.Nome != null && p.Nome.ToLower().Contains(termoLower)) ||
                    (p.Codigo != null && p.Codigo.Contains(termo)) ||
                    (p.CodigoExtra != null && p.CodigoExtra.Contains(termo)) ||
                    (p.Ean != null && p.Ean.Contains(termo)))
                .Take(8)
                .ToList();

            ListaSugestoes.ItemsSource = sugestoes;

            if (sugestoes.Count > 0)
            {
                ListaSugestoes.SelectedIndex = 0;
                PopupSugestoes.IsOpen = true;
            }
            else
            {
                PopupSugestoes.IsOpen = false;
            }
        }

        /// <summary>Clicou numa sugestão da lista: só SELECIONA o produto (mostra preço e total) e
        /// leva o cursor pra quantidade. O item só entra na venda ao confirmar a quantidade.
        /// Só vale se o clique foi em cima de uma sugestão (não em área vazia ou barra de rolagem).</summary>
        private void ListaSugestoes_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var container = System.Windows.Controls.ItemsControl.ContainerFromElement(
                ListaSugestoes, e.OriginalSource as DependencyObject) as System.Windows.Controls.ListBoxItem;

            if (container?.DataContext is Produto produto)
                SelecionarProduto(produto);
        }

        private void TxtProduto_KeyDown(object sender, KeyEventArgs e)
        {
            if (PopupSugestoes.IsOpen)
            {
                if (e.Key == Key.Down)
                {
                    if (ListaSugestoes.SelectedIndex < ListaSugestoes.Items.Count - 1)
                        ListaSugestoes.SelectedIndex++;
                    ListaSugestoes.ScrollIntoView(ListaSugestoes.SelectedItem);
                    e.Handled = true;
                    return;
                }

                if (e.Key == Key.Up)
                {
                    if (ListaSugestoes.SelectedIndex > 0)
                        ListaSugestoes.SelectedIndex--;
                    ListaSugestoes.ScrollIntoView(ListaSugestoes.SelectedItem);
                    e.Handled = true;
                    return;
                }

                if (e.Key == Key.Escape)
                {
                    PopupSugestoes.IsOpen = false;
                    e.Handled = true;
                    return;
                }

            }

            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                ConfirmarBusca();
            }
        }

        private void TxtQuantidade_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                LancarPendente();
            }
        }

        private void BtnLancar_Click(object sender, RoutedEventArgs e)
        {
            LancarPendente();
        }

        private Produto BuscarPorCodigoExato(string termo) =>
            ProdutosRepositorioTemporario.Produtos.FirstOrDefault(p =>
                string.Equals(p.Codigo, termo, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(p.CodigoExtra, termo, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(p.Ean, termo, StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// Enter na barra de busca:
        /// - produto já escolhido: só leva o cursor pra quantidade;
        /// - código/EAN exato (leitor de código de barras): lança direto;
        /// - senão: seleciona a sugestão destacada (ou o 1º produto com esse nome) e vai pra quantidade.
        /// </summary>
        private void ConfirmarBusca()
        {
            if (_produtoPendente != null)
            {
                FocarQuantidade();
                return;
            }

            var termo = TxtProduto.Text?.Trim();

            if (string.IsNullOrWhiteSpace(termo) || termo == PlaceholderProduto)
                return;

            var exato = BuscarPorCodigoExato(termo);
            if (exato != null)
            {
                LancarProduto(exato);
                return;
            }

            if (PopupSugestoes.IsOpen && ListaSugestoes.SelectedItem is Produto sugerido)
            {
                SelecionarProduto(sugerido);
                return;
            }

            var porNome = ProdutosRepositorioTemporario.Produtos.FirstOrDefault(p =>
                p.Nome != null && p.Nome.ToLower().Contains(termo.ToLower()));

            if (porNome != null)
            {
                SelecionarProduto(porNome);
                return;
            }

            MessageBox.Show($"Nenhum produto encontrado para \"{termo}\".", "Atenção",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        /// <summary>Escolhe o produto (sem lançar): mostra Preço e Total e leva o cursor pra Quant.</summary>
        private void SelecionarProduto(Produto produto)
        {
            _produtoPendente = produto;

            _atualizandoCampos = true;
            try
            {
                PopupSugestoes.IsOpen = false;
                TxtProduto.Text = produto.Nome;
                TxtProduto.Foreground = Brushes.Black;
            }
            finally
            {
                _atualizandoCampos = false;
            }

            AtualizarPreviaItem();
            FocarQuantidade();
        }

        private void FocarQuantidade()
        {
            // BeginInvoke: espera o popup terminar de fechar, senão ele devolve o foco pra busca.
            Dispatcher.BeginInvoke(new Action(() =>
            {
                TxtQuantidade.Focus();
                TxtQuantidade.SelectAll();
            }), DispatcherPriority.Input);
        }

        private int QuantidadeDigitada() =>
            int.TryParse(TxtQuantidade.Text, out int q) && q > 0 ? q : 1;

        /// <summary>Atualiza "Preço" e "Total" do item que está sendo preparado (acima da tabela).</summary>
        private void AtualizarPreviaItem()
        {
            if (TxtPreco == null || TxtTotalItem == null)
                return; // evento disparado durante o InitializeComponent

            if (_produtoPendente == null)
            {
                TxtPreco.Text = 0m.ToString("C2");
                TxtTotalItem.Text = 0m.ToString("C2");
                return;
            }

            TxtPreco.Text = _produtoPendente.Preco.ToString("C2");
            TxtTotalItem.Text = (_produtoPendente.Preco * QuantidadeDigitada()).ToString("C2");
        }

        /// <summary>Botão Lançar / Enter na quantidade: adiciona à tabela o produto escolhido.</summary>
        private void LancarPendente()
        {
            if (_produtoPendente != null)
                LancarProduto(_produtoPendente);
            else
                ConfirmarBusca();
        }

        /// <summary>Adiciona o produto na tabela de itens da venda (confirmado pela
        /// quantidade/Lançar, ou lido direto por código de barras).</summary>
        private void LancarProduto(Produto produtoEncontrado)
        {
            var quantidade = QuantidadeDigitada();

            // Soma o que já foi lançado desse produto nesta venda.
            var jaLancada = _itens.Where(i => i.ProdutoId == produtoEncontrado.Id).Sum(i => i.Quantidade);
            if (!TemEstoque(produtoEncontrado.Id, produtoEncontrado.Nome, jaLancada + quantidade))
                return;

            var item = new ItemVenda
            {
                ProdutoId = produtoEncontrado.Id,
                Codigo = produtoEncontrado.Codigo,
                Nome = produtoEncontrado.Nome,
                Quantidade = quantidade,
                ValorUnitario = produtoEncontrado.Preco,
                Desconto = 0m
            };

            // Se a quantidade (ou outro valor) for editada na tabela, o total da venda acompanha.
            item.PropertyChanged += (s, e) => AtualizarTotalVenda();

            _itens.Add(item);

            AtualizarTotalVenda();

            // Limpa os campos e fecha o popup para o próximo lançamento
            _produtoPendente = null;
            _atualizandoCampos = true;
            try
            {
                PopupSugestoes.IsOpen = false;
                TxtProduto.Text = string.Empty;
                TxtQuantidade.Text = "1";
            }
            finally
            {
                _atualizandoCampos = false;
            }

            AtualizarPreviaItem();
            TxtProduto.Focus();
        }

        /// <summary>Confere se há estoque para a quantidade total do produto nesta venda; se não houver, avisa.</summary>
        private bool TemEstoque(int produtoId, string nome, int quantidadeTotal)
        {
            var produto = ProdutosRepositorioTemporario.Produtos.FirstOrDefault(p => p.Id == produtoId);
            if (produto == null)
                return true; // o próprio salvamento avisa se o produto não existir mais

            _quantidadesOriginais.TryGetValue(produtoId, out var daVendaOriginal);
            var disponivel = System.Math.Max(0, produto.Disponivel + daVendaOriginal);

            if (quantidadeTotal <= disponivel)
                return true;

            ConfirmacaoWindow.Avisar(
                "Estoque insuficiente",
                $"{nome}\n\nDisponível em estoque: {disponivel}\nQuantidade na venda: {quantidadeTotal}",
                this,
                "Entendi");
            return false;
        }

        private decimal _descontoVenda = 0m;

        private decimal CalcularSubtotalItens()
        {
            decimal subtotal = 0m;

            foreach (var item in _itens)
                subtotal += item.SubTotal;

            return subtotal;
        }

        private void AtualizarTotalVenda()
        {
            var subtotal = CalcularSubtotalItens();

            // Garante que o desconto nunca fique maior que o subtotal
            // (por exemplo, se um item foi removido depois do desconto aplicado)
            if (_descontoVenda > subtotal)
                _descontoVenda = subtotal;

            var total = subtotal - _descontoVenda;

            TxtTotalVenda.Text = total.ToString("C2");
        }

        // ===================== BARRA DE AÇÕES =====================

        private void BtnConcluir_Click(object sender, RoutedEventArgs e)
        {
            var total = CalcularSubtotalItens() - _descontoVenda;

            if (_itens.Count == 0)
            {
                MessageBox.Show("Lance ao menos um item antes de concluir a venda.", "Atenção",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Confere de novo: a quantidade pode ter sido alterada direto na tabela.
            foreach (var grupo in _itens.GroupBy(i => i.ProdutoId))
            {
                if (!TemEstoque(grupo.Key, grupo.First().Nome, grupo.Sum(i => i.Quantidade)))
                    return;
            }

            var janela = new ConcluirVendaWindow(total, _clienteSelecionado)
            {
                Owner = this
            };

            // Editando uma venda: a tela de pagamento já abre preenchida como a venda foi paga.
            if (_vendaEditandoId.HasValue)
                janela.PreencherPagamento(_meioPagamentoOriginal);

            var resultado = janela.ShowDialog();

            if (resultado != true)
                return;

            // Editando uma venda que já existe: atualiza ela (em vez de criar outra) e fecha.
            if (_vendaEditandoId.HasValue)
            {
                try
                {
                    VendasRepositorioTemporario.AtualizarVenda(
                        _vendaEditandoId.Value, _itens.ToList(), _clienteSelecionado, CalcularSubtotalItens(),
                        _descontoVenda, total, janela.ValorRecebido, janela.MeioPagamento);
                }
                catch (InvalidOperationException ex)
                {
                    MessageBox.Show(ex.Message, "Não foi possível salvar as alterações",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (janela.Imprimir)
                    NotaVendaImpressao.Imprimir(_vendaEditandoId.Value, this);

                Close();
                return;
            }

            (int vendaId, int numeroVenda) resultadoSalvar;

            try
            {
                resultadoSalvar = VendasRepositorioTemporario.Salvar(
                    _itens.ToList(), _clienteSelecionado, CalcularSubtotalItens(), _descontoVenda,
                    total, janela.ValorRecebido, janela.MeioPagamento);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "Não foi possível concluir a venda",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // O banco já baixou o estoque; atualiza a lista em memória também, pra Estoque e
            // Produtos refletirem na hora, sem precisar reabrir o programa.
            foreach (var item in _itens)
            {
                var produto = ProdutosRepositorioTemporario.Produtos.FirstOrDefault(p => p.Id == item.ProdutoId);
                if (produto != null)
                    produto.Disponivel -= item.Quantidade;
            }

            // Lança o efeito financeiro (caixa ou boleto pendente), já vinculado a essa venda —
            // é o mesmo método usado quando o pagamento é editado depois, pra não duplicar a lógica.
            VendasRepositorioTemporario.RegistrarEfeitoFinanceiro(
                resultadoSalvar.vendaId, resultadoSalvar.numeroVenda, _clienteSelecionado,
                CalcularSubtotalItens(), _descontoVenda, total, janela.ValorRecebido, janela.MeioPagamento);

            // Marcou "Imprimir" na conclusão: imprime a nota da venda que acabou de ser salva.
            // Abre a janela de impressão do Windows.
            if (janela.Imprimir)
                NotaVendaImpressao.Imprimir(resultadoSalvar.vendaId, this);

            Close();
        }

        private Cliente _clienteSelecionado;

        private void BtnCliente_Click(object sender, RoutedEventArgs e)
        {
            var janela = new ClienteWindow
            {
                Owner = this
            };

            var resultado = janela.ShowDialog();

            if (resultado == true && janela.ClienteSelecionado != null)
            {
                _clienteSelecionado = janela.ClienteSelecionado;

                // Mostra o nome do cliente escolhido no painel entre a busca e a tabela de itens
                TxtClienteSelecionado.Text = "👤  " + _clienteSelecionado.Nome;
                PainelClienteSelecionado.Visibility = Visibility.Visible;
            }
        }

        private void BtnDesc_Click(object sender, RoutedEventArgs e)
        {
            var subtotal = CalcularSubtotalItens();

            var janela = new DescontoWindow(subtotal, _descontoVenda, _itens.ToList())
            {
                Owner = this
            };

            var resultado = janela.ShowDialog();

            if (resultado == true)
            {
                _descontoVenda = janela.DescontoAplicado;
                AtualizarTotalVenda();
            }
        }


        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            var confirmado = ConfirmacaoWindow.Perguntar(
                _vendaEditandoId.HasValue ? "Descartar alterações" : "Cancelar Venda",
                _vendaEditandoId.HasValue
                    ? "Deseja descartar as alterações desta venda e fechar a tela?"
                    : "Deseja cancelar esta venda e fechar a tela?",
                this,
                _vendaEditandoId.HasValue ? "Sim, descartar" : "Sim, cancelar",
                perigo: false);

            if (confirmado)
                Close();
        }

        // ===================== ATALHOS DE TECLADO =====================

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.F2:
                    BtnConcluir_Click(sender, e);
                    break;
                case Key.F3:
                    BtnDesc_Click(sender, e);
                    break;
                case Key.F5:
                    BtnCliente_Click(sender, e);
                    break;
                case Key.Escape:
                    BtnFechar_Click(sender, e);
                    break;
            }
        }
    }
}
