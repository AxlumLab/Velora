using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace netmusiconline.pages
{
    public partial class makerdetil : Page
    {
        List<string> l1 = new List<string>();
        public makerdetil()
        {
            InitializeComponent();
            playcommon.FulshMemor();
            playcommon.IsopenM = true;
            JObject root = JObject.Parse(Encoding.UTF8.GetString(playcommon.wc.DownloadData("http://163api.qijieya.cn/artist/top/song?id=" + playcommon.Artid[playcommon.Selectindex])));
            JArray songs = JArray.Parse(root["songs"].ToString());
            for(int i = 0; i <= songs.Count - 1; i++)
            {
                hot50count.Items.Add(songs[i]["name"].ToString());
                l1.Add(songs[i]["id"].ToString());
            }
            JObject rootof = JObject.Parse(Encoding.UTF8.GetString(playcommon.wc.DownloadData("http://163api.qijieya.cn/artist/detail?id=" + playcommon.Artid[playcommon.Selectindex])));
            avstart.ProfilePicture = new BitmapImage(new Uri(rootof["data"]["artist"]["cover"].ToString()));
            intro.Document.Blocks.Clear();
            intro.AppendText(rootof["data"]["artist"]["briefDesc"].ToString());
            playcommon.FulshMemor();
        }

        public delegate void detillistplay(string id, string name);
        public static event detillistplay Dlp;

        private void Playa_Click(object sender, RoutedEventArgs e)
        {
            Dlp(l1[hot50count.SelectedIndex], hot50count.SelectedItem.ToString());
        }

        private void Playadd_Click(object sender, RoutedEventArgs e)
        {

        }
    }
}
