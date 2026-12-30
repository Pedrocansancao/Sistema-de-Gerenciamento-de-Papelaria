using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Papelaria
{
    /// <summary>Representa o saldo atual de um meio de pagamento no caixa, e o valor que o usuário
    /// deseja retirar dele na tela de "Retirar valores do caixa".</summary>
    public class SaldoMeioPagamento : INotifyPropertyChanged
    {
        private static readonly CultureInfo CulturaPtBr = new CultureInfo("pt-BR");

        public string Icone { get; set; }
        public string MeioPagamento { get; set; }
        public decimal ValorEmCaixa { get; set; }

        private string _valorRetiradaTexto = "";
        public string ValorRetiradaTexto
        {
            get => _valorRetiradaTexto;
            set
            {
                if (_valorRetiradaTexto == value) return;
                _valorRetiradaTexto = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ValorRetirada));
            }
        }

        /// <summary>Valor de retirada convertido para decimal (0 se o campo estiver vazio ou inválido).</summary>
        public decimal ValorRetirada =>
            decimal.TryParse(ValorRetiradaTexto, NumberStyles.Any, CulturaPtBr, out var valor) ? valor : 0;

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string nomePropriedade = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nomePropriedade));
    }
}
