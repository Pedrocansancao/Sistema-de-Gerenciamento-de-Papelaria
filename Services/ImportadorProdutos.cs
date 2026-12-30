using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using ExcelDataReader;
using PapelariaDb.Entidades;

namespace PapelariaDb
{
    /// <summary>Importa a planilha de produtos (.xls) exportada pelo PDV antigo.</summary>
    public static class ImportadorProdutos
    {
        public class Resultado
        {
            public int Produtos;
            public int Fornecedores;
            public int CodigosTrocados;
            public string Relatorio = "";
        }

        public static Resultado Importar(string caminho)
        {
            using var db = new PapelariaContext();

            // O que já está cadastrado é mantido como está: não é alterado nem duplicado.
            var existentes = db.Produtos.Select(p => new { p.Codigo, p.Nome }).ToList();
            var codigosExistentes = new HashSet<string>(
                existentes.Select(p => (p.Codigo ?? "").Trim()).Where(c => c != ""), StringComparer.OrdinalIgnoreCase);
            var nomesExistentes = new HashSet<string>(
                existentes.Select(p => (p.Nome ?? "").Trim()), StringComparer.OrdinalIgnoreCase);

            var linhas = LerPlanilha(caminho);
            var resultado = new Resultado();
            var relatorio = new StringBuilder("Aviso;Produto;Detalhe\r\n");

            var codigosDaPlanilha = new HashSet<string>(linhas.Select(l => Texto(l, "Código")), StringComparer.OrdinalIgnoreCase);
            var codigosUsados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var codigosDaPrimeiraVez = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long proximoCodigo = 9000001;

            var fornecedores = db.Fornecedores.ToList()
                .Where(f => !string.IsNullOrWhiteSpace(f.Nome))
                .GroupBy(f => f.Nome.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            foreach (var linha in linhas)
            {
                var nome = Texto(linha, "Nome");
                var codigo = Texto(linha, "Código");

                // Já cadastrado (mesmo nome, ou mesmo código na primeira vez que ele aparece): pula.
                var primeiraVez = codigo != "" && codigosDaPrimeiraVez.Add(codigo);
                if (nomesExistentes.Contains(nome) || (primeiraVez && codigosExistentes.Contains(codigo)))
                {
                    Anotar(relatorio, "Já cadastrado, não importado", nome, codigo);
                    continue;
                }

                // Código vazio ou repetido: o primeiro fica como está, os outros ganham um novo.
                if (codigo == "" || codigosExistentes.Contains(codigo) || !codigosUsados.Add(codigo))
                {
                    string novo;
                    do { novo = (proximoCodigo++).ToString(); }
                    while (codigosDaPlanilha.Contains(novo) || codigosExistentes.Contains(novo));

                    codigosUsados.Add(novo);
                    Anotar(relatorio, "Código trocado", nome, $"era {codigo}, agora é {novo}");
                    codigo = novo;
                    resultado.CodigosTrocados++;
                }

                var preco = Numero(linha, "Preço");
                if (preco <= 0)
                {
                    Anotar(relatorio, "Preço zerado", nome, codigo);
                    preco = 0;
                }

                var estoque = Numero(linha, "Disponível");
                if (estoque < 0)
                {
                    Anotar(relatorio, "Estoque negativo virou zero", nome, $"{codigo}: {estoque}");
                    estoque = 0;
                }

                var unidade = Unidade(Texto(linha, "Unidade"));

                // Categoria e marca que não têm campo próprio ficam guardadas nas observações.
                var observacoes = new List<string>();
                var categoria = Texto(linha, "Categoria");
                if (Data(linha, "Categoria") is DateTime dataCategoria)
                {
                    observacoes.Add($"Categoria antiga: {dataCategoria:dd/MM/yyyy}");
                    categoria = "";
                }
                var marca = Texto(linha, "Marca");
                if (marca != "")
                    observacoes.Add("Marca: " + marca);

                var produto = new Produto
                {
                    Codigo = codigo,
                    CodigoExtra = Texto(linha, "Código Extra"),
                    Ean = Texto(linha, "EAN / GTIN"),
                    Nome = nome,
                    Categoria = categoria,
                    Data = Data(linha, "Incluído em")?.Date,
                    Preco = preco,
                    PrecoCusto = 0,
                    Disponivel = (int)Math.Floor(estoque),
                    LimiteEstoque = "Sem limite definido",
                    Unidade = unidade,
                    PermiteFracionamento = unidade == "M",
                    Observacoes = string.Join(" | ", observacoes),
                    Ncm = Mascara(Texto(linha, "NCM"), 4, 2, 2),
                    Cest = Mascara(Texto(linha, "CEST"), 2, 3, 2)
                };

                var nomeFornecedor = Texto(linha, "Fornecedor Principal");
                if (nomeFornecedor != "")
                {
                    if (!fornecedores.TryGetValue(nomeFornecedor, out var fornecedor))
                    {
                        fornecedor = new Fornecedor { Nome = nomeFornecedor };
                        fornecedores.Add(nomeFornecedor, fornecedor);
                        db.Fornecedores.Add(fornecedor);
                        resultado.Fornecedores++;
                    }

                    produto.Fornecedores.Add(new ProdutoFornecedor
                    {
                        Fornecedor = fornecedor,
                        CodigoRef = Texto(linha, "Código Ref.")
                    });
                }

                db.Produtos.Add(produto);
                resultado.Produtos++;
            }

            // Um único SaveChanges: ou entra tudo, ou não entra nada.
            db.SaveChanges();

            resultado.Relatorio = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                $"importacao-{DateTime.Now:yyyyMMdd-HHmmss}.csv");

            try
            {
                File.WriteAllText(resultado.Relatorio, relatorio.ToString(), new UTF8Encoding(true));
            }
            catch (IOException ex)
            {
                resultado.Relatorio = "não foi possível gravar (" + ex.Message + ")";
            }

            return resultado;
        }

        private static List<Dictionary<string, object>> LerPlanilha(string caminho)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            using var arquivo = File.Open(caminho, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var leitor = ExcelReaderFactory.CreateReader(arquivo);

            var colunas = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var linhas = new List<Dictionary<string, object>>();

            while (leitor.Read())
            {
                if (colunas.Count == 0)
                {
                    // Procura a linha de cabeçalho; "Nome" aparece duas vezes, vale a primeira.
                    var titulos = Enumerable.Range(0, leitor.FieldCount)
                        .Select(i => leitor.GetValue(i)?.ToString()?.Trim() ?? "").ToList();

                    if (titulos.Contains("Nome") && titulos.Contains("Código"))
                        for (var i = 0; i < titulos.Count; i++)
                            if (titulos[i] != "" && !colunas.ContainsKey(titulos[i]))
                                colunas.Add(titulos[i], i);
                    continue;
                }

                var linha = colunas.ToDictionary(c => c.Key, c => leitor.GetValue(c.Value), StringComparer.OrdinalIgnoreCase);

                // Sem nome = linha em branco ou o rodapé com os totais.
                if (Texto(linha, "Nome") != "")
                    linhas.Add(linha);
            }

            if (linhas.Count == 0)
                throw new InvalidOperationException("Não encontrei produtos nessa planilha.");

            return linhas;
        }

        private static string Texto(Dictionary<string, object> linha, string coluna)
        {
            if (!linha.TryGetValue(coluna, out var valor) || valor == null)
                return "";

            return valor is double numero
                ? numero.ToString("0.##########", CultureInfo.InvariantCulture)
                : valor.ToString().Trim();
        }

        private static decimal Numero(Dictionary<string, object> linha, string coluna)
        {
            var texto = Texto(linha, coluna);
            var cultura = texto.Contains(",") ? new CultureInfo("pt-BR") : CultureInfo.InvariantCulture;
            return decimal.TryParse(texto, NumberStyles.Number, cultura, out var valor) ? valor : 0m;
        }

        private static DateTime? Data(Dictionary<string, object> linha, string coluna)
        {
            if (linha.TryGetValue(coluna, out var valor) && valor is DateTime data)
                return data;

            return DateTime.TryParseExact(Texto(linha, coluna), new[] { "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd", "dd/MM/yyyy" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var lida) ? lida : (DateTime?)null;
        }

        private static string Unidade(string antiga) => antiga.ToUpperInvariant() switch
        {
            "" or "UNID" or "PEÇA" => "UN",
            "METRO" => "M",
            "FLS" => "FL",
            var outra => outra
        };

        /// <summary>Pega os dígitos do começo do texto e pontua (ex.: NCM 3926.90.90).</summary>
        private static string Mascara(string texto, params int[] grupos)
        {
            var digitos = new string(texto.TakeWhile(c => char.IsDigit(c) || c == '.').Where(char.IsDigit).ToArray());
            if (digitos.Length != grupos.Sum())
                return "";

            var partes = new List<string>();
            var posicao = 0;
            foreach (var tamanho in grupos)
            {
                partes.Add(digitos.Substring(posicao, tamanho));
                posicao += tamanho;
            }

            return string.Join(".", partes);
        }

        private static void Anotar(StringBuilder relatorio, string aviso, string produto, string detalhe) =>
            relatorio.AppendLine($"{aviso};{produto.Replace(';', ',')};{detalhe.Replace(';', ',')}");
    }
}
