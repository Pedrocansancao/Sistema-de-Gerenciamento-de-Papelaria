using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Papelaria
{
    /// <summary>
    /// Janela de confirmação genérica, no visual do sistema, pra substituir o
    /// MessageBox.Show(...) padrão do Windows em ações como cancelar uma venda,
    /// excluir um produto, etc.
    /// </summary>
    public partial class ConfirmacaoWindow : Window
    {
        private ConfirmacaoWindow(string titulo, string mensagem, string textoBotaoConfirmar, bool perigo)
        {
            InitializeComponent();

            TxtTitulo.Text = titulo;
            TxtMensagem.Text = mensagem;
            BtnSim.Content = textoBotaoConfirmar;

            if (!perigo)
            {
                // Versão "neutra" (azul), pra confirmações que não são destrutivas.
                IconeFundo.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E8F3FD"));
                TxtIcone.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1296F3"));
                TxtIcone.Text = "?";
                BtnSim.Style = (Style)FindResource("BotaoPrimarioStyle");
            }
        }

        /// <summary>
        /// Mostra a janela de confirmação e retorna true se o usuário clicou em confirmar.
        /// Uso:
        /// <code>
        /// bool ok = ConfirmacaoWindow.Perguntar(
        ///     "Excluir Produto",
        ///     "Tem certeza que deseja excluir este produto? Essa ação não pode ser desfeita.",
        ///     Window.GetWindow(this),
        ///     "Sim, excluir");
        /// </code>
        /// </summary>
        /// <param name="titulo">Título mostrado ao lado do ícone.</param>
        /// <param name="mensagem">Texto explicando a ação e suas consequências.</param>
        /// <param name="owner">Janela "dona" (pra centralizar o popup em cima dela).</param>
        /// <param name="textoBotaoConfirmar">Texto do botão de confirmação (ex: "Sim, excluir").</param>
        /// <param name="perigo">true = ícone/botão vermelho (ação destrutiva); false = azul (ação neutra).</param>
        public static bool Perguntar(
            string titulo,
            string mensagem,
            Window owner,
            string textoBotaoConfirmar = "Sim, continuar",
            bool perigo = true)
        {
            var janela = new ConfirmacaoWindow(titulo, mensagem, textoBotaoConfirmar, perigo)
            {
                Owner = owner
            };

            return janela.ShowDialog() == true;
        }

        /// <summary>
        /// Mostra um aviso simples (só com botão OK), no lugar de MessageBox.Show(...).
        /// Uso:
        /// <code>
        /// ConfirmacaoWindow.Avisar(
        ///     "Não foi possível excluir",
        ///     "Esse produto foi vendido hoje — tente novamente amanhã.",
        ///     Window.GetWindow(this));
        /// </code>
        /// </summary>
        public static void Avisar(
            string titulo,
            string mensagem,
            Window owner,
            string textoBotao = "OK",
            bool perigo = true)
        {
            var janela = new ConfirmacaoWindow(titulo, mensagem, textoBotao, perigo)
            {
                Owner = owner
            };

            janela.BtnNao.Visibility = Visibility.Collapsed;
            janela.BtnSim.Margin = new Thickness(0);

            // Aviso que não é de perigo = algo que deu certo: ícone verde de "ok" no lugar do "?".
            if (!perigo)
            {
                janela.IconeFundo.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ECFDF3"));
                janela.TxtIcone.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#067647"));
                janela.TxtIcone.Text = "✔";
            }

            janela.ShowDialog();
        }

        private void BtnSim_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }

        private void BtnNao_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
                DialogResult = false;
        }
    }
}
