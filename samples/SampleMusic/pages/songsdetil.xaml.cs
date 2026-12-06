using ModernWpf.Demo.Views;
using netmusiconline.Tool;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace netmusiconline.pages
{
    public partial class Songsdetil : Page
    {
        public delegate void detillistplay(int id, List<string> name);
        public static event detillistplay Dlp;

        public delegate void detillistaddplay(int id, string name);
        public static event detillistaddplay Dap;
        public static event detillistaddplay Changed;

        public BackgroundWorker x02 = new BackgroundWorker();
 
        public Songsdetil()
        {
            InitializeComponent();
            x02.DoWork += X02_DoWork;
            x02.RunWorkerAsync();
            //FulshMemor();
        }

        private void X02_DoWork(object sender, DoWorkEventArgs e)
        {
            try
            {
                Dispatcher.Invoke(new Action(
                           delegate
                           {
                               playcommon.playdetilid.Clear();
                               playlistall.ItemsSource = playcommon.nodata;
                           }));
                string[] idd = File.ReadAllLines("data\\playid" + playcommon.playindex + ".data", Encoding.UTF8);
                for (int i = 0; i <= idd.Length - 2; i++)
                {
                    Dispatcher.Invoke(new Action(
                           delegate
                           {
                               playcommon.playdetilid.Add(idd[i].ToString());
                           }
                    ));
                 }
                idd = new string[] { };
                Dispatcher.Invoke(new Action(
                           delegate
                           {
                               playlistall.ItemsSource = File.ReadAllLines("data\\playname" + playcommon.playindex + ".data", Encoding.UTF8);
                               cover.Source = new BitmapImage(new Uri(playcommon.imgurl.ToString(), UriKind.Absolute));
                           }));
            }
            catch (Exception)
            {

            }

            x02.Dispose();
            playcommon.FulshMemor();
        }

        private void Playa_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            List<string> data = new List<string>();
            data.Clear();
            playcommon.playlistname.Clear();
            playcommon.playlistnameid.Clear();

            string[] data1 = File.ReadAllLines("data\\playname" + playcommon.playindex + ".data", Encoding.UTF8);
            for(int i = 0; i <= data1.Length - 1; i++)
            {
                data.Add(data1[i]);
            }
            Dlp(playlistall.SelectedIndex, data);
        }

        private void Playadd_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            Dap(playlistall.SelectedIndex, playlistall.SelectedItem.ToString());
        }

        private async void Changedetil_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            UpdateDetil updt1 = new UpdateDetil("确定","更改歌单标题", playcommon.playname);
            await updt1.ShowAsync();
            if(playcommon.backti != "")
            {
                string json;
                json = http.Get("http://163api.qijieya.cn/" + "playlist/update?id=" + playcommon.playlistid[playcommon.logicindex] + "&name=" + playcommon.backti);
                //try
                //{
                    JObject root = JObject.Parse(json);
                    if (root["code"].ToString() == "200")
                    {
                        playcommon.forece[playcommon.logicindex] = playcommon.backti;
                        Changed(0, playcommon.backti);
                        Showmessage sh1 = new Showmessage("成功", "更改成功!", "okk");
                        await sh1.ShowAsync();
                    }
                    else
                    {
                        Showmessage sh1 = new Showmessage("失败", root["message"].ToString(), "okk");
                        await sh1.ShowAsync();
                    }
                    playcommon.FulshMemor();
                //}
                //catch (Exception ex)
                //{
                //    Showmessage sh1 = new Showmessage("错误", "失败!错误信息是: " + ex.Message, "okk");
                //    await sh1.ShowAsync();
                //}
                playcommon.FulshMemor();
            }
            else
            {
                Showmessage sh1 = new Showmessage("错误", "失败!题目不能为空", "okk");
                await sh1.ShowAsync();
            }
            playcommon.FulshMemor();
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            string[] data = File.ReadAllLines("data\\playid" + playcommon.logicindex + ".data");
            string datt = data[playlistall.SelectedIndex];
            data[playlistall.SelectedIndex] = "";
            File.WriteAllLines("data\\playid" + playcommon.logicindex + ".data", data);

            data = File.ReadAllLines("data\\playname" + playcommon.logicindex + ".data", Encoding.UTF8);
            data[playlistall.SelectedIndex] = "";
            File.WriteAllLines("data\\playname" + playcommon.logicindex + ".data", data);
            

            playlistall.ItemsSource = playcommon.nodata;
            playlistall.ItemsSource = File.ReadAllLines("data\\playname" + playcommon.playindex + ".data", Encoding.UTF8);


            string json;
            json = http.Get("http://163api.qijieya.cn/playlist/tracks?op=del&pid=" + playcommon.playlistid[playcommon.logicindex] + "&tracks=" + datt);
            try
            {
                
                
                

                
               
                JObject root = JObject.Parse(json);
                if (root["status"].ToString() == "200")
                {
                    Showmessage sh1 = new Showmessage("成功", "删除成功!", "okk");
                    sh1.ShowAsync();
                }
                else
                {
                    Showmessage sh1 = new Showmessage("失败", root["message"].ToString(), "okk");
                    sh1.ShowAsync();
                }
                playcommon.FulshMemor();
            }
            catch (Exception ex)
            {
                Showmessage sh1 = new Showmessage("错误", "失败!错误信息是: " + ex.Message, "okk");
                sh1.ShowAsync();
            }
            playcommon.FulshMemor();

        }
        
    }
}
