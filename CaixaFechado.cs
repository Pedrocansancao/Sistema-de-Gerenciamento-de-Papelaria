using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace Papelaria
{
    /// <summary>Representa um registro de caixa já fechado, exibido na aba "Caixas Anteriores".</summary>
    public class CaixaFechado
    {
        public int Numero { get; set; }
        public string IdExtra { get; set; }
        public string Usuario { get; set; }
        public DateTime Abertura { get; set; }
        public DateTime Fechamento { get; set; }
        public string UsuarioFechamento { get; set; }
        public decimal SaldoInicial { get; set; }
        public decimal Total { get; set; }
        public decimal ValorAdicionado { get; set; }
        public decimal ValorRetirado { get; set; }
        public decimal SaldoFinal { get; set; }
        public decimal SaldoFinalInformado { get; set; }
        public decimal QuebraCaixa { get; set; }
        public decimal DescontosConcedidos { get; set; } = 0m;
        public string Reprocessado { get; set; } = "";
        public string IdentificacaoExtra { get; set; } = "";
        public string Observacoes { get; set; } = "";

        public string AberturaExibicao => Abertura.ToString("dd/MM/yyyy HH:mm:ss");
        public string FechamentoExibicao => Fechamento.ToString("dd/MM/yyyy HH:mm:ss");
    }

    /// <summary>Guarda os caixas já fechados, lendo de verdade do MySQL.</summary>
    public static class CaixasAnterioresRepositorioTemporario
    {
        public static ObservableCollection<CaixaFechado> Caixas { get; } = new ObservableCollection<CaixaFechado>();

        /// <summary>Chamado uma vez, na inicialização do app, pra popular a lista.</summary>
        public static void CarregarDoBanco()
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            Caixas.Clear();

            var caixasFechados = contexto.Caixas
                .Where(c => c.Fechamento != null)
                .OrderByDescending(c => c.Fechamento)
                .ToList();

            foreach (var entidade in caixasFechados)
                Caixas.Add(ParaUi(entidade));
        }

        /// <summary>Adiciona um caixa recém-fechado no topo da lista, sem precisar recarregar tudo do banco.</summary>
        public static void Adicionar(PapelariaDb.Entidades.Caixa entidade)
        {
            Caixas.Insert(0, ParaUi(entidade));
        }

        /// <summary>Tira um caixa da lista de "Caixas Anteriores" (usado quando ele é reaberto,
        /// já que deixa de ser um caixa fechado).</summary>
        public static void Remover(int numero)
        {
            var item = Caixas.FirstOrDefault(c => c.Numero == numero);

            if (item != null)
                Caixas.Remove(item);
        }

        // TODO: trocar "Usuario"/"UsuarioFechamento" pelo nome de verdade assim que o Login
        // autenticar contra um usuário real (e eu souber o nome exato da propriedade em Usuario.cs).
        private static CaixaFechado ParaUi(PapelariaDb.Entidades.Caixa entidade) => new CaixaFechado
        {
            Numero = entidade.Numero,
            IdExtra = entidade.IdExtra ?? "",
            Abertura = entidade.Abertura,
            Fechamento = entidade.Fechamento ?? entidade.Abertura,
            SaldoInicial = entidade.SaldoInicial,
            Total = entidade.Total,
            ValorAdicionado = entidade.ValorAdicionado,
            ValorRetirado = entidade.ValorRetirado,
            SaldoFinal = entidade.SaldoFinal ?? 0m,
            SaldoFinalInformado = entidade.SaldoFinalInformado ?? 0m,
            QuebraCaixa = entidade.QuebraCaixa ?? 0m,
            DescontosConcedidos = entidade.DescontosConcedidos,
            Reprocessado = entidade.Reprocessado ? "Sim" : "Não"
        };
    }
}
