namespace JsonArchiveManagement
{
    using System;
    using System.IO;
    using System.IO.Compression;
    using System.Runtime.InteropServices.ComTypes;
    using System.Text.Json;
    using AmberElectricityAPI.Models;
    using Settings;

    public class JsonArchiveManager
    {
        private string archiveName;
        private string archiveFolder;

        public static void DiagnosticDump(string archiveName, Object data)
        {
            JsonArchiveManager mgr = new JsonArchiveManager(
                "RecentHistory",
                "DiagnosticDump",
                archiveName + "_" + DateTime.Now.ToString("s")
            );
            mgr.SaveIntoArchive(
                archiveName,
                null,
                data.GetType().Name,
                data,
                null,
                FileMode.Create
            );
        }

        public JsonArchiveManager(string? subFolder, string? subSubFolder, string archiveName)
        {
            this.archiveName = archiveName;
            archiveFolder = SettingsBase.GetApplicationFolderName(true, subFolder, subSubFolder);
        }

        public void SaveIntoArchive(
            string source,
            string? device,
            string objectType,
            object data,
            int? index = null,
            FileMode fileMode = FileMode.OpenOrCreate,
            ZipArchiveMode archiveMode = ZipArchiveMode.Update
        )
        {
            List<ArchiveEntry> archiveEntries =
            [
                new ArchiveEntry(source, device, objectType, index, data),
            ];
            SaveIntoArchive(archiveEntries, fileMode, archiveMode);
        }

        public void SaveIntoArchive(
            List<ArchiveEntry> entries,
            FileMode fileMode = FileMode.Create, // Changed from OpenOrCreate
            ZipArchiveMode archiveMode = ZipArchiveMode.Create
        ) // Changed from Update
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            var zipName = Path.Combine(archiveFolder, archiveName + ".zip");
            try
            {
                using (FileStream zipToOpen = new FileStream(zipName, fileMode))
                {
                    using (ZipArchive archive = new ZipArchive(zipToOpen, archiveMode))
                    {
                        foreach (ArchiveEntry entry in entries)
                        {
                            ZipArchiveEntry jsonEntry = archive.CreateEntry(
                                entry.EntryName + ".json",
                                CompressionLevel.Optimal
                            );

                            using (Stream entryStream = jsonEntry.Open())
                            {
                                JsonSerializer.Serialize(entryStream, entry.Data, options);
                            }
                        }
                    } // ZipArchive closes perfectly here, cleanly writing the new directory index
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error saving entries to {zipName}: {ex.Message}", ex);
            }
        }


        public List<ArchiveEntry>? RestoreFromArchiven(string source, string? device, Type type)
        {
            string zipPath = Path.Combine(archiveFolder, archiveName + ".zip");
            List<ArchiveEntry> restoredEntries = new List<ArchiveEntry>();

            try
            { // Open the zip file as a read-only stream
                using FileStream zipStream = File.OpenRead(zipPath);
                using ZipArchive archive = new ZipArchive(zipStream, ZipArchiveMode.Read);

                archive
                    .Entries.ToList()
                    .ForEach(entry =>
                    {
                        string baseName = Path.GetFileNameWithoutExtension(entry.Name);
                        string prefix =
                            source + "_" + (device is null ? "" : (device + "_")) + type.Name;
                        if (!baseName.StartsWith(prefix))
                            return;
                        string endPart = baseName.Substring(prefix.Length);
                        int? index = null;
                        if (endPart.StartsWith("_"))
                        {
                            if (int.TryParse(endPart.Substring(1), out int parseIndex))
                                index = parseIndex;
                        }

                        ArchiveEntry archiveEntry = new ArchiveEntry(
                            source,
                            device,
                            Path.GetFileNameWithoutExtension(entry.Name),
                            index
                        ); // Remove .json extension

                        using Stream entryStream = entry.Open();
                        archiveEntry.Data = JsonSerializer.Deserialize(entryStream, type);
                        restoredEntries.Add(archiveEntry);
                    });
            }
            catch (FileNotFoundException)
            {
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error restoring entries from {zipPath}: {ex.Message}");
            }

            return restoredEntries;
        }
    }

    public class ArchiveEntry
    {
        public string Source { get; set; }
        public string? Device { get; set; }
        public string ObjectType { get; set; }
        public int? Index { get; set; }
        public string EntryName
        {
            get
            {
                return Source
                    + "_"
                    + (Device is null ? "" : Device + "_")
                    + ObjectType
                    + (Index.HasValue ? "_" + Index.Value : "");
            }
        }
        public object? Data { get; set; }

        public ArchiveEntry(
            string source,
            string? device,
            string objectType,
            int? index = null,
            object? data = null
        )
        {
            Source = source;
            Device = device;
            ObjectType = objectType;
            Index = index;
            Data = data;
        }

        public ArchiveEntry(
            string source,
            string objectType,
            int? index = null,
            object? data = null
        )
        {
            Source = source;
            Device = null;
            ObjectType = objectType;
            Index = index;
            Data = data;
        }
    }
}
