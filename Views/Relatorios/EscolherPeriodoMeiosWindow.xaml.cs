using System;
using System.Windows;

namespace Papelaria
{
    /// <summary>Janela simples para escolher data inicial e final do filtro de período.</summary>
    public partial class EscolherPeriodoMeiosWindow : Window
    {
        public DateTime DataInicial { get; private set; }
        public DateTime DataFinal { get; private set; }

        public EscolherPeriodoMeiosWindow(DateTime inicial, DateTime final)
        {
            InitializeComponent();

            DpInicial.SelectedDate = inicial.Date;
            DpFinal.SelectedDate = final.Date;
        }

        private void BtnAplicar_Click(object sender, RoutedEventArgs e)
        {
            if (DpInicial.SelectedDate == null || DpFinal.SelectedDate == null)
            {
                MostrarErro("Informe a data inicial e a data final.");
                return;
            }

            if (DpInicial.SelectedDate > DpFinal.SelectedDate)
            {
                MostrarErro("A data inicial não pode ser maior que a data final.");
                return;
            }

            DataInicial = DpInicial.SelectedDate.Value.Date;
            DataFinal = DpFinal.SelectedDate.Value.Date;
            DialogResult = true;
        }

        private void MostrarErro(string mensagem)
        {
            TxtErro.Text = mensagem;
            TxtErro.Visibility = Visibility.Visible;
        }
    }
}
