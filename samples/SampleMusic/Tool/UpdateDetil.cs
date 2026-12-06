using ModernWpf.Controls;

namespace netmusiconline.Tool;

public partial class UpdateDetil
{
    public UpdateDetil(string ButtonText,string titletext,string defult)
    {
        InitializeComponent();
        cd1.PrimaryButtonText = ButtonText;
        cd1.Title = titletext;
        T1.Text = defult;
        cd1.PrimaryButtonClick += Cd1_PrimaryButtonClick;
    }

    private void Cd1_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        playcommon.backti = T1.Text;
    }
}