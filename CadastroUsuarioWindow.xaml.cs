using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using PapelariaDb;
using PapelariaDb.Entidades;

namespace Papelaria
{
    public partial class CadastroUsuarioWindow : Window
    {
        private readonly Usuario? _usuarioExistente;

        public Usuario? UsuarioCriado { get; private set; }

        public CadastroUsuarioWindow()
        {
            InitializeComponent();
            CmbPerfil.SelectedIndex = 0;

            Loaded += (s, e) => TxtNome.Focus();
        }

        // Construtor para editar um usuário já existente.
        public CadastroUsuarioWindow(Usuario usuarioExistente) : this()
        {
            _usuarioExistente = usuarioExistente;

            Title = "Editar Usuário";
            TxtTitulo.Text = "Editar Usuário";

            TxtNome.Text = usuarioExistente.Nome;
            TxtLogin.Text = usuarioExistente.Login;
            TxtEmail.Text = usuarioExistente.Email;
            TxtNomeEmpresa.Text = usuarioExistente.NomeEmpresa;
            TxtCnpj.Text = usuarioExistente.Cnpj;
            TxtInscricaoEstadual.Text = usuarioExistente.InscricaoEstadual;
            CmbPerfil.SelectedIndex = usuarioExistente.Perfil == PerfilUsuario.Administrador ? 1 : 0;

            // Por segurança, a senha não é reexibida — só é trocada se o campo for preenchido.
        }

        private void BtnSalvar_Click(object sender, RoutedEventArgs e)
        {
            string nome = TxtNome.Text.Trim();
            string login = TxtLogin.Text.Trim();
            string email = TxtEmail.Text.Trim();

            if (nome.Length == 0) { Aviso("Informe o nome do usuário."); TxtNome.Focus(); return; }
            if (login.Length == 0) { Aviso("Informe o login do usuário."); TxtLogin.Focus(); return; }

            if (email.Length == 0 || !System.Net.Mail.MailAddress.TryCreate(email, out _))
            {
                Aviso("Informe um e-mail válido. Ele é necessário para recuperar a senha.");
                TxtEmail.Focus();
                return;
            }

            if (_usuarioExistente == null && string.IsNullOrWhiteSpace(TxtSenha.Password))
            {
                Aviso("Informe uma senha para o novo usuário.");
                TxtSenha.Focus();
                return;
            }

            var perfil = CmbPerfil.SelectedIndex == 1 ? PerfilUsuario.Administrador : PerfilUsuario.Funcionario;

            try
            {
                using var db = new PapelariaContext();
                int idAtual = _usuarioExistente?.Id ?? 0;

                if (db.Usuarios.Any(u => u.Id != idAtual && u.Login == login))
                {
                    Aviso("Já existe um usuário com esse login.");
                    TxtLogin.Focus();
                    return;
                }

                if (db.Usuarios.Any(u => u.Id != idAtual && u.Email == email))
                {
                    Aviso("Este e-mail já está em uso por outro usuário.");
                    TxtEmail.Focus();
                    return;
                }

                Usuario alvo;
                if (_usuarioExistente != null)
                {
                    alvo = db.Usuarios.Find(_usuarioExistente.Id)!;
                }
                else
                {
                    alvo = new Usuario();
                    db.Usuarios.Add(alvo);
                }

                alvo.Nome = nome;
                alvo.Login = login;
                alvo.Email = email;
                alvo.NomeEmpresa = TxtNomeEmpresa.Text;
                alvo.Cnpj = TxtCnpj.Text;
                alvo.InscricaoEstadual = TxtInscricaoEstadual.Text;
                alvo.Perfil = perfil;

                if (!string.IsNullOrWhiteSpace(TxtSenha.Password))
                    alvo.SenhaHash = SenhaHelper.Hash(TxtSenha.Password);

                db.SaveChanges();

                if (_usuarioExistente != null)
                {
                    _usuarioExistente.Nome = alvo.Nome;
                    _usuarioExistente.Login = alvo.Login;
                    _usuarioExistente.Email = alvo.Email;
                    _usuarioExistente.NomeEmpresa = alvo.NomeEmpresa;
                    _usuarioExistente.Cnpj = alvo.Cnpj;
                    _usuarioExistente.InscricaoEstadual = alvo.InscricaoEstadual;
                    _usuarioExistente.Perfil = alvo.Perfil;
                }
                else
                {
                    UsuarioCriado = alvo;
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar o usuário:\n" + (ex.InnerException?.Message ?? ex.Message),
                    "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void Aviso(string msg) =>
            MessageBox.Show(msg, "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);

        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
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
                BtnCancelar_Click(sender, e);
            else if (e.Key == Key.F2)
                BtnSalvar_Click(sender, e);
        }
    }
}
