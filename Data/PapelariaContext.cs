using Microsoft.EntityFrameworkCore;
using PapelariaDb.Entidades;

namespace PapelariaDb
{
    public class PapelariaContext : DbContext
    {
        public DbSet<Produto> Produtos { get; set; }
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<Fornecedor> Fornecedores { get; set; }
        public DbSet<ProdutoFornecedor> ProdutosFornecedores { get; set; }
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<ContaPagar> ContasPagar { get; set; }
        public DbSet<Venda> Vendas { get; set; }
        public DbSet<ItemVenda> ItensVenda { get; set; }
        public DbSet<Caixa> Caixas { get; set; }
        public DbSet<CaixaTransacao> CaixaTransacoes { get; set; }
        public DbSet<Boleto> Boletos { get; set; }
        public DbSet<ControleValidade> ControlesValidade { get; set; }

        // Construtor sem parâmetros: usado quando você não configura as opções na hora
        // (aí OnConfiguring abaixo entra em ação com a string de conexão fixa).
        public PapelariaContext() { }

        // Construtor com opções: usado pelas ferramentas de migration e, futuramente,
        // se você quiser injetar a string de conexão de outro lugar (ex: appsettings).
        public PapelariaContext(DbContextOptions<PapelariaContext> options) : base(options) { }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
{
    if (optionsBuilder.IsConfigured)
        return;

    var connectionString = System.Environment.GetEnvironmentVariable(
        "PAPELARIA_CONNECTION_STRING");

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new System.InvalidOperationException(
            "Configure a variável de ambiente PAPELARIA_CONNECTION_STRING.");
    }

    var versaoServidor = new MySqlServerVersion(
        new System.Version(8, 0, 40));

    optionsBuilder.UseMySql(connectionString, versaoServidor);
}
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // ---------- Produto ----------
            modelBuilder.Entity<Produto>()
                .HasIndex(p => p.Codigo)
                .IsUnique();

            // Campos que a tela de Cadastro de Produto ainda não coleta (sem input pra eles),
            // então precisam poder ficar em branco no banco.
            modelBuilder.Entity<Produto>().Property(p => p.Categoria).IsRequired(false);
            modelBuilder.Entity<Produto>().Property(p => p.Observacoes).IsRequired(false);
            modelBuilder.Entity<Produto>().Property(p => p.CodigoExtra).IsRequired(false);
            modelBuilder.Entity<Produto>().Property(p => p.Ean).IsRequired(false);
            modelBuilder.Entity<Produto>().Property(p => p.LimiteEstoque).IsRequired(false);

            // ---------- Cliente ----------
            modelBuilder.Entity<Cliente>()
                .HasIndex(c => c.Codigo)
                .IsUnique();

            // ---------- Usuario ----------
            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.Login)
                .IsUnique();

            // ---------- ProdutoFornecedor (chave composta) ----------
            modelBuilder.Entity<ProdutoFornecedor>()
                .HasKey(pf => new { pf.ProdutoId, pf.FornecedorId });

            modelBuilder.Entity<ProdutoFornecedor>()
                .HasOne(pf => pf.Produto)
                .WithMany(p => p.Fornecedores)
                .HasForeignKey(pf => pf.ProdutoId);

            modelBuilder.Entity<ProdutoFornecedor>()
                .HasOne(pf => pf.Fornecedor)
                .WithMany(f => f.Produtos)
                .HasForeignKey(pf => pf.FornecedorId);

            // ---------- ContaPagar → Fornecedor ----------
            // Se o fornecedor for excluído, não apaga a conta a pagar em cascata
            // (só quebraria o vínculo) — isso evita apagar histórico financeiro sem querer.
            modelBuilder.Entity<ContaPagar>()
                .HasOne(c => c.Fornecedor)
                .WithMany(f => f.ContasPagar)
                .HasForeignKey(c => c.FornecedorId)
                .OnDelete(DeleteBehavior.SetNull);

            // ---------- ItemVenda ----------
            modelBuilder.Entity<ItemVenda>()
                .HasOne(i => i.Venda)
                .WithMany(v => v.Itens)
                .HasForeignKey(i => i.VendaId)
                .OnDelete(DeleteBehavior.Cascade); // apagar a venda apaga os itens dela

            modelBuilder.Entity<ItemVenda>()
                .HasOne(i => i.Produto)
                .WithMany(p => p.ItensVenda)
                .HasForeignKey(i => i.ProdutoId)
                .OnDelete(DeleteBehavior.Restrict); // não deixa apagar produto com venda vinculada

            // ---------- Venda ----------
            modelBuilder.Entity<Venda>()
                .HasOne(v => v.Cliente)
                .WithMany(c => c.Vendas)
                .HasForeignKey(v => v.ClienteId)
                .OnDelete(DeleteBehavior.SetNull); // apagar cliente não apaga o histórico de vendas dele

            modelBuilder.Entity<Venda>()
                .HasOne(v => v.Usuario)
                .WithMany()
                .HasForeignKey(v => v.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Venda>()
                .HasOne(v => v.Caixa)
                .WithMany(c => c.Vendas)
                .HasForeignKey(v => v.CaixaId)
                .OnDelete(DeleteBehavior.SetNull);

            // ---------- Caixa ----------
            modelBuilder.Entity<Caixa>()
                .HasOne(c => c.UsuarioAbertura)
                .WithMany()
                .HasForeignKey(c => c.UsuarioAberturaId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Caixa>()
                .HasOne(c => c.UsuarioFechamento)
                .WithMany()
                .HasForeignKey(c => c.UsuarioFechamentoId)
                .OnDelete(DeleteBehavior.Restrict);

            // ---------- CaixaTransacao ----------
            modelBuilder.Entity<CaixaTransacao>()
                .HasOne(t => t.Caixa)
                .WithMany(c => c.Transacoes)
                .HasForeignKey(t => t.CaixaId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CaixaTransacao>()
                .HasOne(t => t.Cliente)
                .WithMany()
                .HasForeignKey(t => t.ClienteId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<CaixaTransacao>()
                .HasOne(t => t.Venda)
                .WithMany()
                .HasForeignKey(t => t.VendaId)
                .OnDelete(DeleteBehavior.SetNull);

            // ---------- Boleto ----------
            modelBuilder.Entity<Boleto>()
                .HasOne(b => b.Cliente)
                .WithMany()
                .HasForeignKey(b => b.ClienteId)
                .OnDelete(DeleteBehavior.Restrict); // não deixa apagar empresa com boleto (pago ou não) no histórico

            modelBuilder.Entity<Boleto>()
                .HasOne(b => b.Venda)
                .WithMany()
                .HasForeignKey(b => b.VendaId)
                .OnDelete(DeleteBehavior.SetNull);

            // ---------- Regra global: nenhum campo de texto é obrigatório por padrão ----------
            // Isso evita depender do "Nullable Reference Types" do projeto (que pode não estar
            // habilitado) pra decidir se uma coluna é NOT NULL ou não. Só ficam obrigatórios os
            // campos que a gente marcar explicitamente com .IsRequired() nas configurações acima
            // (nenhum, por enquanto — todo texto pode ficar em branco).
            foreach (var entidade in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var propriedade in entidade.GetProperties())
                {
                    if (propriedade.ClrType == typeof(string))
                        propriedade.IsNullable = true;
                }
            }
        }
    }
}
