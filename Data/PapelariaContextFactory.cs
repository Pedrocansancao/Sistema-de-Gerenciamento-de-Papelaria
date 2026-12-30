using Microsoft.EntityFrameworkCore.Design;

namespace PapelariaDb
{
    /// <summary>
    /// Usada pelas ferramentas de migration (Add-Migration / Update-Database).
    /// Usa a mesma conexão do sistema (definida em PapelariaContext.OnConfiguring),
    /// assim a senha fica escrita em um lugar só.
    /// </summary>
    public class PapelariaContextFactory : IDesignTimeDbContextFactory<PapelariaContext>
    {
        public PapelariaContext CreateDbContext(string[] args)
        {
            return new PapelariaContext();
        }
    }
}