using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.Win32;

namespace Teclapatas
{
    /// <summary>Preferencias y contadores, en %AppData%\Teclapatas\config.ini.</summary>
    internal sealed class Settings
    {
        public bool Dog, LeftHanded;
        public int CatCoat, DogCoat, Keyboard, Pad;
        public Headphones Headphones;
        public int SizePercent = 100;
        public bool TopMost = true, ShowBattery = true;
        public string Microphone = "";
        public bool Talk;                           // apagado hasta que la persona lo active
        public bool ClickThrough;
        public int X = int.MinValue, Y = int.MinValue;
        public long KeysTotal, KeysToday, NextMilestone = 10000;
        public string Day = "";

        public int Coat
        {
            get { return Dog ? DogCoat : CatCoat; }
            set { if (Dog) DogCoat = value; else CatCoat = value; }
        }

        private static string FilePath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    Config.AppName, "config.ini");
            }
        }

        public static Settings Load()
        {
            var s = new Settings();
            var map = new Dictionary<string, string>();
            try
            {
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('=');
                    if (i > 0) map[line.Substring(0, i)] = line.Substring(i + 1);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            s.Dog = Get(map, "dog", 0) == 1;
            s.LeftHanded = Get(map, "leftHanded", 0) == 1;
            s.CatCoat = Clamp(Get(map, "catCoat", 0), 0, Coats.Cats.Length - 1);
            s.DogCoat = Clamp(Get(map, "dogCoat", 0), 0, Coats.Dogs.Length - 1);
            s.Keyboard = Clamp(Get(map, "keyboard", 0), 0, Keyboards.All.Length - 1);
            s.Headphones = (Headphones)Clamp(Get(map, "headphones", 0), 0, 2);
            s.Pad = Clamp(Get(map, "pad", 0), 0, Pads.All.Length - 1);
            s.SizePercent = Clamp(Get(map, "size", 100), 40, 300);
            s.TopMost = Get(map, "topMost", 1) == 1;
            s.ClickThrough = Get(map, "clickThrough", 0) == 1;
            s.ShowBattery = Get(map, "battery", 1) == 1;
            if (!map.TryGetValue("mic", out s.Microphone)) s.Microphone = "";
            s.Talk = Get(map, "talk", 0) == 1;
            s.X = Get(map, "x", int.MinValue);
            s.Y = Get(map, "y", int.MinValue);
            s.KeysTotal = GetLong(map, "keysTotal", 0);
            s.KeysToday = GetLong(map, "keysToday", 0);
            s.NextMilestone = Math.Max(10000, GetLong(map, "nextMilestone", 10000));
            map.TryGetValue("day", out s.Day);
            s.RollDay();
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllLines(FilePath, new[]
                {
                    "dog=" + (Dog ? 1 : 0), "leftHanded=" + (LeftHanded ? 1 : 0), "catCoat=" + CatCoat, "dogCoat=" + DogCoat,
                    "keyboard=" + Keyboard, "pad=" + Pad, "headphones=" + (int)Headphones, "size=" + SizePercent, "topMost=" + (TopMost ? 1 : 0),
                    "battery=" + (ShowBattery ? 1 : 0), "talk=" + (Talk ? 1 : 0), "mic=" + Microphone, "clickThrough=" + (ClickThrough ? 1 : 0), "x=" + X, "y=" + Y,
                    "keysTotal=" + KeysTotal, "keysToday=" + KeysToday,
                    "nextMilestone=" + NextMilestone, "day=" + Day
                });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public void RollDay()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (Day != today) { Day = today; KeysToday = 0; }
        }

        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static bool StartWithWindows
        {
            get
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && k.GetValue(Config.AppName) != null;
            }
            set
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value)
                        k.SetValue(Config.AppName, "\"" + System.Windows.Forms.Application.ExecutablePath + "\"");
                    else
                        k.DeleteValue(Config.AppName, false);
                }
            }
        }

        private static int Get(Dictionary<string, string> m, string key, int fallback)
        {
            string v; int n;
            return m.TryGetValue(key, out v) && int.TryParse(v, out n) ? n : fallback;
        }

        private static long GetLong(Dictionary<string, string> m, string key, long fallback)
        {
            string v; long n;
            return m.TryGetValue(key, out v) && long.TryParse(v, out n) ? n : fallback;
        }

        private static int Clamp(int v, int min, int max) { return Math.Max(min, Math.Min(max, v)); }
    }
}
