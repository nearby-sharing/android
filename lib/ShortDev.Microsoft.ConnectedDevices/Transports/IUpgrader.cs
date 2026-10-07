using ShortDev.Microsoft.ConnectedDevices.Messages.Connection.TransportUpgrade;

namespace ShortDev.Microsoft.ConnectedDevices.Transports;

public interface IUpgrader
{
    ValueTask<EndpointMetadata> CreateUpgradeRequest(CancellationToken cancellationToken = default);
    ValueTask<(EndpointMetadata response, IReadOnlyList<EndpointInfo> endpoints)> CreateUpgradeResponse(EndpointMetadata metadata, CancellationToken cancellationToken = default);
    ValueTask<(EndpointMetadata response, CdpSocket socket)?> CreateUpgradeFinalization(EndpointInfo endpoint, EndpointMetadata metadata, CancellationToken cancellationToken = default);
    ValueTask Cancel();
}
