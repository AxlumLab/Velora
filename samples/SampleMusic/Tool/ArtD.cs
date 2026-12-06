using ModernWpf.Controls;

namespace netmusiconline.Tool;

public partial class ArtD
{
    public ArtD()
    {
        InitializeComponent();
        cd1.PrimaryButtonClick += Cd1_PrimaryButtonClick;
        alllist.ItemsSource = playcommon.nodata;
        alllist.ItemsSource = playcommon.whomade;
        alllist.SelectedIndex = 0;
        cd1.SecondaryButtonClick += Cd1_SecondaryButtonClick;
    }

    private void Cd1_SecondaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
            
    }

    private void Cd1_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        playcommon.Selectindex = alllist.SelectedIndex;
    }
}