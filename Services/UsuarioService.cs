using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PapelariaDb.Entidades;

namespace PapelariaDb
{
    /// <summary>
    /// Resultado de uma tentativa de login.
    /// </summary>
    public class ResultadoLogin
    {
        public Usuario? Usuario { get; init; }
        public string? Mensagem { get; init; }
        public bool Sucesso => Usuario != null;
    }

    public static class UsuarioService
    {
        /// <summary>
        /// Cria o administrador inicial com senha configurada
        /// por variável de ambiente e troca obrigatória.
        /// </summary>
        public static void GarantirAdmin()
        {
            using var db = new PapelariaContext();

            if (db.Usuarios.Any())
                return;

            var senhaInicial = Environment.GetEnvironmentVariable(
                "PAPELARIA_ADMIN_INITIAL_PASSWORD");

            if (string.IsNullOrWhiteSpace(senhaInicial) ||
                senhaInicial.Length < 12)
            {
                throw new InvalidOperationException(
                    "Configure PAPELARIA_ADMIN_INITIAL_PASSWORD " +
                    "com pelo menos 12 caracteres.");
            }

            db.Usuarios.Add(new Usuario
            {
                Nome = "Administrador",
                Login = "admin",
                SenhaHash = SenhaHelper.Hash(senhaInicial),
                Perfil = Papelaria.PerfilUsuario.Administrador,
                DeveTrocarSenha = true
            });

            db.SaveChanges();
        }

        /// <summary>
        /// Tempo de validade da senha temporária enviada por e-mail.
        /// </summary>
        private const int MinutosValidadeTemporaria = 30;

        /// <summary>
        /// Intervalo mínimo entre pedidos de recuperação de senha.
        /// </summary>
        private const int IntervaloMinimoMinutos = 2;

        public static ResultadoLogin Autenticar(string login, string senha)
        {
            const string invalido = "Usuário ou senha inválidos.";

            using var db = new PapelariaContext();

            var u = db.Usuarios.FirstOrDefault(x => x.Login == login);

            if (u == null)
                return new ResultadoLogin { Mensagem = invalido };

            // 1) Autenticação com a senha normal.
            if (SenhaHelper.Verificar(senha, u.SenhaHash))
            {
                // Descarta a senha temporária pendente, caso exista.
                u.SenhaTemporariaHash = null;
                u.SenhaTemporariaExpiraEm = null;

                // Atualiza hashes antigos para o padrão atual.
                if (SenhaHelper.PrecisaAtualizar(u.SenhaHash))
                    u.SenhaHash = SenhaHelper.Hash(senha);

                db.SaveChanges();

                return new ResultadoLogin { Usuario = u };
            }

            // 2) Autenticação com senha temporária.
            if (!string.IsNullOrEmpty(u.SenhaTemporariaHash)
                && u.SenhaTemporariaExpiraEm > DateTime.UtcNow
                && SenhaHelper.Verificar(senha, u.SenhaTemporariaHash))
            {
                // Obriga o usuário a criar uma nova senha.
                u.DeveTrocarSenha = true;

                return new ResultadoLogin { Usuario = u };
            }

            return new ResultadoLogin { Mensagem = invalido };
        }

        public static async Task<string> RecuperarSenhaAsync(string email)
        {
            const string resposta =
                "Se o e-mail estiver cadastrado, você receberá o login " +
                "e uma senha temporária válida por 30 minutos.";

            email = email.Trim();

            using var db = new PapelariaContext();

            var u = await db.Usuarios.FirstOrDefaultAsync(
                x => x.Email == email);

            if (u == null)
                return resposta;

            // Evita solicitações consecutivas de recuperação.
            if (u.SenhaTemporariaExpiraEm != null)
            {
                var geradaEm = u.SenhaTemporariaExpiraEm.Value
                    .AddMinutes(-MinutosValidadeTemporaria);

                if ((DateTime.UtcNow - geradaEm).TotalMinutes
                    < IntervaloMinimoMinutos)
                {
                    return resposta;
                }
            }

            // Gera uma senha temporária.
            var temporaria = SenhaHelper.GerarTemporaria(10);

            // Envia o e-mail antes de gravar a senha temporária.
            await EmailService.EnviarAsync(
                email,
                "Recuperação de acesso - Papelaria",
                $"Olá, {u.Nome}!\n\n" +
                $"Login: {u.Login}\n" +
                $"Senha temporária: {temporaria}\n\n" +
                $"Essa senha vale por {MinutosValidadeTemporaria} minutos. " +
                "Ao entrar com ela, você vai criar uma nova senha.\n" +
                "Sua senha atual continua funcionando normalmente.\n\n" +
                "Se você não pediu isso, ignore este e-mail.");

            // Armazena somente o hash da senha temporária.
            u.SenhaTemporariaHash = SenhaHelper.Hash(temporaria);

            u.SenhaTemporariaExpiraEm = DateTime.UtcNow
                .AddMinutes(MinutosValidadeTemporaria);

            await db.SaveChangesAsync();

            return resposta;
        }
    }
}