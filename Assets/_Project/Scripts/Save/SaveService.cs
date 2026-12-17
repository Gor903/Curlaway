using System;
using System.IO;
using UnityEngine;

namespace Curlaway.Save
{
    // Reads and writes the one save file; a write goes to a temp file that replaces the old save, and a load falls back to a leftover temp file.
    public sealed class SaveService<TData> where TData : class
    {
        const string TempSuffix = ".tmp";

        readonly Func<TData, TData> normalise;

        public string FilePath { get; }
        public TData Data { get; set; }
        public bool LoadedCorrupt { get; private set; }

        public SaveService(string filePath, Func<TData, TData> normalise)
        {
            FilePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
            this.normalise = normalise ?? throw new ArgumentNullException(nameof(normalise));
            Load();
        }

        public static string DefaultPath(string fileName)
        {
            return Path.Combine(Application.persistentDataPath, fileName);
        }

        // A missing or unreadable file hands null to the normaliser, which turns it into a new game.
        public void Load()
        {
            TData loaded = null;
            LoadedCorrupt = false;
            try
            {
                string source = File.Exists(FilePath) ? FilePath : FilePath + TempSuffix;
                if (File.Exists(source)) loaded = JsonUtility.FromJson<TData>(File.ReadAllText(source));
            }
            catch (Exception)
            {
                LoadedCorrupt = true;
            }

            Data = normalise(loaded);
        }

        public bool Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                string temp = FilePath + TempSuffix;
                File.WriteAllText(temp, JsonUtility.ToJson(Data));
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
                else File.Move(temp, FilePath);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
