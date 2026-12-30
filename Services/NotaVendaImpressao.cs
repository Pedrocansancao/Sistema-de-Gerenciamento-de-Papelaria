using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Printing;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media.Imaging;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;

namespace Papelaria
{
    /// <summary>
    /// Dados que aparecem no cabeçalho da nota. Edite aqui se algum dado da empresa mudar.
    /// </summary>
    public static class DadosEmpresaNota
{
    public static string Nome { get; set; } = "Papelaria Demonstração";
    public static string Cnpj { get; set; } = "00.000.000/0000-00";
    public static string Endereco { get; set; } = "Rua Exemplo, 123";
    public static string Cep { get; set; } = "00000-000";
    public static string Email { get; set; } = "contato@example.com";
}

    /// <summary>
    /// Imprime a "nota simples" de uma venda (A4, no modelo da nota antiga): cabeçalho da empresa, dados do
    /// cliente, itens, total e formas de pagamento. Lê a venda direto do banco, então serve tanto pra
    /// imprimir logo depois de concluir a venda quanto pra reimprimir uma venda antiga.
    /// </summary>
    public static class NotaVendaImpressao
    {
        private static readonly CultureInfo PtBr = new CultureInfo("pt-BR");

        private static readonly Regex PadraoPagamento =
            new Regex(@"(?<nome>[^,+;]+?)\s*\(R\$\s*(?<valor>[\d\.]*\d,\d{2})\)", RegexOptions.Compiled);

        private static readonly Brush Preto = new SolidColorBrush(Color.FromRgb(0x22, 0x22, 0x22));
        private static readonly Brush Cinza = new SolidColorBrush(Color.FromRgb(0xE9, 0xE9, 0xE9));

        // ===================== DADOS DA NOTA =====================

        private class ItemNota
        {
            public string Quantidade { get; set; }
            public string Descricao { get; set; }
            public decimal ValorUnitario { get; set; }
            public decimal Valor { get; set; }
        }

        private class NotaDados
        {
            public int Numero { get; set; }
            public DateTime DataHora { get; set; }
            public string Vendedor { get; set; }

            public string ClienteNome { get; set; } = "";
            public string Endereco { get; set; } = "";
            public string Cep { get; set; } = "";
            public string Bairro { get; set; } = "";
            public string Cidade { get; set; } = "";
            public string Estado { get; set; } = "";
            public string RgIe { get; set; } = "";
            public string CpfCnpj { get; set; } = "";
            public string Telefone { get; set; } = "";
            public string Celular { get; set; } = "";
            public string Email { get; set; } = "";

            public List<ItemNota> Itens { get; set; } = new List<ItemNota>();
            public decimal ValorProdutos { get; set; }
            public decimal Desconto { get; set; }
            public decimal TaxaEntrega { get; set; }
            public decimal Total { get; set; }
            public decimal ValorPago { get; set; }
            public List<(string Nome, decimal Valor)> Pagamentos { get; set; } = new List<(string, decimal)>();
            public decimal Troco => ValorPago > Total ? ValorPago - Total : 0m;
        }

        /// <summary>Lê um texto de uma propriedade do objeto, tentando vários nomes possíveis (retorna "" se não achar).</summary>
        private static string Ler(object objeto, params string[] nomes)
        {
            if (objeto == null)
                return string.Empty;

            foreach (var nome in nomes)
            {
                var propriedade = objeto.GetType().GetProperty(nome,
                    BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

                var valor = propriedade?.GetValue(objeto);

                if (valor is DateTime data)
                    return data.ToString("dd/MM/yyyy");

                var texto = valor?.ToString();
                if (!string.IsNullOrWhiteSpace(texto))
                    return texto.Trim();
            }

            return string.Empty;
        }

        private static NotaDados Carregar(int vendaId)
        {
            using var contexto = new PapelariaDb.PapelariaContext();

            var venda = contexto.Vendas
                .Include(v => v.Cliente)
                .Include(v => v.Usuario)
                .Include(v => v.Itens)
                    .ThenInclude(i => i.Produto)
                .FirstOrDefault(v => v.Id == vendaId);

            if (venda == null)
                throw new InvalidOperationException("Venda não encontrada no banco de dados.");

            var cliente = venda.Cliente;

            var enderecoRua = Ler(cliente, "Endereco", "Logradouro", "Rua");
            var enderecoNumero = Ler(cliente, "Numero", "NumeroEndereco");

            var vendedor = Ler(venda.Usuario, "Nome");

            var nota = new NotaDados
            {
                Numero = venda.Numero,
                DataHora = venda.DataHora,
                Vendedor = vendedor.Length > 0 ? vendedor : "Administrador",

                ClienteNome = Ler(cliente, "Nome", "RazaoSocial"),
                Endereco = string.IsNullOrEmpty(enderecoNumero) ? enderecoRua : $"{enderecoRua}, {enderecoNumero}".Trim(' ', ','),
                Cep = Ler(cliente, "Cep"),
                Bairro = Ler(cliente, "Bairro"),
                Cidade = Ler(cliente, "Cidade", "Municipio"),
                Estado = Ler(cliente, "Estado", "Uf"),
                RgIe = Ler(cliente, "RgIe", "RgInscricaoEstadual", "InscricaoEstadual", "Ie", "Rg"),
                CpfCnpj = Ler(cliente, "CpfCnpj", "Cnpj", "Cpf", "Documento"),
                Telefone = Ler(cliente, "Telefone", "Fone"),
                Celular = Ler(cliente, "Celular", "Whatsapp"),
                Email = Ler(cliente, "Email"),

                ValorProdutos = venda.ValorProdutos,
                Desconto = venda.Desconto,
                TaxaEntrega = venda.TaxaEntrega,
                Total = venda.TotalFinal,
                ValorPago = venda.ValorPago
            };

            foreach (var item in venda.Itens)
            {
                var unidade = string.IsNullOrWhiteSpace(item.Produto?.Unidade) ? "UNID" : item.Produto.Unidade.Trim();
                if (unidade.Equals("UN", StringComparison.OrdinalIgnoreCase))
                    unidade = "UNID";

                nota.Itens.Add(new ItemNota
                {
                    Quantidade = $"{item.Quantidade} ({unidade})",
                    Descricao = item.Produto?.Nome ?? string.Empty,
                    ValorUnitario = item.ValorUnitario,
                    Valor = (item.ValorUnitario * item.Quantidade) - item.Desconto
                });
            }

            // Formas de pagamento. O texto vem como "Dinheiro (R$ 10,00) + Pix (R$ 5,00)" ou só "Boleto".
            var meio = (venda.MeioPagamento ?? string.Empty).Trim();
            var partes = PadraoPagamento.Matches(meio);

            if (partes.Count > 0)
            {
                foreach (Match parte in partes)
                {
                    nota.Pagamentos.Add((
                        parte.Groups["nome"].Value.Trim(),
                        decimal.Parse(parte.Groups["valor"].Value, NumberStyles.Number, PtBr)));
                }
            }
            else if (meio.Length > 0)
            {
                nota.Pagamentos.Add((meio, venda.TotalFinal));
            }

            return nota;
        }

        // ===================== IMPRESSÃO =====================

        /// <summary>
        /// Abre a janela de impressão do Windows (com a impressora de Configurações já selecionada)
        /// e imprime a nota da venda se o usuário confirmar.
        /// </summary>
        public static void Imprimir(int vendaId, Window owner)
        {
            try
            {
                var nota = Carregar(vendaId);

                var dialogo = new PrintDialog();

                var fila = ObterFila(OpcoesVendasRepositorioTemporario.Impressora);
                if (fila != null)
                    dialogo.PrintQueue = fila;

                if (dialogo.ShowDialog() != true)
                    return;

                // Área imprimível da folha (se o driver não informar, usa A4: 21 x 29,7 cm).
                var largura = dialogo.PrintableAreaWidth > 100 ? dialogo.PrintableAreaWidth : 793.7;
                var altura = dialogo.PrintableAreaHeight > 100 ? dialogo.PrintableAreaHeight : 1122.5;

                var paginador = new NotaPaginator(nota, new Size(largura, altura));

                dialogo.PrintDocument(paginador, $"Venda #{nota.Numero}");
            }
            catch (Exception ex)
            {
                ConfirmacaoWindow.Avisar(
                    "Não foi possível imprimir",
                    "Confira se a impressora está ligada e conectada.\n\n" + ex.Message,
                    owner);
            }
        }

        /// <summary>
        /// Salva a nota em PDF usando a impressora "Microsoft Print to PDF" do Windows,
        /// que pergunta o nome e a pasta do arquivo.
        /// </summary>
        public static void SalvarPdf(int vendaId, Window owner)
        {
            try
            {
                var fila = ObterFila("Microsoft Print to PDF");
                if (fila == null)
                {
                    ConfirmacaoWindow.Avisar(
                        "Salvar PDF",
                        "A impressora \"Microsoft Print to PDF\" não está instalada neste computador. Ative em \"Recursos do Windows\".",
                        owner);
                    return;
                }

                var nota = Carregar(vendaId);

                var dialogo = new PrintDialog { PrintQueue = fila };
                dialogo.PrintTicket.PageMediaSize = new PageMediaSize(PageMediaSizeName.ISOA4);

                var paginador = new NotaPaginator(nota, new Size(793.7, 1122.5)); // A4

                dialogo.PrintDocument(paginador, $"Venda {nota.Numero}");
            }
            catch (PrintingCanceledException)
            {
                // O usuário fechou a janela de salvar: não é erro.
            }
            catch (Exception ex)
            {
                ConfirmacaoWindow.Avisar(
                    "PDF não salvo",
                    "O arquivo não foi gravado. Se você não cancelou, tente outra pasta.\n\n" + ex.Message,
                    owner);
            }
        }

        /// <summary>Acha a fila de impressão pelo nome salvo em Configurações (null = usar a padrão do Windows).</summary>
        private static PrintQueue ObterFila(string nome)
        {
            if (string.IsNullOrWhiteSpace(nome) || nome == "Impressora Padrão do Windows")
                return null;

            try
            {
                // Sem "using": a fila devolvida ainda vai ser usada na impressão.
                var servidor = new LocalPrintServer();

                return servidor
                    .GetPrintQueues(new[] { EnumeratedPrintQueueTypes.Local, EnumeratedPrintQueueTypes.Connections })
                    .FirstOrDefault(f => f.FullName == nome);
            }
            catch
            {
                return null; // cai na impressora padrão
            }
        }

        // ===================== LAYOUT DA NOTA =====================
        // A nota é montada com elementos normais do WPF (caixas com linha fina), igual ao modelo, e dividida em
        // páginas por um paginador próprio: a nota inteira cabe em UMA folha; só vai pra segunda se tiver muitos itens.

        private static readonly FontFamily Fonte = new FontFamily("Arial");
        private static readonly Brush Linha = Brushes.Black;
        private const double EspessuraLinha = 1.2;

        private static string Moeda(decimal valor) => valor.ToString("C2", PtBr);

        private static TextBlock Texto(string texto, double tamanho, bool negrito = false,
            TextAlignment alinhamento = TextAlignment.Left, bool cortar = false)
        {
            return new TextBlock
            {
                Text = texto ?? string.Empty,
                FontFamily = Fonte,
                FontSize = tamanho,
                FontWeight = negrito ? FontWeights.Bold : FontWeights.Normal,
                TextAlignment = alinhamento,
                Foreground = Brushes.Black,
                TextWrapping = cortar ? TextWrapping.NoWrap : TextWrapping.Wrap,
                TextTrimming = cortar ? TextTrimming.CharacterEllipsis : TextTrimming.None
            };
        }

        /// <summary>"Rótulo : valor" numa linha só.</summary>
        private static TextBlock Campo(string rotulo, string valor, double tamanho = 13.5)
        {
            var t = new TextBlock
            {
                FontFamily = Fonte,
                FontSize = tamanho,
                Foreground = Brushes.Black,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 1.5, 6, 1.5)
            };
            t.Inlines.Add(new Run(rotulo + " "));
            t.Inlines.Add(new Run(valor ?? string.Empty));
            return t;
        }

        private static Border Caixa(UIElement conteudo, Thickness borda, Thickness? padding = null)
        {
            return new Border
            {
                BorderBrush = Linha,
                BorderThickness = borda,
                Padding = padding ?? new Thickness(6, 3, 6, 3),
                Child = conteudo
            };
        }

        private static FrameworkElement Espaco(double altura) => new Border { Height = altura };

        private static BitmapImage CarregarLogo()
        {
            try
            {
                // Se existir imagens/logo.png no projeto (como Resource), o logo aparece no canto esquerdo.
                var imagem = new BitmapImage();
                imagem.BeginInit();
                imagem.UriSource = new Uri("pack://application:,,,/imagens/logo.png");
                imagem.CacheOption = BitmapCacheOption.OnLoad;
                imagem.EndInit();
                imagem.Freeze();
                return imagem;
            }
            catch
            {
                return null;
            }
        }

        // ---------- Cabeçalho: [logo] [empresa] [venda] ----------
        private static FrameworkElement CriarCabecalho(NotaDados n)
        {
            var logo = CarregarLogo();

            var grade = new Grid { MinHeight = 96 };
            var coluna = 0;

            if (logo != null)
            {
                grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.05, GridUnitType.Star) });
                grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });

                var imagem = new Image { Source = logo, Stretch = Stretch.Uniform, Margin = new Thickness(6) };
                var caixaLogo = Caixa(imagem, new Thickness(EspessuraLinha), new Thickness(0));
                Grid.SetColumn(caixaLogo, coluna);
                grade.Children.Add(caixaLogo);
                coluna = 2;
            }

            // Empresa
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(logo != null ? 2.1 : 3.2, GridUnitType.Star) });
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });

            var empresa = new StackPanel();
            empresa.Children.Add(Texto(DadosEmpresaNota.Nome, 20));
            empresa.Children.Add(new Border { Height = 4 });
            empresa.Children.Add(Texto("CNPJ : " + DadosEmpresaNota.Cnpj, 11.5));

            var enderecoCep = new Grid { Margin = new Thickness(0, 4, 0, 0) };
            enderecoCep.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            enderecoCep.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var endereco = Texto(DadosEmpresaNota.Endereco, 11.5);
            var cep = Texto("CEP: " + DadosEmpresaNota.Cep, 11.5);
            cep.Margin = new Thickness(10, 0, 0, 0);
            Grid.SetColumn(cep, 1);
            enderecoCep.Children.Add(endereco);
            enderecoCep.Children.Add(cep);
            empresa.Children.Add(enderecoCep);

            empresa.Children.Add(new Border { Height = 12 });
            empresa.Children.Add(Texto(DadosEmpresaNota.Email, 11.5));

            var caixaEmpresa = Caixa(empresa, new Thickness(EspessuraLinha), new Thickness(8, 6, 8, 6));
            Grid.SetColumn(caixaEmpresa, coluna == 2 ? 2 : 0);
            grade.Children.Add(caixaEmpresa);

            // Venda
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) });

            var venda = new StackPanel();
            venda.Children.Add(Texto("Venda", 14.5, true));
            venda.Children.Add(new Border { Height = 4 });
            venda.Children.Add(Texto("Data / Hora da Transação:", 13.5));
            venda.Children.Add(Texto(n.DataHora.ToString("dd/MM/yyyy HH:mm:ss"), 13.5));
            venda.Children.Add(new Border { Height = 4 });
            venda.Children.Add(Texto("N.Transação: " + n.Numero, 13.5));

            var caixaVenda = Caixa(venda, new Thickness(EspessuraLinha), new Thickness(8, 6, 8, 6));
            Grid.SetColumn(caixaVenda, grade.ColumnDefinitions.Count - 1);
            grade.Children.Add(caixaVenda);

            return grade;
        }

        // ---------- Dados do cliente ----------
        private static FrameworkElement CriarDadosCliente(NotaDados n)
        {
            var corpo = new Grid { Margin = new Thickness(6, 4, 6, 4) };
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.05, GridUnitType.Star) });
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
            corpo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.9, GridUnitType.Star) });
            for (var i = 0; i < 5; i++)
                corpo.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            void Poe(int linha, int coluna, int colunas, string rotulo, string valor)
            {
                var campo = Campo(rotulo, valor);
                Grid.SetRow(campo, linha);
                Grid.SetColumn(campo, coluna);
                Grid.SetColumnSpan(campo, colunas);
                corpo.Children.Add(campo);
            }

            Poe(0, 0, 3, "Nome / Razão Social :", n.ClienteNome);
            Poe(1, 0, 2, "Endereço :", n.Endereco);
            Poe(1, 2, 1, "Bairro :", n.Bairro);
            Poe(2, 0, 1, "CEP :", n.Cep);
            Poe(2, 1, 1, "Cidade :", n.Cidade);
            Poe(2, 2, 1, "Estado :", n.Estado);
            Poe(3, 0, 1, "RG / Insc. Estadual :", n.RgIe);
            Poe(3, 1, 1, "Telefone :", n.Telefone);
            Poe(3, 2, 1, "Celular :", n.Celular);
            Poe(4, 0, 1, "CPF / CNPJ :", n.CpfCnpj);
            Poe(4, 1, 2, "E-mail :", n.Email);

            var titulo = Caixa(Texto("DADOS DO CLIENTE", 14, true, TextAlignment.Center),
                new Thickness(0, 0, 0, EspessuraLinha), new Thickness(0, 2, 0, 2));

            var pilha = new StackPanel();
            pilha.Children.Add(titulo);
            pilha.Children.Add(corpo);

            return Caixa(pilha, new Thickness(EspessuraLinha), new Thickness(0));
        }

        // ---------- Tabela de itens (colunas iguais no cabeçalho e nas linhas) ----------
        private static Grid GradeItens()
        {
            var g = new Grid();
            foreach (var largura in new[] { 13.0, 49.5, 11.0, 12.5, 14.0 })
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(largura, GridUnitType.Star) });
            return g;
        }

        private static FrameworkElement CriarCabecalhoItens()
        {
            var g = GradeItens();
            string[] titulos = { "QUANTIDADE", "DESCRIÇÃO", "PESO LÍQ.", "PREÇO UNIT.", "VALOR" };

            for (var i = 0; i < titulos.Length; i++)
            {
                var celula = Caixa(Texto(titulos[i], 13.5, true, TextAlignment.Center, cortar: true),
                    new Thickness(i == 0 ? EspessuraLinha : 0, EspessuraLinha, EspessuraLinha, EspessuraLinha),
                    new Thickness(3, 2, 3, 2));
                Grid.SetColumn(celula, i);
                g.Children.Add(celula);
            }

            return g;
        }

        private static FrameworkElement CriarLinhaItem(ItemNota item)
        {
            var g = GradeItens();

            void Poe(int coluna, string texto, TextAlignment alinhamento)
            {
                var celula = Caixa(Texto(texto, 13.5, false, alinhamento),
                    new Thickness(coluna == 0 ? EspessuraLinha : 0, 0, EspessuraLinha, EspessuraLinha),
                    new Thickness(4, 3, 4, 3));
                Grid.SetColumn(celula, coluna);
                g.Children.Add(celula);
            }

            Poe(0, item.Quantidade, TextAlignment.Center);
            Poe(1, item.Descricao, TextAlignment.Left);
            Poe(2, "0,000", TextAlignment.Right);
            Poe(3, Moeda(item.ValorUnitario), TextAlignment.Right);
            Poe(4, Moeda(item.Valor), TextAlignment.Right);

            return g;
        }

        // ---------- Total a pagar + formas de pagamento (caixa à direita) ----------
        private static FrameworkElement CriarTotais(NotaDados n, double larguraTotal)
        {
            var linhas = new List<(string Rotulo, string Valor, bool Negrito)>();

            if (n.Desconto > 0 || n.TaxaEntrega > 0)
                linhas.Add(("Subtotal:", Moeda(n.ValorProdutos), false));
            if (n.Desconto > 0)
                linhas.Add(("Desconto:", "- " + Moeda(n.Desconto), false));
            if (n.TaxaEntrega > 0)
                linhas.Add(("Taxa de entrega:", Moeda(n.TaxaEntrega), false));

            linhas.Add(("Total a Pagar:", Moeda(n.Total), true));

            foreach (var (nome, valor) in n.Pagamentos)
                linhas.Add(($"Pg.{nome}:", Moeda(valor), false));

            if (n.Troco > 0)
                linhas.Add(("Troco:", Moeda(n.Troco), false));

            var g = new Grid { Width = larguraTotal * 0.33, HorizontalAlignment = HorizontalAlignment.Right };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(58, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42, GridUnitType.Star) });

            for (var i = 0; i < linhas.Count; i++)
            {
                g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                var rotulo = Caixa(Texto(linhas[i].Rotulo, 13.5, false, TextAlignment.Center),
                    new Thickness(EspessuraLinha, 0, EspessuraLinha, EspessuraLinha), new Thickness(4, 4, 4, 4));
                Grid.SetRow(rotulo, i);
                g.Children.Add(rotulo);

                var valor = Caixa(Texto(linhas[i].Valor, 13.5, linhas[i].Negrito, TextAlignment.Right),
                    new Thickness(0, 0, EspessuraLinha, EspessuraLinha), new Thickness(4, 4, 6, 4));
                Grid.SetRow(valor, i);
                Grid.SetColumn(valor, 1);
                g.Children.Add(valor);
            }

            return g;
        }

        private static FrameworkElement CriarObservacoes()
        {
            var conteudo = Texto("Observações :", 13.5, true);
            var caixa = Caixa(conteudo, new Thickness(EspessuraLinha), new Thickness(6, 4, 6, 4));
            caixa.MinHeight = 66;
            return caixa;
        }

        private static FrameworkElement CriarRodape(NotaDados n)
        {
            var pilha = new StackPanel();
            pilha.Children.Add(Caixa(Texto("Documento sem valor fiscal", 13.5, true, TextAlignment.Center),
                new Thickness(EspessuraLinha), new Thickness(4, 2, 4, 2)));

            var vendedor = Texto("Vendedor: " + n.Vendedor, 12.5, false, TextAlignment.Right);
            vendedor.Margin = new Thickness(0, 3, 0, 0);
            pilha.Children.Add(vendedor);

            return pilha;
        }

        // ===================== PAGINADOR =====================

        /// <summary>Monta as páginas: a nota inteira em uma folha; se tiver muitos itens, continua na próxima
        /// (repetindo o cabeçalho da tabela) e o total/rodapé ficam sempre juntos no fim.</summary>
        private class NotaPaginator : DocumentPaginator
        {
            private const double Margem = 34;

            private readonly List<UIElement> _paginas = new List<UIElement>();
            private Size _tamanho;

            public NotaPaginator(NotaDados nota, Size tamanhoPagina)
            {
                _tamanho = tamanhoPagina;
                Montar(nota);
            }

            private void Montar(NotaDados nota)
            {
                var larguraUtil = _tamanho.Width - (Margem * 2);
                var alturaUtil = _tamanho.Height - (Margem * 2);

                double Altura(FrameworkElement elemento)
                {
                    elemento.Measure(new Size(larguraUtil, double.PositiveInfinity));
                    return elemento.DesiredSize.Height;
                }

                StackPanel pagina = null;
                double usado = 0;

                void NovaPagina()
                {
                    pagina = new StackPanel { Width = larguraUtil };
                    usado = 0;
                }

                void Adicionar(FrameworkElement elemento)
                {
                    usado += Altura(elemento);
                    pagina.Children.Add(elemento);
                }

                void FecharPagina()
                {
                    var host = new Grid { Width = _tamanho.Width, Height = _tamanho.Height, Background = Brushes.White };
                    pagina.Margin = new Thickness(Margem);
                    pagina.VerticalAlignment = VerticalAlignment.Top;
                    pagina.HorizontalAlignment = HorizontalAlignment.Left;
                    host.Children.Add(pagina);
                    host.Measure(_tamanho);
                    host.Arrange(new Rect(_tamanho));
                    host.UpdateLayout();
                    _paginas.Add(host);
                }

                NovaPagina();
                Adicionar(CriarCabecalho(nota));
                Adicionar(Espaco(10));
                Adicionar(CriarDadosCliente(nota));
                Adicionar(Espaco(10));
                Adicionar(CriarCabecalhoItens());

                foreach (var item in nota.Itens)
                {
                    var linha = CriarLinhaItem(item);

                    if (usado + Altura(linha) > alturaUtil)
                    {
                        FecharPagina();
                        NovaPagina();
                        Adicionar(CriarCabecalhoItens());
                    }

                    Adicionar(linha);
                }

                // Total + observações + rodapé: ficam juntos; se não couberem, vão para a próxima folha.
                var fim = new StackPanel();
                fim.Children.Add(Espaco(10));
                fim.Children.Add(CriarTotais(nota, larguraUtil));
                fim.Children.Add(Espaco(14));
                fim.Children.Add(CriarObservacoes());
                fim.Children.Add(Espaco(8));
                fim.Children.Add(CriarRodape(nota));

                if (usado + Altura(fim) > alturaUtil)
                {
                    FecharPagina();
                    NovaPagina();
                }

                Adicionar(fim);
                FecharPagina();
            }

            public override DocumentPage GetPage(int numeroPagina)
            {
                var pagina = _paginas[numeroPagina];
                return new DocumentPage(pagina, _tamanho, new Rect(_tamanho), new Rect(_tamanho));
            }

            public override bool IsPageCountValid => true;
            public override int PageCount => _paginas.Count;

            public override Size PageSize
            {
                get => _tamanho;
                set { /* tamanho fixo, definido na criação */ }
            }

            public override IDocumentPaginatorSource Source => null;
        }
    }
}
