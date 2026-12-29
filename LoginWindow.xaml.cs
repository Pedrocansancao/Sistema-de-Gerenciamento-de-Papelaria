using System;
using System.Windows;
using System.Windows.Input;
using PapelariaDb;
using PapelariaDb.Entidades;

namespace Papelaria
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();

            Loaded += (s, e) => TxtUsuario.Focus();
        }

        private void BtnEntrar_Click(object sender, RoutedEventArgs e)
        {
            RealizarLogin();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                RealizarLogin();
            else if (e.Key == Key.Escape)
                Close();
        }

        private void RealizarLogin()
        {
            string login = TxtUsuario.Text.Trim();
            string senha = TxtSenha.Password;

            ResultadoLogin resultado;
            try
            {
                UsuarioService.GarantirAdmin();
                resultado = UsuarioService.Autenticar(login, senha);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao acessar o banco:\n" + (ex.InnerException?.Message ?? ex.Message),
                    "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var usuario = resultado.Usuario;
            if (usuario == null)
            {
                TxtErro.Text = resultado.Mensagem ?? "Usuário ou senha inválidos.";
                TxtErro.Visibility = Visibility.Visible;
                TxtSenha.Password = string.Empty;
                TxtSenha.Focus();
                return;
            }

            if (usuario.DeveTrocarSenha)
            {
                var troca = new TrocarSenhaWindow(usuario.Id) { Owner = this };
                if (troca.ShowDialog() != true) return;
            }

            SessaoUsuario.Atual = usuario;
            TxtErro.Visibility = Visibility.Collapsed;

            var main = new MainWindow();
            main.Show();

            Close();
        }

        private void EsqueceuSenha_Click(object sender, MouseButtonEventArgs e)
        {
            new PedirEmailWindow { Owner = this }.ShowDialog();
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}
