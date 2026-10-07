using ShortDev.Microsoft.ConnectedDevices.Messages.Connection.TransportUpgrade;
using ShortDev.Microsoft.ConnectedDevices.Transports.Network;
using System.Net;
using System.Net.Sockets;
using System.Text;
using static ShortDev.Microsoft.ConnectedDevices.Transports.WiFiDirect.MetaDataWriter;

namespace ShortDev.Microsoft.ConnectedDevices.Transports.WiFiDirect;

public sealed class WiFiDirectTransport(IWiFiDirectHandler handler) : ICdpTransport
{
    readonly IWiFiDirectHandler _handler = handler;

    TcpListener? _listener;

    public CdpTransportType TransportType { get; } = CdpTransportType.WifiDirect;
    public EndpointInfo GetEndpoint()
        => EndpointInfo.FromWiFiDirect(_handler.MacAddress);

    IUpgrader? ICdpTransport.Upgrader => field ??= new Upgrader(_handler);

    public Task<CdpSocket> ConnectAsync(EndpointInfo endpoint, CancellationToken cancellation = default)
        => throw new NotImplementedException();

    public async Task<CdpSocket> ConnectAsync(EndpointInfo endpoint, EndpointMetadata? metadata, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        ParseHostResponse(metadata.Value.Data, out var address, out var ssid, out var sharedKey);

        var hostIp = await _handler.ConnectAsync(endpoint.Address, new(ssid, sharedKey), cancellation);
        return await NetworkTransport.ConnectTcpAsync(EndpointInfo.FromWiFiDirectTcp(hostIp), cancellation);
    }

    public event DeviceConnectedEventHandler? DeviceConnected;
    public async Task Listen(CancellationToken cancellationToken)
    {
        var listener = _listener ??= new(IPAddress.Any, Constants.WfdTcpPort);
        await NetworkTransport.Listen(listener, socket => DeviceConnected?.Invoke(this, socket), cancellationToken);
    }

    public void Dispose()
    {
        try
        {
            _listener?.Dispose();
        }
        finally
        {
            _handler.Dispose();
        }
    }

    private sealed class Upgrader(IWiFiDirectHandler handler) : IUpgrader
    {
        readonly IWiFiDirectHandler _handler = handler;

        public ValueTask<EndpointMetadata> CreateUpgradeRequest(CancellationToken cancellationToken = default)
        {
            const GroupRole rolePreference = GroupRole.Client;

            var writer = EndianWriter.Create(Endianness.BigEndian, ConnectedDevicesPlatform.MemoryPool);
            WriteHeader(ref writer, MessageType.ClientAvailableForUpgrade, _handler.MacAddress);
            WriteField(ref writer, MessageValueType.RolePreference, [(byte)rolePreference]);
            return ValueTask.FromResult<EndpointMetadata>(new(CdpTransportType.WifiDirect, writer.Stream.WrittenMemory.ToArray()));
        }

        public async ValueTask<(EndpointMetadata response, IReadOnlyList<EndpointInfo> endpoints)> CreateUpgradeResponse(EndpointMetadata metadata, CancellationToken cancellationToken = default)
        {
            const GroupRole roleDecision = GroupRole.GroupOwner;

            ParseClientRequest(metadata.Data, out var deviceAddress, out var rolePreference);

            var groupInfo = await _handler.CreateAutonomousGroup(deviceAddress);

            var writer = EndianWriter.Create(Endianness.BigEndian, ConnectedDevicesPlatform.MemoryPool);
            WriteHeader(ref writer, MessageType.HostGetUpgradeEndpoints, _handler.MacAddress);
            WriteField(ref writer, MessageValueType.RoleDecision, [(byte)roleDecision]);
            WriteField(ref writer, MessageValueType.GOPreSharedKey, groupInfo.PreSharedKey.Span);
            WriteField(ref writer, MessageValueType.GOSSID, Encoding.UTF8.GetBytes(groupInfo.Ssid));

            EndpointMetadata response = new(CdpTransportType.WifiDirect, writer.Stream.WrittenMemory.ToArray());
            var endpoint = EndpointInfo.FromWiFiDirect(_handler.MacAddress);
            return (response, [endpoint]);
        }

        public async ValueTask<(EndpointMetadata response, CdpSocket socket)?> CreateUpgradeFinalization(EndpointInfo endpoint, EndpointMetadata metadata, CancellationToken cancellationToken = default)
        {
            var writer = EndianWriter.Create(Endianness.BigEndian, ConnectedDevicesPlatform.MemoryPool);
            WriteHeader(ref writer, MessageType.ClientFinalizeUpgrade, _handler.MacAddress);

            EndpointMetadata response = new(CdpTransportType.WifiDirect, writer.Stream.WrittenMemory.ToArray());
            return null; // TODO
        }

        public ValueTask Cancel()
            => ValueTask.CompletedTask;
    }
}
