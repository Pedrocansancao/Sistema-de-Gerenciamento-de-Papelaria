using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using PapelariaDb;
using PapelariaDb.Entidades;

namespace Papelaria
{
    /// <summary>Extrai a primeira letra do nome (em maiúscula) para exibir no avatar.</summary>
    public class IniciaisConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var nome = value as string;
            return string.IsNullOrWhiteSpace(nome) ? "?" : nome.Trim().Substring(0, 1).ToUpper();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    public partial class UsuariosView : UserControl
    {
        public UsuariosView()
        {
            InitializeComponent();
            CarregarUsuarios();
        }

        private void CarregarUsuarios()
        {
            try
            {
                using var db = new PapelariaContext();
                ListaUsuarios.ItemsSource = db.Usuarios.OrderBy(u => u.Nome).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar os usuários:\n" + (ex.InnerException?.Message ?? ex.Message),
                    "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnNovoUsuario_Click(object sender, RoutedEventArgs e)
        {
            var janela = new CadastroUsuarioWindow
            {
                Owner = Window.GetWindow(this)
            };

            if (janela.ShowDialog() == true)
                CarregarUsuarios();
        }

        private void BtnEditarUsuario_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is Usuario usuario)
            {
                var janela = new CadastroUsuarioWindow(usuario)
                {
                    Owner = Window.GetWindow(this)
                };

                if (janela.ShowDialog() == true)
                    CarregarUsuarios();
            }
        }
    }
}
