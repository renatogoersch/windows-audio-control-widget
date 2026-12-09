using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using SlotMixer.Audio;

namespace SlotMixer;

/// <summary>Help for people with a setup nobody on the project has: a diagnostic text to paste, and a way to report a problem.</summary>
internal sealed partial class WidgetWindow
{
    string BuildDiagnostics() => SlotMixer.Diagnostics.Build(_settings, _outputs, _inputs, All.Select(DescribeWindow), DescribeAudio());

    /// <summary>
    /// What each slot found in the audio system and, device by device, every session there is: it tells a slot that does
    /// nothing because its app has no audio session apart from one whose devices do not answer.
    /// </summary>
    List<string> DescribeAudio()
    {
        var playback = Endpoints.ProbeSessions(EDataFlow.Render);
        var recording = Endpoints.ProbeSessions(EDataFlow.Capture);

        var lines = new List<string> { "App slots:" };
        for (var i = 0; i < _settings.Slots.Count; i++)
        {
            var config = _settings.Slots[i];
            var runtime = i < _runtime.Count ? _runtime[i] : new SlotRuntime();
            var output = runtime.DeviceId == null
                ? $"system default ({NameOf(_outputs, _defaultOutputId) ?? "unknown device"})"
                : NameOf(_outputs, runtime.DeviceId) ?? "unknown device";
            var input = runtime.InputId == null ? null : NameOf(_inputs, runtime.InputId) ?? "unknown device";
            lines.Add(SlotMixer.Diagnostics.DescribeSlot(i + 1, config, config != null && File.Exists(config.ExePath), runtime.Pids, output, input, playback));
        }

        lines.Add("");
        lines.AddRange(SlotMixer.Diagnostics.DescribeDevices("Playback devices and their audio sessions:", playback));
        lines.Add("");
        lines.AddRange(SlotMixer.Diagnostics.DescribeDevices("Recording devices and their audio sessions:", recording));
        return lines;
    }

    static string DescribeWindow(WidgetWindow window)
    {
        Native.GetWindowRect(window._hwnd, out var rect);
        return $"{(window._isPrimary ? "main" : "other")}: {rect.Left},{rect.Top} {rect.Width}x{rect.Height}, shown={window._shown}, strip scale {window._fit:0.00}";
    }

    /// <summary>Menu action: the diagnostic text goes to the clipboard, ready to paste.</summary>
    void CopyDiagnostics()
    {
        if (!TryCopy(BuildDiagnostics()))
        {
            _osd.Flash(null, "SlotMixer", L("Não foi possível copiar para a área de transferência."), null);
            return;
        }
        _osd.Flash(null, L("Diagnóstico copiado"), L("Cole na sua mensagem ou na issue do GitHub (Ctrl+V)."), null);
    }

    /// <summary>Menu action: copies the diagnostic text and opens the bug report form of the project.</summary>
    void ReportProblem()
    {
        var copied = TryCopy(BuildDiagnostics());
        try
        {
            Process.Start(new ProcessStartInfo($"https://github.com/{Updater.Repository}/issues/new?template=bug_report.yml") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Log.Error(ex);
        }
        _osd.Flash(null, L("Reportar um problema"),
            copied ? L("O diagnóstico foi copiado: cole no campo \"Diagnostics\".") : L("Abra a página e descreva o problema."), null);
    }

    /// <summary>The clipboard can be busy for a moment (another program is reading it): a few tries.</summary>
    static bool TryCopy(string text)
    {
        for (var attempt = 0; attempt < 4; attempt++)
        {
            try
            {
                Clipboard.SetDataObject(text, copy: true);
                return true;
            }
            catch (COMException)
            {
                System.Threading.Thread.Sleep(60);
            }
        }
        return false;
    }
}
