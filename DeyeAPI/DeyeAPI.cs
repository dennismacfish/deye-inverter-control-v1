using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace DeyeAPI
{
    public class JsonAPI
    {
        private HttpClient client;
        private string baseUrl;
        private string appId;
        private string appSecretX;
        private string accessToken;
        public JsonAPI(string baseUrl, string appId, string appSecret)
        {
            client = new HttpClient();
            this.baseUrl = baseUrl;
            this.appId = appId;
            this.appSecretX = appSecret;
            accessToken = "";
        }

        public bool AuthorizeAccess(string email, string password)
        {
            return Task.Run(async () => await GetAccessTokenAsync(email, password)).GetAwaiter().GetResult();         
        }

        public string GetStationList()
        {
            return Task.Run(async () => await GetStationListAsync()).GetAwaiter().GetResult();
        }

        public JsonDeviceList GetStationDeviceList(long stationId)
        {
            return Task.Run(async () => await GetStationDeviceListAsync(stationId)).GetAwaiter().GetResult();
        }

        public string GetDeviceMeasurePoints(string deviceSn, DeviceType deviceType)
        {
            return Task.Run(async () => await GetDeviceMeasurePointsAsync(deviceSn, deviceType)).GetAwaiter().GetResult();
        }

        public InverterMeasures GetDeviceHistory(string deviceSn, DeviceType deviceType, DateTime date)
        {
            return Task.Run(async () => await GetDeviceHistoryAsync(deviceSn, deviceType, date)).GetAwaiter().GetResult();
        }

        public InverterMeasures GetDeviceHistoryRaw(string deviceSn, DeviceType deviceType, DateTime date, InverterMeasurePointType[] measurePoints)
        {
            return Task.Run(async () => await GetDeviceHistoryRawAsync(deviceSn, deviceType, date, measurePoints)).GetAwaiter().GetResult();
        }

        public string GetDeviceList()
        {
            return Task.Run(async () => await GetDeviceListAsync()).GetAwaiter().GetResult();
        }

        private async Task<bool> GetAccessTokenAsync(string accountEmail, string accountPassword)
        {
            var requestUrl = $"{baseUrl}/v1.0/account/token?appId={appId}";

            var payload = new
            {
                appSecret = appSecretX,
                email = accountEmail,
                password = accountPassword // GetSha256Hash(accountPassword)
            };

            var request = new HttpRequestMessage(HttpMethod.Post, requestUrl)
            {
                Content = JsonContent.Create(payload)
            };

            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            // Parse according to Deye's token response structure
            string? token = doc.RootElement.GetProperty("accessToken").GetString();
            if (token != null)
            {
                accessToken = token;
                return true;
            }
            return false;
        }

        private async Task<string> GetStationListAsync()
        {
            var requestUrl = $"{baseUrl}/v1.0/station/list";

            var payload = new
            {
                page = 3,
                size = 50
            };

            var request = new HttpRequestMessage(HttpMethod.Post, requestUrl)
            {
                Content = JsonContent.Create(payload)
            };

            //request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Headers.Add("Authorization", "Bearer " + accessToken);

            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            return json;
        }

        private async Task<JsonDeviceList> GetStationDeviceListAsync(long stationId)
        {
            var requestUrl = $"{baseUrl}/v1.0/station/device";

            var payload = new
            {
                page = 1,
                size = 20,
                stationIds = new [] { stationId }
            };

            var request = new HttpRequestMessage(HttpMethod.Post, requestUrl)
            {
                Content = JsonContent.Create(payload)
            };

            //request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Headers.Add("Authorization", "Bearer " + accessToken);

            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();

            JsonDeviceList? result = JsonSerializer.Deserialize<JsonDeviceList>(json);
            if (result is null)
                throw new Exception("GetStationDeviceListAsync could not find devices for station: " + stationId);
            
            return result;
        }

        private async Task<string> GetDeviceListAsync()
        {
            var requestUrl = $"{baseUrl}/v1.0/device/list";

            var payload = new
            {
                page = 3,
                size = 50
            };

            var request = new HttpRequestMessage(HttpMethod.Post, requestUrl)
            {
                Content = JsonContent.Create(payload)
            };

            //request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Headers.Add("Authorization", "Bearer " + accessToken);

            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
           
            return json;
        }

        private async Task<string> GetDeviceMeasurePointsAsync(string deviceSn, DeviceType deviceType)
        {
            var requestUrl = $"{baseUrl}/v1.0/device/measurePoints";

            var payload = new
            {
                deviceSn = deviceSn,
                deviceType = deviceType.ToString().ToUpper()
            };

            var request = new HttpRequestMessage(HttpMethod.Post, requestUrl)
            {
                Content = JsonContent.Create(payload)
            };

            //request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Headers.Add("Authorization", "Bearer " + accessToken);

            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            
            return json;
        }

        private async Task<InverterMeasures> GetDeviceHistoryAsync(string deviceSn, DeviceType deviceType, DateTime date)
        {
            var requestUrl = $"{baseUrl}/v1.0/device/history";

            var payload = new
            {
                deviceSn = deviceSn,
                deviceType = deviceType.ToString().ToUpper(),
                startAt = date.ToLocalTime().ToString("yyyy-MM-dd"),
                endAt = date.ToLocalTime().ToString("yyyy-MM-dd"),
                granularity = 1,
                measurePoints = new []
                {
                    //InverterMeasurePointType.SOC.ToString()
                    //"SOC",
                    "DCPowerPV1",
                    "DCPowerPV2"
                }
            };

            //string jsonString = JsonSerializer.Serialize(payload);

            var request = new HttpRequestMessage(HttpMethod.Post, requestUrl)
            {
                Content = JsonContent.Create(payload)
            };

            request.Headers.Add("Authorization", "Bearer " + accessToken);

            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();

            InverterMeasures? result = JsonSerializer.Deserialize<InverterMeasures>(json);
            return result;
        }

        private async Task<InverterMeasures> GetDeviceHistoryRawAsync(string deviceSn, DeviceType deviceType, DateTime date, InverterMeasurePointType[] measurePoints)
        {
            var requestUrl = $"{baseUrl}/v1.0/device/historyRaw";

            long unixTimestamp = ((DateTimeOffset)(date.ToUniversalTime())).ToUnixTimeSeconds();
            string startTime_UNIX = unixTimestamp.ToString();
            unixTimestamp = ((DateTimeOffset)(date.AddDays(1).ToUniversalTime())).ToUnixTimeSeconds();
            string endTime_UNIX = unixTimestamp.ToString();

            var payload = new
            {
                deviceSn = deviceSn,
                deviceType = deviceType.ToString().ToUpper(),
                startTimestamp = startTime_UNIX,
                endTimestamp = endTime_UNIX,
                measurePoints = new string[measurePoints.Length]
            };

            for (int i = 0; i < measurePoints.Length; i++)
                payload.measurePoints[i] = measurePoints[i].ToString();

            //string jsonString = JsonSerializer.Serialize(payload);

            var request = new HttpRequestMessage(HttpMethod.Post, requestUrl)
            {
                Content = JsonContent.Create(payload)
            };

            request.Headers.Add("Authorization", "Bearer " + accessToken);

            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();

            InverterMeasures? result = JsonSerializer.Deserialize<InverterMeasures>(json);
            return result;
        }

        

    }
}
