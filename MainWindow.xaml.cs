using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using PapelariaDb;

namespace Papelaria
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // Em telas menores (ou com a escala do Windows em 125%/150%), a janela de 1400x800 ficava
            // maior que a tela e a barra do topo (minimizar / maximizar / fechar) ficava escondida
            // fora da tela. Aqui o tamanho "normal" da janela nunca passa da área útil da tela.
            var areaUtil = SystemParameters.WorkArea;
            Width = System.Math.Min(Width, areaUtil.Width);
            Height = System.Math.Min(Height, areaUtil.Height);

            CarregarDadosIniciais();

            // Tela inicial: Dashboard
            MostrarDashboard();

            // "Usuários" só aparece no menu para quem é Administrador (usuário que fez login).
            BtnMenuUsuarios.Visibility = SessaoUsuario.Atual?.Perfil == PerfilUsuario.Administrador
                ? Visibility.Visible
                : Visibility.Collapsed;

            // Backup: avisa o administrador se estiver parado e faz o backup automático ao fechar.
            Loaded += (s, e) => AvisarSobreBackup();
            Closing += MainWindow_Closing;
        }

        private bool _backupAoFecharConcluido;

        private void AvisarSobreBackup()
        {
            if (SessaoUsuario.Atual?.Perfil != PerfilUsuario.Administrador)
                return;

            var aviso = BackupService.VerificarSituacao();
            if (aviso != null)
                ConfirmacaoWindow.Avisar("Backup", aviso, this);
        }

        private async void MainWindow_Closing(object sender, CancelEventArgs e)
        {
            if (_backupAoFecharConcluido)
                return;

            if (!BackupService.PrecisaBackupAutomatico())
            {
                _backupAoFecharConcluido = true;
                return;
            }

            // Segura o fechamento enquanto o backup roda (leva alguns segundos).
            e.Cancel = true;
            IsEnabled = false;
            Opacity = 0.6;
            Title = "Fazendo backup...";
            Mouse.OverrideCursor = Cursors.Wait;

            try
            {
                await Task.Run(BackupService.ExecutarBackup);
            }
            catch
            {
                // Se falhar, o erro fica gravado e o aviso aparece na próxima vez que o sistema abrir.
            }
            finally
            {
                Mouse.OverrideCursor = null;
                _backupAoFecharConcluido = true;
            }

            Close();
        }

        /// <summary>
        /// Carrega do banco (MySQL) as listas que várias telas compartilham, uma única vez,
        /// antes de qualquer tela ser aberta. Por enquanto só Produtos está migrado — as
        /// outras (Clientes, Fornecedores, Caixa etc.) ainda usam listas em memória.
        /// </summary>
        private void CarregarDadosIniciais()
        {
            // Opções de impressão salvas em Configurações (impressora padrão etc.).
            OpcoesVendasArmazenamento.Carregar();

            try
            {
                ProdutosRepositorioTemporario.CarregarDoBanco();
                ClientesRepositorioTemporario.CarregarDoBanco();
                FornecedoresRepositorioTemporario.CarregarDoBanco();
                ControleValidadeRepositorioTemporario.CarregarDoBanco();
                CaixaRepositorioTemporario.CarregarDoBanco();
                CaixasAnterioresRepositorioTemporario.CarregarDoBanco();
                ContasPagarRepositorioTemporario.CarregarDoBanco();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show(
                    "Não foi possível conectar no banco de dados. O sistema vai abrir mesmo assim, " +
                    "mas as listas de produtos e clientes vão começar vazias até a conexão ser resolvida.\n\n" +
                    $"Detalhe técnico: {ex.Message}",
                    "Erro ao conectar no banco", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnMenuDashboard_Click(object sender, RoutedEventArgs e)
        {
            MostrarDashboard();
        }

        private void MostrarDashboard()
        {
            var dashboard = new DashboardView();
            dashboard.NavegarSolicitado += Dashboard_NavegarSolicitado;
            ContentArea.Content = dashboard;
        }

        private void Dashboard_NavegarSolicitado(string destino)
        {
            if (destino != null && destino.StartsWith("RelatoriosResumo:"))
            {
                var periodo = destino.Split(':')[1];
                ContentArea.Content = new RelatoriosView(periodo);
                return;
            }

            switch (destino)
            {
                case "Vendas": ContentArea.Content = new VendasView(); break;
                case "Clientes": ContentArea.Content = new ClientesView(); break;
                case "Produtos": ContentArea.Content = new ProdutosView(); break;
                case "Fornecedores": ContentArea.Content = new FornecedoresView(); break;
                case "Estoque": ContentArea.Content = new EstoqueView(); break;
                case "EstoqueBaixo": ContentArea.Content = new EstoqueView(destacarEstoqueBaixo: true); break;
                case "Caixa": ContentArea.Content = new CaixaView(); break;
                case "ContasPagar": ContentArea.Content = new ContasPagarView(); break;
                case "Relatorios": ContentArea.Content = new RelatoriosView(); break;
            }
        }
        private void BtnMenuVendas_Click(object sender, RoutedEventArgs e)
        {
            ContentArea.Content = new VendasView();
        }
        private void BtnMenuClientes_Click(object sender, RoutedEventArgs e)
        {
            ContentArea.Content = new ClientesView();
        }
        private void BtnMenuProdutos_Click(object sender, RoutedEventArgs e)
        {
            ContentArea.Content = new ProdutosView();
        }
        private void BtnMenuFornecedores_Click(object sender, RoutedEventArgs e)
        {
            ContentArea.Content = new FornecedoresView();
        }
        private void BtnMenuEstoque_Click(object sender, RoutedEventArgs e)
        {
            ContentArea.Content = new EstoqueView();
        }
        private void BtnMenuCaixa_Click(object sender, RoutedEventArgs e)
        {
            ContentArea.Content = new CaixaView();
        }
        private void BtnMenuContasPagar_Click(object sender, RoutedEventArgs e)
        {
            ContentArea.Content = new ContasPagarView();
        }
        private void BtnMenuRelatorios_Click(object sender, RoutedEventArgs e)
        {
            ContentArea.Content = new RelatoriosView();
        }
        private void BtnMenuConfiguracoes_Click(object sender, RoutedEventArgs e)
        {
            ContentArea.Content = new ConfiguracoesView();
        }
        private void BtnMenuUsuarios_Click(object sender, RoutedEventArgs e)
        {
            ContentArea.Content = new UsuariosView();
        }
    }
}
