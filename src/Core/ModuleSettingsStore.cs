using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace AOToolbox.Core
{
    public class ModuleSettingsStore
    {
        private readonly string _cacheDir;

        public ModuleSettingsStore(string baseDir)
        {
            _cacheDir = Path.Combine(baseDir, "cache");
            if (!Directory.Exists(_cacheDir))
            {
                Directory.CreateDirectory(_cacheDir);
            }
        }

        public T Load<T>(string moduleId) where T : class, new()
        {
            try
            {
                string path = GetFilePath(moduleId);
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    ser.MaxJsonLength = int.MaxValue;
                    T data = ser.Deserialize<T>(json);
                    if (data != null)
                    {
                        return data;
                    }
                }
            }
            catch
            {
            }
            return new T();
        }

        public void Save<T>(string moduleId, T settingsObj)
        {
            try
            {
                string path = GetFilePath(moduleId);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = int.MaxValue;
                string json = ser.Serialize(settingsObj);
                File.WriteAllText(path, json, Encoding.UTF8);
            }
            catch
            {
            }
        }

        private string GetFilePath(string moduleId)
        {
            string safe = (moduleId ?? "default").Replace('/', '_').Replace('\\', '_');
            return Path.Combine(_cacheDir, "settings_" + safe + ".json");
        }
    }
}
