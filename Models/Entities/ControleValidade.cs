namespace PapelariaDb.Entidades
{
    /// <summary>
    /// Representa um lote de produto com validade controlada, no banco de dados.
    /// Corresponde à classe ControleValidade (UI) em EstoqueView.xaml.cs.
    /// </summary>
    public class ControleValidade
    {
        public int Id { get; set; }

        public string ProdutoNome { get; set; }
        public string Codigo { get; set; }
        public System.DateTime Validade { get; set; }
        public string Fornecedor { get; set; }
        public bool Baixado { get; set; }
    }
}
