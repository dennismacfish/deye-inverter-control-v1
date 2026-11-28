using System;
using System.Collections.Generic;
using System.Text;

namespace Settings
{
    public record class SettingsAnalysis : SettingsBase
    {
        // The duration of each interval in minutes
        public int IntervalDuration { get; internal set; } = 5;

        public int IntervalCount { get { return 24 * 60 / IntervalDuration; } }

        public string AmberApiKey { get; private set; } = "psk_977a2a19670c65e9f782fd63b9f51d8c";

        public SettingsCoordinates Coordinates = new SettingsCoordinates(-27.567f, 153.306f);

        public SettingsAnalysis() : base(nameof(SettingsAnalysis) + ".json")
        {
        }
    }

    public record class SettingsCoordinates(float latitude, float longitude);
}
