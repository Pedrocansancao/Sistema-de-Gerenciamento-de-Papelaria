using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Papelaria
{
    public enum PeriodoFiltroRel
    {
        Todo, Hoje, Ontem, Ultimos7, Ultimos30, Ultimos90, EsteAno, Personalizado
    }

    /// <summary>Botão de filtro de período (Hoje, Ontem, Últimos 7 dias... ou datas escolhidas),
    /// usado nas telas de Relatórios. Avisa por PeriodoAlterado quando o usuário troca o período.</summary>
    public partial class FiltroPeriodoRel : UserControl
    {
        public event EventHandler PeriodoAlterado;

        private static readonly string[] MesesAbrev =
            { "Jan", "Fev", "Mar", "Abr", "Mai", "Jun", "Jul", "Ago", "Set", "Out", "Nov", "Dez" };

        private PeriodoFiltroRel _periodo = PeriodoFiltroRel.Hoje;
        private DateTime _inicioPersonalizado = DateTime.Today;
        private DateTime _fimPersonalizado = DateTime.Today;

        public FiltroPeriodoRel()
        {
            InitializeComponent();
            ConstruirMenu();
            AtualizarRotulo();
        }

        public PeriodoFiltroRel Periodo => _periodo;

        /// <summary>Muda o período sem disparar o evento (usado ao abrir a tela).</summary>
        public void Selecionar(PeriodoFiltroRel periodo)
        {
            _periodo = periodo;
            AtualizarRotulo();
        }

        /// <summary>Início e fim do período (ambos inclusos). Null = sem limite.</summary>
        public (DateTime? Inicio, DateTime? Fim) Intervalo
        {
            get
            {
                var hoje = DateTime.Today;

                return _periodo switch
                {
                    PeriodoFiltroRel.Todo => Par(null, null),
                    PeriodoFiltroRel.Hoje => Par(hoje, hoje),
                    PeriodoFiltroRel.Ontem => Par(hoje.AddDays(-1), hoje.AddDays(-1)),
                    PeriodoFiltroRel.Ultimos7 => Par(hoje.AddDays(-7), hoje),
                    PeriodoFiltroRel.Ultimos30 => Par(hoje.AddDays(-30), hoje),
                    PeriodoFiltroRel.Ultimos90 => Par(hoje.AddDays(-90), hoje),
                    PeriodoFiltroRel.EsteAno => Par(new DateTime(hoje.Year, 1, 1), hoje),
                    _ => Par(_inicioPersonalizado.Date, _fimPersonalizado.Date)
                };
            }
        }

        private static (DateTime? Inicio, DateTime? Fim) Par(DateTime? inicio, DateTime? fim) => (inicio, fim);

        private static string DataCurta(DateTime d) => $"{d:dd} {MesesAbrev[d.Month - 1]} {d:yyyy}";

        private void AtualizarRotulo()
        {
            switch (_periodo)
            {
                case PeriodoFiltroRel.Todo: TxtPeriodo.Text = "Todo Período"; break;
                case PeriodoFiltroRel.Hoje: TxtPeriodo.Text = "Hoje"; break;
                case PeriodoFiltroRel.Ontem: TxtPeriodo.Text = "Ontem"; break;
                case PeriodoFiltroRel.Ultimos7: TxtPeriodo.Text = "Últimos 7 dias"; break;
                case PeriodoFiltroRel.Ultimos30: TxtPeriodo.Text = "Últimos 30 dias"; break;
                case PeriodoFiltroRel.Ultimos90: TxtPeriodo.Text = "Últimos 90 dias"; break;
                case PeriodoFiltroRel.EsteAno: TxtPeriodo.Text = "Este Ano"; break;
                default:
                    var (ini, fim) = Intervalo;
                    if (ini.Value.Date == fim.Value.Date)
                        TxtPeriodo.Text = DataCurta(ini.Value);
                    else if (ini.Value.Month == fim.Value.Month && ini.Value.Year == fim.Value.Year)
                        TxtPeriodo.Text = $"{ini:dd} à {DataCurta(fim.Value)}";
                    else
                        TxtPeriodo.Text = $"{DataCurta(ini.Value)} à {DataCurta(fim.Value)}";
                    break;
            }
        }

        private void ConstruirMenu()
        {
            MenuPeriodo.Children.Clear();

            AdicionarItem("Todo Período", PeriodoFiltroRel.Todo);
            AdicionarSeparador();
            AdicionarItem("Hoje", PeriodoFiltroRel.Hoje);
            AdicionarItem("Ontem", PeriodoFiltroRel.Ontem);
            AdicionarItem("Últimos 7 dias", PeriodoFiltroRel.Ultimos7);
            AdicionarItem("Últimos 30 dias", PeriodoFiltroRel.Ultimos30);
            AdicionarItem("Últimos 90 dias", PeriodoFiltroRel.Ultimos90);
            AdicionarItem("Este Ano", PeriodoFiltroRel.EsteAno);
            AdicionarSeparador();
            AdicionarItem("Escolher Período", PeriodoFiltroRel.Personalizado);
        }

        private void AdicionarSeparador()
        {
            MenuPeriodo.Children.Add(new Border
            {
                Height = 1,
                Background = Brushes.Gainsboro,
                Margin = new Thickness(0, 4, 0, 4)
            });
        }

        private void AdicionarItem(string texto, PeriodoFiltroRel periodo)
        {
            var marca = new TextBlock
            {
                Text = periodo == _periodo ? "✓" : string.Empty,
                Foreground = new SolidColorBrush(Color.FromRgb(0x12, 0x96, 0xF3)),
                FontWeight = FontWeights.Bold,
                FontSize = 16,
                Width = 26
            };

            var linha = new StackPanel { Orientation = Orientation.Horizontal };
            linha.Children.Add(marca);
            linha.Children.Add(new TextBlock { Text = texto, FontSize = 16, Foreground = Brushes.Black });

            var botao = new Button
            {
                Content = linha,
                Tag = periodo,
                Style = (Style)FindResource("ItemPeriodoRelStyle")
            };
            botao.Click += Item_Click;

            MenuPeriodo.Children.Add(botao);
        }

        private void BtnPeriodo_Click(object sender, RoutedEventArgs e)
        {
            ConstruirMenu(); // atualiza o ✓
            PopupPeriodo.IsOpen = true;
        }

        private void Item_Click(object sender, RoutedEventArgs e)
        {
            PopupPeriodo.IsOpen = false;

            if ((sender as Button)?.Tag is not PeriodoFiltroRel escolhido)
                return;

            if (escolhido == PeriodoFiltroRel.Personalizado)
            {
                var janela = new EscolherPeriodoMeiosWindow(_inicioPersonalizado, _fimPersonalizado)
                {
                    Owner = Window.GetWindow(this)
                };

                if (janela.ShowDialog() != true)
                    return;

                _inicioPersonalizado = janela.DataInicial;
                _fimPersonalizado = janela.DataFinal;
            }

            _periodo = escolhido;
            AtualizarRotulo();
            PeriodoAlterado?.Invoke(this, EventArgs.Empty);
        }
    }
}
