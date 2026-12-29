using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Papelaria
{
    public partial class FecharBoletoWindow : Window
    {
        private readonly ObservableCollection<BoletoPendente> _boletosAbertos = new ObservableCollection<BoletoPendente>();

        public FecharBoletoWindow()
        {
            InitializeComponent();

            GridBoletos.ItemsSource = _boletosAbertos;

            AtualizarLista();
        }

        private void AtualizarLista()
        {
            _boletosAbertos.Clear();

            foreach (var boleto in BoletosRepositorioTemporario.Boletos.Where(b => !b.Pago).OrderBy(b => b.DataVenda))
                _boletosAbertos.Add(boleto);

            TxtSemBoletos.Visibility = _boletosAbertos.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            GridBoletos.Visibility = _boletosAbertos.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

            var total = _boletosAbertos.Sum(b => b.Valor);
            TxtTotalAberto.Text = total.ToString("C2");
        }

        private void BtnBaixarBoleto_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is not BoletoPendente boleto)
                return;

            var resultado = MessageBox.Show(
                $"Confirma a baixa do boleto de \"{boleto.EmpresaNome}\" no valor de {boleto.ValorExibicao}?\n\n" +
                "O valor será lançado como recebido no caixa atual.",
                "Baixar Boleto", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (resultado != MessageBoxResult.Yes)
                return;

            boleto.PagoEm = System.DateTime.Now;

            // Lança a entrada no caixa atual, agora que o dinheiro realmente chegou.
            CaixaRepositorioTemporario.Transacoes.Add(new TransacaoCaixa
            {
                NumeroTransacao = CaixaRepositorioTemporario.ProximoNumeroTransacao(),
                Tipo = "Recebimento de Boleto",
                Descricao = $"Baixa de boleto - {boleto.EmpresaNome}",
                Cliente = boleto.EmpresaNome,
                TotalFinal = boleto.Valor,
                ValorPago = boleto.Valor,
                MeioPagamento = "Boleto"
            });

            AtualizarLista();
        }
    }
}
