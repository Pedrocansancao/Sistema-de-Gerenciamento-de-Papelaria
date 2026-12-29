using System.Collections.Generic;
using System.Linq;
using PapelariaDb;

namespace Papelaria
{
    /// <summary>
    /// Lê e grava no MySQL (tabela "produtosfornecedores") os fornecedores vinculados a cada produto,
    /// com o código de referência de cada um.
    /// </summary>
    public static class ProdutoFornecedoresRepositorio
    {
        /// <summary>Fornecedores já vinculados ao produto (nome + código de referência).</summary>
        public static List<FornecedorVinculado> Carregar(int produtoId)
        {
            using var db = new PapelariaContext();

            return db.ProdutosFornecedores
                .Where(pf => pf.ProdutoId == produtoId)
                .Select(pf => new { pf.Fornecedor.Nome, pf.CodigoRef })
                .AsEnumerable()
                .Select(x => new FornecedorVinculado { Fornecedor = x.Nome, CodigoRef = x.CodigoRef })
                .ToList();
        }

        /// <summary>
        /// Deixa no banco exatamente os fornecedores da lista: atualiza o código de referência dos que já
        /// existiam, apaga os que saíram da lista e cria os novos.
        /// Devolve os nomes que não foram encontrados no cadastro de fornecedores (não vinculados).
        /// </summary>
        public static List<string> Salvar(int produtoId, IEnumerable<FornecedorVinculado> linhas)
        {
            var naoEncontrados = new List<string>();

            using var db = new PapelariaContext();

            // fornecedorId -> código de referência desejado
            var desejados = new Dictionary<int, string>();

            foreach (var linha in linhas)
            {
                var nome = linha.Fornecedor?.Trim();
                if (string.IsNullOrEmpty(nome))
                    continue; // linha em branco

                var fornecedor = db.Fornecedores.FirstOrDefault(f => f.Nome == nome);
                if (fornecedor == null)
                {
                    naoEncontrados.Add(nome);
                    continue;
                }

                var codigoRef = string.IsNullOrWhiteSpace(linha.CodigoRef) ? null : linha.CodigoRef.Trim();
                desejados[fornecedor.Id] = codigoRef; // o mesmo fornecedor duas vezes vira uma só
            }

            var existentes = db.ProdutosFornecedores.Where(pf => pf.ProdutoId == produtoId).ToList();

            foreach (var existente in existentes)
            {
                if (desejados.TryGetValue(existente.FornecedorId, out var codigoRef))
                {
                    existente.CodigoRef = codigoRef;
                    desejados.Remove(existente.FornecedorId);
                }
                else
                {
                    db.ProdutosFornecedores.Remove(existente);
                }
            }

            foreach (var par in desejados)
            {
                db.ProdutosFornecedores.Add(new PapelariaDb.Entidades.ProdutoFornecedor
                {
                    ProdutoId = produtoId,
                    FornecedorId = par.Key,
                    CodigoRef = par.Value
                });
            }

            db.SaveChanges();
            return naoEncontrados;
        }
    }
}
