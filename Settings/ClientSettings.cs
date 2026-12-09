using System;
using System.Collections.Generic;
using System.Text;

namespace Settings
{
    public record class ClientSettings : SettingsBase
    {
        private string _serverAddress = "";
        public string ServerAddress
        {
            get => _serverAddress;
            set
            {
                if (_serverAddress != value)
                {
                    _serverAddress = value;
                }
            }
        }

        private string _serverPort = "";
        public string ServerPort
        {
            get => _serverPort;
            set
            {
                if (_serverPort != value)
                {
                    _serverPort = value;
                }
            }
        }

        public ClientSettings() : base(nameof(ClientSettings) + ".json")
        {
            
        }
    }
}
