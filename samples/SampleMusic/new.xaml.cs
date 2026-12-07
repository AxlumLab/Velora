using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using ModernWpf;
using ModernWpf.Controls;
using ModernWpf.Demo.Views;
using netmusiconline.other;
using netmusiconline.pages;
using netmusiconline.Tool;
using Newtonsoft.Json.Linq;
using ThemeManager = ModernWpf.ThemeManager;

namespace netmusiconline;

public partial class MainWindow
{
    private readonly MediaElement _myPlayer = new();
    private readonly BackgroundWorker _prepare = new();
    private readonly BackgroundWorker _lgctime = new();
    private const bool Listplay = true;
    private static string[] _logic;
    private int _nowplay;
    private int _searchplay;
    private static bool _isshowdetil;
    private DispatcherTimer _timer;

    public delegate void Chlog(int i);
    public static event Chlog Changelogic;
    private static readonly List<string> Urlofcover = [];
    private static Border _b1;
    public MainWindow()
    {

        //  Server s111 = new Server();
        // s111.Show();
        InitializeComponent();

        menu.Header = "主页";
        if (shower.CanGoBack)
        {
            shower.RemoveBackEntry();
        }
        shower.Navigate(new main());
        _isshowdetil = false;
        playcommon.FulshMemor();
            

        _prepare.DoWork += Prepare_DoWork;
        _prepare.RunWorkerAsync();

        makerdetil.Dlp += History_Dlp;

        _lgctime.DoWork += Lgctime_DoWork;
        _lgctime.RunWorkerCompleted += Lgctime_RunWorkerCompleted;
        _lgctime.WorkerSupportsCancellation = true;

        Setting.Colorchanges += Setting_Colorchanges;
        _myPlayer.LoadedBehavior = MediaState.Manual;
        _myPlayer.MediaEnded += MyPlayer_MediaEnded;
        _myPlayer.MediaOpened += MyPlayer_MediaOpened;
        _myPlayer.Visibility = Visibility.Hidden;
        bck.Children.Add(_myPlayer);
        Songsdetil.Changed += Songsdetil_Changed    ;
        Search.Playmusics += Search_playmusics;
        Search.Showmessagebox += Search_showmessagebox;
        //login.lgd += Page1_lgd;
        lgic.runlogic += Lgic_runlogic;
        main.lgo += Main_lgo;
        Songsdetil.Dlp += Songsdetil_dlp;
        Songsdetil.Dap += Playaddadd;
        history.Dlp += History_Dlp;
        CommentPage.Showmessagebox += Chatofmusic_Showmessagebox;
        Setting.themechange += Setting_themechange;
        
        menu.MenuItems.Add(new NavigationViewItemHeader { Content = "歌单列表" });
        if (playcommon.config[8] == "on")
        {
            ThemeManager.Current.ApplicationTheme = ApplicationTheme.Dark;
        }
        else
        {
            ThemeManager.Current.ApplicationTheme = ApplicationTheme.Light;
        }
        if (playcommon.config[17] == "off")
        {
            smp3.IsEnabled = false;
            playcommon.DeleteUserFile("history.F");
        }
        if (playcommon.config[26] == "on")
        {
            menu.PaneDisplayMode = NavigationViewPaneDisplayMode.LeftCompact;
        }
        ThemeManager.Current.AccentColor = (Color)ColorConverter.ConvertFromString(playcommon.config[23]);
        playcommon.FulshMemor();
        Color color = (Color)ColorConverter.ConvertFromString(playcommon.config[23]);
        BorderBrush = new SolidColorBrush(color);
    }

    private void Setting_Colorchanges(string themeid)
    {
        Color color = (Color)ColorConverter.ConvertFromString(playcommon.config[23]);
        BorderBrush = new SolidColorBrush(color);
    }

    private void Songsdetil_Changed(int id, string name)
    {
        Environment.Exit(-1);
    }

    private void History_Dlp(string id, string name)
    {
        if (_searchplay == 1)
        {
            playcommon.playlistname.Clear();
            playcommon.playlistnameid.Clear();
            _searchplay = 0;
        }

        playcommon.playlistname.Add(name);
        playcommon.playlistnameid.Add(id);
        if (!playcommon.isplaying)
        {
            playcommon.isplaying = true;
            var fontIcon = new FontIcon
            {
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                Glyph = "\xE769"
            };
            b2.Content = fontIcon;
            _nowplay = playcommon.playlistnameid.Count;
            PlaymusicAsync(id, name);
        }
        else
        {
            _myPlayer.Stop();
            PlaymusicAsync(id, name);
        }
    }

    private void Setting_themechange(string themeid)
    {
        if(themeid == "Dark")
        {

        }
    }

    private void Lgic_runlogic(List<string> l1)
    {
        _logic = l1.ToArray();
        if (_lgctime.IsBusy)
        {
            _lgctime.Dispose();
            _lgctime.CancelAsync();
        }
        else
        {
            _lgctime.RunWorkerAsync();
        }
        //File.Decrypt("az");
    }

    private void Lgctime_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
    {
        playcommon.FulshMemor();
    }


    private void Lgctime_DoWork(object sender, DoWorkEventArgs e)
    {
        while (!playcommon.lgcisget)
        {
            try
            {
                // nowatime = logic[logicnow];
                Dispatcher.Invoke(delegate
                {
                    // Clipboard.SetText(logic[playcommon.logicnow]);
                    try
                    {
                        if (time.Text == _logic[playcommon.logicnow])
                        {
                            playcommon.logicnow++;
                            Changelogic(playcommon.logicnow);
                        }
                        if (_logic[playcommon.logicnow] == "00:00")
                        {
                            playcommon.logicnow++;
                            Changelogic(playcommon.logicnow);
                        }
                    }
                    catch (Exception)
                    {

                    }

                });
            }
            catch (Exception)
            {
                break;
            }
            Thread.Sleep(300);
        }
    }

    private void Chatofmusic_Showmessagebox(string a, string b)
    {
        Showmessage shw = new Showmessage(a, b,"确定");
        shw.ShowAsync();
    }

    private void Songsdetil_dlp(int id,List<string> name)
    {
        if (_searchplay == 1)
        {
            playcommon.playlistname.Clear();
            playcommon.playlistnameid.Clear();
            _searchplay = 0;
        }
        if (Boolen.IsSameList)
        {
            if (!playcommon.isplaying)
            {
                playcommon.isplaying = true;
                var fontIcon = new FontIcon
                {
                    FontFamily = new FontFamily("Segoe MDL2 Assets"),
                    Glyph = "\xE769"
                };
                b2.Content = fontIcon;
                _nowplay = playcommon.playlistnameid.Count;
                PlaymusicAsync(playcommon.playdetilid[id], playcommon.playlistname[id]);
            }
            else
            {
                _myPlayer.Stop();
                PlaymusicAsync(playcommon.playdetilid[id], playcommon.playlistname[id]);
            }
        }
        else
        {
            playcommon.playlistname.Clear();
            playcommon.playlistnameid.Clear();

            playcommon.playlistname = name;
            playcommon.playlistnameid = (playcommon.playdetilid);
            if (!playcommon.isplaying)
            {
                playcommon.isplaying = true;
                var fontIcon = new FontIcon
                {
                    FontFamily = new FontFamily("Segoe MDL2 Assets"),
                    Glyph = "\xE769"
                };
                b2.Content = fontIcon;
                _nowplay = playcommon.playlistnameid.Count;
                PlaymusicAsync(playcommon.playdetilid[id], playcommon.playlistname[id]);
            }
            else
            {
                _myPlayer.Stop();
                PlaymusicAsync(playcommon.playdetilid[id], playcommon.playlistname[id]);
            }
            Boolen.IsSameList = true;
        }
    }

    private void Playaddadd(int id, string name)
    {
        if (_searchplay == 1)
        {
            playcommon.playlistname.Clear();
            playcommon.playlistnameid.Clear();
            _searchplay = 0;
        }
        playcommon.playlistname.Add(name);
        playcommon.playlistnameid.Add(playcommon.playdetilid[id]);
        if (!playcommon.isplaying)
        {
            playcommon.isplaying = true;
            var fontIcon = new FontIcon
            {
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                Glyph = "\xE769"
            };
            b2.Content = fontIcon;
            PlaymusicAsync(playcommon.playlistnameid[_nowplay], playcommon.playlistname[_nowplay]);
        }
    }

    private async void Main_lgo()
    {
        try
        {
            if(playcommon.username != "" && playcommon.password != "")
            {
                playcommon.islogintime = true;
                string[] data =
                {
                    "<username>",
                    Encrypt(playcommon.username),
                    "</username>",
                    "<password>",
                    Encrypt(playcommon.password),
                    "</password>"
                };
                Directory.CreateDirectory(Path.Combine("res", "user"));
                File.WriteAllLines(Path.Combine("res", "user", "userdata.userdata"), data);
                _prepare.RunWorkerAsync();
            }
            else
            {
                Showmessage s1 = new Showmessage("错误", "您输入的用户名或者密码是违反格式的", "わかりました!");
                await s1.ShowAsync();
                playcommon.FulshMemor();
            }
        }
        catch (Exception)
        {
            Showmessage s1 = new Showmessage("错误", "登陆似乎失败了", "わかりました!");
            await s1.ShowAsync();
            playcommon.FulshMemor();
        }
    }

    static bool callbackisdone = false;

    void callback()
    {
        while(callbackisdone)
        {
                
        }
    }

    public void PlaymusicAsync(string id, string songname)
    {
        try
        {
            playcommon.chatid = id;
            //get lrc
            try
            {
                JObject jsonObj = JObject.Parse(Encoding.UTF8.GetString(playcommon.wc.DownloadData("http://music.163.com/api/song/lyric?os=pc&id=" + id + "&lv=-1&kv=-1&tv=-1")));
                playcommon.lrc = jsonObj["lrc"]["lyric"].ToString();
                playcommon.klrc = jsonObj["tlyric"]["lyric"].ToString();

            }
            catch (Exception ex)
            {
                var s1 = new Showmessage("错误", ex.Message, "我知道了");
                s1.ShowAsync();
            }
            if (playcommon.config[17] == "on")
            {
                Directory.CreateDirectory(Path.Combine("res", "user"));
                using var sw = File.AppendText(Path.Combine("res", "user", "history.F"));
                sw.WriteLine("<timeline>");
                sw.WriteLine(id);
                sw.WriteLine(songname);
                sw.WriteLine("</timeline>");
                sw.Close();
            }
            //get song picture
            try
            {
                var ids = JObject.Parse(Encoding.UTF8.GetString(playcommon.wc.DownloadData("http://163api.qijieya.cn/song/detail?ids=" + id)));
                var al = JObject.Parse(ids["songs"][0]["al"].ToString());
                playcommon.detillimage = al["picUrl"].ToString();
                cw.Source = new BitmapImage(new Uri(playcommon.detillimage));
                playcommon.FulshMemor();
                playcommon.Artid.Clear();
                var ar = JArray.Parse(ids["songs"][0]["ar"].ToString());
                playcommon.whomade.Clear();
                for (int i = 0; i <= ar.Count - 1; i++)
                {
                    playcommon.whomade.Add(ar[i]["name"].ToString());
                    playcommon.Artid.Add(ar[i]["id"].ToString());
                }
                playcommon.FulshMemor();
            }
            catch (Exception ex)
            {
                Showmessage s1 = new Showmessage("错误", ex.Message, "我知道了");
                s1.ShowAsync();
            }

            playcommon.nowaplay = true;

            var fontIcon = new FontIcon
            {
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                Glyph = "\xE769"
            };
            b2.Content = fontIcon;

            l1.Text = songname + "\n";
            for (int i = 0; i <= playcommon.whomade.Count - 1; i++)
            {
                l1.Text += playcommon.whomade[i] + "/";
            }

            l1.Text = l1.Text.Substring(0, l1.Text.Length - 1);
            playcommon.songname = songname;

            JObject jsonObj1 = JObject.Parse(Encoding.Default.GetString(playcommon.wc.DownloadData("http://music.163.com/api/song/enhance/player/url?id=123456&ids=[" + id + "]&br=3200000")));
            JObject j1 = JObject.Parse(JArray.Parse(jsonObj1["data"].ToString())[0].ToString());

            try
            {
                if (j1["url"].ToString() != "")
                {
                    var url = j1["url"].ToString();
                    if (url.Contains(".mp3"))
                    {
                        url = url.Substring(0, url.IndexOf(".mp3") + 4);
                    } else if (url.Contains(".m4a"))
                    {
                        url = url.Substring(0, url.IndexOf(".m4a") + 4);
                    }
                    _myPlayer.Source = new Uri(url);
                    _myPlayer.Play();
                }
                else
                {
                    Showmessage s1 = new Showmessage("播放失败", "这首音乐可能需要对应平台vip或者没有版权", "我知道了");
                    s1.ShowAsync();
                }
            }
            catch (Exception ex)
            {
                Showmessage s1 = new Showmessage("错误", ex.Message, "我知道了");
                s1.ShowAsync();
            }
        }
        catch (Exception)
        {
            Showmessage sm = new Showmessage("播放失败", "似乎歌曲加载不正确！", "az");
            sm.ShowAsync();
        }
    }


    private void MyPlayer_MediaOpened(object sender, RoutedEventArgs e)
    {
        sliderPosition.Maximum = _myPlayer.NaturalDuration.TimeSpan.TotalSeconds;
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += Timer_Tick; ;
        _timer.Start();
        playcommon.FulshMemor();
    }
    //计时器计时推进进度条前进
    private void Timer_Tick(object sender, EventArgs e)
    {
        try
        {
            time.Text = _myPlayer.Position.ToString().Remove(_myPlayer.Position.ToString().IndexOf(".")).Remove(0, 3);
        }
        catch
        {

        }
        sliderPosition.Value = _myPlayer.Position.TotalSeconds;
    }
    public bool isfuckload;
    private void SliderPosition_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (isfuckload)
        {
            _myPlayer.Position = TimeSpan.FromSeconds(sliderPosition.Value);
        }
    }



    private void MyPlayer_MediaEnded(object sender, RoutedEventArgs e)
    {
        _myPlayer.Close();
        if (Listplay)
        {
            _nowplay += 1;
            try
            {
                PlaymusicAsync(playcommon.playlistnameid[_nowplay], playcommon.playlistname[_nowplay]);
            }
            catch (Exception)
            {
                _nowplay = 0;
                PlaymusicAsync(playcommon.playlistnameid[_nowplay], playcommon.playlistname[_nowplay]);
            }
        }
        playcommon.FulshMemor();
    }

    public static string encryptKey = "kl#%";    //定义密钥 
        
    static string Encrypt(string str)
    {
        DESCryptoServiceProvider descsp = new DESCryptoServiceProvider();   //实例化加/解密类对象  
            
        byte[] key = Encoding.Unicode.GetBytes(encryptKey); //定义字节数组，用来存储密钥   
            
        byte[] data = Encoding.Unicode.GetBytes(str);//定义字节数组，用来存储要加密的字符串 
            
        MemoryStream MStream = new MemoryStream(); //实例化内存流对象     
            
        CryptoStream CStream = new CryptoStream(MStream, descsp.CreateEncryptor(key, key), CryptoStreamMode.Write);
            
        CStream.Write(data, 0, data.Length);  //向加密流中写入数据     
            
        CStream.FlushFinalBlock();              //释放加密流     
            
        return Convert.ToBase64String(MStream.ToArray());
    }



    static string Decrypt(string str)

    {

        DESCryptoServiceProvider descsp = new DESCryptoServiceProvider();   //实例化加/解密类对象   



        byte[] key = Encoding.Unicode.GetBytes(encryptKey); //定义字节数组，用来存储密钥   



        byte[] data = Convert.FromBase64String(str);//定义字节数组，用来存储要解密的字符串 



        MemoryStream MStream = new MemoryStream(); //实例化内存流对象     



        //使用内存流实例化解密流对象      

        CryptoStream CStream = new CryptoStream(MStream, descsp.CreateDecryptor(key, key), CryptoStreamMode.Write);



        CStream.Write(data, 0, data.Length);      //向解密流中写入数据    



        CStream.FlushFinalBlock();               //释放解密流     



        return Encoding.Unicode.GetString(MStream.ToArray());       //返回解密后的字符串 

    }

        

    private void Prepare_DoWork(object sender, DoWorkEventArgs e)
    {
        try
        {
            if (File.Exists(Path.Combine("res", "user", "userdata.userdata")))
            {
                var userdata = File.ReadAllLines(Path.Combine("res", "user", "userdata.userdata"), Encoding.UTF8);
                var user = Decrypt(userdata[1]);
                var pwd = Decrypt(userdata[4]);
                    
                // playcommon.wbR = "http://163api.qijieya.cn/login/cellphone?phone=" + user + "&password=" + pwd;
                playcommon.wbR = "http://163api.qijieya.cn/register/anonimous"; // + user + "&password=" + pwd;
                // var root = JObject.Parse(Encoding.UTF8.GetString(playcommon.wc.DownloadData("http://163api.qijieya.cn/login/cellphone?phone=" + user + "&password=" + pwd)));
                var root = JObject.Parse(Encoding.UTF8.GetString(playcommon.wc.DownloadData("http://163api.qijieya.cn/register/anonimous"))); //login/cellphone?phone=" + user + "&password=" + pwd)));
                    
                // playcommon.wc.Headers.Add("cookie", );
                playcommon.wc.Headers.Add(HttpRequestHeader.Cookie, root["cookie"].ToString());
                var profile = JObject.Parse(root["profile"].ToString());
                playcommon.ProfileImage = profile["backgroundUrl"].ToString();
                playcommon.Profileavstart = profile["avatarUrl"].ToString();
                playcommon.ProfileNickname = profile["nickname"].ToString();
                playcommon.ProfileDesp = profile["signature"].ToString();
                playcommon.Token = root["token"].ToString();
                playcommon.FulshMemor();

                    

                playcommon.islogin = true;
                JObject proot = JObject.Parse(http.Get("http://163api.qijieya.cn/user/playlist?uid=" + profile["userId"]));
                JArray playlist = JArray.Parse(proot["playlist"].ToString());
                for (int i = 0; i <= playlist.Count - 1; i++)
                {
                    Dispatcher.Invoke(delegate
                    {
                        playcommon.forece.Add(playlist[i]["name"].ToString());

                        SymbolIcon s1 = new SymbolIcon
                        {
                            Symbol = Symbol.MusicInfo
                        };

                        menu.MenuItems.Add(new NavigationViewItem { Content = playlist[i]["name"], Icon = s1 });
                        Urlofcover.Add(playlist[i]["coverImgUrl"].ToString());
                        playcommon.playlistid.Add(playlist[i]["id"].ToString());
                    });
                }
            }
            int cok = 0;
            cok = playcommon.forece.Count - 1;
            playcommon.FulshMemor();
            for (int i = 1; i <= cok; i++)
            {
                string fuck = null;
                fuck = playcommon.playlistid[i];

                JObject root1 = JObject.Parse(http.Get("http://163api.qijieya.cn/playlist/detail?id=" + fuck));
                JArray tracks = JArray.Parse(root1["playlist"]["trackIds"].ToString());
                StreamWriter sw = File.AppendText("data\\playid" + i + ".data");
                List<string> id = new List<string>();
                for (int j = 0; j <= tracks.Count - 1; j++)
                {
                    sw.WriteLine(tracks[j]["id"].ToString());
                    id.Add(tracks[j]["id"].ToString());
                }
                sw.Close();
                sw.Dispose();
                string func = null;
                for (int j = 0; j <= id.Count - 1; j++)
                {
                    func += id[j] + ",";
                }
                JObject ids = JObject.Parse(http.Get("http://163api.qijieya.cn/song/detail?ids=" + func.Remove(func.Length - 1)));
                JArray idss = JArray.Parse(ids["songs"].ToString());
                StreamWriter sw1 = File.AppendText("data\\playname" + i + ".data");
                StreamWriter sw2 = File.AppendText("data\\playnameimg" + i + ".data");
                for (int j = 0; j <= idss.Count - 1; j++)
                {
                    sw1.WriteLine(ids["songs"][j]["name"].ToString());
                    JObject al = JObject.Parse(ids["songs"][j]["al"].ToString());
                    sw2.WriteLine(al["picUrl"].ToString());
                }
                sw1.Close();
                sw1.Dispose();
                sw2.Close();
                sw2.Dispose();
                playcommon.FulshMemor();
                string[] col = File.ReadAllLines(Path.Combine("res", "color", "color.resc"));
                for (int j = 0; j <= col.Length - 1; j++)
                {
                    if (col[j].Contains("#"))
                    {
                        playcommon.coombo.Add(col[j + 1]);
                        playcommon.coo.Add(col[j]);
                    }
                }
                playcommon.FulshMemor();
            }

            playcommon.FulshMemor();
        }
        catch (Exception ex)
        {
            if (playcommon.islogintime)
            {
                Dispatcher.Invoke(delegate
                {
                    Showmessage s1 = new Showmessage("错误", "登陆似乎失败了", "わかりました!");
                    s1.ShowAsync();
                });
            }
            else
            {
                System.Diagnostics.Trace.TraceInformation("SampleMusic automatic sign-in failed: {0}", ex.Message);
            }
        }
        CheckAnnouncement();
        playcommon.FulshMemor();
            
    }


    private void CheckAnnouncement()
    {
        try
        {
            using var client = new WebClient();
            var json = Encoding.UTF8.GetString(client.DownloadData(
                "https://fbtstudio.gitee.io/webframwork/notification/annouce.json"));
            var notice = JObject.Parse(json);
            if ((string?)notice["on"] != "true")
                return;

            Dispatcher.BeginInvoke(new Action(() =>
            {
                var dialog = new Showmessage(
                    (string?)notice["title"] ?? string.Empty,
                    (string?)notice["text"] ?? string.Empty,
                    (string?)notice["button"] ?? string.Empty);
                dialog.ShowAsync();
            }));
        }
        catch (WebException ex) when (ex.Response is HttpWebResponse { StatusCode: HttpStatusCode.NotFound })
        {
            ex.Response.Dispose();
        }
        catch (Exception ex) when (ex is WebException or Newtonsoft.Json.JsonException)
        {
            System.Diagnostics.Debug.WriteLine(ex.Message);
        }
    }

    private void B2_Click(object sender, RoutedEventArgs e)
    {
        if (_myPlayer.Source != null)
        {
            if (playcommon.nowaplay)
            {
                _myPlayer.Pause();
                playcommon.isplaying = false;
                playcommon.nowaplay = false;
                var fontIcon = new FontIcon
                {
                    FontFamily = new FontFamily("Segoe MDL2 Assets"),
                    Glyph = "\xE768"
                };
                b2.Content = fontIcon;
            }
            else
            {
                _myPlayer.Play();
                playcommon.isplaying = true;
                playcommon.nowaplay = true;
                var fontIcon = new FontIcon
                {
                    FontFamily = new FontFamily("Segoe MDL2 Assets"),
                    Glyph = "\xE769"
                };
                b2.Content = fontIcon;
            }
        }
    }

    private void B3_Click(object sender, RoutedEventArgs e)
    {
        _myPlayer.Close();
        if (Listplay)
        {
            _nowplay += 1;
            try
            {
                PlaymusicAsync(playcommon.playlistnameid[_nowplay], playcommon.playlistname[_nowplay]);
            }
            catch (Exception)
            {
                try
                {
                    _nowplay = 0;
                    PlaymusicAsync(playcommon.playlistnameid[_nowplay], playcommon.playlistname[_nowplay]);
                }
                catch (Exception)
                {

                }
            }
        }
    }

    private void Backk_Click(object sender, RoutedEventArgs e)
    {
        _myPlayer.Close();
        if (Listplay)
        {
            _nowplay -= 1;
            try
            {
                PlaymusicAsync(playcommon.playlistnameid[_nowplay], playcommon.playlistname[_nowplay]);
            }
            catch (Exception)
            {
                try
                {
                    _nowplay = playcommon.playlistname.Count + 1;
                    PlaymusicAsync(playcommon.playlistnameid[_nowplay], playcommon.playlistname[_nowplay]);
                }
                catch (Exception)
                {

                }
            }
        }
    }

    private void Page1_lgd(JArray playlist)
    {
            
        for (int i = 0; i <= playlist.Count - 1; i++)
        {
            // hambur.Items.Add(playlist[i]["name"]);
            playcommon.playlistid.Add(playlist[i]["id"].ToString());
        }
    }

    private void Search_showmessagebox(string a, string b)
    {
        Showmessage s1 = new Showmessage(a, b, "我知道了");
        s1.ShowAsync();
    }

    private void Search_playmusics(string a, string b)
    {
        if (_searchplay == 0)
        {
            _searchplay = 1;
            playcommon.playlistname.Clear();
            playcommon.playlistnameid.Clear();
        }
        playcommon.playlistname.Add(b);
        //playcommon.playdetilid[int.Parse(a)]
        playcommon.playlistnameid.Add(a);

        if (!playcommon.isplaying)
        {
            playcommon.isplaying = true;
            var fontIcon = new FontIcon
            {
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                Glyph = "\xE769"
            };
            b2.Content = fontIcon;
            _nowplay = playcommon.playlistnameid.Count;
            PlaymusicAsync(playcommon.playdetilid[int.Parse(a)], b);
            //PlaymusicAsync(playcommon.playlistnameid[nowplay], playlistname[nowplay]);
        }
        else
        {
            _myPlayer.Stop();
            PlaymusicAsync(a, b);
        }
    }


    private void Playlist_delete_Click(object sender, RoutedEventArgs e)
    {
            
    }

    private void Lrcshow_Click(object sender, RoutedEventArgs e)
    {
        if(playcommon.isplaying)
        {
            playcommon.IsopenM = false;
            menu.Header = playcommon.songname;
            menu.SelectedItem = null;
            if (shower.CanGoBack)
            {
                shower.RemoveBackEntry();
            }
            shower.Navigate(new lgic());
            _isshowdetil = false;
        }
        else
        {
            Showmessage sh1 = new Showmessage("抱歉", "您没有在播放音乐哦!", "azz");
            sh1.ShowAsync();
            playcommon.FulshMemor();
        }
    }

    private void Message_Click(object sender, RoutedEventArgs e)
    {

        if (playcommon.isplaying)
        {
            playcommon.IsopenM = false;
            menu.Header = "评论: " + playcommon.songname;
            menu.SelectedItem = null;
            if (shower.CanGoBack)
            {
                shower.RemoveBackEntry();
            }
            shower.Navigate(new CommentPage());
            _isshowdetil = false;
        }
        else
        {
            Showmessage sh1 = new Showmessage("抱歉", "您没有在播放音乐哦!", "azz");
            sh1.ShowAsync();
            playcommon.FulshMemor();
        }
    }

        

    private void Grid_MouseLeave(object sender, MouseEventArgs e)
    {
        isfuckload = false;
    }

    private void Grid_MouseEnter(object sender, MouseEventArgs e)
    {
        isfuckload = true;
    }

    private void Menu_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        try
        {
            //Clipboard.SetText(args.SelectedItem.ToString());
            string dataa = args.SelectedItem.ToString().Replace("ModernWpf.Controls.NavigationViewItem: ", "");
            if (dataa == "主页")
            {
                playcommon.IsopenM = false;
                menu.Header = "主页";
                if (shower.CanGoBack)
                {
                    shower.RemoveBackEntry();
                }
                shower.Navigate(new main());
                _isshowdetil = false;
                playcommon.FulshMemor();
            }
            else if (dataa == "搜索")
            {
                playcommon.IsopenM = false;
                menu.Header = "搜索";
                if (shower.CanGoBack)
                {
                    shower.RemoveBackEntry();
                }
                shower.Navigate(new Search());
                _isshowdetil = false;
                playcommon.FulshMemor();
            }
            else if (dataa == "Settings")
            {
                playcommon.IsopenM = false;
                menu.Header = "设置";
                if (shower.CanGoBack)
                {
                    shower.RemoveBackEntry();
                }
                shower.Navigate(new Setting());
                _isshowdetil = false;
            }
            else if (dataa == "历史记录")
            {
                playcommon.IsopenM = false;
                menu.Header = "历史记录";
                if (shower.CanGoBack)
                {
                    shower.RemoveBackEntry();
                }
                shower.Navigate(new history());
                _isshowdetil = false;
            }
            else
            {
                try
                {
                    Boolen.IsSameList = false;
                    playcommon.IsopenM = false;
                    int index = playcommon.forece.IndexOf(dataa);
                    playcommon.logicindex = index;
                    playcommon.playname = playcommon.forece[index];
                    menu.Header = "歌单: " + playcommon.playname;
                    playcommon.playindex = index;
                    playcommon.imgurl = Urlofcover[index];
                    playcommon.FulshMemor();
                    if (!_isshowdetil)
                    {
                        if (shower.CanGoBack)
                        {
                            shower.RemoveBackEntry();
                        }
                        shower.Navigate(new Songsdetil());
                        _isshowdetil = true;
                    }
                    else
                    {
                        shower.Navigate(new Songsdetil());
                    }
                }
                catch (Exception)
                {

                }
            }
        }
        catch (Exception)
        {

        }
    }

    public static int mousedowntime;

    private void Cw_MouseDown(object sender, MouseButtonEventArgs e)
    {
        mousedowntime++;
        if(mousedowntime == 2)
        {
            mini m1 = new mini();
            m1.Show();
            mousedowntime = 0;
            WindowState = WindowState.Minimized;
        }
    }

    OpenFileDialog ofd1 = new OpenFileDialog();

    static MainWindow()
    {
        _b1 = new Border();
    }

    private void L1_MouseDown(object sender, MouseButtonEventArgs e)
    {
        _myPlayer.Stop();

        ofd1.FileName = "";
        ofd1.Filter = "mp3 file|*.mp3|apple m4a file|*.m4a";
        ofd1.ShowDialog();
        ofd1.FileOk += Ofd1_FileOk;
    }

    private void Ofd1_FileOk(object sender, CancelEventArgs e)
    {
        _myPlayer.Source = new Uri(ofd1.FileName);
        try
        {
            _myPlayer.Stop();
            _myPlayer.Play();
        }
        catch (Exception){
            _myPlayer.Play();
        }
    }

    private async void L1_MouseDown_1(object sender, MouseButtonEventArgs e)
    {
        if (l1.Text != "")
        {
            if (playcommon.whomade.Count != 1)
            {
                ArtD a1 = new ArtD();
                await a1.ShowAsync();
            }
            else
            {
                playcommon.Selectindex = 0;
            }
            if (playcommon.IsopenM)
            {
                menu.SelectedItem = null;
                JObject rootof = JObject.Parse(Encoding.UTF8.GetString(playcommon.wc.DownloadData("http://163api.qijieya.cn/artist/detail?id=" + playcommon.Artid[0])));
                menu.Header = "歌手:" + rootof["data"]["artist"]["name"];
                _isshowdetil = false;
                shower.Navigate(new makerdetil());
            }
            else
            {
                menu.SelectedItem = null;
                JObject rootof = JObject.Parse(Encoding.UTF8.GetString(playcommon.wc.DownloadData("http://163api.qijieya.cn/artist/detail?id=" + playcommon.Artid[0])));
                menu.Header = "歌手:" + rootof["data"]["artist"]["name"];
                if (shower.CanGoBack)
                {
                    shower.RemoveBackEntry();
                }
                shower.Navigate(new makerdetil());
                _isshowdetil = false;
            }
        }
    }

    private void Playalllist_Click(object sender, RoutedEventArgs e)
    {
        MusicD mud = new MusicD();
        mud.ShowAsync();
        playcommon.FulshMemor();
    }
        
        
}