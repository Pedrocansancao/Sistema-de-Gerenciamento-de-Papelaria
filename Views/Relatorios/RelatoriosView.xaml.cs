using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Papelaria
{
    public partial class RelatoriosView : UserControl
    {
        public RelatoriosView() : this(null)
        {
        }

        /// <param name="periodoInicial">Vem do Dashboard (ex.: "Hoje", "Semana", "Mes"); define o período do Resumo.</param>
        public RelatoriosView(string periodoInicial)
        {
            InitializeComponent();

            MostrarResumo(ConverterPeriodo(periodoInicial));
        }

        private static PeriodoFiltroRel ConverterPeriodo(string texto)
        {
            var t = (texto ?? string.Empty).Trim().ToLowerInvariant();

            if (t.Contains("semana")) return PeriodoFiltroRel.Ultimos7;
            if (t.Contains("mes") || t.Contains("mês")) return PeriodoFiltroRel.Ultimos30;
            if (t.Contains("ano")) return PeriodoFiltroRel.EsteAno;

            return PeriodoFiltroRel.Hoje;
        }

        private void MostrarResumo(PeriodoFiltroRel periodo)
        {
            Conteudo.Content = new RelResumoView(periodo);
            MarcarSelecionado(BtnResumo);
        }

        private void BtnResumo_Click(object sender, RoutedEventArgs e) => MostrarResumo(PeriodoFiltroRel.Hoje);

        private void BtnMeios_Click(object sender, RoutedEventArgs e)
        {
            Conteudo.Content = new RelMeiosView();
            MarcarSelecionado(BtnMeios);
        }

        private void BtnPorProduto_Click(object sender, RoutedEventArgs e)
        {
            Conteudo.Content = new RelPorProdutoView();
            MarcarSelecionado(BtnPorProduto);
        }

        /// <summary>Destaca no menu o relatório aberto (azul, negrito, fundo claro).</summary>
        private void MarcarSelecionado(Button selecionado)
        {
            foreach (var botao in new[] { BtnResumo, BtnMeios, BtnPorProduto })
            {
                var ativo = botao == selecionado;

                botao.Foreground = ativo ? new SolidColorBrush(Color.FromRgb(0x0B, 0x7F, 0xD6)) : new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55));
                botao.FontWeight = ativo ? FontWeights.Bold : FontWeights.Normal;
                botao.Background = ativo ? new SolidColorBrush(Color.FromRgb(0xE3, 0xF1, 0xFD)) : Brushes.Transparent;
            }
        }
    }
}
