using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using PapelariaDb;

namespace Papelaria
{
    public partial class ConfiguracoesView : UserControl
    {
        public ConfiguracoesView()
        {
            InitializeComponent();

            // Backup: só o Administrador mexe nisso.
            CartaoBackup.Visibility = SessaoUsuario.Atual?.Perfil == PerfilUsuario.Administrador
                ? Visibility.Visible
                : Visibility.Collapsed;

            CarregarPerfil();
            CarregarOpcoesVendas();
        }

        // ===================== PERFIL DO USUÁRIO =====================

        private void CarregarPerfil()
        {
            var usuario = SessaoUsuario.Atual;

            if (usuario == null) return;

            TxtNomeUsuario.Text = usuario.Nome;
            TxtPerfilUsuario.Text = usuario.PerfilExibicao;
            TxtCampoNome.Text = usuario.Nome;
            TxtCampoLogin.Text = usuario.Login;
            TxtIniciais.Text = usuario.Nome.Length > 0 ? usuario.Nome.Substring(0, 1).ToUpper() : "?";
        }

        private void BtnSalvarPerfil_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtCampoNome.Text))
            {
                ConfirmacaoWindow.Avisar("Atenção", "Informe um nome de exibição.", Window.GetWindow(this));
                TxtCampoNome.Focus();
                return;
            }

            var novoNome = TxtCampoNome.Text.Trim();
            var usuario = SessaoUsuario.Atual;

            if (usuario != null)
            {
                try
                {
                    using var db = new PapelariaContext();
                    var noBanco = db.Usuarios.Find(usuario.Id);
                    if (noBanco != null)
                    {
                        noBanco.Nome = novoNome;
                        db.SaveChanges();
                    }
                    usuario.Nome = novoNome;
                }
                catch (Exception ex)
                {
                    ConfirmacaoWindow.Avisar("Erro", "Não foi possível salvar o perfil:\n" + (ex.InnerException?.Message ?? ex.Message), Window.GetWindow(this));
                    return;
                }
            }

            TxtNomeUsuario.Text = novoNome;
            TxtIniciais.Text = novoNome.Substring(0, 1).ToUpper();

            ConfirmacaoWindow.Avisar("Configurações", "Perfil atualizado com sucesso.", Window.GetWindow(this), "OK", perigo: false);
        }

        private void BtnBackup_Click(object sender, RoutedEventArgs e)
        {
            new BackupWindow { Owner = Window.GetWindow(this) }.ShowDialog();
        }

        private void BtnImportar_Click(object sender, RoutedEventArgs e)
        {
            var escolha = new Microsoft.Win32.OpenFileDialog { Filter = "Planilha do Excel|*.xls;*.xlsx" };
            if (escolha.ShowDialog() != true)
                return;

            var janela = Window.GetWindow(this);
            if (!ConfirmacaoWindow.Perguntar("Importar produtos",
                    "Importar os produtos desta planilha? Pode levar alguns minutos.", janela, "Sim, importar", perigo: false))
                return;

            try
            {
                System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
                var r = ImportadorProdutos.Importar(escolha.FileName);
                System.Windows.Input.Mouse.OverrideCursor = null;

                ConfirmacaoWindow.Avisar("Importação concluída",
                    $"Produtos: {r.Produtos}\nFornecedores novos: {r.Fornecedores}\nCódigos trocados: {r.CodigosTrocados}\n\n" +
                    $"Relatório: {r.Relatorio}\n\nFeche e abra o sistema para ver os produtos.",
                    janela, "OK", perigo: false);
            }
            catch (Exception ex)
            {
                System.Windows.Input.Mouse.OverrideCursor = null;
                ConfirmacaoWindow.Avisar("Erro na importação", ex.InnerException?.Message ?? ex.Message, janela);
            }
        }

        private void BtnSair_Click(object sender, RoutedEventArgs e)
        {
            var confirmado = ConfirmacaoWindow.Perguntar(
                "Sair da Conta",
                "Deseja realmente sair da conta?",
                Window.GetWindow(this),
                "Sim, sair",
                perigo: false);

            if (!confirmado) return;

            SessaoUsuario.Atual = null;

            // Volta para a tela de login.
            var login = new LoginWindow();
            login.Show();

            Window.GetWindow(this)?.Close();
        }

        // ===================== OPÇÕES PARA VENDAS =====================

        private void CarregarOpcoesVendas()
        {
            // Lista as impressoras que estão realmente instaladas/conectadas neste computador.
            // O primeiro item continua sendo "Impressora Padrão do Windows" (usa a que o Windows definir).
            CmbImpressora.Items.Clear();
            CmbImpressora.Items.Add("Impressora Padrão do Windows");

            foreach (var nome in ListarImpressorasInstaladas())
                CmbImpressora.Items.Add(nome);

            ChkImprimirVenda.IsChecked = OpcoesVendasRepositorioTemporario.ImprimirVenda;

            var impressoraSalva = OpcoesVendasRepositorioTemporario.Impressora;
            CmbImpressora.SelectedIndex = string.IsNullOrEmpty(impressoraSalva) || !CmbImpressora.Items.Contains(impressoraSalva)
                ? 0
                : CmbImpressora.Items.IndexOf(impressoraSalva);

            AtualizarEstadoImpressora();
        }

        /// <summary>Nomes das impressoras do Windows (locais e de rede), em ordem alfabética.</summary>
        private static List<string> ListarImpressorasInstaladas()
        {
            try
            {
                using var servidor = new System.Printing.LocalPrintServer();

                var filas = servidor.GetPrintQueues(new[]
                {
                    System.Printing.EnumeratedPrintQueueTypes.Local,
                    System.Printing.EnumeratedPrintQueueTypes.Connections
                });

                return filas
                    .Select(fila => fila.FullName)
                    .Where(nome => !string.IsNullOrWhiteSpace(nome))
                    .Distinct()
                    .OrderBy(nome => nome, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Configurações: falha ao listar impressoras: " + ex);
                return new List<string>();
            }
        }

        private void ChkImprimirVenda_Changed(object sender, RoutedEventArgs e)
        {
            AtualizarEstadoImpressora();
        }

        private void AtualizarEstadoImpressora()
        {
            var imprimirVendaAtivo = ChkImprimirVenda.IsChecked == true;

            CmbImpressora.IsEnabled = imprimirVendaAtivo;
        }

        private void BtnSalvarOpcoes_Click(object sender, RoutedEventArgs e)
        {
            OpcoesVendasRepositorioTemporario.ImprimirVenda = ChkImprimirVenda.IsChecked == true;
            OpcoesVendasRepositorioTemporario.Impressora = CmbImpressora.SelectedItem as string ?? "";

            // Grava num arquivo deste computador, pra as opções (e a impressora) valerem depois de fechar o sistema.
            if (!OpcoesVendasArmazenamento.Salvar())
            {
                ConfirmacaoWindow.Avisar(
                    "Configurações",
                    "As opções valem até fechar o sistema, mas não foi possível gravá-las no computador. Verifique as permissões da pasta do usuário.",
                    Window.GetWindow(this));
                return;
            }

            ConfirmacaoWindow.Avisar("Configurações", "Opções de vendas salvas com sucesso.", Window.GetWindow(this), "OK", perigo: false);
        }
    }
}
