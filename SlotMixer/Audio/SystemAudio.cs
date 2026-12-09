using System.Runtime.InteropServices;

namespace SlotMixer.Audio;

internal readonly record struct MasterState(float Level, bool Muted);

/// <summary>
/// The Windows defaults and the master volume of the default output: what every app without an output of its own follows.
/// </summary>
internal static class SystemAudio
{
    const uint ClsctxAll = 0x17;

    /// <summary>
    /// Makes <paramref name="deviceId"/> the Windows default for its direction (console and multimedia roles). The
    /// communications device, the one calls use, only moves along when <paramref name="includeCommunications"/> says so.
    /// </summary>
    public static void SetDefault(string deviceId, EDataFlow flow, bool includeCommunications)
    {
        var policy = (IPolicyConfig)new PolicyConfigClient();
        policy.SetDefaultEndpoint(deviceId, ERole.Console);
        policy.SetDefaultEndpoint(deviceId, ERole.Multimedia);
        if (includeCommunications)
            policy.SetDefaultEndpoint(deviceId, ERole.Communications);
    }

    /// <summary>True when the communications device is the same as the normal default, for playback and for recording.</summary>
    public static bool CommunicationsFollowDefault() =>
        SameDevice(Endpoints.GetDefaultId(EDataFlow.Render, ERole.Communications), Endpoints.GetDefaultId(EDataFlow.Render, ERole.Console))
        && SameDevice(Endpoints.GetDefaultId(EDataFlow.Capture, ERole.Communications), Endpoints.GetDefaultId(EDataFlow.Capture, ERole.Console));

    static bool SameDevice(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>The level meter of the default output (what is playing through it, all apps together); null when there is none.</summary>
    public static IAudioMeterInformation? OpenMasterMeter()
    {
        try
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
            enumerator.GetDefaultAudioEndpoint(EDataFlow.Render, ERole.Multimedia, out var device);
            var iid = typeof(IAudioMeterInformation).GUID;
            device.Activate(ref iid, ClsctxAll, IntPtr.Zero, out var meter);
            return (IAudioMeterInformation)meter;
        }
        catch (Exception ex) when (ComFailure.Absorb(ex))
        {
            return null;
        }
    }

    /// <summary>Whether the default microphone is muted; null when there is none.</summary>
    public static bool? GetMicMuted()
    {
        try
        {
            OpenEndpoint(EDataFlow.Capture, ERole.Console).GetMute(out var muted);
            return muted;
        }
        catch (Exception ex) when (ComFailure.Absorb(ex))
        {
            return null;
        }
    }

    /// <summary>
    /// Flips the mute of the default microphone and returns the new state (null when there is none). The microphone that
    /// calls use, when it is another device, follows, so that "muted" means muted for every app.
    /// </summary>
    public static bool? ToggleMicMute()
    {
        try
        {
            var main = OpenEndpoint(EDataFlow.Capture, ERole.Console);
            main.GetMute(out var muted);
            var context = Guid.Empty;
            main.SetMute(!muted, ref context);
            try
            {
                OpenEndpoint(EDataFlow.Capture, ERole.Communications).SetMute(!muted, ref context);
            }
            catch (Exception ex) when (ComFailure.Absorb(ex))
            {
                // No separate communications microphone.
            }
            return !muted;
        }
        catch (Exception ex) when (ComFailure.Absorb(ex))
        {
            return null;
        }
    }

    /// <summary>Whether this microphone is muted; null when it is not there.</summary>
    public static bool? GetMuted(string deviceId)
    {
        try
        {
            OpenEndpoint(deviceId).GetMute(out var muted);
            return muted;
        }
        catch (Exception ex) when (ComFailure.Absorb(ex))
        {
            return null;
        }
    }

    /// <summary>
    /// Flips the mute of this one microphone, and only this one, and returns the new state (null when it is not there).
    /// Unlike <see cref="ToggleMicMute()"/> it leaves the communications device alone, so it never reaches another microphone.
    /// </summary>
    public static bool? ToggleMute(string deviceId)
    {
        try
        {
            var endpoint = OpenEndpoint(deviceId);
            endpoint.GetMute(out var muted);
            var context = Guid.Empty;
            endpoint.SetMute(!muted, ref context);
            return !muted;
        }
        catch (Exception ex) when (ComFailure.Absorb(ex))
        {
            return null;
        }
    }

    public static MasterState? GetMaster()
    {
        try
        {
            var master = OpenMaster();
            master.GetMasterVolumeLevelScalar(out var level);
            master.GetMute(out var muted);
            return new MasterState(level, muted);
        }
        catch (Exception ex) when (ComFailure.Absorb(ex))
        {
            return null;
        }
    }

    /// <summary>Moves the master volume by <paramref name="delta"/> (1.0 = 100 %); raising it also unmutes. Null when there is no default output.</summary>
    public static float? ChangeMasterVolume(float delta)
    {
        try
        {
            var master = OpenMaster();
            master.GetMasterVolumeLevelScalar(out var current);
            var level = Math.Clamp(current + delta, 0f, 1f);
            var context = Guid.Empty;
            master.SetMasterVolumeLevelScalar(level, ref context);
            if (delta > 0)
                master.SetMute(false, ref context);
            return level;
        }
        catch (Exception ex) when (ComFailure.Absorb(ex))
        {
            return null;
        }
    }

    /// <summary>Flips the master mute. Returns the new state, or null when there is no default output.</summary>
    public static bool? ToggleMasterMute()
    {
        try
        {
            var master = OpenMaster();
            master.GetMute(out var muted);
            var context = Guid.Empty;
            master.SetMute(!muted, ref context);
            return !muted;
        }
        catch (Exception ex) when (ComFailure.Absorb(ex))
        {
            return null;
        }
    }

    static IAudioEndpointVolume OpenMaster() => OpenEndpoint(EDataFlow.Render, ERole.Multimedia);

    static IAudioEndpointVolume OpenEndpoint(EDataFlow flow, ERole role)
    {
        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
        enumerator.GetDefaultAudioEndpoint(flow, role, out var device);
        return OpenVolume(device);
    }

    static IAudioEndpointVolume OpenEndpoint(string deviceId)
    {
        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
        enumerator.GetDevice(deviceId, out var device);
        return OpenVolume(device);
    }

    static IAudioEndpointVolume OpenVolume(IMMDevice device)
    {
        var iid = typeof(IAudioEndpointVolume).GUID;
        device.Activate(ref iid, ClsctxAll, IntPtr.Zero, out var endpoint);
        return (IAudioEndpointVolume)endpoint;
    }
}
