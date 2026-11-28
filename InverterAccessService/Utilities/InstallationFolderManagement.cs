using System;
using System.Collections.Generic;
using System.Text;

namespace InverterAccessService.Utilities
{
    using System;
    using System.IO;

    public class AppFolderManager
    {
        public static string EnsureAppFolderExists(string appName)
        {
            // Safely resolves to C:\Users\<User>\AppData\Local\<appName> on Windows
            // (or ~/.local/share/<appName> on Linux/macOS)
            string baseFolder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string appFolderPath = Path.Combine(baseFolder, appName);

            try
            {
                // Creates all directories in the path unless they already exist.
                // Safe to call even if the folder is already there.
                DirectoryInfo dirInfo = Directory.CreateDirectory(appFolderPath);
                return dirInfo.FullName;
            }
            catch (UnauthorizedAccessException ex)
            {
                // Handle missing write permissions
                Console.WriteLine($"Permission denied creating folder: {ex.Message}");
                throw;
            }
            catch (IOException ex)
            {
                // Handle file system errors (e.g., a file with the exact same name already exists)
                Console.WriteLine($"I/O error creating folder: {ex.Message}");
                throw;
            }
        }
    }

}
