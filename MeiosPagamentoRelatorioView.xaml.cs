using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace Papelaria
{
    // TODO: os valores desta tela estão fixos no XAML como exemplo.
    // Substituir por uma consulta real no MySQL, somando as vendas do período
    // selecionado agrupadas por meio de pagamento (Dinheiro, Cartão de Crédito,
    // Cartão de Débito, Pix), incluindo devoluções, pagamentos de contas (Pagto CP),
    // sangrias e suprimentos de caixa.
    public partial class MeiosPagamentoRelatorioView : UserControl
    {
        public MeiosPagamentoRelatorioView()
        {
            InitializeComponent();
        }

        private void BtnFiltroPeriodo_Click(object sender, RoutedEventArgs e)
        {
            MenuPeriodo.PlacementTarget = BtnFiltroPeriodo;
            MenuPeriodo.IsOpen = true;
        }

        private void FiltroPeriodo_Click(object sender, RoutedEventArgs e)
        {
            var item = sender as MenuItem;
            var tag = item?.Tag as string;

            if (tag == "Escolher")
            {
                var janela = new EscolherPeriodoWindow
                {
                    Owner = Window.GetWindow(this)
                };

                var resultado = janela.ShowDialog();

                if (resultado == true && janela.DataInicio.HasValue && janela.DataFim.HasValue)
                {
                    TxtPeriodoSelecionado.Text = $"{janela.DataInicio.Value:dd/MM/yyyy} - {janela.DataFim.Value:dd/MM/yyyy}";

                    // TODO: refazer a consulta no MySQL filtrando pelo período escolhido.
                }

                return;
            }

            TxtPeriodoSelecionado.Text = item?.Header as string;

            // TODO: refazer a consulta no MySQL filtrando pelo período escolhido.
        }
    }
}
