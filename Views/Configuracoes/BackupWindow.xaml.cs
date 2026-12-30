using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Threading.Tasks;
using PapelariaDb;

namespace Papelaria
{
    public partial class BackupWindow : Window
    {
        public BackupWindow()
        {
            InitializeComponent();
            Loaded += (s, e) => CarregarTela();
        }

        private void CarregarTela()
        {
            var config = BackupService.CarregarConfig();

            TxtPasta.Text = config.Pasta ?? string.Empty;
            ChkAutomatico.IsChecked = config.AutomaticoAoFechar;

            AtualizarUltimo(config);
            MontarSugestoes();

            if (!string.IsNullOrWhiteSpace(config.UltimoErro))
                MostrarMensagem("O último backup falhou: " + config.UltimoErro, false);
        }

        private void AtualizarUltimo(BackupConfig config)
        {
            TxtUltimo.Text = config.UltimoBackup == null
                ? "Nenhum backup foi feito ainda."
                : "Último backup: " + config.UltimoBackup.Value.ToString("dd/MM/yyyy 'às' HH:mm");
        }

        private void MontarSugestoes()
        {
            BotoesSugestao.Children.Clear();
            var encontradas = BackupService.DetectarPastasNuvem();

            if (encontradas.Count == 0)
            {
                TxtSugestoes.Text = "Nenhuma nuvem foi encontrada neste computador. Instale o \"Google Drive para computador\" " +
                                    "(ou use o OneDrive) e entre na conta, depois volte aqui e escolha a pasta dela.";
                return;
            }

            TxtSugestoes.Text = "Nuvens encontradas neste computador (clique para usar):";

            foreach (var (nome, caminho) in encontradas)
            {
                var botao = new Button
                {
                    Height = 34,
                    Margin = new Thickness(0, 0, 8, 6),
                    Style = (Style)FindResource("BotaoSecundarioStyle"),
                    Content = new TextBlock { Text = "Usar " + nome, Margin = new Thickness(14, 0, 14, 0), FontSize = 13 },
                    ToolTip = caminho
                };
                var destino = caminho;
                botao.Click += (s, e) => TxtPasta.Text = destino;
                BotoesSugestao.Children.Add(botao);
            }
        }

        private void MostrarMensagem(string texto, bool sucesso)
        {
            var conversor = new BrushConverter();
            BordaMensagem.Background = (Brush)conversor.ConvertFrom(sucesso ? "#F0FDF4" : "#FEF2F2")!;
            BordaMensagem.BorderBrush = (Brush)conversor.ConvertFrom(sucesso ? "#BBF7D0" : "#FECACA")!;
            TxtMensagem.Foreground = (Brush)conversor.ConvertFrom(sucesso ? "#15803D" : "#B91C1C")!;
            TxtMensagem.Text = texto;
            BordaMensagem.Visibility = Visibility.Visible;
        }

        private void Ocupado(bool ocupado)
        {
            BtnBackup.IsEnabled = !ocupado;
            BtnSalvar.IsEnabled = !ocupado;
            TxtPasta.IsEnabled = !ocupado;
            ChkAutomatico.IsEnabled = !ocupado;
            BtnBackup.Content = ocupado ? "Fazendo backup..." : "Fazer backup agora";
            Mouse.OverrideCursor = ocupado ? Cursors.Wait : null;
        }

        /// <summary>Confere a pasta (cria e testa se dá pra gravar) e salva a configuração.</summary>
        private bool SalvarConfiguracao()
        {
            var pasta = TxtPasta.Text.Trim();

            if (pasta.Length == 0)
            {
                MostrarMensagem("Escolha a pasta onde os backups serão guardados.", false);
                TxtPasta.Focus();
                return false;
            }

            try
            {
                Directory.CreateDirectory(pasta);
                var teste = Path.Combine(pasta, ".teste_" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(teste, "ok");
                File.Delete(teste);
            }
            catch (Exception ex)
            {
                MostrarMensagem("Não consegui gravar nessa pasta: " + ex.Message, false);
                return false;
            }

            var config = BackupService.CarregarConfig();
            config.Pasta = pasta;
            config.AutomaticoAoFechar = ChkAutomatico.IsChecked == true;
            BackupService.SalvarConfig(config);
            return true;
        }

        private void BtnProcurar_Click(object sender, RoutedEventArgs e)
        {
            // Truque do seletor de arquivos para escolher uma pasta (funciona em qualquer versão do .NET).
            var dialogo = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Escolha a pasta dos backups",
                ValidateNames = false,
                CheckFileExists = false,
                CheckPathExists = true,
                FileName = "Selecionar esta pasta"
            };

            if (Directory.Exists(TxtPasta.Text.Trim()))
                dialogo.InitialDirectory = TxtPasta.Text.Trim();

            if (dialogo.ShowDialog(this) == true)
            {
                var pasta = Path.GetDirectoryName(dialogo.FileName);
                if (!string.IsNullOrEmpty(pasta))
                    TxtPasta.Text = pasta;
            }
        }

        private void BtnSalvar_Click(object sender, RoutedEventArgs e)
        {
            BordaMensagem.Visibility = Visibility.Collapsed;

            if (SalvarConfiguracao())
                MostrarMensagem("Configuração salva.", true);
        }

        private async void BtnBackup_Click(object sender, RoutedEventArgs e)
        {
            BordaMensagem.Visibility = Visibility.Collapsed;

            if (!SalvarConfiguracao())
                return;

            Ocupado(true);
            try
            {
                var resultado = await Task.Run(BackupService.ExecutarBackup);
                MostrarMensagem(resultado.Mensagem, resultado.Sucesso);
                AtualizarUltimo(BackupService.CarregarConfig());
            }
            finally
            {
                Ocupado(false);
            }
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && BtnBackup.IsEnabled)
                Close();
        }
    }
}
