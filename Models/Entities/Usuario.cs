using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace PapelariaDb.Entidades
{
    /// <summary>Usuário do sistema, salvo no MySQL. A senha fica sempre em hash.</summary>
    public class Usuario
    {
        public int Id { get; set; }

        public string Nome { get; set; }
        public string Login { get; set; }

        /// <summary>Hash PBKDF2 da senha (veja SenhaHelper). Nunca a senha em texto puro.</summary>
        public string SenhaHash { get; set; }

        public string? Email { get; set; }
        public Papelaria.PerfilUsuario Perfil { get; set; } = Papelaria.PerfilUsuario.Funcionario;

        /// <summary>Quando true, o usuário é obrigado a criar uma nova senha no próximo login.</summary>
        public bool DeveTrocarSenha { get; set; }

        /// <summary>Hash da senha temporária enviada por e-mail (recuperação). Vale até SenhaTemporariaExpiraEm.</summary>
        public string? SenhaTemporariaHash { get; set; }

        /// <summary>Quando a senha temporária deixa de valer (horário UTC).</summary>
        public DateTime? SenhaTemporariaExpiraEm { get; set; }

        // Dados da empresa (usados nos documentos/notas emitidos pelo sistema)
        public string? NomeEmpresa { get; set; }
        public string? Cnpj { get; set; }
        public string? InscricaoEstadual { get; set; }

        [NotMapped]
        public string PerfilExibicao =>
            Perfil == Papelaria.PerfilUsuario.Administrador ? "Administrador" : "Funcionário";
    }
}
