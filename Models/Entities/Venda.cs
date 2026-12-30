using System;
using System.Collections.Generic;

namespace PapelariaDb.Entidades
{
    /// <summary>
    /// Representa uma venda concluída. Não existia antes — hoje o NovaVendaWindow só guarda
    /// os itens (ItemVenda) em memória durante a tela estar aberta, e ao clicar em "Concluir"
    /// nada é salvo (é só um aviso). Essa é a tabela "cabeçalho" da venda.
    /// </summary>
    public class Venda
    {
        public int Id { get; set; }

        /// <summary>Número sequencial exibido pro usuário (diferente do Id interno).</summary>
        public int Numero { get; set; }

        public DateTime DataHora { get; set; }

        public int? ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        public int? UsuarioId { get; set; }
        public Usuario? Usuario { get; set; }

        /// <summary>Caixa em que essa venda foi lançada.</summary>
        public int? CaixaId { get; set; }
        public Caixa? Caixa { get; set; }

        public decimal ValorProdutos { get; set; }
        public decimal Desconto { get; set; }
        public decimal TaxaEntrega { get; set; }
        public decimal TotalFinal { get; set; }
        public decimal ValorPago { get; set; }
        public string? MeioPagamento { get; set; }

        /// <summary>"Concluida", "Cancelada" ou "Devolvida" (trocas/devoluções mudam esse status).</summary>
        public string Status { get; set; } = "Concluida";

        // Navegação
        public ICollection<ItemVenda> Itens { get; set; } = new List<ItemVenda>();
    }

    /// <summary>Um item (linha de produto) dentro de uma Venda.</summary>
    public class ItemVenda
    {
        public int Id { get; set; }

        public int VendaId { get; set; }
        public Venda Venda { get; set; }

        public int ProdutoId { get; set; }
        public Produto Produto { get; set; }

        public int Quantidade { get; set; }
        public decimal ValorUnitario { get; set; }
        public decimal Desconto { get; set; }
    }
}
