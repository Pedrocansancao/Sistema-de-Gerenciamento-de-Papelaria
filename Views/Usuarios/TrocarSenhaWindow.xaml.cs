using System;
using System.Windows;
using System.Windows.Input;
using PapelariaDb;

namespace Papelaria
{
    public partial class TrocarSenhaWindow : Window
    {
        private readonly int _usuarioId;

        public TrocarSenhaWindow(int usuarioId)
        {
            InitializeComponent();
            _usuarioId = usuarioId;
            Loaded += (s, e) => TxtNova.Focus();
        }

        private void MostrarErro(string msg)
        {
            TxtErro.Text = msg;
            BordaErro.Visibility = Visibility.Visible;
        }

        private void BtnSalvar_Click(object sender, RoutedEventArgs e)
        {
            BordaErro.Visibility = Visibility.Collapsed;

            if (TxtNova.Password.Length < 6)
            {
                MostrarErro("A senha precisa ter pelo menos 6 caracteres.");
                TxtNova.Focus();
                return;
            }

            if (TxtNova.Password != TxtConfirma.Password)
            {
                MostrarErro("As duas senhas não são iguais.");
                TxtConfirma.Password = string.Empty;
                TxtConfirma.Focus();
                return;
            }

            try
            {
                using var db = new PapelariaContext();
                var u = db.Usuarios.Find(_usuarioId);
                if (u == null)
                {
                    MostrarErro("Usuário não encontrado.");
                    return;
                }

                u.SenhaHash = SenhaHelper.Hash(TxtNova.Password);
                u.DeveTrocarSenha = false;
                u.SenhaTemporariaHash = null;
                u.SenhaTemporariaExpiraEm = null;
                db.SaveChanges();
            }
            catch (Exception ex)
            {
                MostrarErro("Não foi possível salvar: " + (ex.InnerException?.Message ?? ex.Message));
                return;
            }

            DialogResult = true;
        }

        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
                DialogResult = false;
        }
    }
}
