namespace PapelariaDb.Entidades
{
    /// <summary>
    /// Liga um Produto a um Fornecedor (relação muitos-para-muitos), guardando o "Código Ref."
    /// que já existe na aba "Fornecedores" da tela de Cadastro de Produto — é o código que
    /// aquele fornecedor específico usa pra esse produto (pode ser diferente do código interno).
    /// </summary>
    public class ProdutoFornecedor
    {
        public int ProdutoId { get; set; }
        public Produto Produto { get; set; }

        public int FornecedorId { get; set; }
        public Fornecedor Fornecedor { get; set; }

        public string? CodigoRef { get; set; }
    }
}
