using Microsoft.AspNetCore.SignalR.Client;
using InverterModel;

Console.WriteLine("Starting SignalR Client...");

// 1. Configure the connection to the server's hub endpoint
var connection = new HubConnectionBuilder()
    .WithUrl("http://localhost:5100/inverterHub")
    .WithAutomaticReconnect() // Automatically handles dropouts
    .Build();

// 2. Register a handler to listen for incoming messages from the server
connection.On<string, string>("ReceiveMessage", (user, message) =>
{
    Console.WriteLine($"\n[{user}]: {message}");
    Console.Write("Enter your message: "); // Re-prompt formatting
});

connection.On<InverterReading>("ReceiveInverterReadings", (reading) =>
{
    Console.WriteLine($"\n[Inverter Readings]: Grid Power = {reading.GridPower}, PV1 Power = {reading.PV1Power}");
    
});

// 3. Start the connection asynchronously
try
{
    await connection.StartAsync();
    Console.WriteLine("Connected to SignalR Server successfully!");
}
catch (Exception ex)
{
    Console.WriteLine($"Connection failed: {ex.Message}");
    return;
}

// 4. Send messages to the server using console input
//Console.Write("Enter your username: ");
string? username = "dennis"; // Console.ReadLine() ?? "Anonymous";

//Console.WriteLine("Type your message and press Enter (Type 'exit' to quit):");

while (true)
{
    await Task.Delay(1000);
    //Console.Write("Enter your message: ");
    //string? message = Console.ReadLine();

    //if (string.Equals(message, "exit", StringComparison.OrdinalIgnoreCase))
    //{
    //    break;
    //}

    /*
    if (!string.IsNullOrEmpty(message))
    {
        try
        {
            // Invoke the "BroadcastMessage" method on the server hub
            await connection.InvokeAsync("BroadcastMessage", username, message);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error sending message: {ex.Message}");
        }
    }
    */
}

// 5. Clean up connection when exiting
await connection.StopAsync();
