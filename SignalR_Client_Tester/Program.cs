namespace SignalR_Client_Tester
{
    using Microsoft.AspNetCore.SignalR.Client;
    using System;
    using System.Threading.Tasks;

    class Program
    {
        // Define the shared data model for marshalling
        public class MessageData
        {
            public string User { get; set; }
            public string Message { get; set; }
            public DateTime Timestamp { get; set; }
        }

        static async Task Main(string[] args)
        {
            var connection = new HubConnectionBuilder()
                .WithUrl("http://localhost:5100/chathub")
                .WithAutomaticReconnect()
                .Build();

            
            connection.On<string>("ReceiveMessage", (msg) =>
            {
                Console.WriteLine("Received: " + msg);
            });

            try
            {
                await connection.StartAsync();
                Console.WriteLine("Connected! Type a message and press Enter to send.");

                while (true)
                {
                    string input = Console.ReadLine();
                    if (string.IsNullOrWhiteSpace(input)) break;

                    // Create the strongly typed object
                    var payload = new MessageData
                    {
                        User = "ConsoleClient",
                        Message = input,
                        Timestamp = DateTime.UtcNow
                    };

                    // 2. SEND: Marshals the C# object into JSON for the server
                    // InvokeAsync waits for server completion; use SendAsync for fire-and-forget
                    await connection.InvokeAsync("SendMessage", input);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
            finally
            {
                await connection.DisposeAsync();
            }
        }
    }

}
