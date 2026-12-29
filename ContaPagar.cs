using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;

namespace Papelaria
{
    public enum StatusContaPagar
    {
        Vencida,
        AVencer,
        Paga
    }

    /// <summary>Representa uma conta a pagar exibida na tela "Contas a Pagar".</summary>
    public class ContaPagar
    {
        /// <summary>Chave no banco (tabela de contas a pagar). 0 enquanto a conta ainda não foi salva.</summary>
        public int Id { get; set; }

        public DateTime Vencimento { get; set; }
        public decimal Valor { get; set; }
        public string ReferenteA { get; set; }
        public string Fornecedor { get; set; }
        public string Tipo { get; set; } = "Outro Documento";
        public DateTime? PagoEm { get; set; }
        public string NumDocumento { get; set; }
        public string Observacoes { get; set; }
        public decimal? ValorPago { get; set; }

        public StatusContaPagar Status
        {
            get
            {
                if (PagoEm.HasValue) return StatusContaPagar.Paga;
                return Vencimento.Date < DateTime.Today ? StatusContaPagar.Vencida : StatusContaPagar.AVencer;
            }
        }

        public string StatusTexto => Status switch
        {
            StatusContaPagar.Vencida => "Vencida",
            StatusContaPagar.Paga => "Paga",
            _ => "A vencer"
        };

        public string StatusIcone => Status == StatusContaPagar.Paga ? "✓" : "✕";

        public string AcaoTexto => Status == StatusContaPagar.Paga ? "Editar" : "Baixar";

        public int Dias => (Vencimento.Date - DateTime.Today).Days;

        public string VencimentoExibicao => Vencimento.ToString("dd/MM/yyyy");

        public string MesExibicao => Vencimento.ToString("MM/yyyy");

        public string SemanaExibicao
        {
            get
            {
                var semanas = (int)Math.Round((DateTime.Today - Vencimento.Date).TotalDays / 7.0);
                if (semanas > 0) return $"{semanas} sem. atrás";
                if (semanas < 0) return $"{Math.Abs(semanas)} sem. à frente";
                return "esta semana";
            }
        }

        public string PagoEmExibicao => PagoEm?.ToString("dd/MM/yyyy") ?? "";

        public string ValorExibicao => Valor.ToString("C2", new CultureInfo("pt-BR"));
    }

    /// <summary>
    /// Guarda as contas a pagar em memória (ObservableCollection, pra as telas fazerem binding) e
    /// grava/lê tudo no banco MySQL. O nome "Temporario" ficou do código antigo — a lista em memória
    /// é só uma cópia do que está no banco.
    /// </summary>
    public static class ContasPagarRepositorioTemporario
    {
        public static ObservableCollection<ContaPagar> Contas { get; } = new ObservableCollection<ContaPagar>();

        /// <summary>Chamado uma vez, na inicialização do app (MainWindow), pra popular a lista.</summary>
        public static void CarregarDoBanco()
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            Contas.Clear();

            foreach (var entidade in contexto.Set<PapelariaDb.Entidades.ContaPagar>().OrderBy(c => c.Vencimento))
                Contas.Add(ParaUi(entidade));
        }

        /// <summary>Insere uma conta nova no banco e adiciona na lista em memória.</summary>
        public static void Adicionar(ContaPagar conta)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var entidade = new PapelariaDb.Entidades.ContaPagar();
            CopiarParaEntidade(conta, entidade);

            contexto.Set<PapelariaDb.Entidades.ContaPagar>().Add(entidade);
            contexto.SaveChanges();

            conta.Id = entidade.Id;
            Contas.Add(conta);
        }

        /// <summary>Grava no banco as alterações feitas numa conta já existente (edição ou baixa).</summary>
        public static void Atualizar(ContaPagar conta)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var entidade = contexto.Set<PapelariaDb.Entidades.ContaPagar>().Find(conta.Id);

            if (entidade == null)
                throw new InvalidOperationException($"Conta a pagar com Id {conta.Id} não foi encontrada no banco.");

            CopiarParaEntidade(conta, entidade);
            contexto.SaveChanges();
        }

        /// <summary>Remove a conta do banco e da lista em memória.</summary>
        public static void Excluir(ContaPagar conta)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var entidade = contexto.Set<PapelariaDb.Entidades.ContaPagar>().Find(conta.Id);

            if (entidade != null)
            {
                contexto.Set<PapelariaDb.Entidades.ContaPagar>().Remove(entidade);
                contexto.SaveChanges();
            }

            Contas.Remove(conta);
        }

        private static ContaPagar ParaUi(PapelariaDb.Entidades.ContaPagar entidade) => new ContaPagar
        {
            Id = entidade.Id,
            Vencimento = entidade.Vencimento,
            Valor = entidade.Valor,
            ReferenteA = entidade.ReferenteA,
            Fornecedor = entidade.FornecedorNome,
            Tipo = entidade.Tipo,
            PagoEm = entidade.PagoEm,
            NumDocumento = entidade.NumDocumento,
            Observacoes = entidade.Observacoes,
            ValorPago = entidade.ValorPago
        };

        private static void CopiarParaEntidade(ContaPagar conta, PapelariaDb.Entidades.ContaPagar entidade)
        {
            entidade.Vencimento = conta.Vencimento;
            entidade.Valor = conta.Valor;
            entidade.ReferenteA = conta.ReferenteA;
            entidade.FornecedorNome = conta.Fornecedor;
            entidade.Tipo = conta.Tipo;
            entidade.PagoEm = conta.PagoEm;
            entidade.NumDocumento = conta.NumDocumento;
            entidade.Observacoes = conta.Observacoes;
            entidade.ValorPago = conta.ValorPago;
        }
    }
}
