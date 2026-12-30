using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Papelaria
{
    public partial class ContasPagarView : UserControl
    {
        private readonly ObservableCollection<ContaPagar> _contasFiltradas = new ObservableCollection<ContaPagar>();

        public ContasPagarView()
        {
            InitializeComponent();

            GridContasPagar.ItemsSource = _contasFiltradas;

            ConstruirMenuPeriodo();
            AtualizarRotuloPeriodo();

            AtualizarLista();
        }

        // ===================== FILTRO DE PERÍODO (pelo vencimento) =====================

        private enum PeriodoConta
        {
            Todo,
            EstaSemana, SemanaPassada, ProximaSemana,
            EsteMes, MesPassado, ProximoMes, MesEscolhido,
            EsteAno, AnoPassado, AnoEscolhido,
            Personalizado
        }

        private static readonly string[] NomesMeses =
        {
            "Janeiro", "Fevereiro", "Março", "Abril", "Maio", "Junho",
            "Julho", "Agosto", "Setembro", "Outubro", "Novembro", "Dezembro"
        };

        private static readonly string[] MesesAbrev =
            { "Jan", "Fev", "Mar", "Abr", "Mai", "Jun", "Jul", "Ago", "Set", "Out", "Nov", "Dez" };

        private PeriodoConta _periodo = PeriodoConta.Todo;

        // Datas usadas quando o usuário escolhe um mês, um ano ou um período específico.
        private DateTime _inicioEscolhido = DateTime.Today;
        private DateTime _fimEscolhido = DateTime.Today;

        private static (DateTime? Inicio, DateTime? Fim) Par(DateTime? inicio, DateTime? fim) => (inicio, fim);

        /// <summary>Intervalo de vencimento do período atual (início e fim inclusos). Null = sem limite.</summary>
        private (DateTime? Inicio, DateTime? Fim) CalcularIntervalo()
        {
            var hoje = DateTime.Today;

            // Semana de segunda a domingo.
            var segunda = hoje.AddDays(-(((int)hoje.DayOfWeek + 6) % 7));
            var primeiroDoMes = new DateTime(hoje.Year, hoje.Month, 1);

            return _periodo switch
            {
                PeriodoConta.Todo => Par(null, null),

                PeriodoConta.EstaSemana => Par(segunda, segunda.AddDays(6)),
                PeriodoConta.SemanaPassada => Par(segunda.AddDays(-7), segunda.AddDays(-1)),
                PeriodoConta.ProximaSemana => Par(segunda.AddDays(7), segunda.AddDays(13)),

                PeriodoConta.EsteMes => Par(primeiroDoMes, primeiroDoMes.AddMonths(1).AddDays(-1)),
                PeriodoConta.MesPassado => Par(primeiroDoMes.AddMonths(-1), primeiroDoMes.AddDays(-1)),
                PeriodoConta.ProximoMes => Par(primeiroDoMes.AddMonths(1), primeiroDoMes.AddMonths(2).AddDays(-1)),

                PeriodoConta.EsteAno => Par(new DateTime(hoje.Year, 1, 1), new DateTime(hoje.Year, 12, 31)),
                PeriodoConta.AnoPassado => Par(new DateTime(hoje.Year - 1, 1, 1), new DateTime(hoje.Year - 1, 12, 31)),

                _ => Par(_inicioEscolhido.Date, _fimEscolhido.Date)
            };
        }

        private static string DataCurta(DateTime d) => $"{d:dd} {MesesAbrev[d.Month - 1]} {d:yyyy}";

        private static string FaixaDeDatas(DateTime inicio, DateTime fim)
        {
            if (inicio.Date == fim.Date)
                return DataCurta(inicio);

            if (inicio.Month == fim.Month && inicio.Year == fim.Year)
                return $"{inicio:dd} à {DataCurta(fim)}";

            return $"{DataCurta(inicio)} à {DataCurta(fim)}";
        }

        /// <summary>Texto mostrado no botão do filtro (ex.: "Outubro 2026", "2026", "Semana 19 à 25 Out 2026").</summary>
        private void AtualizarRotuloPeriodo()
        {
            var (inicio, fim) = CalcularIntervalo();

            switch (_periodo)
            {
                case PeriodoConta.Todo:
                    TxtPeriodo.Text = "Todo Período";
                    break;

                case PeriodoConta.EstaSemana:
                case PeriodoConta.SemanaPassada:
                case PeriodoConta.ProximaSemana:
                    TxtPeriodo.Text = "Semana " + FaixaDeDatas(inicio.Value, fim.Value);
                    break;

                case PeriodoConta.EsteMes:
                case PeriodoConta.MesPassado:
                case PeriodoConta.ProximoMes:
                case PeriodoConta.MesEscolhido:
                    TxtPeriodo.Text = $"{NomesMeses[inicio.Value.Month - 1]} {inicio.Value.Year}";
                    break;

                case PeriodoConta.EsteAno:
                case PeriodoConta.AnoPassado:
                case PeriodoConta.AnoEscolhido:
                    TxtPeriodo.Text = inicio.Value.Year.ToString();
                    break;

                default:
                    TxtPeriodo.Text = FaixaDeDatas(inicio.Value, fim.Value);
                    break;
            }
        }

        private void ConstruirMenuPeriodo()
        {
            MenuPeriodo.Children.Clear();

            AdicionarItemPeriodo("Todo Período", PeriodoConta.Todo);
            AdicionarSeparadorPeriodo();

            AdicionarItemPeriodo("Esta Semana", PeriodoConta.EstaSemana);
            AdicionarItemPeriodo("Semana Passada", PeriodoConta.SemanaPassada);
            AdicionarItemPeriodo("Próxima Semana", PeriodoConta.ProximaSemana);
            AdicionarSeparadorPeriodo();

            AdicionarItemPeriodo("Este Mês", PeriodoConta.EsteMes);
            AdicionarItemPeriodo("Mês Passado", PeriodoConta.MesPassado);
            AdicionarItemPeriodo("Próximo Mês", PeriodoConta.ProximoMes);
            AdicionarItemPeriodo("Escolher Mês...", PeriodoConta.MesEscolhido);
            AdicionarSeparadorPeriodo();

            AdicionarItemPeriodo("Este Ano", PeriodoConta.EsteAno);
            AdicionarItemPeriodo("Ano Passado", PeriodoConta.AnoPassado);
            AdicionarItemPeriodo("Escolher Ano...", PeriodoConta.AnoEscolhido);
            AdicionarSeparadorPeriodo();

            AdicionarItemPeriodo("Escolher Período...", PeriodoConta.Personalizado);
        }

        private void AdicionarSeparadorPeriodo()
        {
            MenuPeriodo.Children.Add(new Border
            {
                Height = 1,
                Background = System.Windows.Media.Brushes.Gainsboro,
                Margin = new Thickness(0, 4, 0, 4)
            });
        }

        private void AdicionarItemPeriodo(string texto, PeriodoConta periodo)
        {
            var marca = new TextBlock
            {
                Text = periodo == _periodo ? "✓" : string.Empty,
                Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x12, 0x96, 0xF3)),
                FontWeight = FontWeights.Bold,
                FontSize = 15,
                Width = 24
            };

            var linha = new StackPanel { Orientation = Orientation.Horizontal };
            linha.Children.Add(marca);
            linha.Children.Add(new TextBlock { Text = texto, FontSize = 15, Foreground = System.Windows.Media.Brushes.Black });

            var botao = new Button
            {
                Content = linha,
                Tag = periodo,
                Style = (Style)FindResource("ItemPeriodoStyle")
            };
            botao.Click += ItemPeriodo_Click;

            MenuPeriodo.Children.Add(botao);
        }

        private void BtnPeriodo_Click(object sender, RoutedEventArgs e)
        {
            ConstruirMenuPeriodo(); // atualiza o ✓ do período atual
            PopupPeriodo.IsOpen = true;
        }

        private void ItemPeriodo_Click(object sender, RoutedEventArgs e)
        {
            PopupPeriodo.IsOpen = false;

            if ((sender as Button)?.Tag is not PeriodoConta escolhido)
                return;

            var dono = Window.GetWindow(this);

            if (escolhido == PeriodoConta.MesEscolhido)
            {
                var janela = new EscolherMesAnoWindow(apenasAno: false, _inicioEscolhido.Month, _inicioEscolhido.Year) { Owner = dono };

                if (janela.ShowDialog() != true)
                    return;

                _inicioEscolhido = new DateTime(janela.AnoEscolhido, janela.MesEscolhido, 1);
                _fimEscolhido = _inicioEscolhido.AddMonths(1).AddDays(-1);
            }
            else if (escolhido == PeriodoConta.AnoEscolhido)
            {
                var janela = new EscolherMesAnoWindow(apenasAno: true, _inicioEscolhido.Month, _inicioEscolhido.Year) { Owner = dono };

                if (janela.ShowDialog() != true)
                    return;

                _inicioEscolhido = new DateTime(janela.AnoEscolhido, 1, 1);
                _fimEscolhido = new DateTime(janela.AnoEscolhido, 12, 31);
            }
            else if (escolhido == PeriodoConta.Personalizado)
            {
                var janela = new EscolherPeriodoMeiosWindow(_inicioEscolhido, _fimEscolhido) { Owner = dono };

                if (janela.ShowDialog() != true)
                    return;

                _inicioEscolhido = janela.DataInicial;
                _fimEscolhido = janela.DataFinal;
            }

            _periodo = escolhido;
            AtualizarRotuloPeriodo();
            AtualizarLista();
        }

        private void AtualizarLista()
        {
            AplicarFiltro(TxtBusca?.Text ?? string.Empty);
        }

        private StatusContaPagar? _filtroStatus;

        private void AplicarFiltro(string termo)
        {
            _contasFiltradas.Clear();

            IEnumerable<ContaPagar> lista = ContasPagarRepositorioTemporario.Contas
                .OrderBy(x => x.Vencimento);

            if (_filtroStatus.HasValue)
                lista = lista.Where(x => x.Status == _filtroStatus.Value);

            // Filtro de período, pela data de vencimento.
            var (inicioPeriodo, fimPeriodo) = CalcularIntervalo();

            if (inicioPeriodo.HasValue)
                lista = lista.Where(x => x.Vencimento.Date >= inicioPeriodo.Value);

            if (fimPeriodo.HasValue)
                lista = lista.Where(x => x.Vencimento.Date <= fimPeriodo.Value);

            if (!string.IsNullOrWhiteSpace(termo))
            {
                lista = lista.Where(x =>
                    (x.ReferenteA != null && x.ReferenteA.ToLower().Contains(termo.ToLower())) ||
                    (x.Fornecedor != null && x.Fornecedor.ToLower().Contains(termo.ToLower())) ||
                    (x.Tipo != null && x.Tipo.ToLower().Contains(termo.ToLower())));
            }

            foreach (var conta in lista)
                _contasFiltradas.Add(conta);

            var total = _contasFiltradas.Sum(x => x.Valor);
            TxtTotalContas.Text = total.ToString("C2", new System.Globalization.CultureInfo("pt-BR"));
        }

        private void BtnFiltro_Click(object sender, RoutedEventArgs e)
        {
            MenuFiltro.PlacementTarget = BtnFiltro;
            MenuFiltro.IsOpen = true;
        }

        private void FiltroStatus_Click(object sender, RoutedEventArgs e)
        {
            var tag = (sender as MenuItem)?.Tag as string;

            _filtroStatus = tag switch
            {
                "Vencida" => StatusContaPagar.Vencida,
                "AVencer" => StatusContaPagar.AVencer,
                "Paga" => StatusContaPagar.Paga,
                _ => (StatusContaPagar?)null
            };

            AtualizarLista();
        }

        private void TxtBusca_TextChanged(object sender, TextChangedEventArgs e)
        {
            AplicarFiltro(TxtBusca.Text);
        }

        private void BtnAdicionar_Click(object sender, RoutedEventArgs e)
        {
            var janela = new CadastroContaPagarWindow
            {
                Owner = Window.GetWindow(this)
            };

            var resultado = janela.ShowDialog();

            if (resultado == true && janela.ContaCriada != null)
            {
                try
                {
                    ContasPagarRepositorioTemporario.Adicionar(janela.ContaCriada);

                    foreach (var conta in janela.ContasAdicionais)
                        ContasPagarRepositorioTemporario.Adicionar(conta);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Não foi possível salvar a conta no banco de dados.\n\n{ex.Message}",
                        "Erro ao salvar", MessageBoxButton.OK, MessageBoxImage.Error);
                }

                AtualizarLista();
            }
        }

        private void GridContasPagar_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (GridContasPagar.SelectedItem is ContaPagar conta)
            {
                AbrirEdicao(conta);
            }
        }

        private void BtnAcaoLinha_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is ContaPagar conta)
            {
                AbrirEdicao(conta);
            }
        }

        private void BtnOpcoesLinha_Click(object sender, RoutedEventArgs e)
        {
            var botao = sender as Button;
            if (botao?.ContextMenu != null)
            {
                botao.ContextMenu.PlacementTarget = botao;
                botao.ContextMenu.IsOpen = true;
            }
        }

        private void MenuEditarConta_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as MenuItem)?.Tag is ContaPagar conta)
            {
                AbrirEdicao(conta);
                return;
            }

            // Fallback: pega o Tag do botão de 3 pontinhos que abriu o menu
            if ((sender as MenuItem)?.Parent is ContextMenu menu && menu.PlacementTarget is Button botao && botao.Tag is ContaPagar contaBotao)
            {
                AbrirEdicao(contaBotao);
            }
        }

        private void MenuExcluirConta_Click(object sender, RoutedEventArgs e)
        {
            ContaPagar conta = null;

            if ((sender as MenuItem)?.Parent is ContextMenu menu && menu.PlacementTarget is Button botao)
            {
                conta = botao.Tag as ContaPagar;
            }

            if (conta == null) return;

            var descricao = string.IsNullOrWhiteSpace(conta.ReferenteA) ? "esta conta" : $"a conta \"{conta.ReferenteA}\"";

            var confirmado = ConfirmacaoWindow.Perguntar(
                "Excluir Conta",
                $"Excluir {descricao} ({conta.ValorExibicao})? Essa ação não pode ser desfeita.",
                Window.GetWindow(this),
                "Sim, excluir");

            if (confirmado)
            {
                try
                {
                    ContasPagarRepositorioTemporario.Excluir(conta);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Não foi possível excluir a conta no banco de dados.\n\n{ex.Message}",
                        "Erro ao excluir", MessageBoxButton.OK, MessageBoxImage.Error);
                }

                AtualizarLista();
            }
        }

        private void AbrirEdicao(ContaPagar conta)
        {
            var janela = new CadastroContaPagarWindow(conta)
            {
                Owner = Window.GetWindow(this)
            };

            var resultado = janela.ShowDialog();

            if (resultado == true)
            {
                try
                {
                    ContasPagarRepositorioTemporario.Atualizar(conta);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Não foi possível salvar as alterações no banco de dados.\n\n{ex.Message}",
                        "Erro ao salvar", MessageBoxButton.OK, MessageBoxImage.Error);
                }

                AtualizarLista();
            }
        }
    }
}
