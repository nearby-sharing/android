using Android.Net.Wifi.P2p;
using Android.Runtime;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using static Android.Net.Wifi.P2p.WifiP2pManager;

namespace NearShare.WiFiDirect;

internal static class Extensions
{
    public static async Task StartDiscoveryAsync(this WifiP2pManager manager, Channel channel)
    {
        ActionListener listener = new();
        manager.DiscoverPeers(channel, listener);
        await listener;
    }

    public static async Task StopDiscoveryAsync(this WifiP2pManager manager, Channel channel)
    {
        ActionListener listener = new();
        manager.StopPeerDiscovery(channel, listener);
        await listener;
    }

    public static async Task<WifiP2pGroup?> RequestGroupInfoAsync(this WifiP2pManager manager, Channel channel)
    {
        GroupInfoPromise promise = new();
        manager.RequestGroupInfo(channel, promise);
        return await promise;
    }

    [SupportedOSPlatform("android35.0")]
    public static async Task<WifiP2pGroup> CreateGroupAsync(this WifiP2pManager manager, Channel channel, WifiP2pConfig config)
    {
        GroupCreationPromise promise = new();
        manager.RegisterWifiP2pListener(Application.Context.MainExecutor!, promise);
        try
        {
            ActionListener listener = new();
            manager.CreateGroup(channel, config, listener);
            await listener;

            return await promise;
        }
        finally
        {
            manager.UnregisterWifiP2pListener(promise);
        }
    }

    [SupportedOSPlatform("android35.0")]
    public static async Task<WifiP2pGroup> ConnectAsync(this WifiP2pManager manager, Channel channel, WifiP2pConfig config)
    {
        GroupCreationPromise promise = new();
        manager.RegisterWifiP2pListener(Application.Context.MainExecutor!, promise);
        try
        {
            ActionListener listener = new();
            manager.Connect(channel, config, listener);
            await listener;

            return await promise;
        }
        finally
        {
            manager.UnregisterWifiP2pListener(promise);
        }
    }

    public static async Task RemoveGroupAsync(this WifiP2pManager manager, Channel channel)
    {
        ActionListener listener = new();
        manager.RemoveGroup(channel, listener);
        await listener;
    }

    sealed class ActionListener : Java.Lang.Object, IActionListener
    {
        readonly TaskCompletionSource _promise = new();
        public void OnFailure([GeneratedEnum] WifiP2pFailureReason reason)
            => _promise.SetException(new Exception(reason.ToString()));

        public void OnSuccess()
            => _promise.SetResult();

        public TaskAwaiter GetAwaiter()
            => _promise.Task.GetAwaiter();
    }

    sealed class GroupInfoPromise : Java.Lang.Object, IGroupInfoListener
    {
        readonly TaskCompletionSource<WifiP2pGroup?> _promise = new();

        public void OnGroupInfoAvailable(WifiP2pGroup? group)
            => _promise.TrySetResult(group);

        public TaskAwaiter<WifiP2pGroup?> GetAwaiter()
            => _promise.Task.GetAwaiter();
    }

    sealed class GroupCreationPromise : Java.Lang.Object, IWifiP2pListener
    {
        readonly TaskCompletionSource<WifiP2pGroup> _promise = new();

        void IWifiP2pListener.OnGroupCreated(WifiP2pInfo p2pInfo, WifiP2pGroup groupInfo)
            => _ = _promise.TrySetResult(groupInfo);

        void IWifiP2pListener.OnGroupCreationFailed(int reason)
            => _ = _promise.TrySetException(new InvalidOperationException($"Group creation failed (reason={reason}"));

        public TaskAwaiter<WifiP2pGroup> GetAwaiter()
            => _promise.Task.GetAwaiter();
    }
}
