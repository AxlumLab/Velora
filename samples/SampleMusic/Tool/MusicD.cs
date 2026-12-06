using System;
using ModernWpf.Controls;
using ModernWpf.Demo.Views;

namespace netmusiconline.Tool;

public partial class MusicD
{
    public MusicD()
    {
        InitializeComponent();
        cd1.PrimaryButtonClick += Cd1_PrimaryButtonClick;
        alllist.ItemsSource = playcommon.nodata;
        alllist.ItemsSource = playcommon.playlistname;
        alllist.SelectedIndex = 0;
        cd1.SecondaryButtonClick += Cd1_SecondaryButtonClick;
    }

    private void Cd1_SecondaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
            
    }

    private void Cd1_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        try
        {
            if (alllist.Items.Count == 1)
            {
                Showmessage s1 = new Showmessage("Warning", "只剩下一项了，不能再删除了", "我知道了");
                s1.ShowAsync();
            }
            else
            {
                playcommon.playlistname.Remove(alllist.SelectedItem.ToString());
                playcommon.playlistnameid.Remove(playcommon.playlistnameid[alllist.SelectedIndex]);
                alllist.ItemsSource = playcommon.nodata;
                alllist.ItemsSource = playcommon.playlistname;
                Showmessage s1 = new Showmessage("成功", "移除成功", "我知道了");
                s1.ShowAsync();
            }
        }
        catch (Exception)
        {
            Showmessage s1 = new Showmessage("错误", "你没有选中你要移除的东西哦", "我知道了");
            s1.ShowAsync();
        }
    }
}