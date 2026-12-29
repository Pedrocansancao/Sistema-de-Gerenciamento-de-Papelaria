using System;
using System.Windows;
using System.Windows.Input;

namespace Papelaria
{
    public partial class EscolherPeriodoWindow : Window
    {
        public DateTime? DataInicio { get; private set; }
        public DateTime? DataFim { get; private set; }

        public EscolherPeriodoWindow()
        {
            InitializeComponent();

            DpInicio.SelectedDate = DateTime.Today;
            DpFim.SelectedDate = DateTime.Today;
        }

        private void BtnAplicar_Click(object sender, RoutedEventArgs e)
        {
            if (DpInicio.SelectedDate == null || DpFim.SelectedDate == null)
            {
                MessageBox.Show("Selecione as duas datas do período.", "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (DpFim.SelectedDate < DpInicio.SelectedDate)
            {
                MessageBox.Show("A data final não pode ser antes da data inicial.", "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataInicio = DpInicio.SelectedDate;
            DataFim = DpFim.SelectedDate;

            DialogResult = true;
            Close();
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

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
