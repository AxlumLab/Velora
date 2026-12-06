using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace netmusiconline
{
    public partial class lgic : Page
    {
        BackgroundWorker worker = new BackgroundWorker();
        public static List<String> lrctime = new List<string>();
        public delegate void lgicdone(List<string> l1);
        public static event lgicdone runlogic;

        public lgic()
        {
            InitializeComponent();

            worker.DoWork += X01_DoWork;
            worker.RunWorkerAsync();

            MainWindow.Changelogic += MainWindow_changelogic;
        }
        public static int lgcramcount = 0;
        private void MainWindow_changelogic(int i)
        {
            lrcview.SelectedIndex = i -1;
            lgcramcount++;
            if (lgcramcount == 10)
            {
                playcommon.FulshMemor();
            }
        }

        public void X01_DoWork(object sender, DoWorkEventArgs e)
        {
            if (playcommon.detillimage != null)
            {
                Dispatcher.Invoke(delegate
                {
                    lrcview.Items.Clear();
                    
                    who.Content = "歌手: "+playcommon.whomade;
                    detil_img.Source = new BitmapImage(new Uri(playcommon.detillimage, UriKind.RelativeOrAbsolute));
                });
                worker.Dispose();
            }
            worker.Dispose();
            playcommon.FulshMemor();
            if (playcommon.lrc != null && playcommon.klrc != null)
            {

                File.WriteAllText("data\\data", playcommon.lrc);
                string[] af = File.ReadAllLines("data\\data", Encoding.UTF8);
                File.WriteAllText("data\\data1", playcommon.klrc);
                string[] af1 = File.ReadAllLines("data\\data1", Encoding.UTF8);
                worker.Dispose();
                Dispatcher.Invoke(new Action(delegate
                {
                    for (int i = 0; i <= af.Length - 1; i++)
                    {
                        string data = af[i].Remove(0, af[i].IndexOf("]") + 1);
                        if (data != "")
                        {
                            lrctime.Add(af[i].Remove(af[i].IndexOf("]")).Remove(0, 1).Remove(af[i].IndexOf(".") - 1));
                            lrcview.Items.Add(data);
                        }   
                    }
                    playcommon.FulshMemor();
                    try
                    {
                        if (playcommon.config[14] == "on")
                        {
                            bool isknown = false;
                            for (int i = 0; i <= af1.Length - 1; i++)
                            {
                                int startcount = 0;
                                if (isknown == false)
                                {
                                    try
                                    {
                                        string data = af1[i].Remove(af1[i].IndexOf("]")).Remove(0, 1).Remove(af1[i].IndexOf(".") - 1);
                                        for (int j = 0; j <= lrctime.Count - 1; j++)
                                        {
                                            if (lrctime[j] == data)
                                            {
                                                startcount = j;
                                                isknown = true;
                                                break;
                                            }
                                        }
                                    }
                                    catch (Exception)
                                    {

                                    }
                                }
                                else
                                {
                                    lrcview.Items[i] += "\n" + af1[i - 1].Remove(0, af1[i - 1].IndexOf("]") + 1) + "\n";
                                }
                            }
                        }
                        playcommon.FulshMemor();
                        runlogic(lrctime);
                        lrctime.Clear();
                    }
                    catch (Exception)
                    {
                        
                    }
                }));
                worker.Dispose();
            }
            
            worker.Dispose();
            playcommon.FulshMemor();
        }

        private void Lrcview_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}
