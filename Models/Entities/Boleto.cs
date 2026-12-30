using System;

namespace PapelariaDb.Entidades
{
    /// <summary>
    /// Representa uma venda feita a prazo pra uma empresa (equivalente à classe BoletoPendente
    /// que já existe no front-end, em BoletoPendente.cs). Fica pendente até ser baixado na
    /// tela "Fechar Boleto", momento em que o valor entra de fato no caixa atual.
    /// </summary>
    public class Boleto
    {
        public int Id { get; set; }

        /// <summary>Número sequencial exibido pro usuário.</summary>
        public int Numero { get; set; }

        public int ClienteId { get; set; }
        public Cliente Cliente { get; set; }

        public decimal Valor { get; set; }
        public DateTime DataVenda { get; set; }

        /// <summary>Null enquanto o boleto está em aberto.</summary>
        public DateTime? PagoEm { get; set; }

        /// <summary>Venda que originou esse boleto (a venda concluída com MeioPagamento = "Boleto").</summary>
        public int? VendaId { get; set; }
        public Venda? Venda { get; set; }
    }
}
