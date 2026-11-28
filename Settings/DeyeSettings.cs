using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Settings
{
    public record class DeyeAuthorisationSettings : SettingsBase
    {
        public string email { get; set; }
        public string passwordHash { get; set; }
        public string appId { get; set; }
        public string appSecret { get; set; }

        public DeyeAuthorisationSettings() : base(nameof(DeyeAuthorisationSettings) + ".json")
        {
            email = "";
            passwordHash = "";
            appId = "";
            appSecret = "";
        }

        public static string GetSha256Hash(string input)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input))).ToLower();
        }
    }

    public record class DeyeServer
    {
        public string serverName { get; internal set; }
        public string serverURL { get; internal set; }

        public DeyeServer(string name, string url)
        {
            serverName = name;
            serverURL = url;
        }
    }

    public record class DeyeStaticConfig : SettingsBase
    {
        public DeyeServer[] ServerList { get; internal set; }

        public DeyeStaticConfig() : base(nameof(DeyeStaticConfig) + ".json")
        {
            ServerList = new DeyeServer[]
            {
                new DeyeServer("Europe", "https://eu1-developer.deyecloud.com"),
                new DeyeServer("North America", "https://us1-developer.deyecloud.com"),
                new DeyeServer("Asia", "https://asia1-developer.deyecloud.com")
            };
        }
    }

    public record class DeyeServerSettings : SettingsBase
    {
        public string serverURL { get; set; } = "https://eu1-developer.deyecloud.com";

        public string modbusAddress { get; set; } = "";

        public string modbusPort { get; set; } = "502";

        public DeyeServerSettings() : base(nameof(DeyeServerSettings) + ".json")
        {

        }
    }
}
