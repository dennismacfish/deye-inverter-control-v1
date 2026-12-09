using AmberAccessUtilities;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Settings;
using TaranisInterfaces;
using TaranisInterfaces.InverterReadings;

namespace InverterAccessService.Services
{
    public interface IReceiveInverterReading
    {
        Task ReceiveInverterReadings(TaranisInterfaces.InverterReadings.InverterReading reading);
        Task ReceiveInverterPowerReadings(InverterPowerReading reading);
        Task ReceiveInverterEnergyReadings(InverterEnergyReading reading);
        Task ReceiveInverterBatteryReadings(InverterBatteryReading reading);
        //Task ReceiveAmberDayPrices(AmberDayPrices prices);
        Task ReceiveCurrentPrices(CurrentPriceRecord prices);
        Task ReceiveMessage(string user, string message);
        Task ReceiceChartData(ChartData chartData);
    }

    public class InverterHub(SettingsService settingsService, QueryInverterService queryInverterService,
            ILogger<InverterHub> logger) : Hub<IReceiveInverterReading>
    {
        public SettingsService SettingsService { get { return settingsService; } }
        public QueryInverterService QueryInverterService { get { return queryInverterService; } }

        public static NotificationController NotificationController { get; set; }

        public async Task<SettingsInverterControl_Raw> GetSettingsInverterControlAsync()
        {
            return new SettingsInverterControl_Raw(SettingsService.SettingsInverterControl); ;
        }

        public async Task<bool> SaveSettingsInverterControlAsync(SettingsInverterControl_Raw inverterControlRaw)
        {
            SettingsService.SettingsInverterControl = new SettingsInverterControl(inverterControlRaw);
            SettingsService.SettingsInverterControl.SaveSettings();
            return true;
        }

        public async Task<SettingsTimeOfUse_Raw?> GetSettingsTimeOfUseAsync()
        {
            SettingsTimeOfUse? tou = await QueryInverterService.GetCurrentInverterTOUAsync();
            if (tou is null)
                return null;
            return new SettingsTimeOfUse_Raw(tou); ;
        }

        public async Task<bool> SaveSettingsTimeOfUseAsync(SettingsTimeOfUse_Raw touSettingsRaw)
        {
            var touSettings = new SettingsTimeOfUse_Modbus(touSettingsRaw);
            await QueryInverterService.SetCurrentInverterTOUAsync(touSettings);
            return true;
        }

        public async Task<SettingsInverter_Raw?> GetSettingsInverterAsync()
        {
            SettingsInverter? si = SettingsService.SettingsInverterCopy;
            if (si is null)
                return null;
            return new SettingsInverter_Raw(si); ;
        }

        public async Task<bool> SaveSettingsInverterAsync(SettingsInverter_Raw settingsInverterRaw)
        {
            SettingsService.SettingsInverter = new SettingsInverter(settingsInverterRaw);
            SettingsService.SettingsInverter.SaveSettings();
            return true;
        }

        // Clients call this method to broadcast messages
        public async Task BroadcastMessage(string user, string message)
        {
            logger.LogInformation($"InverterHub.BroadcastMessage - Received from {user} - {message}", user, message); ;

            // Push the message to all connected clients
            await Clients.All.ReceiveMessage(user, message);
            //await Clients.All.SendAsync("ReceiveMessage", user, message);
        }

        public async Task ReceiveInverterReadings(TaranisInterfaces.InverterReadings.InverterReading reading)
        {
            await Clients.All.ReceiveInverterReadings(reading);
        }

        public override async Task OnConnectedAsync()
        {
            logger.LogInformation($"InverterHub.OnConnectedAsync - Client connected: {Context.ConnectionId}"); 
            await Clients.Caller.ReceiveCurrentPrices(NotificationController.CurrentPrices);
            await base.OnConnectedAsync();
        }

        public override Task OnDisconnectedAsync(Exception? exception)
        {
            logger.LogInformation($"InverterHub.OnDisconnectedAsync - Client disconnected: {Context.ConnectionId}");
            return base.OnDisconnectedAsync(exception);
        }
    }

    [ApiController]
    [Route("api/alerts")]
    public class NotificationController : ControllerBase
    {
        public CurrentPriceRecord CurrentPrices { get; private set; }

        private readonly IHubContext<InverterHub, IReceiveInverterReading> _hubContext;
        private ILogger<NotificationController> logger;

        // Inject the strongly-typed hub context
        public NotificationController(IHubContext<InverterHub, IReceiveInverterReading> hubContext, ILogger<NotificationController> logger)
        {
            _hubContext = hubContext;
            this.logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> SendReadings([FromBody] TaranisInterfaces.InverterReadings.InverterReading reading)
        {
            // Invoke the client method with full type safety
            await _hubContext.Clients.All.ReceiveInverterReadings(reading);

            return Ok("Readings broadcast successfully.");
        }

        [HttpPost]
        public async Task<IActionResult> SendPowerReadings([FromBody] InverterPowerReading reading)
        {
            // Invoke the client method with full type safety
            await _hubContext.Clients.All.ReceiveInverterPowerReadings(reading);

            return Ok("Readings broadcast successfully.");
        }

        [HttpPost]
        public async Task<IActionResult> SendEnergyReadings(
            [FromBody] InverterEnergyReading reading
        )
        {
            // Invoke the client method with full type safety
            await _hubContext.Clients.All.ReceiveInverterEnergyReadings(reading);

            return Ok("Readings broadcast successfully.");
        }

        [HttpPost]
        public async Task<IActionResult> SendBatteryReadings(
            [FromBody] InverterBatteryReading reading
        )
        {
            // Invoke the client method with full type safety
            await _hubContext.Clients.All.ReceiveInverterBatteryReadings(reading);

            return Ok("Readings broadcast successfully.");
        }

        /*
        [HttpPost]
        public async Task<IActionResult> SendDayPrices([FromBody] AmberDayPrices prices)
        {
            // Invoke the client method with full type safety
            await _hubContext.Clients.All.ReceiveAmberDayPrices(prices);

            return Ok("Readings broadcast successfully.");
        }
        */

        [HttpPost]
        public async Task<IActionResult> SendCurrentPrices([FromBody] CurrentPriceRecord prices)
        { 
            CurrentPrices = prices;
            // Invoke the client method with full type safety
            await _hubContext.Clients.All.ReceiveCurrentPrices(prices); 
            logger.LogInformation($"InverterHub.SendCurrentPrices: Buy {prices.ActualBuyPrice}  Sell {prices.ActualSellPrice}");

            return Ok("Readings broadcast successfully.");
        }

        [HttpPost]
        public async Task<IActionResult> SendChartData([FromBody] ChartData chartData)
        {
            // Invoke the client method with full type safety
            await _hubContext.Clients.All.ReceiceChartData(chartData);

            return Ok("Readings broadcast successfully.");
        }
    }
}
