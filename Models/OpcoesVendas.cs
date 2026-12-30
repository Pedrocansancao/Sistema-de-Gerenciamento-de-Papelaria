namespace Papelaria
{
    /// <summary>
    /// Guarda as opções de impressão de vendas em memória.
    /// TODO: substituir por uma tabela de configurações no MySQL (ou um arquivo de
    /// configuração local), já que essas opções devem persistir entre execuções do programa.
    /// </summary>
    public static class OpcoesVendasRepositorioTemporario
    {
        public static bool ImprimirVenda { get; set; } = true;
        public static string Impressora { get; set; } = "";
    }
}
