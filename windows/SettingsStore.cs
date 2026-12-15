using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Serialization;

namespace TeleArchiveNative
{
    public sealed class SettingsStore
    {
        public string RootDirectory { get; private set; }
        public string DataDirectory { get; private set; }
        public string SettingsPath { get; private set; }

        internal const string ProfileName = "TeleArchiveDesktop";
        private readonly string _previousSettings;

        public SettingsStore() : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ProfileName))
        {
            _previousSettings = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TeleArchiveNative", "settings.xml");
        }

        internal SettingsStore(string rootDirectory)
        {
            RootDirectory = rootDirectory;
            DataDirectory = Path.Combine(RootDirectory, "data");
            SettingsPath = Path.Combine(RootDirectory, "settings.xml");
            Directory.CreateDirectory(DataDirectory);
        }

        public AppSettings Load()
        {
            try
            {
                bool importing = !File.Exists(SettingsPath);
                string path = importing ? _previousSettings : SettingsPath;
                if (String.IsNullOrEmpty(path) || !File.Exists(path)) return new AppSettings();
                XmlSerializer serializer = new XmlSerializer(typeof(AppSettings));
                using (FileStream stream = File.OpenRead(path))
                {
                    AppSettings settings = serializer.Deserialize(stream) as AppSettings;
                    if (settings == null) return new AppSettings();
                    if (importing)
                    {
                        foreach (ArchiveEntry entry in settings.Archives)
                            if (!String.IsNullOrWhiteSpace(entry.JsonPath)) entry.DatabasePath = DatabasePathFor(entry.JsonPath);
                    }
                    return settings;
                }
            }
            catch
            {
                return new AppSettings();
            }
        }

        public void Save(AppSettings settings)
        {
            Directory.CreateDirectory(RootDirectory);
            string temp = SettingsPath + ".tmp";
            XmlSerializer serializer = new XmlSerializer(typeof(AppSettings));
            using (FileStream stream = File.Create(temp)) serializer.Serialize(stream, settings);
            if (File.Exists(SettingsPath)) File.Replace(temp, SettingsPath, null);
            else File.Move(temp, SettingsPath);
        }

        public string DatabasePathFor(string jsonPath)
        {
            string canonical = Path.GetFullPath(jsonPath).ToUpperInvariant();
            byte[] bytes = Encoding.UTF8.GetBytes(canonical);
            byte[] hash;
            using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(bytes);
            StringBuilder name = new StringBuilder();
            for (int i = 0; i < 12; i++) name.Append(hash[i].ToString("x2"));
            return Path.Combine(DataDirectory, name + ".db");
        }
    }
}
