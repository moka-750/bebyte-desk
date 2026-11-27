using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;
using Orbit.Core.Models;
using Orbit.Core.Services;

namespace Orbit.App.Integrations;

public sealed class OrbitWindowBehavior : IDisposable
{
    private const int GwlExStyle = -20;
    private const long WsExToolWindow = 0x00000080L;
    private const long WsExNoActivate = 0x08000000L;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpFrameChanged = 0x0020;
    private readonly MainWindow _window;
    private readonly SettingsService _settingsService;
    private bool _attached;

    public OrbitWindowBehavior(MainWindow window, SettingsService settingsService)
    {
        _window = window;
        _settingsService = settingsService;
    }

    public void Attach()
    {
        if (_attached)
        {
            throw new InvalidOperationException("Window behavior is already attached.");
        }

        var handle = new WindowInteropHelper(_window).EnsureHandle();
        var style = GetWindowLongPointer(handle, GwlExStyle);
        SetWindowLongPointer(handle, GwlExStyle, new IntPtr(style.ToInt64() | WsExToolWindow | WsExNoActivate));
        Marshal.SetLastPInvokeError(0);
        if (!SetWindowPos(
                handle,
                IntPtr.Zero,
                0,
                0,
                0,
                0,
                SwpNoSize | SwpNoMove | SwpNoZOrder | SwpNoActivate | SwpFrameChanged))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        _settingsService.SettingsChanged += SettingsService_SettingsChanged;
        SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;
        _attached = true;
        ApplySettings(_settingsService.Current);
    }

    public void ApplySettings(OrbitSettings settings)
    {
        if (!_attached)
        {
            return;
        }

        void Apply()
        {
            if (!_attached)
            {
                return;
            }

            _window.Topmost = true;
            _window.RefreshPosition();
            if (settings.EnableIsland)
            {
                if (!_window.IsVisible)
                {
                    _window.Show();
                }
            }
            else
            {
                _window.Hide();
            }
        }

        if (_window.Dispatcher.CheckAccess())
        {
            Apply();
        }
        else
        {
            _window.Dispatcher.BeginInvoke(Apply);
        }
    }

    public void Dispose()
    {
        if (!_attached)
        {
            return;
        }

        _attached = false;
        _settingsService.SettingsChanged -= SettingsService_SettingsChanged;
        SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
        _window.Topmost = false;
    }

    private void SettingsService_SettingsChanged(OrbitSettings settings)
    {
        ApplySettings(settings);
    }

    private void SystemEvents_DisplaySettingsChanged(object? sender, EventArgs e)
    {
        if (_window.Dispatcher.CheckAccess())
        {
            if (_attached)
            {
                _window.RefreshPosition();
            }
        }
        else
        {
            _window.Dispatcher.BeginInvoke(() =>
            {
                if (_attached)
                {
                    _window.RefreshPosition();
                }
            });
        }
    }

    private static IntPtr GetWindowLongPointer(IntPtr handle, int index)
    {
        Marshal.SetLastPInvokeError(0);
        var value = IntPtr.Size == 8
            ? GetWindowLongPtr64(handle, index)
            : new IntPtr(GetWindowLong32(handle, index));
        var error = Marshal.GetLastPInvokeError();
        if (value == IntPtr.Zero && error != 0)
        {
            throw new Win32Exception(error);
        }

        return value;
    }

    private static void SetWindowLongPointer(IntPtr handle, int index, IntPtr value)
    {
        Marshal.SetLastPInvokeError(0);
        var previousValue = IntPtr.Size == 8
            ? SetWindowLongPtr64(handle, index, value)
            : new IntPtr(SetWindowLong32(handle, index, value.ToInt32()));
        var error = Marshal.GetLastPInvokeError();
        if (previousValue == IntPtr.Zero && error != 0)
        {
            throw new Win32Exception(error);
        }
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr64(IntPtr handle, int index);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
    private static extern int GetWindowLong32(IntPtr handle, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr64(IntPtr handle, int index, IntPtr value);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
    private static extern int SetWindowLong32(IntPtr handle, int index, int value);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr handle,
        IntPtr insertAfter,
        int x,
        int y,
        int width,
        int height,
        uint flags);
}
