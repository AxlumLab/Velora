using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;

namespace netmusiconline
{
    class playcommon
    {

        [DllImport("kernel32.dll")]
        public static extern bool SetProcessWorkingSetSize(IntPtr proc, int min, int max);
        public static void FulshMemor()
        {
            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
                SetProcessWorkingSetSize(System.Diagnostics.Process.GetCurrentProcess().Handle, -1, -1);
        }
        public static bool nowaplay { get; set; } = false;
        public static bool lgcisget { get; set; } = false;
        public static bool isplaying { get; set; } = false;
        public static bool islogin { get; set; } = false;

        public static string Token { set; get; } = null;
        public static string wbR { set; get; } = null;

        public static List<String> Artid { set; get; } = new List<string>();

        public static List<string> coo { get; set; } = new List<string>();
        public static List<string> coombo { get; set; } = new List<string>();

        public static string ProfileImage { set; get; } = null;
        public static string ProfileNickname { set; get; } = null;
        public static string Profileavstart { set; get; } = null;
        public static string Playto { set; get; } = null;
        public static string ProfileDesp { set; get; } = null;
        
        public static string detillimage { get; set; } = null;
        public static string lrc { get; set; } = null;
        public static string klrc { get; set; } = null;
        public static string chatid { get; set; } = null;
        public static string songname { get; set; } = null;
        public static string playname { get; set; } = null;
        public static string imgurl { get; set; } = null;
        public static List<String> whomade { get; set; } = new List<string>();
        public static string backti { get; set; } = null;
        public static string backt2 { get; set; } = null;

        public static int Selectindex { set; get; } = 0;

        public static WebClient wc = new WebClient();
        public static int playindex { get; set; } = 0;
        public static int chatpageid { get; set; } = 0;
        public static int logicnow { get; set; } = 0;
        public static int logicindex { get; set; } = 0;
        public static List<String> playlistname { get; set; } = new List<string>();
        public static List<String> playlistnameid { get; set; } = new List<string>();

        public static string username { set; get; } = null;
        public static string password { set; get; } = null;

        public static List<string> nodata = new List<string>();
        public static List<string> forece = new List<string>();
        public static List<string> playdetilid { get; set; } = new List<string>();
        //public static JArray idss { get; set; } = null;
        public static List<string> playlistid { get; set; } = new List<string>();

        private static readonly string ConfigPath = Path.Combine("res", "config.F");

        public static string[] config { get; set; } = LoadConfig();

        private static string[] LoadConfig()
        {
            var defaults = new string[27];
            Array.Fill(defaults, string.Empty);
            foreach (var index in new[] { 5, 8, 11, 14, 17, 20, 26 })
                defaults[index] = "off";
            defaults[23] = "#0078D4";
            if (File.Exists(ConfigPath))
            {
                var saved = File.ReadAllLines(ConfigPath);
                Array.Copy(saved, defaults, Math.Min(saved.Length, defaults.Length));
            }

            return defaults;
        }

        internal static void DeleteUserFile(string name)
        {
            var path = Path.Combine("res", "user", name);
            if (File.Exists(path))
                File.Delete(path);
        }

        internal static void SaveConfig()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath)!);
            File.WriteAllLines(ConfigPath, config);
        }

        public static bool IsopenM { set; get; } = false;
        public static bool islogintime { set; get; } = false;
    }
}
