using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using PapelariaDb;

namespace Papelaria
{
    /// <summary>Uma linha da lista "Custo dos produtos" na tela de desconto.</summary>
    public class DescontoLinhaCusto
    {
        public string Nome { get; set; }
        public string QuantidadeTexto { get; set; }
        public string ValorUnitarioTexto { get; set; }
        public string CustoUnitarioTexto { get; set; }
        public string CustoTotalTexto { get; set; }
    }

    public partial class DescontoWindow : Window
    {
        private readonly List<ItemVenda> _itens;
        private decimal _custoTotal;
        private bool _erroAoCarregarCusto;
        private decimal _subtotal;
        private decimal _descontoInicial;
        private bool _atualizandoInternamente;

        // Buscados manualmente via FindName no Loaded, em vez de depender
        // da conexão automática do x:Name (que estava vindo nula nesse projeto).
        private TextBox _txtSubtotal;
        private TextBox _txtDesconto;
        private TextBox _txtPercentual;
        private TextBox _txtTotalFinal;

        // Controles da área de custo (também buscados via FindName no Loaded).
        private ItemsControl _listaCustos;
        private StackPanel _painelCustos;
        private TextBlock _txtCustoTotal;
        private TextBlock _txtLucro;
        private Border _bordaAvisoCusto;
        private TextBlock _txtAvisoCusto;

        /// <summary>Valor do desconto em R$, disponível depois que a janela fecha com Salvar.</summary>
        public decimal DescontoAplicado { get; private set; }

        /// <summary>Total final (subtotal - desconto), já calculado.</summary>
        public decimal TotalFinal { get; private set; }

        public DescontoWindow(decimal subtotal, decimal descontoAtual = 0, IEnumerable<ItemVenda> itens = null)
        {
            InitializeComponent();

            _itens = itens?.ToList() ?? new List<ItemVenda>();

            _subtotal = subtotal;
            _descontoInicial = descontoAtual;

            Loaded += DescontoWindow_Loaded;
        }

        private void DescontoWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Busca os controles manualmente pelo nome, em vez de usar o campo
            // gerado automaticamente (que estava chegando nulo nesse projeto).
            _txtSubtotal = (TextBox)FindName("TxtSubtotal");
            _txtDesconto = (TextBox)FindName("TxtDesconto");
            _txtPercentual = (TextBox)FindName("TxtPercentual");
            _txtTotalFinal = (TextBox)FindName("TxtTotalFinal");

            if (_txtSubtotal == null || _txtDesconto == null || _txtPercentual == null || _txtTotalFinal == null)
            {
                MessageBox.Show(
                    "Não foi possível localizar um dos campos da tela de Desconto.\n\n" +
                    "TxtSubtotal: " + (_txtSubtotal == null ? "NÃO encontrado" : "ok") + "\n" +
                    "TxtDesconto: " + (_txtDesconto == null ? "NÃO encontrado" : "ok") + "\n" +
                    "TxtPercentual: " + (_txtPercentual == null ? "NÃO encontrado" : "ok") + "\n" +
                    "TxtTotalFinal: " + (_txtTotalFinal == null ? "NÃO encontrado" : "ok"),
                    "Diagnóstico", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            _listaCustos = FindName("ListaCustos") as ItemsControl;
            _painelCustos = FindName("PainelCustos") as StackPanel;
            _txtCustoTotal = FindName("TxtCustoTotal") as TextBlock;
            _txtLucro = FindName("TxtLucro") as TextBlock;
            _bordaAvisoCusto = FindName("BordaAvisoCusto") as Border;
            _txtAvisoCusto = FindName("TxtAvisoCusto") as TextBlock;

            CarregarCustos();

            _atualizandoInternamente = true;

            _txtSubtotal.Text = _subtotal.ToString("C2");
            _txtDesconto.Text = _descontoInicial.ToString("F2", CultureInfo.InvariantCulture);

            AtualizarPercentualAPartirDoDesconto();
            AtualizarTotalFinal();

            _atualizandoInternamente = false;

            _txtDesconto.Focus();
            _txtDesconto.SelectAll();
        }

        // ===================== CUSTO DOS PRODUTOS =====================

        /// <summary>Busca no banco o preço de custo de cada produto da venda e monta a lista.</summary>
        private void CarregarCustos()
        {
            if (_painelCustos == null)
                return;

            _custoTotal = 0m;

            if (_itens.Count == 0)
            {
                _painelCustos.Visibility = Visibility.Collapsed;
                return;
            }

            var custos = new Dictionary<int, decimal>();

            try
            {
                using var db = new PapelariaContext();
                var ids = _itens.Select(i => i.ProdutoId).Distinct().ToList();

                custos = db.Produtos
                    .IgnoreQueryFilters()
                    .Where(p => ids.Contains(p.Id))
                    .Select(p => new { p.Id, p.PrecoCusto })
                    .ToDictionary(x => x.Id, x => x.PrecoCusto);
            }
            catch (Exception ex)
            {
                _erroAoCarregarCusto = true;
                System.Diagnostics.Debug.WriteLine("Desconto: falha ao carregar custos: " + ex);
            }

            var linhas = new List<DescontoLinhaCusto>();

            foreach (var item in _itens)
            {
                custos.TryGetValue(item.ProdutoId, out var custoUnitario);
                var custoLinha = custoUnitario * item.Quantidade;
                _custoTotal += custoLinha;

                linhas.Add(new DescontoLinhaCusto
                {
                    Nome = item.Nome,
                    QuantidadeTexto = item.Quantidade.ToString(),
                    ValorUnitarioTexto = item.ValorUnitario.ToString("C2"),
                    CustoUnitarioTexto = custoUnitario.ToString("C2"),
                    CustoTotalTexto = custoLinha.ToString("C2")
                });
            }

            if (_listaCustos != null)
                _listaCustos.ItemsSource = linhas;

            if (_txtCustoTotal != null)
                _txtCustoTotal.Text = _custoTotal.ToString("C2");
        }

        /// <summary>Atualiza o lucro estimado e avisa se o total final ficou abaixo do custo.</summary>
        private void AtualizarResumoCusto(decimal totalFinal)
        {
            if (_painelCustos == null || _itens.Count == 0 || _txtLucro == null)
                return;

            var lucro = totalFinal - _custoTotal;
            _txtLucro.Text = lucro.ToString("C2");

            var abaixoDoCusto = lucro < 0;
            var cor = abaixoDoCusto ? "#B91C1C" : "#15803D";
            _txtLucro.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(cor));

            if (_bordaAvisoCusto == null || _txtAvisoCusto == null)
                return;

            if (_erroAoCarregarCusto)
            {
                _txtAvisoCusto.Text = "Não foi possível carregar o custo dos produtos. Os valores de custo podem estar incorretos.";
                _bordaAvisoCusto.Visibility = Visibility.Visible;
            }
            else if (abaixoDoCusto)
            {
                _txtAvisoCusto.Text = "Atenção: com esse desconto, a venda fica abaixo do custo dos produtos (prejuízo de "
                                      + Math.Abs(lucro).ToString("C2") + ").";
                _bordaAvisoCusto.Visibility = Visibility.Visible;
            }
            else
            {
                _bordaAvisoCusto.Visibility = Visibility.Collapsed;
            }
        }

        // ===================== CÁLCULOS =====================

        private void TxtDesconto_GotFocus(object sender, RoutedEventArgs e)
        {
            (sender as TextBox)?.SelectAll();
        }

        private void TxtPercentual_GotFocus(object sender, RoutedEventArgs e)
        {
            (sender as TextBox)?.SelectAll();
        }

        private void TxtDesconto_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_atualizandoInternamente || _txtPercentual == null)
                return;

            _atualizandoInternamente = true;
            AtualizarPercentualAPartirDoDesconto();
            AtualizarTotalFinal();
            _atualizandoInternamente = false;
        }

        private void TxtPercentual_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_atualizandoInternamente || _txtDesconto == null)
                return;

            _atualizandoInternamente = true;
            AtualizarDescontoAPartirDoPercentual();
            AtualizarTotalFinal();
            _atualizandoInternamente = false;
        }

        /// <summary>Lê um número digitado, aceitando "0,50" (vírgula, pt-BR) e "0.50" (ponto).</summary>
        private static decimal LerNumero(string texto)
        {
            texto = (texto ?? "").Replace("R$", "").Replace("%", "").Trim();
            if (texto.Length == 0) return 0m;

            var cultura = texto.Contains(',')
                ? CultureInfo.GetCultureInfo("pt-BR")
                : CultureInfo.InvariantCulture;

            return decimal.TryParse(texto, NumberStyles.Number, cultura, out var valor) ? valor : 0m;
        }

        private decimal LerDesconto() => LerNumero(_txtDesconto.Text);

        private decimal LerPercentual() => LerNumero(_txtPercentual.Text);

        private void AtualizarPercentualAPartirDoDesconto()
        {
            var desconto = LerDesconto();

            if (desconto < 0) desconto = 0;
            if (_subtotal > 0 && desconto > _subtotal) desconto = _subtotal;

            var percentual = _subtotal > 0 ? (desconto / _subtotal) * 100 : 0;

            _txtPercentual.Text = percentual.ToString("F2") + "%";
        }

        private void AtualizarDescontoAPartirDoPercentual()
        {
            var percentual = LerPercentual();

            if (percentual < 0) percentual = 0;
            if (percentual > 100) percentual = 100;

            var desconto = _subtotal * (percentual / 100);

            _txtDesconto.Text = desconto.ToString("F2", CultureInfo.InvariantCulture);
        }

        private void AtualizarTotalFinal()
        {
            var desconto = LerDesconto();

            if (desconto < 0) desconto = 0;
            if (_subtotal > 0 && desconto > _subtotal) desconto = _subtotal;

            var totalFinal = _subtotal - desconto;

            _txtTotalFinal.Text = totalFinal.ToString("C2");

            AtualizarResumoCusto(totalFinal);
        }

        // ===================== SALVAR / FECHAR =====================

        private void BtnSalvar_Click(object sender, RoutedEventArgs e)
        {
            if (_txtDesconto == null)
                return;

            var desconto = LerDesconto();

            if (desconto < 0) desconto = 0;
            if (_subtotal > 0 && desconto > _subtotal) desconto = _subtotal;

            DescontoAplicado = desconto;
            TotalFinal = _subtotal - desconto;

            DialogResult = true;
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
                BtnFechar_Click(sender, e);
        }
    }
}
