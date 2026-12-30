using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;

namespace Papelaria
{
    /// <summary>Representa um boleto (venda a prazo pra empresa) pendente ou já baixado.</summary>
    public class BoletoPendente
    {
        public int Numero { get; set; }
        public Cliente Empresa { get; set; }
        public decimal Valor { get; set; }
        public DateTime DataVenda { get; set; } = DateTime.Now;
        public DateTime? PagoEm { get; set; }

        /// <summary>Id da Venda (no banco) que gerou este boleto — permite desfazer se a
        /// venda for cancelada ou tiver o pagamento editado (desde que ainda não tenha sido baixado).</summary>
        public int? VendaId { get; set; }

        public bool Pago => PagoEm.HasValue;

        public string EmpresaNome => Empresa?.Nome ?? "";
        public string DataVendaExibicao => DataVenda.ToString("dd/MM/yyyy");
        public string ValorExibicao => Valor.ToString("C2", new CultureInfo("pt-BR"));

        public int DiasEmAberto => Pago ? 0 : (DateTime.Today - DataVenda.Date).Days;
    }

    /// <summary>
    /// Guarda os boletos das vendas feitas a empresas em memória durante a execução do programa.
    /// TODO: substituir por uma tabela "boletos" real no MySQL (ligada em vendas e clientes).
    /// </summary>
    public static class BoletosRepositorioTemporario
    {
        public static ObservableCollection<BoletoPendente> Boletos { get; } = new ObservableCollection<BoletoPendente>();

        public static int ProximoNumero() =>
            Boletos.Count == 0 ? 1 : Boletos.Max(b => b.Numero) + 1;
    }
}
