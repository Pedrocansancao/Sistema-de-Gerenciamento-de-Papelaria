using PapelariaDb.Entidades;

namespace Papelaria
{
    /// <summary>Guarda o usuário que fez login (preenchido pela LoginWindow).</summary>
    public static class SessaoUsuario
    {
        public static Usuario? Atual { get; set; }
    }
}
