using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace Papelaria
{
    /// <summary>
    /// Guarda os fornecedores em memória durante a execução do programa, compartilhado
    /// entre todas as telas que precisam selecionar um fornecedor.
    /// TODO: substituir por uma consulta real "SELECT * FROM fornecedores" no MySQL.
    /// </summary>
    public static class FornecedoresRepositorioTemporario
    {
        public static ObservableCollection<FornecedorCadastro> Fornecedores { get; } =
            new ObservableCollection<FornecedorCadastro>();

        /// <summary>Chamado uma vez, na inicialização do app (MainWindow), pra popular a lista.</summary>
        public static void CarregarDoBanco()
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            Fornecedores.Clear();

            foreach (var entidade in contexto.Fornecedores.OrderBy(f => f.Nome))
                Fornecedores.Add(ParaUi(entidade));
        }

        /// <summary>Insere um fornecedor novo no banco e adiciona na lista em memória.</summary>
        public static void Adicionar(FornecedorCadastro fornecedor)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var entidade = new PapelariaDb.Entidades.Fornecedor();
            CopiarParaEntidade(fornecedor, entidade);

            contexto.Fornecedores.Add(entidade);
            contexto.SaveChanges();

            fornecedor.Id = entidade.Id;
            Fornecedores.Add(fornecedor);
        }

        /// <summary>Grava no banco as alterações feitas num fornecedor já existente.</summary>
        public static void Atualizar(FornecedorCadastro fornecedor)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var entidade = contexto.Fornecedores.Find(fornecedor.Id);

            if (entidade == null)
                throw new InvalidOperationException($"Fornecedor com Id {fornecedor.Id} não foi encontrado no banco.");

            CopiarParaEntidade(fornecedor, entidade);
            contexto.SaveChanges();
        }

        /// <summary>
        /// Produtos deste fornecedor que AINDA TÊM ESTOQUE (ex.: "TESTE (5 UN)"). Produtos já
        /// excluídos não contam. Se a lista voltar vazia, o fornecedor pode ser excluído.
        /// </summary>
        public static List<string> ProdutosComEstoque(int fornecedorId)
        {
            using var contexto = new PapelariaDb.PapelariaContext();
            return ProdutosComEstoque(contexto, fornecedorId);
        }

        private static List<string> ProdutosComEstoque(PapelariaDb.PapelariaContext contexto, int fornecedorId)
        {
            return contexto.ProdutosFornecedores
                .Where(pf => pf.FornecedorId == fornecedorId && !pf.Produto.Excluido && pf.Produto.Disponivel > 0)
                .Select(pf => new { pf.Produto.Nome, pf.Produto.Disponivel, pf.Produto.Unidade })
                .ToList()
                .Select(p => $"{p.Nome} ({p.Disponivel}{(string.IsNullOrWhiteSpace(p.Unidade) ? string.Empty : " " + p.Unidade)})")
                .ToList();
        }

        /// <summary>Texto pronto pra mostrar quando a exclusão é bloqueada por causa do estoque.</summary>
        public static string MensagemBloqueio(string nomeFornecedor, List<string> produtosComEstoque)
        {
            return $"Não dá para excluir o fornecedor \"{nomeFornecedor}\" porque estes produtos dele ainda têm estoque:\n\n" +
                   string.Join("\n", produtosComEstoque.Select(p => "  •  " + p)) +
                   "\n\nO fornecedor só pode ser excluído quando todos os produtos dele estão com o estoque zerado " +
                   "(ou quando ele não tem nenhum produto). Zere o estoque desses produtos, ou troque o fornecedor " +
                   "deles na aba Fornecedores do cadastro do produto, e tente de novo.";
        }

        /// <summary>
        /// Exclui o fornecedor do banco e da lista em memória.
        /// Bloqueia (InvalidOperationException) se algum produto dele ainda tiver estoque.
        /// Os produtos NÃO são apagados: só perdem o vínculo com este fornecedor. As contas a pagar
        /// dele também continuam existindo (ficam só com o nome do fornecedor, sem o vínculo).
        /// </summary>
        public static void Excluir(FornecedorCadastro fornecedor)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var entidade = contexto.Fornecedores.Find(fornecedor.Id);

            if (entidade == null)
            {
                Fornecedores.Remove(fornecedor);
                return;
            }

            var comEstoque = ProdutosComEstoque(contexto, fornecedor.Id);

            if (comEstoque.Count > 0)
                throw new InvalidOperationException(MensagemBloqueio(entidade.Nome, comEstoque));

            // Tira o vínculo com os produtos (zerados ou já excluídos). Os produtos continuam cadastrados.
            var vinculos = contexto.ProdutosFornecedores.Where(pf => pf.FornecedorId == fornecedor.Id).ToList();
            contexto.ProdutosFornecedores.RemoveRange(vinculos);

            // Contas a pagar: não são apagadas (é histórico financeiro). Só perdem o vínculo,
            // guardando o nome do fornecedor pra tela de Contas a Pagar continuar mostrando.
            var contas = contexto.ContasPagar.Where(c => c.FornecedorId == fornecedor.Id).ToList();

            foreach (var conta in contas)
            {
                if (string.IsNullOrWhiteSpace(conta.FornecedorNome))
                    conta.FornecedorNome = entidade.Nome;

                conta.FornecedorId = null;
            }

            contexto.Fornecedores.Remove(entidade);
            contexto.SaveChanges();

            Fornecedores.Remove(fornecedor);
        }

        private static FornecedorCadastro ParaUi(PapelariaDb.Entidades.Fornecedor entidade) => new FornecedorCadastro
        {
            Id = entidade.Id,
            Nome = entidade.Nome,
            Telefone = entidade.Telefone,
            Cnpj = entidade.Cnpj,
            NaoContribuinteIcms = entidade.NaoContribuinteIcms,
            Ie = entidade.Ie,
            IsentoIe = entidade.IsentoIe,
            RegimeEspecialIcms = entidade.RegimeEspecialIcms,
            Endereco = entidade.Endereco,
            Email = entidade.Email,
            Observacoes = entidade.Observacoes
        };

        private static void CopiarParaEntidade(FornecedorCadastro fornecedor, PapelariaDb.Entidades.Fornecedor entidade)
        {
            entidade.Nome = fornecedor.Nome;
            entidade.Telefone = fornecedor.Telefone;
            entidade.Cnpj = fornecedor.Cnpj;
            entidade.NaoContribuinteIcms = fornecedor.NaoContribuinteIcms;
            entidade.Ie = fornecedor.Ie;
            entidade.IsentoIe = fornecedor.IsentoIe;
            entidade.RegimeEspecialIcms = fornecedor.RegimeEspecialIcms;
            entidade.Endereco = fornecedor.Endereco;
            entidade.Email = fornecedor.Email;
            entidade.Observacoes = fornecedor.Observacoes;
        }
    }

    /// <summary>Devolve a primeira letra do nome em maiúscula (usada no "avatar" de cada linha).</summary>
    public class PrimeiraLetraConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var nome = (value as string)?.Trim();
            return string.IsNullOrEmpty(nome) ? "?" : nome.Substring(0, 1).ToUpperInvariant();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }

    public partial class FornecedorSelecaoWindow : Window
    {
        private readonly ObservableCollection<FornecedorCadastro> _fornecedoresFiltrados =
            new ObservableCollection<FornecedorCadastro>();

        /// <summary>Fornecedor escolhido pelo usuário (null se a janela fechar sem seleção).</summary>
        public FornecedorCadastro FornecedorSelecionado { get; private set; }

        public FornecedorSelecaoWindow()
        {
            InitializeComponent();

            GridFornecedores.ItemsSource = _fornecedoresFiltrados;

            AplicarFiltro(string.Empty);

            Loaded += (s, e) => TxtBusca.Focus();
        }

        private void AplicarFiltro(string termo)
        {
            termo = termo?.Trim() ?? string.Empty;

            _fornecedoresFiltrados.Clear();

            var lista = string.IsNullOrEmpty(termo)
                ? FornecedoresRepositorioTemporario.Fornecedores.ToList()
                : FornecedoresRepositorioTemporario.Fornecedores
                    .Where(f => f.Nome != null &&
                                f.Nome.IndexOf(termo, StringComparison.CurrentCultureIgnoreCase) >= 0)
                    .ToList();

            foreach (var fornecedor in lista)
                _fornecedoresFiltrados.Add(fornecedor);

            AtualizarRodapeEEstadoVazio(termo);
        }

        private void AtualizarRodapeEEstadoVazio(string termo)
        {
            int total = _fornecedoresFiltrados.Count;

            TxtContagem.Text = total == 1 ? "1 fornecedor" : $"{total} fornecedores";

            if (total == 0)
            {
                TxtVazio.Text = string.IsNullOrEmpty(termo)
                    ? "Nenhum fornecedor cadastrado ainda"
                    : $"Nenhum fornecedor encontrado para \"{termo}\"";
                PainelVazio.Visibility = Visibility.Visible;
            }
            else
            {
                PainelVazio.Visibility = Visibility.Collapsed;
            }
        }

        private void Selecionar(FornecedorCadastro fornecedor)
        {
            if (fornecedor == null)
                return;

            FornecedorSelecionado = fornecedor;
            DialogResult = true;
            Close();
        }

        // ===================== BUSCA =====================

        private void TxtBusca_TextChanged(object sender, TextChangedEventArgs e)
        {
            AplicarFiltro(TxtBusca.Text);
        }

        private void TxtBusca_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && _fornecedoresFiltrados.Count > 0)
            {
                Selecionar(_fornecedoresFiltrados[0]);
                e.Handled = true;
            }
            else if (e.Key == Key.Down && _fornecedoresFiltrados.Count > 0)
            {
                // Seta pra baixo passa o foco pra lista
                GridFornecedores.SelectedIndex = 0;
                GridFornecedores.Focus();

                if (GridFornecedores.ItemContainerGenerator.ContainerFromIndex(0) is DataGridRow linha)
                    linha.Focus();

                e.Handled = true;
            }
        }

        // ===================== LISTA =====================

        private void GridFornecedores_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && GridFornecedores.SelectedItem is FornecedorCadastro fornecedor)
            {
                Selecionar(fornecedor);
                e.Handled = true;
            }
        }

        private void Linha_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            // Ignora duplo clique em cima dos botões (Editar / Selecionar)
            if (e.OriginalSource is DependencyObject origem && EstaDentroDeBotao(origem))
                return;

            if ((sender as DataGridRow)?.Item is FornecedorCadastro fornecedor)
                Selecionar(fornecedor);
        }

        private static bool EstaDentroDeBotao(DependencyObject elemento)
        {
            while (elemento != null)
            {
                if (elemento is System.Windows.Controls.Primitives.ButtonBase)
                    return true;

                elemento = System.Windows.Media.VisualTreeHelper.GetParent(elemento);
            }

            return false;
        }

        // ===================== AÇÕES =====================

        private void BtnSelecionar_Click(object sender, RoutedEventArgs e)
        {
            Selecionar((sender as Button)?.Tag as FornecedorCadastro);
        }

        private void BtnEditar_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is FornecedorCadastro fornecedor)
            {
                var janela = new CadastroFornecedorPopupWindow(fornecedor) { Owner = this };
                janela.ShowDialog();
                GridFornecedores.Items.Refresh();
            }
        }

        private void BtnAdicionar_Click(object sender, RoutedEventArgs e)
        {
            var janela = new CadastroFornecedorPopupWindow { Owner = this };
            var resultado = janela.ShowDialog();

            if (resultado == true && janela.FornecedorResultado != null)
            {
                // O fornecedor já foi adicionado ao repositório pela própria tela de cadastro —
                // aqui só precisa atualizar o filtro local e destacar o novo item.
                AplicarFiltro(TxtBusca.Text);

                if (_fornecedoresFiltrados.Contains(janela.FornecedorResultado))
                {
                    GridFornecedores.SelectedItem = janela.FornecedorResultado;
                    GridFornecedores.ScrollIntoView(janela.FornecedorResultado);
                }
            }
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        // Ligado ao cabeçalho: arrastar a janela só pelo topo
        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
                BtnFechar_Click(sender, e);
        }
    }
}
