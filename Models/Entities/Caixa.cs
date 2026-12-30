using System;
using System.Collections.Generic;

namespace PapelariaDb.Entidades
{
    /// <summary>
    /// Representa um período de caixa — aberto ou já fechado.
    /// IMPORTANTE: isso unifica dois conceitos que hoje estão separados no front-end
    /// (CaixaRepositorioTemporario, o caixa "de hoje", e CaixasAnterioresRepositorioTemporario,
    /// o histórico). No banco faz mais sentido ser UMA tabela: o "caixa atual" é simplesmente
    /// a linha mais recente onde Fechamento ainda é null. Quando ele é fechado, você preenche
    /// Fechamento/SaldoFinal/etc nessa mesma linha — não move pra outra tabela.
    /// </summary>
    public class Caixa
    {
        public int Id { get; set; }

        /// <summary>Número sequencial exibido pro usuário (ex: 3337 na tela de Caixas Anteriores).</summary>
        public int Numero { get; set; }

        public string? IdExtra { get; set; }

        public int? UsuarioAberturaId { get; set; }
        public Usuario? UsuarioAbertura { get; set; }

        public DateTime Abertura { get; set; }

        /// <summary>Null enquanto o caixa está aberto.</summary>
        public DateTime? Fechamento { get; set; }

        public int? UsuarioFechamentoId { get; set; }
        public Usuario? UsuarioFechamento { get; set; }

        public decimal SaldoInicial { get; set; }

        /// <summary>Total de vendas do período (equivale ao "Vendas realizadas" do relatório).</summary>
        public decimal Total { get; set; }

        public decimal ValorAdicionado { get; set; }
        public decimal ValorRetirado { get; set; }
        public decimal DescontosConcedidos { get; set; }

        /// <summary>Só fazem sentido depois que o caixa é fechado.</summary>
        public decimal? SaldoFinal { get; set; }
        public decimal? SaldoFinalInformado { get; set; }
        public decimal? QuebraCaixa { get; set; }

        public bool Reprocessado { get; set; }

        // Navegação
        public ICollection<CaixaTransacao> Transacoes { get; set; } = new List<CaixaTransacao>();
        public ICollection<Venda> Vendas { get; set; } = new List<Venda>();
    }

    /// <summary>
    /// Representa uma linha do extrato do caixa (venda, sangria ou suprimento) — equivale à
    /// classe TransacaoCaixa (UI) que hoje está dentro de CaixaView.xaml.cs.
    /// </summary>
    public class CaixaTransacao
    {
        public int Id { get; set; }

        public int CaixaId { get; set; }
        public Caixa Caixa { get; set; }

        /// <summary>Número sequencial exibido na coluna "No.Tran".</summary>
        public int NumeroTransacao { get; set; }

        public DateTime DataHora { get; set; }

        /// <summary>"Venda", "Sangria de Caixa" ou "Suprimento de Caixa".</summary>
        public string Tipo { get; set; }

        public string? Descricao { get; set; }

        public int? ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        /// <summary>Preenchido quando Tipo == "Venda", ligando a transação à venda de verdade.</summary>
        public int? VendaId { get; set; }
        public Venda? Venda { get; set; }

        public decimal ValorProdutos { get; set; }
        public decimal Desconto { get; set; }
        public decimal TaxaEntrega { get; set; }
        public decimal TotalFinal { get; set; }
        public decimal ValorPago { get; set; }
        public string MeioPagamento { get; set; }
    }
}
