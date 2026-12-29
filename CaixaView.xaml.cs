using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;

namespace Papelaria
{
    /// <summary>Representa uma linha do extrato do caixa (venda, sangria ou suprimento).</summary>
    public class TransacaoCaixa
    {
        public int Id { get; set; }
        public int NumeroTransacao { get; set; }
        public DateTime DataHora { get; set; } = DateTime.Now;
        public string Tipo { get; set; }
        public string Descricao { get; set; }
        public int? ClienteId { get; set; }
        public string Cliente { get; set; }
        public decimal ValorProdutos { get; set; }
        public decimal Desconto { get; set; }
        public decimal TaxaEntrega { get; set; }
        public decimal TotalFinal { get; set; }
        public decimal ValorPago { get; set; }
        public string MeioPagamento { get; set; }

        /// <summary>Id da Venda (no banco) que gerou esta transação, se for do Tipo "Venda".
        /// Usado pra desfazer o efeito no caixa se a venda for cancelada ou tiver o pagamento editado.</summary>
        public int? VendaId { get; set; }

        public string DataExibicao => DataHora.ToString("dd/MM/yyyy");
        public string HoraExibicao => DataHora.ToString("HH:mm:ss");
    }

    /// <summary>
    /// Guarda as transações do caixa aberto agora, lendo e gravando de verdade no MySQL.
    /// </summary>
    public static class CaixaRepositorioTemporario
    {
        public static ObservableCollection<TransacaoCaixa> Transacoes { get; } = new ObservableCollection<TransacaoCaixa>();

        /// <summary>Saldo inicial do caixa aberto agora (0 se não houver caixa aberto).</summary>
        private static decimal _saldoInicial;

        /// <summary>Quanto o sistema espera ter no caixa: saldo inicial + lançamentos
        /// (sangrias e devoluções já são gravadas com valor negativo).</summary>
        public static decimal SaldoAtual => _saldoInicial + Transacoes.Sum(t => t.TotalFinal);

        public static int ProximoNumeroTransacao() =>
            Transacoes.Count == 0 ? 1 : Transacoes.Max(t => t.NumeroTransacao) + 1;

        /// <summary>Chamado uma vez, na inicialização do app, pra carregar as transações do
        /// caixa que estiver aberto agora (se houver nenhum, a lista fica vazia).</summary>
        public static void CarregarDoBanco()
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var caixaAberto = contexto.Caixas.FirstOrDefault(c => c.Fechamento == null);
            _saldoInicial = caixaAberto?.SaldoInicial ?? 0m;

            Transacoes.Clear();
            if (caixaAberto == null)
                return;

            var transacoes = contexto.CaixaTransacoes
                .Include(t => t.Cliente)
                .Where(t => t.CaixaId == caixaAberto.Id)
                .OrderBy(t => t.NumeroTransacao)
                .ToList();

            foreach (var entidade in transacoes)
                Transacoes.Add(ParaUi(entidade));
        }

        /// <summary>Lança uma transação no caixa aberto agora. Lança InvalidOperationException
        /// se não houver nenhum caixa aberto — o usuário precisa abrir o caixa antes.</summary>
        public static void Adicionar(TransacaoCaixa item)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var caixa = contexto.Caixas.FirstOrDefault(c => c.Fechamento == null);

            if (caixa == null)
                throw new InvalidOperationException("Não há um caixa aberto. Abra o caixa antes de continuar.");

            var entidade = new PapelariaDb.Entidades.CaixaTransacao { CaixaId = caixa.Id };
            CopiarParaEntidade(item, entidade);

            contexto.CaixaTransacoes.Add(entidade);
            contexto.SaveChanges();

            item.Id = entidade.Id;
            Transacoes.Add(item);
        }

        /// <summary>Remove uma transação do banco e da lista em memória (usado ao cancelar uma
        /// venda ou editar o pagamento dela).</summary>
        public static void Remover(TransacaoCaixa item)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var entidade = contexto.CaixaTransacoes.Find(item.Id);
            if (entidade != null)
            {
                contexto.CaixaTransacoes.Remove(entidade);
                contexto.SaveChanges();
            }

            Transacoes.Remove(item);
        }

        /// <summary>Devolve o Id do caixa aberto agora, ou null se nenhum caixa estiver aberto.</summary>
        public static int? IdCaixaAberto()
        {
            using var contexto = new PapelariaDb.PapelariaContext();
            return contexto.Caixas.Where(c => c.Fechamento == null).Select(c => (int?)c.Id).FirstOrDefault();
        }

        /// <summary>Número, data de abertura e saldo inicial do caixa aberto agora (null se não houver caixa aberto).
        /// O saldo inicial é o valor informado em "Abrir Caixa" e conta como dinheiro dentro do caixa.</summary>
        public static (int Numero, DateTime Abertura, decimal SaldoInicial)? DadosCaixaAberto()
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var caixa = contexto.Caixas
                .Where(c => c.Fechamento == null)
                .Select(c => new { c.Numero, c.Abertura, c.SaldoInicial })
                .FirstOrDefault();

            if (caixa == null)
                return null;

            return (caixa.Numero, caixa.Abertura, caixa.SaldoInicial);
        }

        /// <summary>Abre um caixa novo, de propósito — chamado só pelo botão "Abrir Caixa".
        /// Lança InvalidOperationException se já existir um caixa aberto.</summary>
        public static void AbrirCaixa(decimal saldoInicial)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            if (contexto.Caixas.Any(c => c.Fechamento == null))
                throw new InvalidOperationException("Já existe um caixa aberto.");

            var ultimoNumero = contexto.Caixas
                .OrderByDescending(c => c.Numero)
                .Select(c => c.Numero)
                .FirstOrDefault();

            // TODO: usar o Id do usuário logado de verdade quando o Login autenticar contra o banco.
            var primeiroUsuarioId = contexto.Usuarios.Select(u => (int?)u.Id).FirstOrDefault();

            var novoCaixa = new PapelariaDb.Entidades.Caixa
            {
                Numero = ultimoNumero + 1,
                UsuarioAberturaId = primeiroUsuarioId,
                Abertura = DateTime.Now,
                SaldoInicial = saldoInicial
            };

            contexto.Caixas.Add(novoCaixa);
            contexto.SaveChanges();

            _saldoInicial = saldoInicial;
            Transacoes.Clear();
        }

        /// <summary>
        /// Reabre um caixa já fechado (pelo Número que aparece em "Caixas Anteriores"): o
        /// registro volta a ser o caixa aberto (Fechamento = null) e as transações dele
        /// voltam pra tela de Caixa. Os valores que só existem depois do fechamento (saldo
        /// final, quebra, totais) são zerados — eles são recalculados do zero, a partir das
        /// transações, quando esse caixa for fechado de novo.
        /// Lança InvalidOperationException se já existir outro caixa aberto.
        /// </summary>
        public static void ReabrirCaixa(int numeroCaixa)
        {
            using (var contexto = new PapelariaDb.PapelariaContext())
            {
                if (contexto.Caixas.Any(c => c.Fechamento == null))
                    throw new InvalidOperationException(
                        "Já existe um caixa aberto. Feche o caixa atual antes de reabrir um anterior.");

                var caixa = contexto.Caixas.FirstOrDefault(c => c.Numero == numeroCaixa);

                if (caixa == null)
                    throw new InvalidOperationException($"O caixa nº {numeroCaixa} não foi encontrado no banco.");

                caixa.Fechamento = null;
                caixa.UsuarioFechamentoId = null;
                caixa.SaldoFinal = null;
                caixa.SaldoFinalInformado = null;
                caixa.QuebraCaixa = null;
                caixa.Total = 0m;
                caixa.ValorAdicionado = 0m;
                caixa.ValorRetirado = 0m;
                caixa.DescontosConcedidos = 0m;

                contexto.SaveChanges();
            }

            // Deixa de ser um caixa "anterior" e passa a ser o atual, com as transações dele de volta.
            CaixasAnterioresRepositorioTemporario.Remover(numeroCaixa);
            CarregarDoBanco();
        }

        /// <summary>
        /// Fecha o caixa aberto agora: calcula o saldo final pelo sistema (a partir das
        /// transações lançadas), compara com o saldo informado pelo usuário (quebra de caixa),
        /// marca o registro como fechado e manda ele pra lista de Caixas Anteriores.
        /// </summary>
        public static (decimal SaldoFinal, decimal QuebraCaixa) FecharCaixaAtual(decimal saldoFinalInformado)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var caixa = contexto.Caixas
                .Include(c => c.Transacoes)
                .FirstOrDefault(c => c.Fechamento == null);

            if (caixa == null)
                throw new InvalidOperationException("Não há um caixa aberto pra fechar.");

            var totalVendas = caixa.Transacoes.Where(t => t.Tipo == "Venda").Sum(t => t.TotalFinal);
            var valorAdicionado = caixa.Transacoes.Where(t => t.Tipo == "Suprimento de Caixa").Sum(t => t.TotalFinal);
            var valorRetirado = caixa.Transacoes.Where(t => t.Tipo == "Sangria de Caixa").Sum(t => -t.TotalFinal);
            var descontos = caixa.Transacoes.Sum(t => t.Desconto);

            // Dinheiro devolvido a clientes (transações "Devolução", gravadas com valor negativo).
            var valorDevolvido = caixa.Transacoes.Where(t => t.Tipo == "Devolução").Sum(t => -t.TotalFinal);

            var saldoFinalCalculado = caixa.SaldoInicial + totalVendas + valorAdicionado - valorRetirado - valorDevolvido;
            var quebraCaixa = saldoFinalInformado - saldoFinalCalculado;

            // TODO: usar o Id do usuário logado de verdade quando o Login autenticar contra o banco.
            var primeiroUsuarioId = contexto.Usuarios.Select(u => (int?)u.Id).FirstOrDefault();

            caixa.Fechamento = DateTime.Now;
            caixa.UsuarioFechamentoId = primeiroUsuarioId;
            caixa.Total = totalVendas;
            caixa.ValorAdicionado = valorAdicionado;
            caixa.ValorRetirado = valorRetirado;
            caixa.DescontosConcedidos = descontos;
            caixa.SaldoFinal = saldoFinalCalculado;
            caixa.SaldoFinalInformado = saldoFinalInformado;
            caixa.QuebraCaixa = quebraCaixa;

            contexto.SaveChanges();

            _saldoInicial = 0m;
            Transacoes.Clear();
            CaixasAnterioresRepositorioTemporario.Adicionar(caixa);

            return (saldoFinalCalculado, quebraCaixa);
        }

        private static TransacaoCaixa ParaUi(PapelariaDb.Entidades.CaixaTransacao entidade) => new TransacaoCaixa
        {
            Id = entidade.Id,
            NumeroTransacao = entidade.NumeroTransacao,
            DataHora = entidade.DataHora,
            Tipo = entidade.Tipo,
            Descricao = entidade.Descricao,
            ClienteId = entidade.ClienteId,
            Cliente = entidade.Cliente?.Nome,
            ValorProdutos = entidade.ValorProdutos,
            Desconto = entidade.Desconto,
            TaxaEntrega = entidade.TaxaEntrega,
            TotalFinal = entidade.TotalFinal,
            ValorPago = entidade.ValorPago,
            MeioPagamento = entidade.MeioPagamento,
            VendaId = entidade.VendaId
        };

        private static void CopiarParaEntidade(TransacaoCaixa item, PapelariaDb.Entidades.CaixaTransacao entidade)
        {
            entidade.NumeroTransacao = item.NumeroTransacao;
            entidade.DataHora = item.DataHora;
            entidade.Tipo = item.Tipo;
            entidade.Descricao = item.Descricao;
            entidade.ClienteId = item.ClienteId;
            entidade.VendaId = item.VendaId;
            entidade.ValorProdutos = item.ValorProdutos;
            entidade.Desconto = item.Desconto;
            entidade.TaxaEntrega = item.TaxaEntrega;
            entidade.TotalFinal = item.TotalFinal;
            entidade.ValorPago = item.ValorPago;
            entidade.MeioPagamento = item.MeioPagamento;
        }
    }

    public partial class CaixaView : UserControl
    {
        public CaixaView()
        {
            InitializeComponent();

            GridTransacoes.ItemsSource = CaixaRepositorioTemporario.Transacoes;
            GridCaixasAnteriores.ItemsSource = CaixasAnterioresRepositorioTemporario.Caixas;

            CaixaRepositorioTemporario.Transacoes.CollectionChanged += (s, e) => AtualizarTotal();
            GridCaixasAnteriores.SelectionChanged += (s, e) => AtualizarVisibilidadeAbaConferir();

            AtualizarEstadoCaixa();
        }

        /// <summary>Mostra a barra de ações certa (caixa aberto ou fechado) e recarrega os dados.</summary>
        private void AtualizarEstadoCaixa()
        {
            var caixaAberto = CaixaRepositorioTemporario.IdCaixaAberto() != null;

            BarraAcoesCaixaAtual.Visibility = caixaAberto ? Visibility.Visible : Visibility.Collapsed;
            BarraAcoesCaixaFechado.Visibility = caixaAberto ? Visibility.Collapsed : Visibility.Visible;

            CaixaRepositorioTemporario.CarregarDoBanco();
            AtualizarTotal();

            AtualizarVisibilidadeAbaConferir();
        }

        /// <summary>A aba "Conferir Meio de Pagamento" só existe com um caixa em contexto:
        /// o caixa atual aberto, ou um caixa anterior selecionado na lista.</summary>
        private void AtualizarVisibilidadeAbaConferir()
        {
            var caixaAberto = CaixaRepositorioTemporario.IdCaixaAberto() != null;
            var caixaAnteriorSelecionado = GridCaixasAnteriores.SelectedItem != null;
            var podeExibir = caixaAberto || caixaAnteriorSelecionado;

            AbaConferirMeioPagamento.Visibility = podeExibir ? Visibility.Visible : Visibility.Collapsed;

            // Se o usuário estava nessa aba e ela sumiu, volta para "Caixa Atual".
            if (!podeExibir && PainelConferirMeioPagamento.Visibility == Visibility.Visible)
                Aba_Click(TabCaixaAtual, new RoutedEventArgs());
        }

        private void AtualizarTotal()
        {
            TxtTotalCaixa.Text = CaixaRepositorioTemporario.SaldoAtual.ToString("C2");
        }

        // ===================== AÇÕES DO CAIXA =====================

        private void BtnAbrirCaixa_Click(object sender, RoutedEventArgs e)
        {
            var janela = new MovimentoCaixaWindow("Abrir caixa — informe o saldo inicial")
            {
                Owner = Window.GetWindow(this)
            };

            var resultado = janela.ShowDialog();

            if (resultado != true)
                return;

            try
            {
                CaixaRepositorioTemporario.AbrirCaixa(janela.Valor);
            }
            catch (InvalidOperationException ex)
            {
                ConfirmacaoWindow.Avisar("Não foi possível abrir o caixa", ex.Message, Window.GetWindow(this));
                return;
            }

            AtualizarEstadoCaixa();
        }

        private void BtnFecharCaixa_Click(object sender, RoutedEventArgs e)
        {
            var janela = new FecharCaixaWindow
            {
                Owner = Window.GetWindow(this)
            };

            var resultado = janela.ShowDialog();

            if (resultado == true)
                AtualizarEstadoCaixa();
        }

        private void BtnVerTotal_Click(object sender, RoutedEventArgs e)
        {
            var janela = new CaixaRelatorioWindow
            {
                Owner = Window.GetWindow(this)
            };

            janela.ShowDialog();
        }

        private void BtnAdicionarDinheiro_Click(object sender, RoutedEventArgs e)
        {
            var janela = new MovimentoCaixaWindow("Adicionar dinheiro ao caixa", escolherFormaPagamento: true)
            {
                Owner = Window.GetWindow(this)
            };

            var resultado = janela.ShowDialog();

            if (resultado == true)
            {
                try
                {
                    CaixaRepositorioTemporario.Adicionar(new TransacaoCaixa
                    {
                        NumeroTransacao = CaixaRepositorioTemporario.ProximoNumeroTransacao(),
                        Tipo = "Suprimento de Caixa",
                        Descricao = janela.Descricao,
                        TotalFinal = janela.Valor,
                        ValorPago = janela.Valor,
                        MeioPagamento = janela.MeioPagamento
                    });
                }
                catch (InvalidOperationException ex)
                {
                    ConfirmacaoWindow.Avisar("Não foi possível lançar", ex.Message, Window.GetWindow(this));
                }
            }
        }

        private void BtnRetirarValores_Click(object sender, RoutedEventArgs e)
        {
            // O saldo inicial informado ao abrir o caixa é dinheiro e também pode ser retirado.
            var saldoInicial = CaixaRepositorioTemporario.DadosCaixaAberto()?.SaldoInicial ?? 0m;

            var janela = new RetirarValoresWindow(CaixaRepositorioTemporario.Transacoes, saldoInicial)
            {
                Owner = Window.GetWindow(this)
            };

            var resultado = janela.ShowDialog();

            if (resultado == true)
            {
                try
                {
                    foreach (var retirada in janela.Retiradas)
                    {
                        CaixaRepositorioTemporario.Adicionar(new TransacaoCaixa
                        {
                            NumeroTransacao = CaixaRepositorioTemporario.ProximoNumeroTransacao(),
                            Tipo = "Sangria de Caixa",
                            Descricao = string.IsNullOrWhiteSpace(janela.Observacao) ? "Retirada de valores" : janela.Observacao,
                            TotalFinal = -retirada.Valor,
                            ValorPago = -retirada.Valor,
                            MeioPagamento = retirada.MeioPagamento
                        });
                    }
                }
                catch (InvalidOperationException ex)
                {
                    ConfirmacaoWindow.Avisar("Não foi possível lançar", ex.Message, Window.GetWindow(this));
                }
            }
        }

        private void BtnFecharBoleto_Click(object sender, RoutedEventArgs e)
        {
            var janela = new FecharBoletoWindow
            {
                Owner = Window.GetWindow(this)
            };

            janela.ShowDialog();
        }

        // ===================== CAIXAS ANTERIORES =====================

        private void BtnVerDetalhesCaixaAnterior_Click(object sender, RoutedEventArgs e)
        {
            if (!ExigirCaixaSelecionado(out var caixaSelecionado)) return;

            var janela = new CaixaRelatorioWindow(caixaSelecionado)
            {
                Owner = Window.GetWindow(this)
            };

            janela.ShowDialog();
        }

        private void BtnCorrigirCaixaAnterior_Click(object sender, RoutedEventArgs e)
        {
            if (!ExigirCaixaSelecionado(out _)) return;

            MessageBox.Show(
                "A correção de um caixa já fechado ainda será implementada.",
                "Corrigir", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnReabrirCaixaAnterior_Click(object sender, RoutedEventArgs e)
        {
            if (!ExigirCaixaSelecionado(out var caixaSelecionado)) return;

            // Só pode existir um caixa aberto por vez — avisa já de cara, antes de perguntar qualquer coisa.
            if (CaixaRepositorioTemporario.IdCaixaAberto() != null)
            {
                ConfirmacaoWindow.Avisar(
                    "Já existe um caixa aberto",
                    "Feche o caixa atual antes de reabrir um caixa anterior.",
                    Window.GetWindow(this));
                return;
            }

            var resposta = MessageBox.Show(
                $"Deseja reabrir o caixa nº {caixaSelecionado.Numero}?\n\n" +
                "Ele volta a ser o caixa atual, com todas as transações dele, e as novas vendas e " +
                "movimentações passam a ser lançadas nele.",
                "Reabrir Caixa", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (resposta != MessageBoxResult.Yes) return;

            try
            {
                CaixaRepositorioTemporario.ReabrirCaixa(caixaSelecionado.Numero);
            }
            catch (InvalidOperationException ex)
            {
                ConfirmacaoWindow.Avisar("Não foi possível reabrir o caixa", ex.Message, Window.GetWindow(this));
                return;
            }

            // Leva pra aba "Caixa Atual", já mostrando o caixa reaberto.
            Aba_Click(TabCaixaAtual, new RoutedEventArgs());
            AtualizarEstadoCaixa();
        }

        private bool ExigirCaixaSelecionado(out CaixaFechado caixaSelecionado)
        {
            caixaSelecionado = GridCaixasAnteriores.SelectedItem as CaixaFechado;

            if (caixaSelecionado == null)
            {
                MessageBox.Show(
                    "Selecione um caixa na lista primeiro.",
                    "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        // ===================== ABAS =====================

        private void Aba_Click(object sender, RoutedEventArgs e)
        {
            var azul = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x12, 0x96, 0xF3));
            var transparente = System.Windows.Media.Brushes.Transparent;
            var preto = System.Windows.Media.Brushes.Black;
            var cinza = System.Windows.Media.Brushes.Gray;

            PainelCaixaAtual.Visibility = Visibility.Collapsed;
            PainelCaixasAnteriores.Visibility = Visibility.Collapsed;
            PainelConferirMeioPagamento.Visibility = Visibility.Collapsed;

            BarraAcoesCaixaAtual.Visibility = Visibility.Collapsed;
            BarraAcoesCaixaFechado.Visibility = Visibility.Collapsed;
            BarraAcoesCaixasAnteriores.Visibility = Visibility.Collapsed;

            IndicadorCaixaAtual.Background = transparente;
            IndicadorCaixasAnteriores.Background = transparente;
            IndicadorConferirMeioPagamento.Background = transparente;

            TabCaixaAtual.Foreground = cinza;
            TabCaixasAnteriores.Foreground = cinza;
            TabConferirMeioPagamento.Foreground = cinza;

            if (sender == TabCaixaAtual)
            {
                PainelCaixaAtual.Visibility = Visibility.Visible;

                var caixaAberto = CaixaRepositorioTemporario.IdCaixaAberto() != null;
                BarraAcoesCaixaAtual.Visibility = caixaAberto ? Visibility.Visible : Visibility.Collapsed;
                BarraAcoesCaixaFechado.Visibility = caixaAberto ? Visibility.Collapsed : Visibility.Visible;

                IndicadorCaixaAtual.Background = azul;
                TabCaixaAtual.Foreground = preto;
            }
            else if (sender == TabCaixasAnteriores)
            {
                PainelCaixasAnteriores.Visibility = Visibility.Visible;
                BarraAcoesCaixasAnteriores.Visibility = Visibility.Visible;
                IndicadorCaixasAnteriores.Background = azul;
                TabCaixasAnteriores.Foreground = preto;
            }
            else
            {
                PainelConferirMeioPagamento.Visibility = Visibility.Visible;
                PainelConferirMeioPagamento.Recarregar();
                IndicadorConferirMeioPagamento.Background = azul;
                TabConferirMeioPagamento.Foreground = preto;
            }
        }
    }
}
