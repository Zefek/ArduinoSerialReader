using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Buffers;
using System.IO.Ports;
using System.Text;
using TemperatureSensorArduinoReader.Resolvers;

namespace TemperatureSensorArduinoReader;

internal class Worker : BackgroundService
{
    private readonly ArduinoSerialPort serialPort;
    private readonly ILogger<Worker> logger;
    private readonly IServiceProvider serviceProvider;
    private readonly TX07KTXCResolver resolver;
    private CancellationToken cancellationToken;

    public Worker(ILogger<Worker> logger, IServiceProvider serviceProvider, TX07KTXCResolver resolver, ArduinoSerialPort serialPort)
    {
        this.logger = logger;
        this.serviceProvider = serviceProvider;
        this.resolver = resolver;
        this.serialPort = serialPort;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        cancellationToken = stoppingToken;
        logger.LogInformation("Worker running at: {Time}", DateTimeOffset.Now);

        using var scope = serviceProvider.CreateScope();
        var sensorService = scope.ServiceProvider.GetService<SensorService>();
        await sensorService!.SendAllSensorsDiscovery(stoppingToken);
        serialPort.DataReceived += Sp_DataReceived;
        serialPort.Open();
        while (!stoppingToken.IsCancellationRequested)
        {
            // Keep the service running
            await Task.Delay(1000, stoppingToken);
        }
    }

    private async void Sp_DataReceived(object sender, SerialDataReceivedEventArgs e)
    {
        logger.LogInformation("Data received at: {Time}", DateTimeOffset.Now);
        Thread.Sleep(1000);
        var buffer = serialPort.ReadAvailable();
        await ProcessBuffer(buffer, cancellationToken);
    }

    async Task ProcessBuffer(byte[] buffer, CancellationToken cancellationToken)
    {
        var data = new List<byte>();
        for (int i = 0; i < buffer.Length; i++)
        {
            if (buffer[i] == 13 && buffer[i + 1] == 10)
            {
                if (data.Count != 5)
                {
                    //Error - musí jich být pět
                }
                else
                {
                    StringBuilder sb = new StringBuilder();
                    foreach (var d in data)
                    {
                        sb.Append(string.Format("{0:X2}", d));
                    }
                    logger.LogInformation("Data received: {Data}", sb.ToString());
                    using var scope = serviceProvider.CreateScope();
                    var sensorPipeline = scope.ServiceProvider.GetService<SensorPipeline>();
                    var payload = new ReadOnlySequence<byte>(data.ToArray(), 0, data.Count);
                    var sensorData = resolver.Resolve(payload);
                    await sensorPipeline!.Process(sensorData, cancellationToken);
                }
                data.Clear();
            }
            else
            {
                data.Add(buffer[i]);
            }
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Worker stopping at: {Time}", DateTimeOffset.Now);
        if (serialPort.IsOpen)
        {
            serialPort.Close();
        }
        return base.StopAsync(cancellationToken);
    }
}
