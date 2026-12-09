using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Settings
{
    public abstract record class SettingsBase
    {
        public static readonly string ApplicationName = "Taranis";

        static SettingsBase()
        {
        }

        public SettingsBase(string fileName)
        {
            SettingsFileName = fileName;
        }

        [JsonIgnore]
        public string SettingsFileName { get; private set; }

        /*
        // An override for the following is required for Settings that represent Modbus register valued
        protected virtual void ExtractModbusValues(RegisterRangeForGroupId registerRange)
        {
            throw new Exception("An override method for LoadModbusValues is required here");
        }

        public virtual RegisterRangeForGroupId[] StoreModbusValues()
        {
            throw new Exception("An override method for StoreModbusValues is required here");
        }
        */

        public void SaveSettings()
        {
            string fileFolder = GetApplicationFolderName(true);
            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };
            var name = Path.Combine(fileFolder, SettingsFileName);
            try
            {
                string jsonString = JsonSerializer.Serialize(this, this.GetType(), options);

                File.WriteAllText(Path.Combine(fileFolder, SettingsFileName), jsonString);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving settings to {name}: {ex.Message}");
            }
        }

        public static string GetApplicationFolderName(bool createIfNotExists = false, string? subFolderName = null, string? subSubFolderName = null)
        {
            // 1. Get the base OS-specific application data directory
            string baseDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            // 2. Combine with your specific application name
            string appConfigDir = Path.Combine(baseDir, ApplicationName);

            // 3. Ensure the directory exists before saving files
            if (createIfNotExists && !Directory.Exists(appConfigDir))
            {
                try
                {
                    Directory.CreateDirectory(appConfigDir);
                }
                catch (Exception ex)
                {
                    throw new Exception($"Error creating application directory {appConfigDir}: {ex.Message}");
                }
            }

            if (string.IsNullOrEmpty(subFolderName))
                return appConfigDir;

            appConfigDir = Path.Combine(appConfigDir, subFolderName);

            if (createIfNotExists && !Directory.Exists(appConfigDir))
            {
                try
                {
                    Directory.CreateDirectory(appConfigDir);
                }
                catch (Exception ex)
                {
                    throw new Exception($"Error creating application directory {appConfigDir}: {ex.Message}");
                }
            }

            if (string.IsNullOrEmpty(subSubFolderName))
                return appConfigDir;

            appConfigDir = Path.Combine(appConfigDir, subSubFolderName);

            if (createIfNotExists && !Directory.Exists(appConfigDir))
            {
                try
                {
                    Directory.CreateDirectory(appConfigDir);
                }
                catch (Exception ex)
                {
                    throw new Exception($"Error creating application directory {appConfigDir}: {ex.Message}");
                }
            }
            return appConfigDir;
        }

        public static T LoadSettings<T>() where T : new()
        {
            string fileFolder = GetApplicationFolderName(true);
            var name = Path.Combine(fileFolder, typeof(T).Name + ".json");
            string jsonString;
            try
            {
                jsonString = File.ReadAllText(name);
            }
            catch (FileNotFoundException)
            {
                return new T();
            }
            catch (Exception ex)
            {
                throw new Exception($"Error loading settings from {name}: {ex.Message}");
            }

            T? obj;
            try
            {
                obj = JsonSerializer.Deserialize<T>(jsonString);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error deserializing settings from {name}: {ex.Message}");
            }

            if (obj is null)
                return new T();
            else
                return obj;
        }
    }

}
