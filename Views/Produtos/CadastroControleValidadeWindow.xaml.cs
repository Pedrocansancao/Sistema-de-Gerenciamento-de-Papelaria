using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Papelaria
{
    public partial class CadastroControleValidadeWindow : Window
    {
        private readonly Produto _produto;
        private readonly ControleValidade _itemEditando;

        public ControleValidade ItemCriado { get; private set; }

        private const string PlaceholderValidade = "__/__/____";

        /// <param name="produto">Produto já escolhido na tela de seleção — obrigatório.</param>
        public CadastroControleValidadeWindow(Produto produto)
        {
            InitializeComponent();

            _produto = produto;
            TxtNomeProduto.Text = produto?.Nome ?? string.Empty;

            Loaded += (s, e) =>
            {
                TxtValidade.Focus();
            };
        }

        /// <summary>Construtor usado para EDITAR a validade de um item já cadastrado.</summary>
        public CadastroControleValidadeWindow(ControleValidade itemExistente)
        {
            InitializeComponent();

            _itemEditando = itemExistente;
            TxtNomeProduto.Text = itemExistente.ProdutoNome;
            TxtValidade.Text = itemExistente.Validade.ToString("dd/MM/yyyy");
            TxtValidade.Foreground = System.Windows.Media.Brushes.Black;
            AtualizarAviso();

            Loaded += (s, e) => TxtValidade.Focus();
        }

        // ===================== MÁSCARA DE DATA =====================

        private void TxtValidade_GotFocus(object sender, RoutedEventArgs e)
        {
            if (TxtValidade.Text == PlaceholderValidade)
            {
                TxtValidade.Text = string.Empty;
                TxtValidade.Foreground = System.Windows.Media.Brushes.Black;
            }
        }

        private void TxtValidade_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtValidade.Text))
            {
                TxtValidade.Text = PlaceholderValidade;
                TxtValidade.Foreground = System.Windows.Media.Brushes.Gray;
            }
        }

        private void TxtValidade_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }

        private void TxtValidade_TextChanged(object sender, TextChangedEventArgs e)
        {
            AtualizarAviso();

            if (TxtValidade.Text == PlaceholderValidade)
                return;

            var digitos = new string(TxtValidade.Text.Where(char.IsDigit).ToArray());

            if (digitos.Length > 8)
                digitos = digitos.Substring(0, 8);

            var grupos = new[] { 2, 2, 4 };
            var sb = new StringBuilder();
            var pos = 0;

            for (var i = 0; i < grupos.Length && pos < digitos.Length; i++)
            {
                var tamanho = Math.Min(grupos[i], digitos.Length - pos);

                if (i > 0)
                    sb.Append('/');

                sb.Append(digitos.Substring(pos, tamanho));
                pos += tamanho;
            }

            var textoFormatado = sb.ToString();

            if (TxtValidade.Text != textoFormatado)
            {
                TxtValidade.Text = textoFormatado;
                TxtValidade.CaretIndex = TxtValidade.Text.Length;
            }
        }

        /// <summary>Mostra, enquanto se digita, quanto falta para vencer.</summary>
        private void AtualizarAviso()
        {
            if (PainelAviso == null)
                return;

            if (!DateTime.TryParseExact(TxtValidade.Text, "dd/MM/yyyy", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var data))
            {
                PainelAviso.Visibility = Visibility.Collapsed;
                return;
            }

            var item = new ControleValidade { Validade = data };
            var cores = item.Situacao == "Vencido" ? ("#FEF2F2", "#B91C1C")
                      : item.Situacao == "Vence em breve" ? ("#FFF7E6", "#B45309")
                      : ("#ECFDF3", "#067647");
            var conversor = new System.Windows.Media.BrushConverter();

            PainelAviso.Background = (System.Windows.Media.Brush)conversor.ConvertFromString(cores.Item1);
            TxtAviso.Foreground = (System.Windows.Media.Brush)conversor.ConvertFromString(cores.Item2);
            TxtAviso.Text = $"{item.Situacao}  •  {item.PrazoExibicao}";
            PainelAviso.Visibility = Visibility.Visible;
        }

        // ===================== SALVAR / CANCELAR =====================

        private void BtnSalvar_Click(object sender, RoutedEventArgs e)
        {
            if (!DateTime.TryParseExact(TxtValidade.Text, "dd/MM/yyyy", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var validade))
            {
                ConfirmacaoWindow.Avisar("Atenção", "Informe uma data de validade válida.", this);
                TxtValidade.Focus();
                return;
            }

            if (_itemEditando != null)
            {
                _itemEditando.Validade = validade;
                ItemCriado = _itemEditando;
            }
            else
            {
                ItemCriado = new ControleValidade
                {
                    ProdutoNome = _produto?.Nome,
                    Codigo = _produto?.Codigo,
                    Validade = validade
                };
            }

            DialogResult = true;
            Close();
        }

        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F2)
                BtnSalvar_Click(sender, e);
            else if (e.Key == Key.Escape)
                BtnCancelar_Click(sender, e);
        }
    }
}
