using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Orbit.App.Integrations;

public sealed class WindowsBrightnessService : IDisposable
{
    private readonly List<PhysicalMonitor> _physicalMonitors = [];
    private readonly MonitorEnumCallback _monitorEnumCallback;
    private PhysicalMonitor? _brightnessMonitor;
    private uint _minimumBrightness;
    private uint _maximumBrightness;
    private bool _disposed;

    public WindowsBrightnessService()
    {
        _monitorEnumCallback = EnumerateMonitor;
        if (!EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, _monitorEnumCallback, IntPtr.Zero))
        {
            var enumerationError = new Win32Exception(Marshal.GetLastPInvokeError());
            if (_physicalMonitors.Count > 0)
            {
                var monitors = _physicalMonitors.ToArray();
                _physicalMonitors.Clear();
                if (!DestroyPhysicalMonitors((uint)monitors.Length, monitors))
                {
                    throw new AggregateException(
                        "Display enumeration and physical monitor cleanup both failed.",
                        enumerationError,
                        new Win32Exception(Marshal.GetLastPInvokeError()));
                }
            }

            throw enumerationError;
        }
    }

    public bool IsAvailable => _brightnessMonitor.HasValue;

    public int BrightnessPercentage
    {
        get
        {
            EnsureAvailable();
            if (!GetMonitorBrightness(
                    _brightnessMonitor!.Value.MonitorHandle,
                    out _,
                    out var current,
                    out _))
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            }

            return ToPercentage(current);
        }
    }

    public void SetBrightnessPercentage(int percentage)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsureAvailable();

        var clamped = Math.Clamp(percentage, 0, 100);
        var value = _minimumBrightness +
            (uint)Math.Round((_maximumBrightness - _minimumBrightness) * clamped / 100d);
        if (!SetMonitorBrightness(_brightnessMonitor!.Value.MonitorHandle, value))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (_physicalMonitors.Count == 0)
        {
            _disposed = true;
            return;
        }

        var monitors = _physicalMonitors.ToArray();
        if (!DestroyPhysicalMonitors((uint)monitors.Length, monitors))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        _physicalMonitors.Clear();
        _brightnessMonitor = null;
        _disposed = true;
    }

    private bool EnumerateMonitor(IntPtr monitor, IntPtr deviceContext, IntPtr monitorRectangle, IntPtr data)
    {
        if (!GetNumberOfPhysicalMonitorsFromHMONITOR(monitor, out var monitorCount) || monitorCount == 0)
        {
            return true;
        }

        var monitors = new PhysicalMonitor[monitorCount];
        if (!GetPhysicalMonitorsFromHMONITOR(monitor, monitorCount, monitors))
        {
            return true;
        }

        _physicalMonitors.AddRange(monitors);
        foreach (var physicalMonitor in monitors)
        {
            if (!_brightnessMonitor.HasValue &&
                GetMonitorBrightness(
                    physicalMonitor.MonitorHandle,
                    out var minimum,
                    out _,
                    out var maximum) &&
                maximum > minimum)
            {
                _brightnessMonitor = physicalMonitor;
                _minimumBrightness = minimum;
                _maximumBrightness = maximum;
            }
        }

        return true;
    }

    private int ToPercentage(uint value)
    {
        var normalized = Math.Clamp(value, _minimumBrightness, _maximumBrightness);
        return (int)Math.Round((normalized - _minimumBrightness) * 100d /
            (_maximumBrightness - _minimumBrightness));
    }

    private void EnsureAvailable()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_brightnessMonitor.HasValue)
        {
            throw new InvalidOperationException("No display exposes DDC/CI brightness control.");
        }
    }

    private delegate bool MonitorEnumCallback(
        IntPtr monitor,
        IntPtr deviceContext,
        IntPtr monitorRectangle,
        IntPtr data);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct PhysicalMonitor
    {
        public IntPtr MonitorHandle;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Description;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(
        IntPtr deviceContext,
        IntPtr clipRectangle,
        MonitorEnumCallback callback,
        IntPtr data);

    [DllImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(
        IntPtr monitor,
        out uint numberOfPhysicalMonitors);

    [DllImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetPhysicalMonitorsFromHMONITOR(
        IntPtr monitor,
        uint physicalMonitorArraySize,
        [Out] PhysicalMonitor[] physicalMonitorArray);

    [DllImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorBrightness(
        IntPtr monitor,
        out uint minimumBrightness,
        out uint currentBrightness,
        out uint maximumBrightness);

    [DllImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetMonitorBrightness(IntPtr monitor, uint brightness);

    [DllImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyPhysicalMonitors(
        uint physicalMonitorArraySize,
        [In] PhysicalMonitor[] physicalMonitorArray);
}
