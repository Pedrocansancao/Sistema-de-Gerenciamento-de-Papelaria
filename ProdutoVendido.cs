using System.Collections.Generic;
using System.Globalization;

namespace Papelaria
{
    /// <summary>Uma linha do relatório "Vendas / por Produto".</summary>
    public class ProdutoVendido
    {
        public string Produto { get; set; }
        public string Categoria { get; set; }
        public int QtdVendida { get; set; }
        public decimal PrecoMedio { get; set; }
        public decimal Faturamento { get; set; }
        public decimal Custo { get; set; }
        public decimal LucroBruto { get; set; }

        public decimal MargemPercentual => Faturamento == 0 ? 0 : (LucroBruto / Faturamento) * 100;

        public string PrecoMedioExibicao => PrecoMedio.ToString("C2", new CultureInfo("pt-BR"));
        public string FaturamentoExibicao => Faturamento.ToString("C2", new CultureInfo("pt-BR"));
        public string CustoExibicao => Custo.ToString("C2", new CultureInfo("pt-BR"));
        public string LucroBrutoExibicao => LucroBruto.ToString("C2", new CultureInfo("pt-BR"));
        public string MargemExibicao => MargemPercentual.ToString("N1", new CultureInfo("pt-BR")) + "%";
    }

    /// <summary>
    /// Guarda os dados do relatório "Vendas / por Produto" em memória.
    /// TODO: substituir por uma consulta real no MySQL, agrupando os itens de venda
    /// por produto dentro do período selecionado no filtro de datas.
    /// </summary>
    public static class RelatorioPorProdutoRepositorioTemporario
    {
        public static List<ProdutoVendido> Linhas { get; } = new List<ProdutoVendido>();
    }
}
