using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using Orbit.Core.Services;

namespace Orbit.App.Integrations;

public sealed class WindowsPowerMonitor : IDisposable
{
    private const int WmPowerBroadcast = 0x0218;
    private const int PbtApmPowerStatusChange = 0x000A;
    private const int PbtApmResumeAutomatic = 0x0012;
    private readonly IslandService _islandService;
    private HwndSource? _source;

    public WindowsPowerMonitor(IslandService islandService)
    {
        _islandService = islandService;
    }

    public event Action<Exception>? ErrorOccurred;

    public void Attach(MainWindow window)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (_source is not null)
        {
            throw new InvalidOperationException("The power monitor is already attached.");
        }

        var handle = new WindowInteropHelper(window).EnsureHandle();
        _source = HwndSource.FromHwnd(handle)
            ?? throw new InvalidOperationException("Could not obtain the Orbit window message source.");
        _source.AddHook(WindowProcedure);
        RefreshStatus();
    }

    public void Dispose()
    {
        if (_source is null)
        {
            return;
        }

        _source.RemoveHook(WindowProcedure);
        _source = null;
    }

    private IntPtr WindowProcedure(
        IntPtr hwnd,
        int message,
        IntPtr wParam,
        IntPtr lParam,
        ref bool handled)
    {
        if (message == WmPowerBroadcast &&
            wParam.ToInt32() is PbtApmPowerStatusChange or PbtApmResumeAutomatic)
        {
            try
            {
                RefreshStatus();
            }
            catch (Win32Exception exception)
            {
                ErrorOccurred?.Invoke(exception);
            }
        }

        return IntPtr.Zero;
    }

    private void RefreshStatus()
    {
        if (!GetSystemPowerStatus(out var powerStatus))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        var hasBattery = powerStatus.BatteryLifePercent != byte.MaxValue &&
            (powerStatus.BatteryFlag == byte.MaxValue || (powerStatus.BatteryFlag & 0x80) == 0);
        var percentage = hasBattery ? powerStatus.BatteryLifePercent : (byte?)null;
        var isCharging = hasBattery &&
            powerStatus.BatteryFlag != byte.MaxValue &&
            (powerStatus.BatteryFlag & 0x08) != 0;
        var isOnAcPower = powerStatus.AcLineStatus switch
        {
            0 => false,
            1 => true,
            _ => (bool?)null
        };

        _islandService.UpdateBattery(percentage, isCharging, isOnAcPower);
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemPowerStatus(out SystemPowerStatus systemPowerStatus);

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        public byte AcLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public uint BatteryLifeTime;
        public uint BatteryFullLifeTime;
    }
}
