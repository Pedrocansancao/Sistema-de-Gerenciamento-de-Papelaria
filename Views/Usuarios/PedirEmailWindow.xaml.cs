using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using PapelariaDb;

namespace Papelaria
{
    public partial class PedirEmailWindow : Window
    {
        private bool _concluido;

        public PedirEmailWindow()
        {
            InitializeComponent();
            Loaded += (s, e) => TxtEmail.Focus();
        }

        private void MostrarMensagem(string texto, bool sucesso)
        {
            BordaMensagem.Background = (Brush)new BrushConverter().ConvertFrom(sucesso ? "#F0FDF4" : "#FEF2F2")!;
            BordaMensagem.BorderBrush = (Brush)new BrushConverter().ConvertFrom(sucesso ? "#BBF7D0" : "#FECACA")!;
            TxtMensagem.Foreground = (Brush)new BrushConverter().ConvertFrom(sucesso ? "#15803D" : "#B91C1C")!;
            TxtMensagem.Text = texto;
            BordaMensagem.Visibility = Visibility.Visible;
        }

        private async void BtnEnviar_Click(object sender, RoutedEventArgs e)
        {
            if (_concluido)
            {
                DialogResult = true;
                return;
            }

            BordaMensagem.Visibility = Visibility.Collapsed;
            string email = TxtEmail.Text.Trim();

            if (email.Length == 0 || !System.Net.Mail.MailAddress.TryCreate(email, out _))
            {
                MostrarMensagem("Informe um e-mail válido.", false);
                TxtEmail.Focus();
                return;
            }

            BtnEnviar.IsEnabled = false;
            BtnCancelar.IsEnabled = false;
            TxtEmail.IsEnabled = false;
            BtnEnviar.Content = "Enviando...";

            try
            {
                string resposta = await UsuarioService.RecuperarSenhaAsync(email);
                MostrarMensagem(resposta, true);

                _concluido = true;
                BtnEnviar.Content = "Fechar";
                BtnCancelar.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                MostrarMensagem("Não foi possível enviar o e-mail: " + (ex.InnerException?.Message ?? ex.Message), false);
                BtnEnviar.Content = "Tentar novamente";
                BtnCancelar.IsEnabled = true;
                TxtEmail.IsEnabled = true;
            }
            finally
            {
                BtnEnviar.IsEnabled = true;
            }
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = _concluido;
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && BtnCancelar.IsEnabled)
                DialogResult = _concluido;
        }
    }
}
