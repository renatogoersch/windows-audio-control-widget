using System.Diagnostics;
using System.Runtime.InteropServices;

namespace SlotMixer.Audio;

/// <summary>What the device physically is, as far as Windows says (drives the icon shown for it).</summary>
internal enum DeviceKind { Speakers, Headphones, Headset, Monitor, Microphone, Other }

internal sealed record AudioDevice(string Id, string Name, DeviceKind Kind);

internal readonly record struct AudioSession(uint Pid, bool Active);

/// <summary>One audio session as the diagnostic walk saw it. <see cref="Note"/> is empty for a session the app can use, else why it is left out.</summary>
internal sealed record SessionInfo(uint Pid, string? Process, bool Active, string? Volume, string Note, bool Counted);

/// <summary>What listing the sessions of one device gave: the time it took, the error that stopped it (if any), the sessions found.</summary>
internal sealed record DeviceProbe(string Name, long Milliseconds, string? Error, List<SessionInfo> Sessions);

internal static class Endpoints
{
    const uint DeviceStateActive = 1;
    const uint ClsctxAll = 0x17;
    const ushort VtUi4 = 19;
    const ushort VtLpwstr = 31;

    static readonly PropertyKey FriendlyNameKey = new()
    {
        fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),
        pid = 14,
    };

    static readonly PropertyKey FormFactorKey = new()
    {
        fmtid = new Guid("1da5d803-d492-4edd-8c23-e0c0ffee7f0e"),
        pid = 0,
    };

    [DllImport("ole32.dll")]
    static extern int PropVariantClear(ref PropVariant value);

    public static List<AudioDevice> GetRenderDevices() => GetDevices(EDataFlow.Render);

    /// <summary>Active devices of one direction (playback or recording), ordered by id so anything derived from the position stays stable.</summary>
    public static List<AudioDevice> GetDevices(EDataFlow flow)
    {
        var list = new List<AudioDevice>();
        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
        enumerator.EnumAudioEndpoints(flow, DeviceStateActive, out var devices);
        devices.GetCount(out var count);

        for (uint i = 0; i < count; i++)
        {
            devices.Item(i, out var device);
            device.GetId(out var id);
            var (name, kind) = ReadProperties(device, flow);
            list.Add(new AudioDevice(id, name ?? id, kind));
        }

        list.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        return list;
    }

    public static string? GetDefaultRenderId() => GetDefaultId(EDataFlow.Render);

    public static string? GetDefaultId(EDataFlow flow, ERole role = ERole.Multimedia)
    {
        try
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
            enumerator.GetDefaultAudioEndpoint(flow, role, out var device);
            device.GetId(out var id);
            return id;
        }
        catch (Exception ex) when (ComFailure.Absorb(ex))
        {
            return null;
        }
    }

    /// <summary>Every audio session on every active playback device (system sounds excluded).</summary>
    public static List<AudioSession> GetSessions()
    {
        var result = new List<AudioSession>();
        ForEachSession((pid, session) =>
        {
            session.GetState(out var state);
            result.Add(new AudioSession(pid, state == 1));
        });
        return result;
    }

    /// <summary>Visits every per-app audio session on every active playback (or, with <paramref name="flow"/>, recording) device with the owning process id.</summary>
    internal static void ForEachSession(Action<uint, IAudioSessionControl2> visit, EDataFlow flow = EDataFlow.Render) =>
        ForEachSession((_, pid, session) => visit(pid, session), flow);

    /// <summary>The same walk, also giving the id of the device each session is on.</summary>
    internal static void ForEachSession(Action<string, uint, IAudioSessionControl2> visit, EDataFlow flow)
    {
        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
        enumerator.EnumAudioEndpoints(flow, DeviceStateActive, out var devices);
        devices.GetCount(out var deviceCount);

        for (uint d = 0; d < deviceCount; d++)
        {
            try
            {
                devices.Item(d, out var device);
                device.GetId(out var deviceId);
                var iid = typeof(IAudioSessionManager2).GUID;
                device.Activate(ref iid, ClsctxAll, IntPtr.Zero, out var manager);
                ((IAudioSessionManager2)manager).GetSessionEnumerator(out var sessions);
                sessions.GetCount(out var sessionCount);

                for (var s = 0; s < sessionCount; s++)
                {
                    try
                    {
                        sessions.GetSession(s, out var session);
                        if (session.IsSystemSoundsSession() == 0)
                            continue;
                        // A failure skips the session; a success code does not: a session shared by several processes answers
                        // AUDCLNT_S_NO_SINGLE_PROCESS (a positive HRESULT) with the id of the process that created it.
                        if (session.GetProcessId(out var pid) < 0 || pid == 0)
                            continue;

                        visit(deviceId, pid, session);
                    }
                    catch (Exception ex) when (ComFailure.Absorb(ex))
                    {
                        // A session that ends mid-enumeration is simply skipped.
                    }
                }
            }
            catch (Exception ex) when (ComFailure.Absorb(ex))
            {
                // A device that disappears mid-enumeration just has no sessions.
            }
        }
    }

    /// <summary>
    /// The same walk as <see cref="ForEachSession(Action{string, uint, IAudioSessionControl2}, EDataFlow)"/>, for the
    /// diagnostic text: it writes down everything it meets (also what the real walk leaves out), how long each device took
    /// and the error that stopped a device, instead of swallowing it. Never throws.
    /// </summary>
    internal static List<DeviceProbe> ProbeSessions(EDataFlow flow)
    {
        var result = new List<DeviceProbe>();
        IMMDeviceCollection devices;
        uint deviceCount;
        try
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
            enumerator.EnumAudioEndpoints(flow, DeviceStateActive, out devices);
            devices.GetCount(out deviceCount);
        }
        catch (Exception ex)
        {
            result.Add(new DeviceProbe("(device list)", 0, ComFailure.Describe(ex), new List<SessionInfo>()));
            return result;
        }

        for (uint d = 0; d < deviceCount; d++)
        {
            var watch = Stopwatch.StartNew();
            var name = $"device {d + 1}";
            string? error = null;
            var found = new List<SessionInfo>();
            try
            {
                devices.Item(d, out var device);
                device.GetId(out var deviceId);
                name = deviceId;
                try
                {
                    name = ReadProperties(device, flow).Name ?? deviceId;
                }
                catch (Exception)
                {
                    // The name is a nicety: the id will do.
                }

                var iid = typeof(IAudioSessionManager2).GUID;
                device.Activate(ref iid, ClsctxAll, IntPtr.Zero, out var manager);
                ((IAudioSessionManager2)manager).GetSessionEnumerator(out var sessions);
                sessions.GetCount(out var sessionCount);

                for (var s = 0; s < sessionCount; s++)
                    found.Add(ProbeSession(sessions, s));
            }
            catch (Exception ex)
            {
                error = ComFailure.Describe(ex);
            }
            result.Add(new DeviceProbe(name, watch.ElapsedMilliseconds, error, found));
        }
        return result;
    }

    static SessionInfo ProbeSession(IAudioSessionEnumerator sessions, int index)
    {
        try
        {
            sessions.GetSession(index, out var session);
            var system = session.IsSystemSoundsSession() == 0;
            var hr = session.GetProcessId(out var pid);
            session.GetState(out var state);

            string? volume = null;
            try
            {
                var simple = (ISimpleAudioVolume)session;
                simple.GetMasterVolume(out var level);
                simple.GetMute(out var muted);
                volume = muted ? $"{Math.Round(level * 100)}% muted" : $"{Math.Round(level * 100)}%";
            }
            catch (Exception ex)
            {
                volume = $"volume {ComFailure.Describe(ex)}";
            }

            // What the real walk (ForEachSession) does with it: system sounds and a failing or zero process id are skipped.
            var note = system ? "system sounds"
                : hr < 0 ? $"GetProcessId failed 0x{hr:X8}"
                : pid == 0 ? "no process"
                : hr > 0 ? $"shared by several processes (0x{hr:X8}), id of the one that created it"
                : "";

            string? process = null;
            if (pid != 0 && Apps.GetExePath(pid) is { } path)
                process = System.IO.Path.GetFileName(path);

            return new SessionInfo(pid, process, state == 1, volume, note, Counted: !system && hr >= 0 && pid != 0);
        }
        catch (Exception ex)
        {
            return new SessionInfo(0, null, false, null, $"unreadable {ComFailure.Describe(ex)}", Counted: false);
        }
    }

    static (string? Name, DeviceKind Kind) ReadProperties(IMMDevice device, EDataFlow flow)
    {
        device.OpenPropertyStore(0, out var properties);

        string? name = null;
        var nameKey = FriendlyNameKey;
        properties.GetValue(ref nameKey, out var nameValue);
        try
        {
            if (nameValue.vt == VtLpwstr)
                name = Marshal.PtrToStringUni(nameValue.ptr);
        }
        finally
        {
            PropVariantClear(ref nameValue);
        }

        var formFactor = uint.MaxValue;
        var formKey = FormFactorKey;
        properties.GetValue(ref formKey, out var formValue);
        try
        {
            if (formValue.vt == VtUi4)
                formFactor = unchecked((uint)formValue.ptr.ToInt64());
        }
        finally
        {
            PropVariantClear(ref formValue);
        }

        var kind = KindFrom(formFactor, flow);

        // Many USB and wireless headsets announce themselves as plain "Speakers"; the name usually gives them away.
        if (kind is DeviceKind.Speakers or DeviceKind.Other && name != null && LooksLikeHeadset(name))
            kind = DeviceKind.Headset;

        return (name, kind);
    }

    static readonly string[] HeadsetWords =
    {
        "headset", "headphone", "earphone", "earbud", "fone", "buds", "airpods", "arctis", "hyperx", "pro x",
        "kraken", "barracuda", "wh-1000", "g733", "g935", "g435",
    };

    static bool LooksLikeHeadset(string name) =>
        HeadsetWords.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase));

    /// <summary>EndpointFormFactor from mmdeviceapi.h.</summary>
    static DeviceKind KindFrom(uint formFactor, EDataFlow flow) => formFactor switch
    {
        1 or 2 => DeviceKind.Speakers,       // Speakers, LineLevel
        3 => DeviceKind.Headphones,
        5 or 6 => DeviceKind.Headset,        // Headset, Handset
        9 => DeviceKind.Monitor,             // DigitalAudioDisplayDevice: HDMI / DisplayPort
        4 => DeviceKind.Microphone,
        _ => flow == EDataFlow.Capture ? DeviceKind.Microphone : DeviceKind.Other,
    };
}
