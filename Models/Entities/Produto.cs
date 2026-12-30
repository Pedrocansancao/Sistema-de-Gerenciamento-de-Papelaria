using System;
using System.Collections.Generic;

namespace PapelariaDb.Entidades
{
    /// <summary>
    /// Representa um produto no banco de dados. Esta é a versão "de persistência":
    /// sem INotifyPropertyChanged, sem propriedades calculadas de exibição — isso fica
    /// na classe Produto (UI) que já existe em ProdutosView.xaml.cs.
    /// </summary>
    public class Produto
    {
        public int Id { get; set; }

        public string Codigo { get; set; }
        public string CodigoExtra { get; set; }
        public string Ean { get; set; }
        public string Nome { get; set; }
        public string Categoria { get; set; }
        public DateTime? Data { get; set; }

        public decimal Preco { get; set; }
        public decimal PrecoCusto { get; set; }
        public bool Excluido { get; set; }

        public int Disponivel { get; set; }
        public string LimiteEstoque { get; set; }
        public string Unidade { get; set; }
        public bool PermiteFracionamento { get; set; }
        public string Observacoes { get; set; }
        public string Ncm { get; set; }
        public string Cest { get; set; }
        public string Tributacao { get; set; }

        // Navegação
        public ICollection<ProdutoFornecedor> Fornecedores { get; set; } = new List<ProdutoFornecedor>();
        public ICollection<ItemVenda> ItensVenda { get; set; } = new List<ItemVenda>();
    }
}
