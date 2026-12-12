using System.Diagnostics.CodeAnalysis;
using System.Net.NetworkInformation;
using System.Text;
using System.Text.Unicode;

namespace ShortDev.Microsoft.ConnectedDevices.Transports.Bluetooth;

public sealed record BLeBeacon(DeviceType DeviceType, PhysicalAddress MacAddress, string DeviceName)
{
    [Flags]
    enum BeaconFlags : byte
    {
        MyDevice,
        Public
    }

    public static bool TryParse(byte[] beaconData, [MaybeNullWhen(false)] out BLeBeacon data)
    {
        data = null;

        if (beaconData == null)
            return false;

        var reader = EndianReader.FromMemory(Endianness.BigEndian, beaconData);

        var scenarioType = (ScenarioType)reader.ReadUInt8();
        if (scenarioType != ScenarioType.Bluetooth)
            return false;

        var deviceType = (DeviceType)reader.ReadUInt8();

        var versionAndFlags = reader.ReadUInt8();
        if (versionAndFlags >> 5 != 1)
            return false; // wrong version

        var flags = (BeaconFlags)(versionAndFlags & 0x1f);
        if ((int)flags >= 2)
            return false; // wrong flags

        /* deviceStatus */
        _ = (ExtendedDeviceStatus)reader.ReadUInt8();

        if (flags != BeaconFlags.Public)
            return false;

        var deviceAddress = reader.ReadPhysicalAddress();

        var deviceNameLength = Math.Min(
            Constants.BLeBeaconDeviceNameMaxByteLength,
            reader.Stream.Length - reader.Stream.Position
        );
        Span<byte> deviceNameBuffer = stackalloc byte[(int)deviceNameLength];
        reader.ReadBytes(deviceNameBuffer);

        data = new(
            deviceType,
            deviceAddress,
            Encoding.UTF8.GetString(deviceNameBuffer)
        );

        return true;
    }

    public byte[] ToArray()
    {
        var writer = EndianWriter.Create(Endianness.LittleEndian, ConnectedDevicesPlatform.MemoryPool);
        try
        {
            writer.Write((byte)ScenarioType.Bluetooth);
            writer.Write((byte)DeviceType);

            byte versionAndFlags = (byte)BeaconFlags.Public;
            versionAndFlags |= Constants.BLeBeaconVersion << 5;
            writer.Write(versionAndFlags);

            var deviceStatus = ExtendedDeviceStatus.RemoteSessionsNotHosted | ExtendedDeviceStatus.NearShareAuthPolicyPermissive;
            writer.Write((byte)deviceStatus);

            writer.Write(MacAddress);

            Span<byte> deviceNameBuffer = stackalloc byte[Constants.BLeBeaconDeviceNameMaxByteLength];
            Utf8.FromUtf16(DeviceName, deviceNameBuffer, out _, out var bytesWritten);
            writer.Write(deviceNameBuffer[..bytesWritten]);

            return writer.Stream.WrittenSpan.ToArray();
        }
        finally
        {
            writer.Dispose();
        }
    }
}
