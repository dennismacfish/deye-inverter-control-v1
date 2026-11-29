using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace InverterAccessService.Utilities
{
    public class VersionInfo
    {
        public static string GetProgramVersion()
        {
            string? version = Assembly.GetEntryAssembly()?
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
                .InformationalVersion;

            if (version is null)
                version = GetModuleVersion();

            return version;
        }

        public static string GetModuleVersion()
        {
            string? version = Assembly.GetExecutingAssembly()
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
                .InformationalVersion;

            return version ?? "Unknown";
        }

        public static void LogProgramVersion(ILogger logger)
        {
            string version = GetProgramVersion();
            logger.LogInformation("Program Version: {version}", version);
        }

        public static void LogModuleVersion(ILogger logger)
        {
            string version = GetProgramVersion();
            logger.LogInformation("Module Version: {version}", version);
        }
    }
}
