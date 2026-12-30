using System;
using System.IO;
using System.Text.Json;

namespace Papelaria
{
    /// <summary>
    /// Guarda as "Opções para Vendas" (imprimir venda e a impressora escolhida) num
    /// arquivo deste computador, pra elas continuarem valendo depois de fechar e abrir o sistema.
    /// Fica em  %AppData%\Papelaria\opcoes-vendas.json  — um arquivo por computador, o que faz sentido,
    /// já que a impressora escolhida é daquela máquina.
    /// </summary>
    public static class OpcoesVendasArmazenamento
    {
        private class Dados
        {
            public bool ImprimirVenda { get; set; }
            public string Impressora { get; set; } = "";
        }

        private static string Caminho => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Papelaria",
            "opcoes-vendas.json");

        /// <summary>Lê o arquivo (se existir) e preenche OpcoesVendasRepositorioTemporario. Chamado ao abrir o sistema.</summary>
        public static void Carregar()
        {
            try
            {
                if (!File.Exists(Caminho))
                    return;

                var dados = JsonSerializer.Deserialize<Dados>(File.ReadAllText(Caminho));
                if (dados == null)
                    return;

                OpcoesVendasRepositorioTemporario.ImprimirVenda = dados.ImprimirVenda;
                OpcoesVendasRepositorioTemporario.Impressora = dados.Impressora ?? "";
            }
            catch (Exception ex)
            {
                // Arquivo corrompido ou sem permissão: segue com os valores padrão.
                System.Diagnostics.Debug.WriteLine("Opções de vendas: falha ao carregar: " + ex);
            }
        }

        /// <summary>Grava as opções atuais no arquivo. Retorna false se não conseguiu gravar.</summary>
        public static bool Salvar()
        {
            try
            {
                var dados = new Dados
                {
                    ImprimirVenda = OpcoesVendasRepositorioTemporario.ImprimirVenda,
                    Impressora = OpcoesVendasRepositorioTemporario.Impressora ?? ""
                };

                Directory.CreateDirectory(Path.GetDirectoryName(Caminho)!);

                File.WriteAllText(Caminho, JsonSerializer.Serialize(dados, new JsonSerializerOptions { WriteIndented = true }));
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Opções de vendas: falha ao salvar: " + ex);
                return false;
            }
        }
    }
}
