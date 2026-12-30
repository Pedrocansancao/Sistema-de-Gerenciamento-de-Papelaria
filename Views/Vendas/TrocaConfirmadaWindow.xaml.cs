using System.Windows;
using System.Windows.Input;

namespace Papelaria
{
    public partial class TrocaConfirmadaWindow : Window
    {
        public TrocaConfirmadaWindow(int numeroVenda, int qtdItens, string motivo, decimal valorTotal)
        {
            InitializeComponent();

            TxtNumeroVenda.Text = $"Nº {numeroVenda}";
            TxtQtdItens.Text = qtdItens.ToString();
            TxtMotivoResumo.Text = string.IsNullOrWhiteSpace(motivo) ? "Não informado" : motivo;
            TxtValorTotal.Text = valorTotal.ToString("C2");
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter || e.Key == Key.Escape)
                BtnOk_Click(sender, e);
        }
    }
}
