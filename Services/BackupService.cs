using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace PapelariaDb
{
    /// <summary>Configurações do backup, salvas em %AppData%\Papelaria\backup.json.</summary>
    public class BackupConfig
    {
        public string? Pasta { get; set; }
        public bool AutomaticoAoFechar { get; set; } = true;
        public int DiasManter { get; set; } = 30;
        public DateTime? UltimoBackup { get; set; }
        public string? UltimoErro { get; set; }
        public string? CaminhoMysqldump { get; set; }
    }

    public class BackupResultado
    {
        public bool Sucesso { get; set; }
        public string Mensagem { get; set; } = "";
    }

    /// <summary>
    /// Faz o backup do banco com o mysqldump, compacta em .zip e grava na pasta escolhida
    /// (que deve ser uma pasta sincronizada com a nuvem: Google Drive, OneDrive...).
    /// </summary>
    public static class BackupService
    {
        private static readonly string PastaConfig =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Papelaria");

        private static readonly string ArquivoConfig = Path.Combine(PastaConfig, "backup.json");

        // ===================== CONFIGURAÇÃO =====================

        public static BackupConfig CarregarConfig()
        {
            try
            {
                if (File.Exists(ArquivoConfig))
                    return JsonSerializer.Deserialize<BackupConfig>(File.ReadAllText(ArquivoConfig)) ?? new BackupConfig();
            }
            catch { /* arquivo corrompido: volta ao padrão */ }

            return new BackupConfig();
        }

        public static void SalvarConfig(BackupConfig config)
        {
            Directory.CreateDirectory(PastaConfig);
            File.WriteAllText(ArquivoConfig,
                JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true }));
        }

        /// <summary>Procura no computador pastas de nuvem já instaladas (OneDrive, Google Drive, Dropbox).</summary>
        public static List<(string Nome, string Caminho)> DetectarPastasNuvem()
        {
            var lista = new List<(string Nome, string Caminho)>();
            const string subpasta = "Backups Papelaria";

            // OneDrive
            foreach (var variavel in new[] { "OneDrive", "OneDriveConsumer" })
            {
                var pasta = Environment.GetEnvironmentVariable(variavel);
                if (!string.IsNullOrWhiteSpace(pasta) && Directory.Exists(pasta))
                {
                    lista.Add(("OneDrive", Path.Combine(pasta, subpasta)));
                    break;
                }
            }

            // Google Drive para computador (unidade virtual, ex: G:\Meu Drive)
            try
            {
                foreach (var unidade in DriveInfo.GetDrives())
                {
                    if (!unidade.IsReady) continue;
                    foreach (var nome in new[] { "Meu Drive", "My Drive" })
                    {
                        var pasta = Path.Combine(unidade.RootDirectory.FullName, nome);
                        if (Directory.Exists(pasta))
                            lista.Add(("Google Drive", Path.Combine(pasta, subpasta)));
                    }
                }
            }
            catch { }

            // Pastas na área do usuário (Google Drive em modo "espelhar", Dropbox)
            var perfil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (var (nome, pasta) in new[]
            {
                ("Google Drive", "Google Drive"),
                ("Google Drive", "Meu Drive"),
                ("Dropbox", "Dropbox")
            })
            {
                var completo = Path.Combine(perfil, pasta);
                if (Directory.Exists(completo))
                    lista.Add((nome, Path.Combine(completo, subpasta)));
            }

            return lista.DistinctBy(x => x.Caminho).ToList();
        }

        // ===================== BACKUP =====================

        public static BackupResultado ExecutarBackup()
        {
            var config = CarregarConfig();

            try
            {
                if (string.IsNullOrWhiteSpace(config.Pasta))
                    return Falha(config, "Escolha a pasta dos backups antes de continuar.");

                Directory.CreateDirectory(config.Pasta);

                var mysqldump = LocalizarMysqldump(config)
                    ?? throw new InvalidOperationException(
                        "Não encontrei o programa mysqldump.exe. Ele vem junto com o MySQL, na pasta \"bin\".");

                var conexao = ObterConexao();

                var nomeBase = $"papelaria_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}";
                var temp = Path.Combine(Path.GetTempPath(), "PapelariaBackup_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(temp);

                string destino;
                long tamanho;

                try
                {
                    var arquivoSql = Path.Combine(temp, nomeBase + ".sql");
                    GerarDump(mysqldump, conexao, arquivoSql);

                    if (!DumpCompleto(arquivoSql))
                        throw new InvalidOperationException("O arquivo de backup saiu incompleto. Tente de novo.");

                    var zipTemporario = Path.Combine(temp, nomeBase + ".zip");
                    using (var zip = ZipFile.Open(zipTemporario, ZipArchiveMode.Create))
                        zip.CreateEntryFromFile(arquivoSql, nomeBase + ".sql", CompressionLevel.Optimal);

                    // Só copia pra pasta da nuvem depois de pronto, assim ela nunca sincroniza um arquivo pela metade.
                    destino = Path.Combine(config.Pasta, nomeBase + ".zip");
                    File.Copy(zipTemporario, destino, overwrite: false);

                    tamanho = new FileInfo(destino).Length;
                    if (tamanho != new FileInfo(zipTemporario).Length)
                        throw new IOException("O arquivo copiado para a pasta de backup está diferente do original.");
                }
                finally
                {
                    try { Directory.Delete(temp, true); } catch { }
                }

                LimparAntigos(config);

                config = CarregarConfig();
                config.UltimoBackup = DateTime.Now;
                config.UltimoErro = null;
                SalvarConfig(config);

                return new BackupResultado
                {
                    Sucesso = true,
                    Mensagem = $"Backup concluído: {Path.GetFileName(destino)} ({FormatarTamanho(tamanho)}).\n" +
                               "Confira se o programa da nuvem está sincronizando essa pasta."
                };
            }
            catch (Exception ex)
            {
                return Falha(config, ex.InnerException?.Message ?? ex.Message);
            }
        }

        /// <summary>
        /// Usado ao fechar o sistema: faz backup toda vez que o sistema fecha (se estiver ligado e configurado).
        /// Só pula se o último backup foi feito há menos de 2 minutos (ex: acabou de clicar em "Fazer backup agora").
        /// </summary>
        public static bool PrecisaBackupAutomatico()
        {
            var config = CarregarConfig();
            if (!config.AutomaticoAoFechar || string.IsNullOrWhiteSpace(config.Pasta))
                return false;

            if (config.UltimoBackup != null && config.UltimoErro == null &&
                (DateTime.Now - config.UltimoBackup.Value).TotalMinutes < 2)
                return false;

            return true;
        }

        /// <summary>Mensagem de alerta para mostrar ao administrador quando o backup está parado ou com problema (null = tudo certo).</summary>
        public static string? VerificarSituacao()
        {
            var config = CarregarConfig();

            if (string.IsNullOrWhiteSpace(config.Pasta))
                return "O backup ainda não foi configurado. Vá em Configurações > Backup e escolha a pasta da nuvem. " +
                       "Sem backup, se o computador estragar ou for roubado, os dados da loja são perdidos.";

            if (!string.IsNullOrWhiteSpace(config.UltimoErro))
                return "O último backup falhou: " + config.UltimoErro + "\n\nVá em Configurações > Backup para tentar de novo.";

            if (config.UltimoBackup == null)
                return "Nenhum backup foi feito ainda. Vá em Configurações > Backup e clique em \"Fazer backup agora\".";

            var dias = (DateTime.Now - config.UltimoBackup.Value).TotalDays;
            if (dias > 3)
                return $"Faz {(int)dias} dias que não é feito backup. Abra Configurações > Backup e confira.";

            return null;
        }

        // ===================== INTERNOS =====================

        private static BackupResultado Falha(BackupConfig config, string mensagem)
        {
            try
            {
                config.UltimoErro = mensagem;
                SalvarConfig(config);
            }
            catch { }

            return new BackupResultado { Sucesso = false, Mensagem = mensagem };
        }

        private static MySqlConnectionStringBuilder ObterConexao()
        {
            using var db = new PapelariaContext();
            var texto = db.Database.GetConnectionString()
                ?? throw new InvalidOperationException("Não consegui ler a conexão com o banco de dados.");
            return new MySqlConnectionStringBuilder(texto);
        }

        private static string? LocalizarMysqldump(BackupConfig config)
        {
            var candidatos = new List<string>();

            if (!string.IsNullOrWhiteSpace(config.CaminhoMysqldump))
                candidatos.Add(config.CaminhoMysqldump);

            var raizes = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                @"C:\Program Files"
            }.Distinct();

            foreach (var raiz in raizes)
            {
                var pastaMySql = Path.Combine(raiz, "MySQL");
                if (!Directory.Exists(pastaMySql)) continue;

                foreach (var versao in Directory.GetDirectories(pastaMySql, "MySQL Server*")
                                                .OrderByDescending(x => x))
                    candidatos.Add(Path.Combine(versao, "bin", "mysqldump.exe"));
            }

            candidatos.Add(@"C:\xampp\mysql\bin\mysqldump.exe");

            return candidatos.FirstOrDefault(File.Exists);
        }

        private static string Escapar(string valor) => valor.Replace("\\", "\\\\").Replace("\"", "\\\"");

        private static void GerarDump(string mysqldump, MySqlConnectionStringBuilder conexao, string arquivoSql)
        {
            // A senha vai num arquivo temporário (apagado no final), e não na linha de comando,
            // pra não ficar visível na lista de processos do Windows.
            var credenciais = Path.Combine(Path.GetTempPath(), "pp_" + Guid.NewGuid().ToString("N") + ".cnf");

            try
            {
                var host = string.IsNullOrWhiteSpace(conexao.Server) ? "127.0.0.1" : conexao.Server;
                var porta = conexao.Port == 0 ? 3306 : conexao.Port;

                File.WriteAllText(credenciais,
                    "[client]\n" +
                    $"user=\"{Escapar(conexao.UserID)}\"\n" +
                    $"password=\"{Escapar(conexao.Password)}\"\n" +
                    $"host=\"{Escapar(host)}\"\n" +
                    $"port={porta}\n");

                var info = new ProcessStartInfo(mysqldump)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true,
                    StandardErrorEncoding = Encoding.UTF8
                };

                // --defaults-extra-file precisa ser o primeiro argumento.
                info.ArgumentList.Add("--defaults-extra-file=" + credenciais);
                info.ArgumentList.Add("--single-transaction");
                info.ArgumentList.Add("--no-tablespaces");
                info.ArgumentList.Add("--default-character-set=utf8mb4");
                info.ArgumentList.Add("--result-file=" + arquivoSql);
                info.ArgumentList.Add("--databases");
                info.ArgumentList.Add(conexao.Database);

                using var processo = Process.Start(info)
                    ?? throw new InvalidOperationException("Não foi possível iniciar o mysqldump.");

                var erro = processo.StandardError.ReadToEndAsync();
                var saida = processo.StandardOutput.ReadToEndAsync();

                if (!processo.WaitForExit(5 * 60 * 1000))
                {
                    try { processo.Kill(true); } catch { }
                    throw new TimeoutException("O backup demorou demais e foi cancelado.");
                }

                if (processo.ExitCode != 0)
                    throw new InvalidOperationException("O mysqldump falhou: " + erro.Result.Trim());
            }
            finally
            {
                try { File.Delete(credenciais); } catch { }
            }
        }

        /// <summary>O mysqldump escreve "Dump completed" na última linha quando termina direito.</summary>
        private static bool DumpCompleto(string arquivo)
        {
            if (!File.Exists(arquivo)) return false;

            using var fs = File.OpenRead(arquivo);
            if (fs.Length == 0) return false;

            var tamanho = (int)Math.Min(512, fs.Length);
            fs.Seek(-tamanho, SeekOrigin.End);

            var buffer = new byte[tamanho];
            var lido = 0;
            while (lido < tamanho)
            {
                var n = fs.Read(buffer, lido, tamanho - lido);
                if (n <= 0) break;
                lido += n;
            }

            return Encoding.UTF8.GetString(buffer, 0, lido).Contains("Dump completed");
        }

        /// <summary>
        /// Apaga backups com mais de DiasManter dias (padrão 30), mas sempre mantém os 7 mais recentes.
        /// Como agora há um backup a cada fechamento, também limita o total a 200 arquivos.
        /// </summary>
        private static void LimparAntigos(BackupConfig config)
        {
            try
            {
                var limite = DateTime.Now.AddDays(-Math.Max(7, config.DiasManter));

                var arquivos = new DirectoryInfo(config.Pasta!)
                    .GetFiles("papelaria_*.zip")
                    .OrderByDescending(f => f.CreationTime)
                    .ToList();

                foreach (var arquivo in arquivos.Skip(7).Where(f => f.CreationTime < limite))
                    arquivo.Delete();

                foreach (var arquivo in arquivos.Skip(200))
                    if (arquivo.Exists) arquivo.Delete();
            }
            catch { /* limpar é opcional: não pode derrubar o backup */ }
        }

        private static string FormatarTamanho(long bytes) =>
            bytes >= 1024 * 1024 ? $"{bytes / 1024d / 1024d:F1} MB" : $"{Math.Max(1, bytes / 1024)} KB";
    }
}
