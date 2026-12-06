using ModernWpf.Controls;

namespace netmusiconline.Tool;

public partial class Login : ContentDialog
{
    public Login()
    {
        InitializeComponent();
            
        cd1.PrimaryButtonClick += Cd1_PrimaryButtonClick;
    }

    private void Cd1_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        playcommon.username = T1.Text;
        playcommon.password = T2.Password;
    }
}