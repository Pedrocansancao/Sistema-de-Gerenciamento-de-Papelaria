using System;

namespace PapelariaDb.Entidades
{
    /// <summary>
    /// Representa uma conta a pagar no banco de dados.
    /// Diferença em relação à classe ContaPagar (UI) em ContaPagar.cs: aqui o fornecedor é uma
    /// chave estrangeira de verdade (FornecedorId), em vez de uma string solta com o nome —
    /// isso evita erro de digitação e permite trocar o nome do fornecedor num lugar só.
    /// O Status (Vencida/A vencer/Paga) continua sendo calculado, não fica salvo no banco.
    /// </summary>
    public class ContaPagar
    {
        public int Id { get; set; }

        public DateTime Vencimento { get; set; }
        public decimal Valor { get; set; }
        public string ReferenteA { get; set; }

        public int? FornecedorId { get; set; }
        public Fornecedor Fornecedor { get; set; }

        /// <summary>Nome do fornecedor como foi digitado na tela (o campo aceita texto livre,
        /// inclusive fornecedor que não está cadastrado). É o que a tela de Contas a Pagar exibe.</summary>
        public string? FornecedorNome { get; set; }

        public string Tipo { get; set; } = "Outro Documento";
        public DateTime? PagoEm { get; set; }
        public string NumDocumento { get; set; }
        public string Observacoes { get; set; }
        public decimal? ValorPago { get; set; }
    }
}
