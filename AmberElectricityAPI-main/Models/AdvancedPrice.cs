//+-------------------------------------------------------------------------------------
// 
// Amber Electricity API, added by Dennis Mackay-Fisher 2026
//
// 
// 
//+-------------------------------------------------------------------------------------

using System.Text.Json.Serialization;

namespace AmberElectricityAPI.Models;

public class AdvancedPrice
{
    [JsonPropertyName("low")]
    public float Low { get; set; }

    [JsonPropertyName("predicted")]
    public float Predicted { get; set; }

    [JsonPropertyName("high")]
    public float High { get; set; }
}