using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace Papelaria
{
    /// <summary>Uma linha (por venda) da tabela "Histórico" — visualização "Resumida".</summary>
    public class VendaResumo
    {
        public int Id { get; set; }
        public int Numero { get; set; }
        public DateTime DataHora { get; set; }
        public string MeioPagamento { get; set; }
        public string Cliente { get; set; }
        public string ItensResumo { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Desconto { get; set; }
        public decimal ValorPago { get; set; }
        public decimal TotalFinal { get; set; }
        public string Status { get; set; }

        public string DataExibicao => DataHora.ToString("dd/MM/yyyy");
        public string HoraExibicao => DataHora.ToString("HH:mm:ss");
        public string SubtotalExibicao => Subtotal.ToString("C2", new CultureInfo("pt-BR"));
        public string DescontoExibicao => Desconto.ToString("C2", new CultureInfo("pt-BR"));
        public string ValorPagoExibicao => ValorPago.ToString("C2", new CultureInfo("pt-BR"));
        public string TotalExibicao => TotalFinal.ToString("C2", new CultureInfo("pt-BR"));

        public string IconePagamento => MeioPagamento switch
        {
            "Dinheiro" => "💵",
            "Cartão de Crédito" => "💳",
            "Cartão de Débito" => "💳",
            "Pix" => "📱",
            "Boleto" => "🧾",
            _ => "💰"
        };

        public bool Cancelada => Status == "Cancelada";
        public bool Devolvida => Status == "Devolvida";
    }

    /// <summary>Uma linha (por produto vendido) da tabela "Histórico" — visualização "Por Produto".</summary>
    public class VendaItemLinha
    {
        private static readonly CultureInfo PtBr = new CultureInfo("pt-BR");

        public int VendaId { get; set; }
        public int NumeroVenda { get; set; }
        public DateTime DataHora { get; set; }
        public string Produto { get; set; }
        public string Codigo { get; set; }
        public int Quantidade { get; set; }
        public decimal ValorUnitario { get; set; }
        public decimal Desconto { get; set; }
        public string Cliente { get; set; }
        public string MeioPagamento { get; set; }
        public string Status { get; set; }

        public decimal Subtotal => (ValorUnitario * Quantidade) - Desconto;

        public string NumeroExibicao => "#" + NumeroVenda;
        public string DataExibicao => DataHora.ToString("dd/MM/yyyy");
        public string HoraExibicao => DataHora.ToString("HH:mm:ss");
        public string ValorUnitarioExibicao => ValorUnitario.ToString("C2", PtBr);
        public string DescontoExibicao => Desconto.ToString("C2", PtBr);
        public string SubtotalExibicao => Subtotal.ToString("C2", PtBr);

        public bool Devolvida => Status == "Devolvida";
    }

    /// <summary>Um item dentro do detalhe de uma venda.</summary>
    public class ItemVendaDetalhe
    {
        public int ProdutoId { get; set; }
        public string Codigo { get; set; }
        public string Nome { get; set; }
        public int Quantidade { get; set; }
        public decimal ValorUnitario { get; set; }
        public decimal SubTotal => ValorUnitario * Quantidade;

        public string LinhaExibicao => $"{Quantidade}x {Nome}";
        public string SubTotalExibicao => SubTotal.ToString("C2", new CultureInfo("pt-BR"));
    }

    /// <summary>Todos os dados de uma venda, exibidos no painel de detalhes.</summary>
    public class VendaDetalhe
    {
        public int Id { get; set; }
        public int Numero { get; set; }
        public int? ClienteId { get; set; }
        public DateTime DataHora { get; set; }
        public string Cliente { get; set; }
        public string Vendedor { get; set; }
        public string MeioPagamento { get; set; }
        public decimal ValorProdutos { get; set; }
        public decimal Desconto { get; set; }
        public decimal TotalFinal { get; set; }
        public decimal ValorPago { get; set; }
        public string Status { get; set; }

        public List<ItemVendaDetalhe> Itens { get; set; } = new List<ItemVendaDetalhe>();

        public string DataExibicao => DataHora.ToString("dd/MM/yyyy 'às' HH:mm");
        public string TotalExibicao => TotalFinal.ToString("C2", new CultureInfo("pt-BR"));
        public string PagamentoExibicao => $"{MeioPagamento}: {ValorPago.ToString("C2", new CultureInfo("pt-BR"))}";

        public string IconePagamento => MeioPagamento switch
        {
            "Dinheiro" => "💵",
            "Cartão de Crédito" => "💳",
            "Cartão de Débito" => "💳",
            "Pix" => "📱",
            "Boleto" => "🧾",
            _ => "💰"
        };

        public bool Cancelada => Status == "Cancelada";
        public bool Devolvida => Status == "Devolvida";
    }

    /// <summary>
    /// Grava as vendas de verdade no banco (tabelas "vendas" e "itens_venda"), baixa/devolve o
    /// estoque, monta o Histórico (resumido e detalhado), e permite cancelar ou editar o
    /// pagamento de uma venda já concluída.
    /// </summary>
    public static class VendasRepositorioTemporario
    {
        /// <summary>
        /// Salva a venda (cabeçalho + itens) no banco e desconta a quantidade vendida do
        /// estoque de cada produto. Retorna o Id e o Número da venda criada.
        /// </summary>
        public static (int Id, int Numero) Salvar(
            List<ItemVenda> itens,
            Cliente clienteSelecionado,
            decimal valorProdutos,
            decimal desconto,
            decimal totalFinal,
            decimal valorPago,
            string meioPagamento)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var caixaAbertoId = CaixaRepositorioTemporario.IdCaixaAberto();

            if (caixaAbertoId == null)
                throw new InvalidOperationException("Não há um caixa aberto. Abra o caixa (na tela Caixa) antes de registrar uma venda.");

            var entidade = new PapelariaDb.Entidades.Venda
            {
                Numero = ProximoNumero(contexto),
                DataHora = DateTime.Now,
                ClienteId = (clienteSelecionado != null && clienteSelecionado.Id > 0) ? clienteSelecionado.Id : (int?)null,
                UsuarioId = null, // TODO: preencher quando o Login autenticar de verdade contra um usuário do banco.
                CaixaId = caixaAbertoId.Value,
                ValorProdutos = valorProdutos,
                Desconto = desconto,
                TaxaEntrega = 0,
                TotalFinal = totalFinal,
                ValorPago = valorPago,
                MeioPagamento = meioPagamento,
                Status = "Concluida"
            };

            foreach (var item in itens)
            {
                var produtoEntidade = contexto.Produtos.Find(item.ProdutoId);

                if (produtoEntidade == null)
                    throw new InvalidOperationException(
                        $"O produto \"{item.Nome}\" não foi encontrado no banco (pode ter sido excluído " +
                        "depois de lançado na venda). Remova o item e tente novamente.");

                entidade.Itens.Add(new PapelariaDb.Entidades.ItemVenda
                {
                    ProdutoId = produtoEntidade.Id,
                    Quantidade = item.Quantidade,
                    ValorUnitario = item.ValorUnitario,
                    Desconto = 0m // O desconto hoje é lançado só no total da venda, não por item.
                });

                produtoEntidade.Disponivel -= item.Quantidade;
            }

            contexto.Vendas.Add(entidade);
            contexto.SaveChanges();

            return (entidade.Id, entidade.Numero);
        }

        private static int ProximoNumero(PapelariaDb.PapelariaContext contexto)
        {
            var ultimoNumero = contexto.Vendas
                .OrderByDescending(v => v.Numero)
                .Select(v => v.Numero)
                .FirstOrDefault();

            return ultimoNumero + 1;
        }

        /// <summary>Monta a lista "por venda" exibida no Histórico (visualização Resumida).
        /// Com apenasCaixaAtual=true, mostra só as vendas ligadas ao caixa que está aberto
        /// agora — as demais telas que chamam sem esse parâmetro continuam vendo tudo.</summary>
        public static List<VendaResumo> ListarResumo(bool apenasCaixaAtual = false)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var consulta = contexto.Vendas
                .Include(v => v.Cliente)
                .Include(v => v.Itens)
                    .ThenInclude(i => i.Produto)
                .AsQueryable();

            if (apenasCaixaAtual)
            {
                var caixaAbertoId = contexto.Caixas
                    .Where(c => c.Fechamento == null)
                    .Select(c => (int?)c.Id)
                    .FirstOrDefault();

                if (caixaAbertoId == null)
                {
                    // Não há caixa aberto agora (acabou de ser fechado, por exemplo) — a tela
                    // fica em branco até a próxima venda abrir um caixa novo, em vez de mostrar
                    // por engano vendas antigas que nunca tiveram um CaixaId de verdade.
                    return new List<VendaResumo>();
                }

                var idCaixaAberto = caixaAbertoId.Value;

                // Uma venda pertence ao caixa aberto se o próprio registro dela aponta pra ele
                // (CaixaId) OU se ela gerou uma transação nesse caixa — a mesma que aparece na
                // tela de Caixa. O segundo caso cobre vendas antigas, de antes da venda guardar
                // o CaixaId, que só estão ligadas ao caixa por essa transação.
                consulta = consulta.Where(v =>
                    v.CaixaId == idCaixaAberto ||
                    contexto.CaixaTransacoes.Any(t => t.VendaId == v.Id && t.CaixaId == idCaixaAberto));
            }

            var vendas = consulta
                .OrderByDescending(v => v.DataHora)
                .ToList();

            return vendas.Select(venda => new VendaResumo
            {
                Id = venda.Id,
                Numero = venda.Numero,
                DataHora = venda.DataHora,
                MeioPagamento = venda.MeioPagamento,
                Cliente = venda.Cliente?.Nome ?? "",
                ItensResumo = MontarResumoItens(venda),
                Subtotal = venda.ValorProdutos,
                Desconto = venda.Desconto,
                ValorPago = venda.ValorPago,
                TotalFinal = venda.TotalFinal,
                Status = venda.Status
            }).ToList();
        }

        /// <summary>Monta a lista "por produto" do Histórico: uma linha para cada item vendido
        /// (uma venda com 3 produtos vira 3 linhas). Vendas canceladas ficam de fora.</summary>
        public static List<VendaItemLinha> ListarPorProduto(bool apenasCaixaAtual = false)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var consulta = contexto.Vendas
                .Include(v => v.Cliente)
                .Include(v => v.Itens)
                    .ThenInclude(i => i.Produto)
                .Where(v => v.Status != "Cancelada")
                .AsQueryable();

            if (apenasCaixaAtual)
            {
                var caixaAbertoId = contexto.Caixas
                    .Where(c => c.Fechamento == null)
                    .Select(c => (int?)c.Id)
                    .FirstOrDefault();

                if (caixaAbertoId == null)
                    return new List<VendaItemLinha>();

                var idCaixaAberto = caixaAbertoId.Value;

                // Mesma regra do "Resumida": venda ligada ao caixa aberto pelo CaixaId ou por uma transação dele.
                consulta = consulta.Where(v =>
                    v.CaixaId == idCaixaAberto ||
                    contexto.CaixaTransacoes.Any(t => t.VendaId == v.Id && t.CaixaId == idCaixaAberto));
            }

            var vendas = consulta
                .OrderByDescending(v => v.DataHora)
                .ToList();

            return vendas
                .SelectMany(venda => venda.Itens.Select(item => new VendaItemLinha
                {
                    VendaId = venda.Id,
                    NumeroVenda = venda.Numero,
                    DataHora = venda.DataHora,
                    Produto = item.Produto?.Nome ?? "",
                    Codigo = item.Produto?.Codigo ?? "",
                    Quantidade = item.Quantidade,
                    ValorUnitario = item.ValorUnitario,
                    Desconto = item.Desconto,
                    Cliente = venda.Cliente?.Nome ?? "",
                    MeioPagamento = venda.MeioPagamento,
                    Status = venda.Status
                }))
                .ToList();
        }

        private static string MontarResumoItens(PapelariaDb.Entidades.Venda venda)
        {
            if (venda.Itens.Count == 0)
                return "";

            if (venda.Itens.Count == 1)
            {
                var item = venda.Itens.First();
                return $"{item.Quantidade} {item.Produto?.Nome ?? ""}";
            }

            // Venda com vários produtos diferentes — resumida pra caber na coluna.
            return $"{venda.Itens.Count} produtos diferentes";
        }

        /// <summary>Monta os dados completos de uma venda pro painel de detalhes.</summary>
        public static VendaDetalhe ObterDetalhe(int vendaId)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var venda = contexto.Vendas
                .Include(v => v.Cliente)
                .Include(v => v.Itens)
                    .ThenInclude(i => i.Produto)
                .FirstOrDefault(v => v.Id == vendaId);

            if (venda == null)
                throw new InvalidOperationException($"Venda com Id {vendaId} não foi encontrada no banco.");

            return new VendaDetalhe
            {
                Id = venda.Id,
                Numero = venda.Numero,
                ClienteId = venda.ClienteId,
                DataHora = venda.DataHora,
                Cliente = venda.Cliente?.Nome ?? "",
                Vendedor = "Administrador", // TODO: usar o usuário logado de verdade quando o Login autenticar contra o banco.
                MeioPagamento = venda.MeioPagamento,
                ValorProdutos = venda.ValorProdutos,
                Desconto = venda.Desconto,
                TotalFinal = venda.TotalFinal,
                ValorPago = venda.ValorPago,
                Status = venda.Status,
                Itens = venda.Itens.Select(i => new ItemVendaDetalhe
                {
                    ProdutoId = i.ProdutoId,
                    Codigo = i.Produto?.Codigo ?? "",
                    Nome = i.Produto?.Nome ?? "",
                    Quantidade = i.Quantidade,
                    ValorUnitario = i.ValorUnitario
                }).ToList()
            };
        }

        /// <summary>
        /// Marca a venda como "Devolvida" (usado quando uma troca/devolução é confirmada).
        /// TODO: por enquanto só marca o status — ainda falta devolver a quantidade pro
        /// estoque e registrar os itens/valores exatos da devolução (pra isso, provavelmente
        /// vai precisar de uma tabela própria de trocas/devoluções, ligada à venda original).
        /// </summary>
        public static void MarcarComoDevolvida(int vendaId)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var venda = contexto.Vendas.Find(vendaId);

            if (venda == null)
                throw new InvalidOperationException($"Venda com Id {vendaId} não foi encontrada no banco.");

            venda.Status = "Devolvida";
            contexto.SaveChanges();
        }

        /// <summary>
        /// Fração do valor dos produtos que o cliente realmente pagou (1 = sem desconto).
        /// Se a venda teve desconto, a devolução devolve só o que foi pago, proporcional ao item.
        /// </summary>
        public static decimal FatorDesconto(decimal valorProdutos, decimal desconto)
        {
            if (valorProdutos <= 0m)
                return 1m;

            var fator = (valorProdutos - desconto) / valorProdutos;

            if (fator < 0m) return 0m;
            if (fator > 1m) return 1m;
            return fator;
        }

        /// <summary>
        /// Registra uma troca/devolução de verdade:
        ///  1) devolve as unidades ao estoque (banco e telas);
        ///  2) lança uma SAÍDA no caixa (transação "Devolução", valor negativo) no valor pago
        ///     pelas unidades devolvidas (com o desconto proporcional, se a venda teve);
        ///  3) marca a venda como "Devolvida".
        /// Só dá pra registrar uma devolução por venda. Devolve o valor que saiu do caixa.
        /// Lança InvalidOperationException (com mensagem pronta pra mostrar) se algo impedir.
        /// </summary>
        public static decimal RegistrarDevolucao(
            int vendaId, IEnumerable<(int ProdutoId, int Quantidade)> itens, string motivo)
        {
            var pedidos = (itens ?? Enumerable.Empty<(int ProdutoId, int Quantidade)>())
                .Where(i => i.Quantidade > 0)
                .ToList();

            if (pedidos.Count == 0)
                throw new InvalidOperationException("Informe ao menos uma quantidade a devolver.");

            using var contexto = new PapelariaDb.PapelariaContext();

            var venda = contexto.Vendas
                .Include(v => v.Itens)
                .FirstOrDefault(v => v.Id == vendaId);

            if (venda == null)
                throw new InvalidOperationException($"Venda com Id {vendaId} não foi encontrada no banco.");

            if (venda.Status == "Cancelada")
                throw new InvalidOperationException("Essa venda foi cancelada, então não há o que devolver.");

            if (venda.Status == "Devolvida")
                throw new InvalidOperationException("Essa venda já teve uma devolução registrada.");

            if (venda.MeioPagamento == "Boleto")
                throw new InvalidOperationException(
                    "Essa venda foi paga no boleto, então não há dinheiro no caixa para devolver.\n\n" +
                    "Para desfazê-la, abra a venda no Histórico e use \"Cancelar venda\".");

            if (CaixaRepositorioTemporario.IdCaixaAberto() == null)
                throw new InvalidOperationException(
                    "Não há um caixa aberto. Abra o caixa (na tela Caixa) antes de registrar uma devolução.");

            // ---- Confere as quantidades e calcula o valor (sem desconto) das unidades devolvidas ----
            decimal valorBruto = 0m;
            var devolverAoEstoque = new Dictionary<int, int>();

            foreach (var grupo in pedidos.GroupBy(p => p.ProdutoId))
            {
                var quantidadePedida = grupo.Sum(g => g.Quantidade);
                var linhas = venda.Itens.Where(i => i.ProdutoId == grupo.Key).ToList();

                if (linhas.Count == 0 || quantidadePedida > linhas.Sum(l => l.Quantidade))
                    throw new InvalidOperationException(
                        "A quantidade a devolver é maior do que a quantidade que foi vendida.");

                var restante = quantidadePedida;

                foreach (var linha in linhas)
                {
                    if (restante == 0)
                        break;

                    var usar = Math.Min(restante, linha.Quantidade);
                    valorBruto += usar * linha.ValorUnitario;
                    restante -= usar;
                }

                devolverAoEstoque[grupo.Key] = quantidadePedida;
            }

            var valorDevolvido = Math.Round(
                valorBruto * FatorDesconto(venda.ValorProdutos, venda.Desconto),
                2, MidpointRounding.AwayFromZero);

            // ---- Estoque e status (gravados juntos, numa transação só) ----
            // Anota quais produtos (e quantos) voltaram: vai na descrição da saída do caixa, e é
            // com isso que a aba "Movimentação de Estoque" do caixa sabe o que entrou de volta.
            var detalhesDevolvidos = new List<string>();

            foreach (var par in devolverAoEstoque)
            {
                var produtoEntidade = contexto.Produtos.Find(par.Key);

                if (produtoEntidade == null)
                    continue;

                produtoEntidade.Disponivel += par.Value;

                var nomeLimpo = (produtoEntidade.Nome ?? string.Empty).Replace(" | ", " / ").Replace("; ", ", ");
                detalhesDevolvidos.Add($"{par.Value}x {nomeLimpo}");
            }

            venda.Status = "Devolvida";

            // ---- Saída no caixa ----
            var clienteNome = venda.ClienteId.HasValue
                ? ClientesRepositorioTemporario.Clientes.FirstOrDefault(c => c.Id == venda.ClienteId.Value)?.Nome
                : null;

            // Formato: "Devolução da venda #16 | 1x TESTE; 2x CANETA | motivo: não gostou"
            // (a aba Movimentação de Estoque do caixa lê esse formato; o motivo é sempre a última parte).
            var descricao = $"Devolução da venda #{venda.Numero} | {string.Join("; ", detalhesDevolvidos)}";

            if (!string.IsNullOrWhiteSpace(motivo))
            {
                motivo = motivo.Trim();
                if (motivo.Length > 100)
                    motivo = motivo.Substring(0, 100);

                descricao += $" | motivo: {motivo}";
            }

            var transacao = new TransacaoCaixa
            {
                NumeroTransacao = CaixaRepositorioTemporario.ProximoNumeroTransacao(),
                Tipo = "Devolução",
                Descricao = descricao,
                ClienteId = venda.ClienteId,
                Cliente = clienteNome,
                ValorProdutos = -valorBruto,
                Desconto = 0m,
                TotalFinal = -valorDevolvido,
                ValorPago = -valorDevolvido,
                MeioPagamento = venda.MeioPagamento,
                VendaId = venda.Id
            };

            CaixaRepositorioTemporario.Adicionar(transacao);

            try
            {
                contexto.SaveChanges();
            }
            catch
            {
                // Não conseguiu gravar estoque/status: desfaz a saída no caixa pra não ficar pela metade.
                CaixaRepositorioTemporario.Remover(transacao);
                throw;
            }

            // ---- Atualiza as listas em memória (Estoque e Produtos refletem na hora) ----
            foreach (var par in devolverAoEstoque)
            {
                var produtoUi = ProdutosRepositorioTemporario.Produtos.FirstOrDefault(p => p.Id == par.Key);
                if (produtoUi != null)
                    produtoUi.Disponivel += par.Value;
            }

            return valorDevolvido;
        }

        /// <summary>
        /// Cancela a venda: marca como Cancelada, devolve a quantidade vendida pro estoque, e
        /// desfaz o efeito financeiro (remove a transação do caixa, ou o boleto pendente).
        /// Bloqueia se o boleto dessa venda já tiver sido baixado.
        /// </summary>
        public static void CancelarVenda(int vendaId)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var venda = contexto.Vendas
                .Include(v => v.Itens)
                .FirstOrDefault(v => v.Id == vendaId);

            if (venda == null)
                throw new InvalidOperationException($"Venda com Id {vendaId} não foi encontrada no banco.");

            if (venda.Status == "Cancelada")
                throw new InvalidOperationException("Essa venda já está cancelada.");

            if (venda.Status == "Devolvida")
                throw new InvalidOperationException(
                    "Essa venda já teve uma devolução registrada (o estoque e o caixa já foram acertados), " +
                    "então não pode ser cancelada.");

            if (venda.MeioPagamento == "Boleto")
            {
                var boleto = BoletosRepositorioTemporario.Boletos.FirstOrDefault(b => b.VendaId == venda.Id);
                if (boleto != null && boleto.Pago)
                    throw new InvalidOperationException(
                        "Esse boleto já foi baixado no caixa — não é possível cancelar esta venda.");
            }

            foreach (var item in venda.Itens)
            {
                var produtoEntidade = contexto.Produtos.Find(item.ProdutoId);
                if (produtoEntidade == null)
                    continue;

                produtoEntidade.Disponivel += item.Quantidade;

                var produtoUi = ProdutosRepositorioTemporario.Produtos.FirstOrDefault(p => p.Id == produtoEntidade.Id);
                if (produtoUi != null)
                    produtoUi.Disponivel += item.Quantidade;
            }

            venda.Status = "Cancelada";
            contexto.SaveChanges();

            ReverterEfeitoFinanceiro(venda.Id);
        }

        /// <summary>
        /// Edita uma venda já concluída: troca os itens, o cliente, o desconto e o pagamento.
        /// O estoque é acertado pela diferença (devolve o que saiu da venda antiga e baixa o da nova),
        /// e o efeito financeiro (caixa ou boleto pendente) é refeito com os valores novos.
        /// Bloqueia se a venda foi cancelada/devolvida ou se o boleto dela já foi baixado.
        /// </summary>
        public static void AtualizarVenda(
            int vendaId,
            List<ItemVenda> itens,
            Cliente clienteSelecionado,
            decimal valorProdutos,
            decimal desconto,
            decimal totalFinal,
            decimal valorPago,
            string meioPagamento)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var venda = contexto.Vendas
                .Include(v => v.Itens)
                .FirstOrDefault(v => v.Id == vendaId);

            if (venda == null)
                throw new InvalidOperationException($"Venda com Id {vendaId} não foi encontrada no banco.");

            if (venda.Status == "Cancelada")
                throw new InvalidOperationException("Não é possível editar uma venda cancelada.");

            if (venda.Status == "Devolvida")
                throw new InvalidOperationException("Não é possível editar uma venda que já foi devolvida.");

            if (venda.MeioPagamento == "Boleto")
            {
                var boletoAntigo = BoletosRepositorioTemporario.Boletos.FirstOrDefault(b => b.VendaId == venda.Id);
                if (boletoAntigo != null && boletoAntigo.Pago)
                    throw new InvalidOperationException(
                        "O boleto dessa venda já foi baixado no caixa — não é possível editar a venda.");
            }

            if (itens == null || itens.Count == 0)
                throw new InvalidOperationException("A venda precisa ter pelo menos um item.");

            // produtoId -> quanto soma no estoque (positivo = devolve, negativo = baixa)
            var ajustesEstoque = new Dictionary<int, int>();

            void Ajustar(int produtoId, int quantidade)
            {
                ajustesEstoque.TryGetValue(produtoId, out var atual);
                ajustesEstoque[produtoId] = atual + quantidade;
            }

            // Itens antigos: devolvem o estoque e saem da venda.
            foreach (var itemAntigo in venda.Itens.ToList())
                Ajustar(itemAntigo.ProdutoId, itemAntigo.Quantidade);

            contexto.RemoveRange(venda.Itens.ToList());

            // Itens novos: entram na venda e baixam o estoque.
            foreach (var item in itens)
            {
                var produtoEntidade = contexto.Produtos.Find(item.ProdutoId);

                if (produtoEntidade == null)
                    throw new InvalidOperationException(
                        $"O produto \"{item.Nome}\" não foi encontrado no banco. Remova o item e tente novamente.");

                venda.Itens.Add(new PapelariaDb.Entidades.ItemVenda
                {
                    ProdutoId = produtoEntidade.Id,
                    Quantidade = item.Quantidade,
                    ValorUnitario = item.ValorUnitario,
                    Desconto = 0m // O desconto é lançado só no total da venda, não por item.
                });

                Ajustar(item.ProdutoId, -item.Quantidade);
            }

            foreach (var ajuste in ajustesEstoque)
            {
                var produtoEntidade = contexto.Produtos.Find(ajuste.Key);
                if (produtoEntidade != null)
                    produtoEntidade.Disponivel += ajuste.Value;
            }

            venda.ClienteId = (clienteSelecionado != null && clienteSelecionado.Id > 0) ? clienteSelecionado.Id : (int?)null;
            venda.ValorProdutos = valorProdutos;
            venda.Desconto = desconto;
            venda.TotalFinal = totalFinal;
            venda.ValorPago = valorPago;
            venda.MeioPagamento = meioPagamento;

            // Tudo (itens, estoque e totais) é gravado de uma vez: ou salva tudo, ou nada.
            contexto.SaveChanges();

            // Atualiza a lista de produtos em memória, pra Estoque e Produtos refletirem na hora.
            foreach (var ajuste in ajustesEstoque)
            {
                var produtoUi = ProdutosRepositorioTemporario.Produtos.FirstOrDefault(p => p.Id == ajuste.Key);
                if (produtoUi != null)
                    produtoUi.Disponivel += ajuste.Value;
            }

            // Refaz o efeito financeiro com os valores novos.
            ReverterEfeitoFinanceiro(venda.Id);

            RegistrarEfeitoFinanceiro(venda.Id, venda.Numero, clienteSelecionado, valorProdutos, desconto,
                totalFinal, valorPago, meioPagamento);
        }

        /// <summary>
        /// Troca o meio de pagamento (e o valor pago) de uma venda já concluída, desfazendo o
        /// efeito financeiro antigo e lançando o novo. Bloqueia se o boleto antigo já tiver sido baixado.
        /// </summary>
        public static void EditarPagamento(int vendaId, string novoMeioPagamento, decimal novoValorPago)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var venda = contexto.Vendas.Find(vendaId);

            if (venda == null)
                throw new InvalidOperationException($"Venda com Id {vendaId} não foi encontrada no banco.");

            if (venda.Status == "Cancelada")
                throw new InvalidOperationException("Não é possível editar o pagamento de uma venda cancelada.");

            if (venda.Status == "Devolvida")
                throw new InvalidOperationException("Não é possível editar o pagamento de uma venda que já foi devolvida.");

            if (venda.MeioPagamento == "Boleto")
            {
                var boletoAntigo = BoletosRepositorioTemporario.Boletos.FirstOrDefault(b => b.VendaId == venda.Id);
                if (boletoAntigo != null && boletoAntigo.Pago)
                    throw new InvalidOperationException(
                        "Esse boleto já foi baixado no caixa — não é possível editar o pagamento desta venda.");
            }

            ReverterEfeitoFinanceiro(venda.Id);

            venda.MeioPagamento = novoMeioPagamento;
            venda.ValorPago = novoValorPago;
            contexto.SaveChanges();

            var clienteUi = venda.ClienteId.HasValue
                ? ClientesRepositorioTemporario.Clientes.FirstOrDefault(c => c.Id == venda.ClienteId.Value)
                : null;

            RegistrarEfeitoFinanceiro(venda.Id, venda.Numero, clienteUi, venda.ValorProdutos, venda.Desconto,
                venda.TotalFinal, novoValorPago, novoMeioPagamento);
        }

        /// <summary>
        /// Lança o efeito financeiro de uma venda: se for Boleto, vira uma dívida pendente da
        /// empresa; senão, lança a transação no caixa atual. Usado tanto ao concluir a venda
        /// quanto ao editar o pagamento dela depois — pra não duplicar essa lógica nos dois lugares.
        /// </summary>
        public static void RegistrarEfeitoFinanceiro(
            int vendaId, int numeroVenda, Cliente cliente, decimal valorProdutos,
            decimal desconto, decimal totalFinal, decimal valorPago, string meioPagamento)
        {
            if (meioPagamento == "Boleto")
            {
                BoletosRepositorioTemporario.Boletos.Add(new BoletoPendente
                {
                    Numero = BoletosRepositorioTemporario.ProximoNumero(),
                    Empresa = cliente,
                    Valor = valorPago,
                    VendaId = vendaId
                });
            }
            else
            {
                CaixaRepositorioTemporario.Adicionar(new TransacaoCaixa
                {
                    NumeroTransacao = CaixaRepositorioTemporario.ProximoNumeroTransacao(),
                    Tipo = "Venda",
                    Descricao = $"Venda #{numeroVenda}",
                    ClienteId = cliente?.Id,
                    Cliente = cliente?.Nome,
                    ValorProdutos = valorProdutos,
                    Desconto = desconto,
                    TotalFinal = totalFinal,
                    ValorPago = valorPago,
                    MeioPagamento = meioPagamento,
                    VendaId = vendaId
                });
            }
        }

        /// <summary>Desfaz o efeito financeiro de uma venda (usado ao cancelar ou editar o pagamento).</summary>
        public static void ReverterEfeitoFinanceiro(int vendaId)
        {
            var transacao = CaixaRepositorioTemporario.Transacoes.FirstOrDefault(t => t.VendaId == vendaId);
            if (transacao != null)
                CaixaRepositorioTemporario.Remover(transacao);

            var boleto = BoletosRepositorioTemporario.Boletos.FirstOrDefault(b => b.VendaId == vendaId);
            if (boleto != null)
                BoletosRepositorioTemporario.Boletos.Remove(boleto);
        }
    }
}
