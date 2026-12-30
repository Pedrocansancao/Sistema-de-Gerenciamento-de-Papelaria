using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Papelaria
{
    /// <summary>Uma venda concluída, já com o custo dos produtos vendidos.</summary>
    public class RelVenda
    {
        public int Id { get; set; }
        public DateTime DataHora { get; set; }
        public decimal Total { get; set; }
        public decimal Custo { get; set; }
        public decimal Lucro => Total - Custo;
    }

    /// <summary>Uma linha do relatório "por Produto".</summary>
    public class RelProdutoLinha
    {
        private static readonly CultureInfo PtBr = new CultureInfo("pt-BR");

        public string Nome { get; set; }
        public string Codigo { get; set; }
        public int Quantidade { get; set; }
        public decimal Faturamento { get; set; }
        public decimal CustoTotal { get; set; }

        public bool SemCusto => CustoTotal <= 0 && Quantidade > 0;
        public decimal Lucro => Faturamento - CustoTotal;
        public decimal Margem => (!SemCusto && Faturamento > 0) ? Lucro / Faturamento * 100m : 0m;

        public string QuantidadeTxt => Quantidade.ToString("N0", PtBr);
        public string FaturamentoTxt => Faturamento.ToString("C2", PtBr);
        public string CustoTxt => SemCusto ? "sem custo" : CustoTotal.ToString("C2", PtBr);
        public string LucroTxt => SemCusto ? "—" : Lucro.ToString("C2", PtBr);
        public string MargemTxt => SemCusto ? "—" : Margem.ToString("N1", PtBr) + "%";
    }

    /// <summary>Consultas ao banco usadas pelas telas de Relatórios. Só entram vendas com status
    /// "Concluida" (canceladas e devolvidas ficam de fora).</summary>
    public static class RelDados
    {
        private static IQueryable<PapelariaDb.Entidades.Venda> VendasNoPeriodo(
            PapelariaDb.PapelariaContext contexto, DateTime? inicio, DateTime? fim)
        {
            var consulta = contexto.Vendas.Where(v => v.Status == "Concluida");

            if (inicio.HasValue)
            {
                var ini = inicio.Value.Date;
                consulta = consulta.Where(v => v.DataHora >= ini);
            }

            if (fim.HasValue)
            {
                var limite = fim.Value.Date.AddDays(1);
                consulta = consulta.Where(v => v.DataHora < limite);
            }

            return consulta;
        }

        public static List<RelVenda> Vendas(DateTime? inicio, DateTime? fim)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var dados = VendasNoPeriodo(contexto, inicio, fim)
                .Select(v => new
                {
                    v.Id,
                    v.DataHora,
                    v.TotalFinal,
                    Itens = v.Itens.Select(i => new { i.Quantidade, Custo = i.Produto.PrecoCusto }).ToList()
                })
                .ToList();

            return dados.Select(v => new RelVenda
            {
                Id = v.Id,
                DataHora = v.DataHora,
                Total = v.TotalFinal,
                Custo = v.Itens.Sum(i => i.Quantidade * i.Custo)
            }).ToList();
        }

        public static List<RelProdutoLinha> PorProduto(DateTime? inicio, DateTime? fim)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var itens = VendasNoPeriodo(contexto, inicio, fim)
                .SelectMany(v => v.Itens)
                .Select(i => new
                {
                    i.ProdutoId,
                    Nome = i.Produto.Nome,
                    Codigo = i.Produto.Codigo,
                    i.Quantidade,
                    i.ValorUnitario,
                    i.Desconto,
                    Custo = i.Produto.PrecoCusto
                })
                .ToList();

            return itens
                .GroupBy(i => i.ProdutoId)
                .Select(g => new RelProdutoLinha
                {
                    Nome = g.First().Nome,
                    Codigo = g.First().Codigo,
                    Quantidade = g.Sum(i => i.Quantidade),
                    Faturamento = g.Sum(i => (i.ValorUnitario * i.Quantidade) - i.Desconto),
                    CustoTotal = g.Sum(i => i.Custo * i.Quantidade)
                })
                .OrderByDescending(l => l.Faturamento)
                .ToList();
        }
    }
}
