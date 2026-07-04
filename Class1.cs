using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using System.Diagnostics;

namespace PerAppVolume;

public sealed class PerAppVolumeControl : IDisposable
{
    private readonly MMDeviceEnumerator _enumerator;
    private readonly MMDevice _defaultPlaybackDevice;
    private bool _disposed;
    public string ApplicationName;
    private Process _applicationProcess;
    private SimpleAudioVolume? _volumeController;
    public int CurrentVolume = 0;
    public bool IsMuted = false;

    public PerAppVolumeControl(string name)
    {
        _enumerator = new MMDeviceEnumerator();
        // Get the default audio endpoint for playback (e.g., speakers)
        _defaultPlaybackDevice = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        ApplicationName = name;
        _applicationProcess = GetProcess(ApplicationName);
        _volumeController = GetVolumeController();
        if (_volumeController != null) CurrentVolume = (int)_volumeController.Volume * 100;

    }
    private Process GetProcess(string name)
    {
        return Process.GetProcessesByName(name)[0];
    }

    private SimpleAudioVolume? GetVolumeController()
    {


        var sessionManager = _defaultPlaybackDevice.AudioSessionManager;
        var sessionEnumerator = sessionManager.Sessions;
        SimpleAudioVolume? volumeController = null;


        for (var i = 0; i < sessionEnumerator.Count; i++)
        {
            var session = sessionEnumerator[i];

            if (session.GetProcessID != (uint)_applicationProcess.Id)
            {
                continue;
            }
            else
            {
                volumeController = session.SimpleAudioVolume;
                break;
            }

        }

        if (sessionManager != null) Marshal.ReleaseComObject(sessionManager);
        if (sessionEnumerator != null) Marshal.ReleaseComObject(sessionEnumerator);

        return volumeController;

    }

    public void SetAppVolume(float volume)
    {

        if (_volumeController != null)
        {
            _volumeController.Volume = volume;
            CurrentVolume = (int)_volumeController.Volume * 100;
        }

    }

    public void ToggleAppMute()
    {
        if (_volumeController != null)
        {
            bool mute_status = _volumeController.Mute;
            _volumeController.Mute = !mute_status;
            IsMuted = _volumeController.Mute;
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            if (_volumeController != null) Marshal.ReleaseComObject(_volumeController);
            if (_defaultPlaybackDevice != null) Marshal.ReleaseComObject(_defaultPlaybackDevice);
            if (_enumerator != null) Marshal.ReleaseComObject(_enumerator);
            _volumeController?.Dispose();
            _defaultPlaybackDevice?.Dispose();
            _enumerator?.Dispose();
            _disposed = true;
        }
    }
}
