using System.Runtime.InteropServices;
using MagicMusicWall.Streaming;
using NAudio.CoreAudioApi;

namespace MagicMusicWall.App;

public partial class MainWindow
{
    private readonly BluetoothAudio _bluetooth = new();

    private sealed partial class RemoteBridge : IRemoteBluetooth
    {
        public async Task<BluetoothResult> BluetoothAsync(Guid? device, CancellationToken cancellation)
        {
            if (await main.Dispatcher.InvokeAsync(() => main._cast.Renderer is not null || main._closing))
                return new("Stop casting before connecting PC audio.");
            var result = await Task.Run(() => main._bluetooth.RunAsync(device, cancellation), cancellation);
            if (result.OutputId is not null)
            {
                return await main.Dispatcher.InvokeAsync(() =>
                {
                    if (main._closing || main._cast.Renderer is not null || cancellation.IsCancellationRequested)
                        return new BluetoothResult("Refresh outputs when PC playback is available.");
                    main.RefreshAudio();
                    var output = main._vlc.AudioOutputDevices("mmdevice")
                        .FirstOrDefault(d => SameOutput(d.DeviceIdentifier, result.OutputId));
                    return string.IsNullOrEmpty(output.DeviceIdentifier) ? new BluetoothResult("Windows connected. Refresh outputs in a moment and choose your speaker.")
                        : result with { OutputId = output.DeviceIdentifier };
                });
            }
            return result;
        }
    }
}

internal sealed class BluetoothAudio
{
    private const int ErrorNoMoreItems = 259;
    private sealed record Target(string Name, string? Endpoint, DeviceInfo? Nearby);
    private sealed record Output(string Id, string Adapter, string Instance, string Name, bool Active);
    private readonly SemaphoreSlim _gate = new(1);
    private readonly Dictionary<Guid, Target> _targets = [];
    private long _expires;

    public async Task<BluetoothResult> RunAsync(Guid? id, CancellationToken token)
    {
        if (!_gate.Wait(0)) return new("Another Bluetooth request is in progress. Try again shortly.");
        try
        {
            if (id is null) return Scan(token);
            if (Environment.TickCount64 >= _expires || !_targets.TryGetValue(id.Value, out var target))
                return new("Search again to refresh the Bluetooth device list.");
            var nearby = target.Nearby;
            if (nearby is DeviceInfo info)
            {
                token.ThrowIfCancellationRequested();
                // Let Windows handle any required consent and PIN exchange on the playback PC.
                var status = BluetoothAuthenticateDeviceEx(0, 0, ref info, 0, 0);
                // Windows also returns ERROR_NO_MORE_ITEMS if pairing finished elsewhere.
                if (status != 0 && status != ErrorNoMoreItems)
                    return new("Pairing did not finish. Check the PC for a Windows prompt, then search again.");
                _targets.Remove(id.Value);
            }

            var attempted = false;
            for (var i = 0; i < 32; i++)
            {
                token.ThrowIfCancellationRequested();
                var output = Outputs().FirstOrDefault(o => target.Endpoint is not null
                    ? o.Id == target.Endpoint
                    : o.Instance.Contains("&" + nearby!.Value.Address.ToString("X12") + "_", StringComparison.OrdinalIgnoreCase));
                if (output?.Active == true)
                    return new($"{output.Name} is connected. Choose Use output to switch playback.", OutputId: output.Id);
                if (output is not null && !attempted)
                {
                    try { Reconnect(output.Adapter); }
                    catch (COMException) when (nearby is not null)
                    { /* A newly paired device may still be installing its driver and connecting automatically. */ }
                    attempted = true;
                }
                await Task.Delay(500, token);
            }
            return new("No active audio output yet. Check power, range and other connections, then search again.");
        }
        catch (Exception ex) when (ex is COMException or ArgumentException or DllNotFoundException or EntryPointNotFoundException)
        {
            return new("Windows could not complete the Bluetooth request. Check Bluetooth settings on the PC.");
        }
        finally { _gate.Release(); }
    }

    private BluetoothResult Scan(CancellationToken token)
    {
        var nearby = new List<DeviceInfo>();
        var search = new Search { Size = Marshal.SizeOf<Search>(), Unknown = 1, Inquiry = 1, Timeout = 5 };
        var info = new DeviceInfo { Size = Marshal.SizeOf<DeviceInfo>() };
        var handle = BluetoothFindFirstDevice(ref search, ref info);
        var failed = handle == 0 && Marshal.GetLastWin32Error() != ErrorNoMoreItems;
        if (handle != 0)
        {
            try
            {
                do
                {
                    token.ThrowIfCancellationRequested();
                    // Classic Bluetooth audio/video major class with rendering service.
                    if ((info.Class & 0x201F00) == 0x200400 && info.Authenticated == 0 && !string.IsNullOrWhiteSpace(info.Name))
                        nearby.Add(info);
                } while (BluetoothFindNextDevice(handle, ref info));
            }
            finally { BluetoothFindDeviceClose(handle); }
        }
        var choices = new List<BluetoothChoice>();
        _targets.Clear();
        void Add(Target target, bool active)
        {
            var key = Guid.NewGuid();
            _targets.Add(key, target);
            choices.Add(new(key, target.Name, target.Endpoint is not null, active));
        }
        var outputs = Outputs();
        foreach (var o in outputs) Add(new(o.Name, o.Id, null), o.Active);
        foreach (var d in nearby.DistinctBy(d => d.Address))
            if (!outputs.Any(o => o.Instance.Contains("&" + d.Address.ToString("X12") + "_", StringComparison.OrdinalIgnoreCase)))
                Add(new(d.Name, null, d), false);
        _expires = Environment.TickCount64 + 180000;
        return new(failed ? "Nearby search unavailable. Check Bluetooth on the PC. Saved outputs are listed if available."
            : choices.Count == 0 ? "No speakers found. Put the device in pairing mode and search again."
            : "Choose a speaker or headphones. Saved devices may be out of range.", choices);
    }

    private static List<Output> Outputs()
    {
        using var devices = new MMDeviceEnumerator();
        var results = new List<Output>();
        foreach (var endpoint in devices.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active | DeviceState.Unplugged))
        {
            using (endpoint)
            try
            {
                var adapterId = endpoint.DeviceTopology.GetConnector(0).ConnectedToDeviceId;
                using var adapter = devices.GetDevice(adapterId);
                var instance = adapter.InstanceId;
                if (instance.StartsWith(@"BTHENUM\", StringComparison.OrdinalIgnoreCase) ||
                    instance.StartsWith(@"BTHHFENUM\", StringComparison.OrdinalIgnoreCase) ||
                    instance.StartsWith(@"BTHLE", StringComparison.OrdinalIgnoreCase))
                    results.Add(new(endpoint.ID, adapterId, instance, endpoint.FriendlyName, endpoint.State == DeviceState.Active));
            }
            catch (Exception ex) when (ex is COMException or ArgumentException or InvalidOperationException)
            { /* Virtual and disappearing endpoints may have no backing adapter. */ }
        }
        return results;
    }

    // KSPROPSETID_BtAudio / KSPROPERTY_ONESHOT_RECONNECT is a GET on the audio adapter.
    private static void Reconnect(string adapter)
    {
        var enumerator = (IDevices)Activator.CreateInstance(Type.GetTypeFromCLSID(new("BCDE0395-E52F-467C-8E3D-C4579291692E"))!)!;
        enumerator.GetDevice(adapter, out var device);
        var iid = typeof(IKsControl).GUID;
        device.Activate(ref iid, 23, 0, out var control);
        var request = new Property { Set = new("7FA06C40-B8F6-4C7E-8556-E8C33A12E54D"), Flags = 1 };
        control.KsProperty(ref request, Marshal.SizeOf<Property>(), 0, 0, out _);
    }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDevices
    {
        void EnumAudioEndpoints();
        void GetDefaultAudioEndpoint();
        void GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IDevice device);
    }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDevice { void Activate(ref Guid iid, int context, nint parameters, out IKsControl control); }
    [ComImport, Guid("28F54685-06FD-11D2-B27A-00A0C9223196"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IKsControl { void KsProperty(ref Property property, int length, nint data, int size, out int returned); }
    [StructLayout(LayoutKind.Sequential)]
    private struct Property { public Guid Set; public int Id, Flags; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Search { public int Size, Authenticated, Remembered, Unknown, Connected, Inquiry; public byte Timeout; public nint Radio; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DeviceInfo
    {
        public int Size;
        public ulong Address;
        public int Class, Connected, Remembered, Authenticated;
        public Guid LastSeen, LastUsed; // Two 16-byte SYSTEMTIME fields, unused.
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)] public string Name;
    }
    [DllImport("bthprops.cpl", SetLastError = true)] private static extern nint BluetoothFindFirstDevice(ref Search search, ref DeviceInfo info);
    [DllImport("bthprops.cpl")] private static extern bool BluetoothFindNextDevice(nint handle, ref DeviceInfo info);
    [DllImport("bthprops.cpl")] private static extern bool BluetoothFindDeviceClose(nint handle);
    [DllImport("bthprops.cpl")] private static extern uint BluetoothAuthenticateDeviceEx(nint parent, nint radio, ref DeviceInfo info, nint oob, int requirements);
}
