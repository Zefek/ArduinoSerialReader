using Microsoft.Extensions.Options;
using System.IO.Ports;

namespace TemperatureSensorArduinoReader;

internal sealed class ArduinoSerialPort : IDisposable
{
    private readonly SerialPort serialPort;
    private readonly object writeLock = new();

    public ArduinoSerialPort(IOptions<TemperatureAppSettings> options)
    {
        serialPort = new SerialPort(options.Value.COMPort, 9600)
        {
            WriteTimeout = 1000
        };
    }

    public event SerialDataReceivedEventHandler DataReceived
    {
        add => serialPort.DataReceived += value;
        remove => serialPort.DataReceived -= value;
    }

    public bool IsOpen => serialPort.IsOpen;

    public void Open() => serialPort.Open();

    public void Close() => serialPort.Close();

    public byte[] ReadAvailable()
    {
        var buffer = new byte[serialPort.BytesToRead];
        var read = serialPort.Read(buffer, 0, buffer.Length);
        return read == buffer.Length ? buffer : buffer[..read];
    }

    public bool TryWriteLine(string line)
    {
        lock (writeLock)
        {
            if (!serialPort.IsOpen)
            {
                return false;
            }
            serialPort.Write(line + "\n");
            return true;
        }
    }

    public void Dispose() => serialPort.Dispose();
}
