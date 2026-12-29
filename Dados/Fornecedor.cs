using System.Collections.Generic;

namespace PapelariaDb.Entidades
{
    /// <summary>
    /// Representa um fornecedor no banco de dados.
    /// Corresponde à classe FornecedorCadastro (UI) em CadastroFornecedorWindow.xaml.cs.
    /// </summary>
    public class Fornecedor
    {
        public int Id { get; set; }

        public string Nome { get; set; }
        public string Telefone { get; set; }
        public string Cnpj { get; set; }
        public bool NaoContribuinteIcms { get; set; }
        public string Ie { get; set; }
        public bool IsentoIe { get; set; }
        public bool RegimeEspecialIcms { get; set; }
        public string Endereco { get; set; }
        public string Email { get; set; }
        public string Observacoes { get; set; }

        // Navegação
        public ICollection<ProdutoFornecedor> Produtos { get; set; } = new List<ProdutoFornecedor>();
        public ICollection<ContaPagar> ContasPagar { get; set; } = new List<ContaPagar>();
    }
}
