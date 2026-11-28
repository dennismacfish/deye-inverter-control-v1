//+-------------------------------------------------------------------------------------
// 
// Amber Electricity API, added by Dennis Mackay-Fisher 2026
//
// 
// 
//+-------------------------------------------------------------------------------------

using System.Text.Json.Serialization;

namespace AmberElectricityAPI.Models;

public class Range
{
    [JsonPropertyName("min")]
    public float Min { get; set; }

    [JsonPropertyName("max")]
    public float max{ get; set; }
}
