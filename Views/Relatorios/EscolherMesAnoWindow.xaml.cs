using System;
using System.Windows;

namespace Papelaria
{
    /// <summary>Janela simples para escolher um mês + ano, ou só um ano.</summary>
    public partial class EscolherMesAnoWindow : Window
    {
        private static readonly string[] NomesMeses =
        {
            "Janeiro", "Fevereiro", "Março", "Abril", "Maio", "Junho",
            "Julho", "Agosto", "Setembro", "Outubro", "Novembro", "Dezembro"
        };

        public int MesEscolhido { get; private set; }
        public int AnoEscolhido { get; private set; }

        public EscolherMesAnoWindow(bool apenasAno, int mesInicial, int anoInicial)
        {
            InitializeComponent();

            foreach (var mes in NomesMeses)
                CmbMes.Items.Add(mes);

            // Do ano passado até 5 anos à frente (contas a pagar costumam ser futuras).
            var anoAtual = DateTime.Today.Year;
            for (var ano = anoAtual - 5; ano <= anoAtual + 5; ano++)
                CmbAno.Items.Add(ano);

            CmbMes.SelectedIndex = Math.Clamp(mesInicial, 1, 12) - 1;
            CmbAno.SelectedItem = anoInicial >= anoAtual - 5 && anoInicial <= anoAtual + 5 ? anoInicial : anoAtual;

            if (apenasAno)
            {
                Title = "Escolher ano";
                TxtTitulo.Text = "Escolha o ano:";
                PainelMes.Visibility = Visibility.Collapsed;
                ColunaEspaco.Width = new GridLength(0);
            }
            else
            {
                Title = "Escolher mês";
            }
        }

        private void BtnAplicar_Click(object sender, RoutedEventArgs e)
        {
            MesEscolhido = CmbMes.SelectedIndex + 1;
            AnoEscolhido = (int)CmbAno.SelectedItem;
            DialogResult = true;
        }
    }
}
