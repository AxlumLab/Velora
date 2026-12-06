using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using ModernWpf.Demo.Views;
using netmusiconline.Tool;
using Newtonsoft.Json.Linq;

namespace netmusiconline;

public partial class main
{
    string ver, date,annou;
    public main()
    {
        InitializeComponent();
        if (playcommon.islogin)
        {
            tt1t.Text = "退出登录";
        }
        try
        {

            WebClient w1 = new WebClient();
            JObject root = JObject.Parse(Encoding.UTF8.GetString(w1.DownloadData("https://fbtstudio.gitee.io/webframwork/notification/netmusic.json")));
            annou = (root["text"].ToString());
            ver = root["version"].ToString();
            date = root["date"].ToString();
            playcommon.FulshMemor();
        }
        catch (Exception)
        {

        }
        try
        {
            avstart.ProfilePicture = new BitmapImage(new Uri(playcommon.Profileavstart));
            nickname.Text = playcommon.ProfileNickname;
            desp.Document.Blocks.Clear();
            desp.AppendText(playcommon.ProfileDesp);
            playcommon.FulshMemor();
        }
        catch (Exception)
        {

        }
    }

    public delegate void loginopen();
    public static event loginopen lgo;

    private void B3_Copy_Click(object sender, RoutedEventArgs e)
    {
            
    }

    private void Button_Click(object sender, RoutedEventArgs e)
    {
            
    }

    private void Setting_Click(object sender, RoutedEventArgs e)
    {
        Showmessage s1 = new Showmessage("公告", annou, "我知道了");
        s1.ShowAsync();
    }

    private void Web_Click(object sender, RoutedEventArgs e)
    {
        Showmessage s1 = new Showmessage("来自作者的提示", "最近有一个咸蛋人士没事干，攻击我们团队网站服务器，所以我们为了保证安全，启用了请求网速限制，可能稍微慢一点，抱歉!", "我清楚了，也表示想打死那个人");
        s1.ShowAsync();
        Process.Start("https://fbtstudio2021.top");
    }

    private async void Anno_Copy_Click(object sender, RoutedEventArgs e)
    {
        if (tt1t.Text == "退出登录")
        {
            File.Delete("res\\user\\userdata.userdata");
            Showmessage s1 = new Showmessage("重启程序提示","退出登录需要重启程序哦!","明白了");
            await s1.ShowAsync();
            Environment.Exit(-1);
        }
        else
        {
            Login login = new Login();
            await login.ShowAsync();
            lgo();
        }
    }

    private void Musichot_Click(object sender, RoutedEventArgs e)
    {
            
    }

    private void Update_Click(object sender, RoutedEventArgs e)
    {
        if(ver == "1.0.21" && date == "20220126")
        {
            tt22.Text = "您的版本已经是最新的了!";
        }
        else
        {
            tt22.Text = "有更新!";
        }
    }

    private void Button_Click_1(object sender, RoutedEventArgs e)
    {
        //fly.Visibility = Visibility.Hidden;
    }

    private void Musichot_Click_1(object sender, RoutedEventArgs e)
    {
        Showmessage s1 = new Showmessage("提示", "暂未开放!", "我知道了");
        s1.ShowAsync();
    }

    private void Grid_MouseEnter(object sender, MouseEventArgs e)
    {

    }

    private void Recomand_Click(object sender, RoutedEventArgs e)
    {

    }
}