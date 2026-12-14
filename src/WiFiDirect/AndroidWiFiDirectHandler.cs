using Android.Content;
using Android.Net.Wifi.P2p;
using ShortDev.Microsoft.ConnectedDevices.Transports.WiFiDirect;
using System.Net;
using System.Net.NetworkInformation;
using System.Security.Cryptography;

namespace NearShare.WiFiDirect;

internal sealed class AndroidWiFiDirectHandler : IWiFiDirectHandler
{
    public Context Context { get; }
    public WifiP2pManager Manager { get; }
    public WifiP2pManager.Channel Channel { get; }
    public AndroidWiFiDirectHandler(Context context)
    {
        Context = context;
        Manager = (WifiP2pManager?)context.GetSystemService(Context.WifiP2pService) ?? throw new InvalidOperationException($"Could not get {nameof(WifiP2pManager)}");
        Channel = Manager.Initialize(context, context.MainLooper, null) ?? throw new InvalidOperationException("Could not create WiFi-Direct channel");
    }

    public bool IsEnabled => true;  // TODO

    public PhysicalAddress MacAddress { get; } = PhysicalAddress.Parse("EA:C9:13:64:89:5C");

    public async Task<IPAddress> ConnectAsync(string address, GroupInfo groupInfo, CancellationToken cancellationToken = default)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(35))
            throw new InvalidOperationException("Not supported on OS < 35");

        var group = await Manager.ConnectAsync(
            Channel,
            new WifiP2pConfig.Builder()
                .SetNetworkName(groupInfo.Ssid)
                .SetPassphrase(Convert.ToHexString(groupInfo.PreSharedKey.Span))
                .SetDeviceAddress(Android.Net.MacAddress.FromString(address))
                .Build()
        );
        if (group.IsGroupOwner || group.Owner is not { } owner)
            throw new InvalidOperationException("Device has no remte GO");

        if (!IPAddress.TryParse(owner.IpAddress?.ToString(), out var ownerIp))
            throw new InvalidOperationException("GO IP is not known");

        return ownerIp;
    }

    public async Task<GroupInfo> CreateAutonomousGroup(PhysicalAddress peerAddress)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(35))
            throw new InvalidOperationException("Not supported on OS < 35");

        await Manager.StopDiscoveryAsync(Channel);

        var groupInfo = await Manager.RequestGroupInfoAsync(Channel);
        if (groupInfo != null)
            await Manager.RemoveGroupAsync(Channel);

        WifiP2pConfig config = new WifiP2pConfig.Builder()
            .SetNetworkName(Helper.RandomSsid)
            .SetPassphrase(Helper.RandomPassphrase)
            .SetDeviceAddress(Android.Net.MacAddress.FromBytes(peerAddress.GetAddressBytes()))
            .Build();

        groupInfo = await Manager.CreateGroupAsync(Channel, config);
        System.Diagnostics.Debug.Print($"SSID={groupInfo.NetworkName}, PWD={groupInfo.Passphrase}, Peer={peerAddress}");
        return GroupInfo.Create(groupInfo.NetworkName ?? "", groupInfo.Passphrase ?? "");
    }

    public void Dispose()
    {
        Manager.RemoveGroup(Channel, null);
        Manager.CancelConnect(Channel, null);
        Manager.StopPeerDiscovery(Channel, null);
    }
}

file static class Helper
{
    const string SsidPrefix = "DIRECT-";
    const string Alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";
    const string AlphabetWithDigits = $"{Alphabet}1234567890";

    public static string RandomSsid => string.Concat(SsidPrefix, RandomNumberGenerator.GetString(Alphabet, 32 - SsidPrefix.Length));
    public static string RandomPassphrase => RandomNumberGenerator.GetString(AlphabetWithDigits, 63);
}
