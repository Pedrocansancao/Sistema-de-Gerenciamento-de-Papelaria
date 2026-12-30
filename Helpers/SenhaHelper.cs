using System;
using System.Linq;
using System.Security.Cryptography;

namespace PapelariaDb
{
    public static class SenhaHelper
    {
        /// <summary>Recomendação atual para PBKDF2-SHA256. Senhas antigas (100 mil) continuam funcionando e são atualizadas no próximo login.</summary>
        private const int Iteracoes = 600_000;

        public static string Hash(string senha)
        {
            var salt = RandomNumberGenerator.GetBytes(16);
            var hash = Rfc2898DeriveBytes.Pbkdf2(senha, salt, Iteracoes, HashAlgorithmName.SHA256, 32);
            return $"PBKDF2${Iteracoes}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        public static bool Verificar(string senha, string? armazenada)
        {
            if (string.IsNullOrEmpty(armazenada)) return false;
            var p = armazenada.Split('$');
            if (p.Length != 4) return false;

            var salt = Convert.FromBase64String(p[2]);
            var esperado = Convert.FromBase64String(p[3]);
            var calculado = Rfc2898DeriveBytes.Pbkdf2(senha, salt, int.Parse(p[1]), HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(calculado, esperado);
        }

        /// <summary>True se o hash foi gerado com menos iterações que o padrão atual (precisa ser refeito).</summary>
        public static bool PrecisaAtualizar(string? armazenada)
        {
            if (string.IsNullOrEmpty(armazenada)) return false;
            var p = armazenada.Split('$');
            return p.Length == 4 && int.TryParse(p[1], out var iteracoes) && iteracoes < Iteracoes;
        }

        public static string GerarTemporaria(int tamanho = 8)
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
            return new string(Enumerable.Range(0, tamanho)
                .Select(_ => chars[RandomNumberGenerator.GetInt32(chars.Length)]).ToArray());
        }
    }
}
