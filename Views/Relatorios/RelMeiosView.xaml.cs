using System.Windows.Controls;

namespace Papelaria
{
    public partial class RelMeiosView : UserControl
    {
        public RelMeiosView()
        {
            InitializeComponent();

            Loaded += (s, e) => Conteudo.Recarregar();
        }
    }
}
