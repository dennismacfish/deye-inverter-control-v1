using System;
using System.Collections.Generic;
using System.Text;
//using CoordinateSharp;
using Settings;
using Innovative.SolarCalculator;

namespace InverterAccessService.AnalysisUtilities
{
    public class Coordinates
    {
        
        /*
        // Returns the next Sunrise and Sunset DateTimes that are after the requested DateTime
        public static (DateTime sunrise, DateTime sunset) SunriseSunsetDateTimes(Settings.SettingsCoordinates coords, DateTime? asAt = null)
        {
            
            DateTime localTime = DateTime.Now;
            localTime = new DateTime(DateOnly.FromDateTime(localTime), TimeOnly.FromDateTime(localTime), DateTimeKind.Local);

            DateTime? sunrise;
            DateTime? sunset;

            (sunrise, sunset) = SunriseSunsetDateTimesCore(coords, localTime);

            return (sunrise.Value, sunset.Value);

        }

        private static (DateTime sunrise, DateTime sunset) SunriseSunsetDateTimesCore(Settings.SettingsCoordinates coords, DateTime dateTime)
        {
            GlobalSettings.Allow_Coordinate_DateTimeKind_Specification = true;

            // Instantiate with location coordinates and target date
            Coordinate coord = new Coordinate(coords.latitude, coords.longitude, dateTime);

            // CoordinateSharp calculates sunrise in UTC by default
            DateTime? sunrise = coord.CelestialInfo.SunRise;
            DateTime? sunset = coord.CelestialInfo.SunSet;

            if (sunrise is null || sunset is null)
                throw new Exception("Sunrise and / or Sunset time is null");

            return (sunrise.Value, sunset.Value);
        }
        */

        public static (DateTime sunrise, DateTime sunset) SunriseSunsetDateTimes(Settings.SettingsCoordinates coords, DateTime? dateTime = null)
        {
            //
            // Geo coordinates of Oak Street Beach in Chicago, IL
            //
            // NOTE: the .Date is not necessary but is included to demonstrate that time input 
            // does not affect the output. Time will be returned in the current time zone so it 
            // will need to be adjusted to the time zone where the coordinates are from (there 
            // are services that can be used to get time zone from a latitude and longitude position).
            //
            TimeZoneInfo cst = TimeZoneInfo.Local;
            SolarTimes solarTimes = new SolarTimes((dateTime.HasValue ? dateTime.Value : DateTime.Now).Date, coords.latitude,coords.longitude);
            DateTime sunrise = TimeZoneInfo.ConvertTimeFromUtc(solarTimes.Sunrise.ToUniversalTime(), cst);
            DateTime sunset = TimeZoneInfo.ConvertTimeFromUtc(solarTimes.Sunset.ToUniversalTime(), cst);
            return (sunrise, sunset);
        }
    }
}
