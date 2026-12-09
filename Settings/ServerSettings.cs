using System;
using System.Collections.Generic;
using System.Text;

namespace Settings
{
    public record class ServerSettings : SettingsBase
    {
        public string InverterManufacturer { get; set; } = "Deye";

        public string InverterModel { get; set; } = "SUN-10K-SG02LP1-AU-AM3";

        public ServerSettings() : base(nameof(ServerSettings) + ".json")
        {

        }
    }
}
