using ShortDev.Microsoft.ConnectedDevices.Transports;
using System.Collections.Concurrent;

namespace ShortDev.Microsoft.ConnectedDevices;

partial class ConnectedDevicesPlatform
{
    readonly ConcurrentDictionary<CdpTransportType, ICdpTransport> _transportMap = new();

    public IEnumerable<ICdpTransport> Transports => _transportMap.Values;

    public void AddTransport<T>(T transport) where T : ICdpTransport
    {
        _transportMap.AddOrUpdate(
            transport.TransportType,
            static (key, newTansport) => newTansport,
            (key, newTansport, oldTransport) =>
            {
                oldTransport.Dispose();
                return newTansport;
            },
            transport
        );
    }

    public ICdpTransport? TryGetTransport(CdpTransportType transportType)
        => _transportMap.GetValueOrDefault(transportType);

    internal IUpgrader? TryGetUpgrader(CdpTransportType transportType)
        => TryGetTransport(transportType)?.Upgrader;
}
