using System;
using System.Collections.Generic;
using System.IO;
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
    public partial class history : Page
    {
        public static List<string> list = new List<string>();
        public history()
        {
            InitializeComponent();
            try
            {
                string[] Data1 = File.ReadAllLines(System.IO.Path.Combine("res", "user", "history.F"), Encoding.UTF8);
                for (int i = 0; i <= Data1.Length - 1; i++)
                {
                    if (Data1[i] == "<timeline>")
                    {
                        mainlist.Items.Add(Data1[i + 2]);
                        list.Add(Data1[i + 1]);
                    }
                }
                mainlist.SelectedIndex = 0;
            }
            catch (Exception)
            {

            }
        }

        public delegate void detillistplay(string id, string name);
        public static event detillistplay Dlp;

        private void Playa_Click(object sender, RoutedEventArgs e)
        {
            Dlp(list[mainlist.SelectedIndex], mainlist.SelectedItem.ToString());
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            playcommon.DeleteUserFile("history.F");
            mainlist.Items.Clear();
            list.Clear();
        }
    }
}
