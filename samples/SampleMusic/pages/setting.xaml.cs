using ControlzEx.Theming;
using ModernWpf.Controls;
using ModernWpf.Demo.Views;
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace netmusiconline
{
    public partial class Setting : System.Windows.Controls.Page
    {
        bool isfirst = true;
        public Setting()
        {
            InitializeComponent();
            if (playcommon.config[5] == "on")
            {
                t1.IsOn = true;
            }
            if (playcommon.config[8] == "on")
            {
                t2.IsOn = true;
            }
            if (playcommon.config[11] == "on")
            {
                t3.IsOn = true;
            }
            if (playcommon.config[14] == "on")
            {
                t4.IsOn = true;
            }
            if (playcommon.config[17] == "on")
            {
                t7.IsOn = true;
            }
            if (playcommon.config[20] == "on")
            {
                t8.IsOn = true;
            }
            if (playcommon.config[26] == "on")
            {
                t9.IsOn = true;
            }
            color.ItemsSource = playcommon.coombo;
            playcommon.FulshMemor();
            isfirst = false;
        }

        private void ToggleSwitch_Toggled(object sender, RoutedEventArgs e)
        {
            if (isfirst == false)
            {
                if (t1.IsOn == true)
                {
                    playcommon.config[5] = "on";
                }
                else
                {
                    playcommon.config[5] = "off";
                }
                File.WriteAllLines("res\\config.F", playcommon.config);
            }
        }

        public delegate void theme(string themeid);
        public static event theme themechange;
        public static event theme Colorchanges;
        //ModernWpf.ThemeManager.Current.AccentColor = System.Windows.Media.Color.FromRgb(0,0,0);
        private void T2_Toggled(object sender, RoutedEventArgs e)
        {
            if (isfirst == false)
            {
                if (t2.IsOn == true)
                {

                    ModernWpf.ThemeManager.Current.ApplicationTheme = ModernWpf.ApplicationTheme.Dark;
                    playcommon.config[8] = "on";
                    themechange("Dark");
                }
                else
                {
                    themechange("Light");
                    ModernWpf.ThemeManager.Current.ApplicationTheme = ModernWpf.ApplicationTheme.Light;
                    playcommon.config[8] = "off";
                }
                File.WriteAllLines("res\\config.F", playcommon.config);
            }
        }

        private void T3_Toggled(object sender, RoutedEventArgs e)
        {
            ToggleSwitch toggleSwitch = sender as ToggleSwitch;
            if (toggleSwitch != null)
            {
                if (toggleSwitch.IsOn == true)
                {
                    playcommon.config[11] = "on";
                }
                else
                {
                    playcommon.config[11] = "off";
                }
            }
            File.WriteAllLines("res\\config.F", playcommon.config);
        }

        private void T4_Toggled(object sender, RoutedEventArgs e)
        {
            if (isfirst == false)
            {
                if (t4.IsOn == true)
                {
                    playcommon.config[14] = "on";
                }
                else
                {
                    playcommon.config[14] = "off";

                }
                File.WriteAllLines("res\\config.F", playcommon.config);
            }
        }

        private void Special_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                 
            }
            catch(Exception)
            {
                
            }
        }

        private void TextBlock_MouseDown(object sender, MouseButtonEventArgs e)
        {
            special.Visibility = Visibility.Visible;
        }

        private void Playa_Click(object sender, RoutedEventArgs e)
        {

        }

        private async void T7_Toggled(object sender, RoutedEventArgs e)
        {
            if (isfirst == false)
            {

                if (t7.IsOn == true)
                {
                    playcommon.config[17] = "on";
                }
                else
                {
                    playcommon.config[17] = "off";

                }
                File.WriteAllLines("res\\config.F", playcommon.config);
                Showmessage sh1 = new Showmessage("提示", "重启程序后，历史记录才能关闭或开启哦!", "azzz");
                await sh1.ShowAsync();
                Environment.Exit(-1);
            }
        }

        private void T8_Toggled(object sender, RoutedEventArgs e)
        {
            if (isfirst == false)
            {
                if (t8.IsOn == true)
                {
                    playcommon.config[20] = "on";
                }
                else
                {
                    playcommon.config[20] = "off";

                }
                File.WriteAllLines("res\\config.F", playcommon.config);
            }
        }

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ModernWpf.ThemeManager.Current.AccentColor = (Color)ColorConverter.ConvertFromString(playcommon.coo[color.SelectedIndex]);
            playcommon.config[23] = playcommon.coo[color.SelectedIndex];
            File.WriteAllLines("res\\config.F", playcommon.config);
            Colorchanges(playcommon.config[23]);
        }

        private async void T9_Toggled(object sender, RoutedEventArgs e)
        {
            if (isfirst == false)
            {
                if (t9.IsOn == true)
                {
                    playcommon.config[26] = "on";
                }
                else
                {
                    playcommon.config[26] = "off";

                }
                File.WriteAllLines("res\\config.F", playcommon.config);
                Showmessage sh1 = new Showmessage("提示", "重启程序后，才能生效哦!", "azzz");
                await sh1.ShowAsync();
                Environment.Exit(-1);
            }
        }
    }
}
