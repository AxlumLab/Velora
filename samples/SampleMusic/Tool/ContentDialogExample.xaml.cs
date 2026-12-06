using ModernWpf.Controls;

namespace ModernWpf.Demo.Views
{
    public partial class Showmessage : ContentDialog
    {
        public Showmessage(string Title ,string Text,string ButtonText)
        {
            InitializeComponent();
            cd1.Title = Title;
            text.Text = Text;
            cd1.PrimaryButtonText = ButtonText;
        }
    }
}
