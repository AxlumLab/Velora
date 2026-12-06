using netmusiconline.Tool;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace netmusiconline
{
    public partial class CommentPage : Page
    {

        public delegate void showmessage(string title, string message);
        public static event showmessage Showmessagebox;

        BackgroundWorker b1 = new BackgroundWorker();
        public CommentPage()
        {
            InitializeComponent();
            if (playcommon.chatid == null)
            {
                Showmessagebox("Error", "Page.getid()失败");
            }
            else
            {
                b1.DoWork += B1_DoWork;
                b1.RunWorkerAsync();
                b1.RunWorkerCompleted += B1_RunWorkerCompleted; ;
            }
        }

        private void B1_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            b1.Dispose();
            playcommon.FulshMemor();
            what.SelectedIndex = 0;
        }

        List<string> dataid = new List<string>();

        private void B1_DoWork(object sender, DoWorkEventArgs e)
        {
            try {
                
                JObject root = JObject.Parse(Encoding.UTF8.GetString(playcommon.wc.DownloadData("http://163api.qijieya.cn/comment/music?id=" + playcommon.chatid+ "&offset="+playcommon.chatpageid)));
                JArray hotComments;
                if (playcommon.chatpageid < 1)
                {
                    hotComments = JArray.Parse(root["hotComments"].ToString());
                    for (int i = 0; i <= hotComments.Count - 1; i++)
                    {
                        string data = hotComments[i]["content"].ToString();

                        dataid.Add(hotComments[i]["commentId"].ToString());

                        Dispatcher.Invoke(new Action(
                                   delegate
                                   {
                                       if (playcommon.config[5] == "on")
                                       {
                                           Grid c1 = new Grid();

                                           Image data1 = new Image();
                                           data1.Source = new BitmapImage(new Uri(hotComments[i]["user"]["avatarUrl"].ToString(), UriKind.Absolute));
                                           data1.Width = 50;
                                           data1.Height = 50;
                                           //  data1.Margin = new Thickness(1,1,1,1);
                                           data1.HorizontalAlignment = HorizontalAlignment.Left;

                                           data1.Stretch = System.Windows.Media.Stretch.UniformToFill;
                                           TextBlock t1 = new TextBlock();
                                           t1.Text = "                " + hotComments[i]["user"]["nickname"].ToString() + " : " + data.Remove(data.Length / 2) + "\n                " + data.Remove(0, data.Length / 2);
                                           t1.HorizontalAlignment = HorizontalAlignment.Right;
                                           c1.Children.Add(data1);
                                           c1.Children.Add(t1);
                                           c1.HorizontalAlignment = HorizontalAlignment.Left;
                                           what.Items.Add(c1);
                                           playcommon.FulshMemor();
                                       }
                                       else
                                       {
                                           what.Items.Add(hotComments[i]["user"]["nickname"].ToString() + " : " + data.Remove(data.Length / 2) + "\n" + data.Remove(0, data.Length / 2));
                                       }
                                   }));
                        b1.Dispose();
                    }

                    hotComments = JArray.Parse(root["comments"].ToString());
                    for (int i = 0; i <= hotComments.Count - 1; i++)
                    {
                        string data = hotComments[i]["content"].ToString();

                        dataid.Add(hotComments[i]["commentId"].ToString());

                        Dispatcher.Invoke(new Action(
                                    delegate
                                    {
                                        if (playcommon.config[5] == "on")
                                        {
                                            Grid c1 = new Grid();

                                            Image data1 = new Image();
                                            data1.Source = new BitmapImage(new Uri(hotComments[i]["user"]["avatarUrl"].ToString(), UriKind.Absolute));
                                            data1.Width = 50;
                                            data1.Height = 50;
                                           //  data1.Margin = new Thickness(1,1,1,1);
                                           data1.HorizontalAlignment = HorizontalAlignment.Left;

                                            data1.Stretch = System.Windows.Media.Stretch.UniformToFill;
                                            TextBlock t1 = new TextBlock();
                                            t1.Text = "                " + hotComments[i]["user"]["nickname"].ToString() + " : " + data.Remove(data.Length / 2) + "\n                " + data.Remove(0, data.Length / 2);
                                            t1.HorizontalAlignment = HorizontalAlignment.Right;
                                            c1.Children.Add(data1);
                                            c1.Children.Add(t1);
                                            c1.HorizontalAlignment = HorizontalAlignment.Left;
                                            what.Items.Add(c1);
                                            playcommon.FulshMemor();
                                        }
                                        else
                                        {
                                            what.Items.Add(hotComments[i]["user"]["nickname"].ToString() + " : " + data.Remove(data.Length / 2) + "\n" + data.Remove(0, data.Length / 2));
                                        }
                                    }));
                        b1.Dispose();
                    }
                }
                else
                {
                    hotComments = JArray.Parse(root["comments"].ToString());
                    for (int i = 0; i <= hotComments.Count - 1; i++)
                    {
                        string data = hotComments[i]["content"].ToString();

                        dataid.Add(hotComments[i]["commentId"].ToString());

                        Dispatcher.Invoke(new Action(
                                    delegate
                                    {
                                        if (playcommon.config[5] == "on")
                                        {
                                            Grid c1 = new Grid();

                                            Image data1 = new Image();
                                            data1.Source = new BitmapImage(new Uri(hotComments[i]["user"]["avatarUrl"].ToString(), UriKind.Absolute));
                                            data1.Width = 50;
                                            data1.Height = 50;
                                           //  data1.Margin = new Thickness(1,1,1,1);
                                           data1.HorizontalAlignment = HorizontalAlignment.Left;

                                            data1.Stretch = System.Windows.Media.Stretch.UniformToFill;
                                            TextBlock t1 = new TextBlock();
                                            t1.Text = "                " + hotComments[i]["user"]["nickname"].ToString() + " : " + data.Remove(data.Length / 2) + "\n                " + data.Remove(0, data.Length / 2);
                                            t1.HorizontalAlignment = HorizontalAlignment.Right;
                                            c1.Children.Add(data1);
                                            c1.Children.Add(t1);
                                            c1.HorizontalAlignment = HorizontalAlignment.Left;
                                            what.Items.Add(c1);
                                            
                                            playcommon.FulshMemor();
                                        }
                                        else
                                        {
                                            what.Items.Add(hotComments[i]["user"]["nickname"].ToString() + " : " + data.Remove(data.Length / 2) + "\n" + data.Remove(0, data.Length / 2));
                                        }
                                    }));
                        b1.Dispose();
                    }

                }
                
                b1.Dispose();
                playcommon.FulshMemor();
            }
            catch (Exception)
            {
                Showmessagebox("Error", "失败");
            }
            
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            playcommon.chatpageid -= 20;
            what.Items.Clear();
            playcommon.FulshMemor();
            b1.RunWorkerAsync();
        }

        private void Next(object sender, RoutedEventArgs e)
        {
            playcommon.chatpageid += 20;
            what.Items.Clear();
            playcommon.FulshMemor();
            b1.RunWorkerAsync();

        }

        private void Mainpage_Click(object sender, RoutedEventArgs e)
        {
            playcommon.chatpageid = 0;
            what.Items.Clear();
            playcommon.FulshMemor();
            b1.RunWorkerAsync();
        }

        private void like_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string json;
                json = http.Get("http://cloud-music.pl-fe.cn/comment/like?id=" + playcommon.chatid + "&cid=" + dataid[what.SelectedIndex] + "&t=1&type=0");
                JObject root = JObject.Parse(json);
                if (root["code"].ToString() == "200")
                {
                    Showmessagebox("成功", "点赞成功!");
                }
                else
                {
                    Showmessagebox("失败", root["message"].ToString());
                }
                playcommon.FulshMemor();
            }
            catch (Exception)
            {
                Showmessagebox("错误", "错误");
            }
        }

        WebClient wc = new WebClient();
         
        private void sent_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (whatsent.Text != "")
                {
                    string json;
                    json = http.Get("http://cloud-music.pl-fe.cn/comment?t=1&type=0&id=" + playcommon.chatid + "&content=" + whatsent.Text);
                    JObject root = JObject.Parse(json);
                    if (root["code"].ToString() == "200")
                    {
                        Showmessagebox("成功", "评论成功!");
                    }
                    else
                    {
                        Showmessagebox("失败", root["message"].ToString());
                    }
                    playcommon.FulshMemor();

                }
                else
                {
                    Showmessagebox("错误", "评论不能为空的!");
                }
            }
            catch (Exception)
            {
                Showmessagebox("错误", "错误");
            }
        }
    }
}
