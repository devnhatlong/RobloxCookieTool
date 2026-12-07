using System;
using System.Collections.Generic;
using System.IO;

namespace RobloxCookieTool
{
    /// <summary>Tiny key=value settings file stored next to the exe (settings.ini).</summary>
    internal static class Settings
    {
        private static readonly string Path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.ini");
        private static readonly Dictionary<string, string> Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        static Settings() => Load();

        public static string ApiKey
        {
            get => Get("ApiKey");
            set => Set("ApiKey", value);
        }

        public static string Get(string key) => Values.TryGetValue(key, out string v) ? v : string.Empty;

        public static void Set(string key, string value)
        {
            Values[key] = value ?? string.Empty;
            Save();
        }

        private static void Load()
        {
            try
            {
                if (!File.Exists(Path)) return;

                foreach (string Line in File.ReadAllLines(Path))
                {
                    int Eq = Line.IndexOf('=');
                    if (Eq <= 0) continue;

                    Values[Line.Substring(0, Eq).Trim()] = Line.Substring(Eq + 1).Trim();
                }
            }
            catch { }
        }

        private static void Save()
        {
            try
            {
                var Lines = new List<string>();
                foreach (var Pair in Values) Lines.Add($"{Pair.Key}={Pair.Value}");
                File.WriteAllLines(Path, Lines);
            }
            catch { }
        }
    }
}
