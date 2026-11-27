using System.Runtime.InteropServices;

namespace Orbit.App.Integrations;

public sealed class WindowsAudioService : IDisposable
{
    private static readonly Guid AudioEndpointVolumeId = new("5CDF2C82-841E-4546-9722-0CF74078229A");
    private static readonly Guid EventContext = Guid.NewGuid();

    private readonly IMMDeviceEnumerator _enumerator;
    private readonly IMMDevice _device;
    private readonly IAudioEndpointVolume _endpointVolume;
    private readonly AudioEndpointVolumeCallback _callback;
    private bool _disposed;

    public WindowsAudioService()
    {
        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        IMMDevice? device = null;
        IAudioEndpointVolume? endpointVolume = null;
        AudioEndpointVolumeCallback? callback = null;
        object? activatedEndpoint = null;

        try
        {
            Check(enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia, out var resolvedDevice));
            device = resolvedDevice;

            var interfaceId = AudioEndpointVolumeId;
            Check(device.Activate(ref interfaceId, 23, IntPtr.Zero, out activatedEndpoint));
            endpointVolume = (IAudioEndpointVolume)activatedEndpoint;

            callback = new AudioEndpointVolumeCallback(OnVolumeChanged);
            Check(endpointVolume.RegisterControlChangeNotify(callback));
        }
        catch (Exception initializationError)
        {
            var cleanupErrors = new List<Exception>();
            if (endpointVolume is not null)
            {
                TryReleaseComObject(endpointVolume, cleanupErrors);
            }
            else if (activatedEndpoint is not null)
            {
                TryReleaseComObject(activatedEndpoint, cleanupErrors);
            }

            if (device is not null)
            {
                TryReleaseComObject(device, cleanupErrors);
            }

            TryReleaseComObject(enumerator, cleanupErrors);
            if (cleanupErrors.Count > 0)
            {
                cleanupErrors.Insert(0, initializationError);
                throw new AggregateException(
                    "Audio initialization and cleanup both failed.",
                    cleanupErrors);
            }

            throw;
        }

        _enumerator = enumerator;
        _device = device ?? throw new InvalidOperationException("The default audio endpoint was not returned.");
        _endpointVolume = endpointVolume
            ?? throw new InvalidOperationException("The audio endpoint volume interface was not returned.");
        _callback = callback
            ?? throw new InvalidOperationException("The audio endpoint callback was not created.");
    }

    public event Action<float>? VolumeChanged;

    public float Volume
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            Check(_endpointVolume.GetMasterVolumeLevelScalar(out var volume));
            return Math.Clamp(volume, 0f, 1f);
        }
    }

    public void SetVolume(float volume)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!float.IsFinite(volume))
        {
            throw new ArgumentOutOfRangeException(nameof(volume), "Volume must be finite.");
        }

        var context = EventContext;
        Check(_endpointVolume.SetMasterVolumeLevelScalar(Math.Clamp(volume, 0f, 1f), ref context));
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        var errors = new List<Exception>();
        try
        {
            Check(_endpointVolume.UnregisterControlChangeNotify(_callback));
        }
        catch (Exception exception) when (
            exception is ExternalException or InvalidOperationException)
        {
            errors.Add(exception);
        }

        TryReleaseComObject(_endpointVolume, errors);
        TryReleaseComObject(_device, errors);
        TryReleaseComObject(_enumerator, errors);

        if (errors.Count == 1)
        {
            throw errors[0];
        }

        if (errors.Count > 1)
        {
            throw new AggregateException("One or more audio resources could not be released.", errors);
        }
    }

    private void OnVolumeChanged(float volume)
    {
        if (_disposed)
        {
            return;
        }

        VolumeChanged?.Invoke(volume);
    }

    private static void Check(int result)
    {
        Marshal.ThrowExceptionForHR(result);
    }

    private static void ReleaseComObject(object instance)
    {
        if (Marshal.IsComObject(instance))
        {
            Marshal.ReleaseComObject(instance);
        }
    }

    private static void TryReleaseComObject(object instance, ICollection<Exception> errors)
    {
        try
        {
            ReleaseComObject(instance);
        }
        catch (Exception exception) when (
            exception is ExternalException or InvalidOperationException)
        {
            errors.Add(exception);
        }
    }

    [ComImport]
    [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumerator
    {
    }

    private enum DataFlow
    {
        Render
    }

    private enum Role
    {
        Multimedia
    }

    [ComImport]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig]
        int EnumAudioEndpoints(DataFlow dataFlow, int stateMask, out IntPtr devices);

        [PreserveSig]
        int GetDefaultAudioEndpoint(DataFlow dataFlow, Role role, out IMMDevice endpoint);

        [PreserveSig]
        int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice endpoint);

        [PreserveSig]
        int RegisterEndpointNotificationCallback(IntPtr client);

        [PreserveSig]
        int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport]
    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig]
        int Activate(
            ref Guid interfaceId,
            int classContext,
            IntPtr activationParameters,
            [MarshalAs(UnmanagedType.IUnknown)] out object interfacePointer);

        [PreserveSig]
        int OpenPropertyStore(int storageAccess, out IntPtr properties);

        [PreserveSig]
        int GetId(out IntPtr id);

        [PreserveSig]
        int GetState(out int state);
    }

    [ComImport]
    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        [PreserveSig]
        int RegisterControlChangeNotify(IAudioEndpointVolumeCallback callback);

        [PreserveSig]
        int UnregisterControlChangeNotify(IAudioEndpointVolumeCallback callback);

        [PreserveSig]
        int GetChannelCount(out uint channelCount);

        [PreserveSig]
        int SetMasterVolumeLevel(float level, ref Guid eventContext);

        [PreserveSig]
        int SetMasterVolumeLevelScalar(float level, ref Guid eventContext);

        [PreserveSig]
        int GetMasterVolumeLevel(out float level);

        [PreserveSig]
        int GetMasterVolumeLevelScalar(out float level);

        [PreserveSig]
        int SetChannelVolumeLevel(uint channel, float level, ref Guid eventContext);

        [PreserveSig]
        int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid eventContext);

        [PreserveSig]
        int GetChannelVolumeLevel(uint channel, out float level);

        [PreserveSig]
        int GetChannelVolumeLevelScalar(uint channel, out float level);

        [PreserveSig]
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool muted, ref Guid eventContext);

        [PreserveSig]
        int GetMute([MarshalAs(UnmanagedType.Bool)] out bool muted);

        [PreserveSig]
        int GetVolumeStepInfo(out uint step, out uint stepCount);

        [PreserveSig]
        int VolumeStepUp(ref Guid eventContext);

        [PreserveSig]
        int VolumeStepDown(ref Guid eventContext);

        [PreserveSig]
        int QueryHardwareSupport(out uint hardwareSupportMask);

        [PreserveSig]
        int GetVolumeRange(out float volumeMin, out float volumeMax, out float volumeIncrement);
    }

    [ComVisible(true)]
    [Guid("657804FA-D6AD-4496-8A60-352752AF4F89")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolumeCallback
    {
        [PreserveSig]
        int OnNotify(IntPtr notificationData);
    }

    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.None)]
    private sealed class AudioEndpointVolumeCallback : IAudioEndpointVolumeCallback
    {
        private readonly Action<float> _onVolumeChanged;

        public AudioEndpointVolumeCallback(Action<float> onVolumeChanged)
        {
            _onVolumeChanged = onVolumeChanged;
        }

        public int OnNotify(IntPtr notificationData)
        {
            var data = Marshal.PtrToStructure<AudioVolumeNotificationData>(notificationData);
            _onVolumeChanged(Math.Clamp(data.MasterVolume, 0f, 1f));
            return 0;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AudioVolumeNotificationData
    {
        public Guid EventContext;
        [MarshalAs(UnmanagedType.Bool)]
        public bool Muted;
        public float MasterVolume;
        public uint ChannelCount;
    }
}
