using ShortDev.Microsoft.ConnectedDevices.Transports.Bluetooth;
using System.Data;
using System.Net.NetworkInformation;

namespace ShortDev.Microsoft.ConnectedDevices.Test.Transports.Bluetooth;

public class BLeBeaconTest
{
    private static readonly PhysicalAddress DeviceAddress = PhysicalAddress.Parse("02:00:00:00:00:01");

    [Theory]
    [InlineData("Office-PC")]
    [InlineData("\u6d4b\u8bd5\u673a")]
    public void RoundtripDeviceName(string deviceName)
    {
        var buffer = new BLeBeacon(DeviceType.Linux, DeviceAddress, deviceName).ToArray();

        var result = BLeBeacon.TryParse(buffer, out var beacon);

        Assert.True(result);
        Assert.NotNull(beacon);
        Assert.Equal(expected: DeviceType.Linux, actual: beacon.DeviceType);
        Assert.Equal(expected: DeviceAddress, actual: beacon.MacAddress);
        Assert.Equal(expected: deviceName, actual: beacon.DeviceName);
    }

    [Theory]
    [InlineData("\u8fd9\u4e2a\u8bbe\u5907\u7684\u540d\u79f0\u592a\u957f\u4e86\u3002", "\u8fd9\u4e2a\u8bbe\u5907\u7684")]
    public void DontCropMultiCharLetters(string longName, string croppedName)
    {
        var buffer = new BLeBeacon(DeviceType.Linux, DeviceAddress, longName).ToArray();

        var result = BLeBeacon.TryParse(buffer, out var beacon);

        Assert.True(result);
        Assert.NotNull(beacon);
        Assert.Equal(expected: croppedName, actual: beacon.DeviceName);
    }
}
