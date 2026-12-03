using System.IO;
using System.Runtime.InteropServices;

namespace SlotMixer.Audio;

/// <summary>
/// .NET turns some failing HRESULTs into exception types of their own instead of a <see cref="COMException"/>:
/// ERROR_PATH_NOT_FOUND (0x80070003, what Activate says for a microphone that is unplugged or not ready yet at sign-in)
/// becomes a DirectoryNotFoundException, E_ACCESSDENIED an UnauthorizedAccessException, E_INVALIDARG an
/// ArgumentException and E_NOINTERFACE an InvalidCastException. For the audio calls they all mean the same thing:
/// that device, or that session, is not there right now.
/// </summary>
internal static class ComFailure
{
    public static bool Is(Exception ex) =>
        ex is COMException or IOException or UnauthorizedAccessException or ArgumentException or InvalidCastException;
}
