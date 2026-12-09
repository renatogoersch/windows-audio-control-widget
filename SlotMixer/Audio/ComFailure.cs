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

    /// <summary>
    /// For the <c>when</c> of a catch that treats the failure as "not there": says whether it is one of those and writes it
    /// down, so that the diagnostic text can say what was swallowed and how often (see <see cref="Summary"/>).
    /// </summary>
    public static bool Absorb(Exception ex)
    {
        if (!Is(ex))
            return false;

        Note(ex);
        return true;
    }

    static readonly Dictionary<string, (int Count, string Last)> Seen = new();

    static void Note(Exception ex)
    {
        var key = Where(ex);
        lock (Seen)
        {
            Seen.TryGetValue(key, out var known);
            Seen[key] = (known.Count + 1, Describe(ex));
        }
    }

    /// <summary>One line per place that failed: the call that threw and the one that called it, how many times, and the last error.</summary>
    public static IReadOnlyList<string> Summary()
    {
        lock (Seen)
            return Seen.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key}: {pair.Value.Count}x, last {pair.Value.Last}").ToList();
    }

    internal static void Clear()
    {
        lock (Seen)
            Seen.Clear();
    }

    /// <summary>The exception type and its HRESULT, for example <c>DirectoryNotFoundException 0x80070003</c>.</summary>
    public static string Describe(Exception ex) => $"{ex.GetType().Name} 0x{ex.HResult:X8}";

    /// <summary>The two innermost frames ("IMMDevice.Activate &lt; Endpoints.ForEachSession"); the type name when it has no stack yet.</summary>
    static string Where(Exception ex)
    {
        var frames = (ex.StackTrace ?? "")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Take(2)
            .Select(frame =>
            {
                if (frame.StartsWith("at ", StringComparison.Ordinal))
                    frame = frame[3..];
                var paren = frame.IndexOf('(');
                return (paren > 0 ? frame[..paren] : frame).Replace("SlotMixer.Audio.", "").Replace("SlotMixer.", "");
            });

        var where = string.Join(" < ", frames);
        return where.Length == 0 ? ex.GetType().Name : where;
    }
}
