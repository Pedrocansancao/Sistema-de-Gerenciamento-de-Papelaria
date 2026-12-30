using System;
using System.Collections.Generic;

namespace PapelariaDb.Entidades
{
    /// <summary>
    /// Representa um cliente (Pessoa Física ou Empresa) no banco de dados.
    /// Versão de persistência — a classe Cliente (UI) em ClienteWindow.xaml.cs continua
    /// existindo, com INotifyPropertyChanged e propriedades de exibição (Iniciais, CorAvatar etc).
    /// </summary>
    public class Cliente
    {
        public int Id { get; set; }

        public string Codigo { get; set; }
        public string Nome { get; set; }
        public bool IsEmpresa { get; set; }

        /// <summary>Na tela é string (formatado); aqui é decimal, que é o tipo certo pra dinheiro.</summary>
        public decimal Credito { get; set; }

        // Comuns
        public string Telefone { get; set; }
        public string Celular { get; set; }
        public string Endereco { get; set; }
        public string Email { get; set; }
        public string Observacoes { get; set; }
        public string InfoExtra1 { get; set; }
        public string InfoExtra2 { get; set; }

        // Pessoa Física
        public DateTime? DataNascimento { get; set; }
        public string Genero { get; set; }
        public string Rg { get; set; }
        public string Cpf { get; set; }
        public bool ProdutorRural { get; set; }
        public string Pai { get; set; }
        public string Mae { get; set; }

        // Empresa
        public string Ie { get; set; }
        public bool IsentoIe { get; set; }
        public string Cnpj { get; set; }
        public bool NaoContribuinteIcms { get; set; }

        // Navegação
        public ICollection<Venda> Vendas { get; set; } = new List<Venda>();
    }
}
