using netmusiconline.Tool;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Windows;

namespace netmusiconline;

public partial class Search
{

    public Search()
    {
        InitializeComponent();
    }
    public class Foo
    {
        // public int Index { get; set; }
        public string Name { get; set; }

        public string Remark { get; set; }
    }
    public List<string> link = [];
    public ObservableCollection<Foo> DataList { get; } = [];

    private void B5_Click(object sender, RoutedEventArgs e)
    {
        link.Clear();
        if (t2.Text != "")
        {
            bplay.IsEnabled = false;
            ll1.ItemsSource = null;
            DataList.Clear();

            var wc = new WebClient();
            
            var root = JObject.Parse(Encoding.UTF8.GetString(playcommon.wc.DownloadData("http://163api.qijieya.cn/register/anonimous"))); //login/cellphone?phone=" + user + "&password=" + pwd)));
            // playcommon.wc.Headers.Add("cookie", );
            wc.Headers.Add(HttpRequestHeader.Cookie, root["cookie"].ToString());
            
            JObject jsonObj = JObject.Parse(Encoding.UTF8.GetString(wc.DownloadData("https://163api.qijieya.cn/search?keywords=" + t2.Text)));
            JArray jar1 = JArray.Parse(JObject.Parse(jsonObj["result"].ToString())["songs"].ToString());

            // l1.Content = j1["name"];
            for (int i = 0; i <= jar1.Count - 1; i++)
            {
                string what = null;

                JObject j1 = JObject.Parse(jar1[i].ToString());
                JArray art = JArray.Parse(j1["artists"].ToString());
                for (int j = 0; j <= art.Count - 1; j++)
                {
                    what += JObject.Parse(art[j].ToString())["name"] + "/";
                }
                link.Add(j1["id"].ToString());
                DataList.Add(new Foo
                {

                    //Index = int.Parse(j1["id"].ToString()),
                    Name = what,
                    Remark = j1["name"].ToString()
                });
            }
            ll1.ItemsSource = DataList;
            bplay.IsEnabled = true;
            ll1.SelectedIndex = 0;
            //play(Readjson("http://music.163.com/api/song/enhance/player/url?id=123456&ids=[" + (j1["id"]).ToString() + "]&br=3200000"));
        }

        playcommon.FulshMemor();
    }

    public delegate void playmusic(string a, string b);
    public static event playmusic Playmusics;

    public delegate void showmessage(string title, string message);
    public static event playmusic Showmessagebox;

    private void Bplay_Click(object sender, RoutedEventArgs e)
    {
        playcommon.isplaying = true;
        Playmusics(link[ll1.SelectedIndex], ll1.SelectedItem.GetType().GetProperty("Remark").GetValue(ll1.SelectedItem).ToString());
    }

    private string Readjson(string v)
    {
        WebClient wc = new WebClient();
        JObject jsonObj = JObject.Parse(Encoding.Default.GetString(wc.DownloadData("http://music.163.com/api/song/enhance/player/url?id=123456&ids=[" + v + "]&br=3200000")));
        JObject j1 = JObject.Parse(JArray.Parse(jsonObj["data"].ToString())[0].ToString());

        return (j1["url"].ToString());
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!Directory.Exists("download")) Directory.CreateDirectory("download");
            if (!Directory.Exists("download\\songs")) Directory.CreateDirectory("download\\songs");
            // Process.Start();
            Random r1 = new Random();

            try
            {
                playcommon.wc.DownloadFile(Readjson(link[ll1.SelectedIndex]), "download\\songs\\music " + r1.Next(10000, 10000000) + ".m4a");
            }
            catch
            {
                playcommon.wc.DownloadFile(Readjson(link[ll1.SelectedIndex]), "download\\songs\\music " + r1.Next(10000, 10000000) + ".mp3");
            }
            Process.Start("download\\songs\\");

            Showmessagebox("成功!", "下载成功");
        }
        catch (Exception ex)
        {
            Showmessagebox("错误", "出现了一点问题\n" + ex.ToString());
        }
        playcommon.FulshMemor();
    }

    private void Add2list_Click(object sender, RoutedEventArgs e)
    {
        string json;
        json = http.Get("http://163api.qijieya.cn/playlist/tracks?op=add&pid=24381616&tracks=347231");

    }
}