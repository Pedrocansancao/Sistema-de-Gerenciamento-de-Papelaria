using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PapelariaDb.Entidades;

namespace PapelariaDb
{
    /// <summary>Resultado de uma tentativa de login: ou veio o usuário, ou veio a mensagem do motivo.</summary>
    public class ResultadoLogin
    {
        public Usuario? Usuario { get; init; }
        public string? Mensagem { get; init; }
        public bool Sucesso => Usuario != null;
    }

    public static class UsuarioService
    {
        /// <summary>Se não houver nenhum usuário, cria o admin inicial (admin / admin) com troca obrigatória.</summary>
        public static void GarantirAdmin()
        {
            using var db = new PapelariaContext();
            if (db.Usuarios.Any()) return;

            db.Usuarios.Add(new Usuario
            {
                Nome = "Administrador",
                Login = "admin",
                SenhaHash = SenhaHelper.Hash("admin"),
                Perfil = Papelaria.PerfilUsuario.Administrador,
                DeveTrocarSenha = true
            });
            db.SaveChanges();
        }

        /// <summary>Quanto tempo a senha temporária enviada por e-mail continua valendo.</summary>
        private const int MinutosValidadeTemporaria = 30;

        /// <summary>Intervalo mínimo entre dois pedidos de recuperação do mesmo usuário (evita encher a caixa de e-mail).</summary>
        private const int IntervaloMinimoMinutos = 2;

        public static ResultadoLogin Autenticar(string login, string senha)
        {
            const string invalido = "Usuário ou senha inválidos.";

            using var db = new PapelariaContext();
            var u = db.Usuarios.FirstOrDefault(x => x.Login == login);
            if (u == null)
                return new ResultadoLogin { Mensagem = invalido };

            // 1) Senha normal.
            if (SenhaHelper.Verificar(senha, u.SenhaHash))
            {
                // Entrou com a senha de sempre: descarta a senha temporária pendente, se houver.
                u.SenhaTemporariaHash = null;
                u.SenhaTemporariaExpiraEm = null;

                // Hash antigo (menos iterações)? Refaz com o padrão atual, agora que a senha está em mãos.
                if (SenhaHelper.PrecisaAtualizar(u.SenhaHash))
                    u.SenhaHash = SenhaHelper.Hash(senha);

                db.SaveChanges();
                return new ResultadoLogin { Usuario = u };
            }

            // 2) Senha temporária da recuperação (só vale dentro do prazo).
            if (!string.IsNullOrEmpty(u.SenhaTemporariaHash)
                && u.SenhaTemporariaExpiraEm > DateTime.UtcNow
                && SenhaHelper.Verificar(senha, u.SenhaTemporariaHash))
            {
                // Só na memória (não salva): obriga a criar uma senha nova agora.
                u.DeveTrocarSenha = true;
                return new ResultadoLogin { Usuario = u };
            }

            return new ResultadoLogin { Mensagem = invalido };
        }

        public static async Task<string> RecuperarSenhaAsync(string email)
        {
            const string resposta =
                "Se o e-mail estiver cadastrado, você receberá o login e uma senha temporária válida por 30 minutos.";

            email = email.Trim();

            using var db = new PapelariaContext();
            var u = await db.Usuarios.FirstOrDefaultAsync(x => x.Email == email);
            if (u == null) return resposta;

            // Já pediu há pouco tempo? Não manda outro e-mail (resposta igual, para não revelar nada).
            if (u.SenhaTemporariaExpiraEm != null)
            {
                var geradaEm = u.SenhaTemporariaExpiraEm.Value.AddMinutes(-MinutosValidadeTemporaria);
                if ((DateTime.UtcNow - geradaEm).TotalMinutes < IntervaloMinimoMinutos)
                    return resposta;
            }

            var temporaria = SenhaHelper.GerarTemporaria(10);

            // Envia primeiro: se o e-mail falhar, nada é gravado.
            await EmailService.EnviarAsync(email, "Recuperação de acesso - Papelaria",
                $"Olá, {u.Nome}!\n\n" +
                $"Login: {u.Login}\n" +
                $"Senha temporária: {temporaria}\n\n" +
                $"Essa senha vale por {MinutosValidadeTemporaria} minutos. Ao entrar com ela, você vai criar uma nova senha.\n" +
                "Sua senha atual continua funcionando normalmente.\n\n" +
                "Se você não pediu isso, ignore este e-mail.");

            // A senha atual NÃO é alterada: a temporária fica guardada à parte, com prazo de validade.
            u.SenhaTemporariaHash = SenhaHelper.Hash(temporaria);
            u.SenhaTemporariaExpiraEm = DateTime.UtcNow.AddMinutes(MinutosValidadeTemporaria);
            await db.SaveChangesAsync();

            return resposta;
        }
    }
}
