namespace TemperatureSensorArduinoReader;

/// <summary>
/// Builds the frame of the wireless sensor expected by the weather station.
/// The Arduino transmits the first 42 bits (MSB first); the frame is sent to it
/// as 12 hex characters (6 bytes, the last 6 bits are zero padding).
/// <code>
/// bits  0-7   sensor id
/// bits  8-9   flags (always 00 on the original sensor)
/// bits 10-11  channel - 1
/// bits 12-23  temperature in 0.1 °C, 12-bit two's complement
/// bits 24-30  humidity in %
/// bits 31-35  always 00100 on the original sensor
/// bits 36-41  checksum: sum of the first 9 nibbles &amp; 0x3F
/// </code>
/// </summary>
internal static class WeatherStationFrame
{
    public const int MinSensorId = 0;
    public const int MaxSensorId = 255;
    public const int MinChannel = 1;
    public const int MaxChannel = 3;

    public static string Build(int sensorId, int channel, double temperature, int humidity)
    {
        if (sensorId < MinSensorId || sensorId > MaxSensorId)
        {
            throw new ArgumentOutOfRangeException(nameof(sensorId), sensorId, "Sensor id must be 0-255.");
        }
        if (channel < MinChannel || channel > MaxChannel)
        {
            throw new ArgumentOutOfRangeException(nameof(channel), channel, "Channel must be 1-3.");
        }

        var tenths = (int)Math.Clamp(Math.Round(temperature * 10, MidpointRounding.AwayFromZero), -2048, 2047) & 0xFFF;
        var relativeHumidity = Math.Clamp(humidity, 0, 100);

        var frame = new byte[6];
        frame[0] = (byte)sensorId;
        frame[1] = (byte)(((channel - 1) << 4) | (tenths >> 8));
        frame[2] = (byte)(tenths & 0xFF);
        int c = 1; // konstanta, 0-31
        frame[3] = (byte)((relativeHumidity << 1) | (c >> 4));
        frame[4] = (byte)((c & 0x0F) << 4);

        var sum = 0;
        for (var nibble = 0; nibble < 9; nibble++)
        {
            sum += nibble % 2 == 0 ? frame[nibble / 2] >> 4 : frame[nibble / 2] & 0x0F;
        }
        sum &= 0x3F;

        frame[4] |= (byte)(sum >> 2);
        frame[5] = (byte)((sum & 0x03) << 6);
        return Convert.ToHexString(frame);
    }
}
