using System.Collections.Generic;
using System.Globalization;

namespace Papelaria
{
    /// <summary>Métricas exibidas nos 4 cartões do relatório "Resumo".</summary>
    public enum MetricaResumo
    {
        Faturamento,
        QuantVendas,
        TicketMedio,
        LucroBruto
    }

    /// <summary>Uma linha do relatório "Resumo", agrupada por hora.</summary>
    public class HoraResumo
    {
        public string Hora { get; set; }
        public int Vendas { get; set; }
        public decimal TicketMedio { get; set; }
        public decimal LucroBruto { get; set; }
        public decimal Faturamento { get; set; }

        public string TicketMedioExibicao => TicketMedio.ToString("C2", new CultureInfo("pt-BR"));
        public string LucroBrutoExibicao => LucroBruto.ToString("C2", new CultureInfo("pt-BR"));
        public string FaturamentoExibicao => Faturamento.ToString("C2", new CultureInfo("pt-BR"));

        public decimal ValorDaMetrica(MetricaResumo metrica) => metrica switch
        {
            MetricaResumo.Faturamento => Faturamento,
            MetricaResumo.QuantVendas => Vendas,
            MetricaResumo.TicketMedio => TicketMedio,
            MetricaResumo.LucroBruto => LucroBruto,
            _ => 0
        };
    }

    /// <summary>
    /// Guarda os dados do relatório "Resumo" em memória.
    /// TODO: substituir por uma consulta real no MySQL (agrupando as vendas por hora
    /// dentro do período selecionado no filtro de datas).
    /// </summary>
    public static class RelatorioResumoRepositorioTemporario
    {
        public static List<HoraResumo> Linhas { get; } = new List<HoraResumo>();
    }
}
