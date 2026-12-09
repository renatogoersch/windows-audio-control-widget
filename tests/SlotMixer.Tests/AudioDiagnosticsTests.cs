using System.Runtime.InteropServices;
using SlotMixer.Audio;
using Xunit;

namespace SlotMixer.Tests;

public class AudioDiagnosticsTests
{
    static void FailLikeAnUnreadyDevice() => throw Marshal.GetExceptionForHR(unchecked((int)0x80070003))!;

    [Fact]
    public void A_swallowed_audio_failure_is_counted_with_its_error()
    {
        ComFailure.Clear();

        for (var i = 0; i < 2; i++)
        {
            try
            {
                FailLikeAnUnreadyDevice();
            }
            catch (Exception ex) when (ComFailure.Absorb(ex))
            {
                // Treated as "not there", and written down.
            }
        }

        var line = Assert.Single(ComFailure.Summary());
        Assert.Contains("2x, last DirectoryNotFoundException 0x80070003", line);
        ComFailure.Clear();
    }

    [Fact]
    public void A_programming_error_is_not_absorbed()
    {
        ComFailure.Clear();

        Assert.False(ComFailure.Absorb(new InvalidOperationException()));
        Assert.Empty(ComFailure.Summary());
    }

    static SlotConfig Chrome => new() { Name = "Google Chrome", ExePath = @"C:\Program Files\Google\Chrome\Application\chrome.exe" };

    static DeviceProbe Device(string name, params SessionInfo[] sessions) => new(name, 3, null, sessions.ToList());

    static SessionInfo Session(uint pid, bool counted = true, string note = "", bool active = false) =>
        new(pid, "chrome.exe", active, "80%", note, counted);

    [Fact]
    public void An_empty_slot_says_so()
    {
        var line = Diagnostics.DescribeSlot(2, null, false, Array.Empty<uint>(), "x", null, Array.Empty<DeviceProbe>());

        Assert.Equal("  #2: empty", line);
    }

    [Fact]
    public void An_app_that_is_not_running_is_reported_as_closed()
    {
        var line = Diagnostics.DescribeSlot(1, Chrome, true, Array.Empty<uint>(), "x", null, Array.Empty<DeviceProbe>());

        Assert.Contains("Google Chrome (chrome.exe)", line);
        Assert.Contains("no process running", line);
    }

    [Fact]
    public void A_running_app_lists_the_audio_sessions_found_for_its_processes()
    {
        var playback = new[]
        {
            Device("Speakers", Session(10, active: true), Session(99)),
            Device("Headphones"),
        };

        var line = Diagnostics.DescribeSlot(1, Chrome, true, new uint[] { 10, 11 }, "Speakers (system default)", null, playback);

        Assert.Contains("2 processes running", line);
        Assert.Contains("1 audio session: Speakers active 80%", line);
        Assert.DoesNotContain("NO audio session", line);
    }

    [Fact]
    public void A_running_app_without_a_session_is_flagged_because_the_volume_line_and_the_scroll_then_do_nothing()
    {
        var playback = new[] { Device("Speakers", Session(99)) };

        var line = Diagnostics.DescribeSlot(1, Chrome, true, new uint[] { 10 }, "Speakers", null, playback);

        Assert.Contains("NO audio session found", line);
    }

    [Fact]
    public void A_session_that_is_left_out_is_named_with_its_reason()
    {
        var playback = new[] { Device("Speakers", Session(10, counted: false, note: "GetProcessId failed 0x80004005")) };

        var line = Diagnostics.DescribeSlot(1, Chrome, true, new uint[] { 10 }, "Speakers", null, playback);

        Assert.Contains("NO audio session found", line);
        Assert.Contains("left out: Speakers (GetProcessId failed 0x80004005)", line);
    }

    [Fact]
    public void A_session_shared_by_several_processes_counts_and_says_so()
    {
        var playback = new[] { Device("Speakers", Session(10, note: "shared by several processes (0x0889000D), id of the one that created it")) };

        var line = Diagnostics.DescribeSlot(1, Chrome, true, new uint[] { 10 }, "Speakers", null, playback);

        Assert.Contains("1 audio session: Speakers idle 80% (shared by several processes", line);
    }

    [Fact]
    public void A_device_that_failed_is_listed_with_the_error_and_the_time_it_took()
    {
        var probes = new[]
        {
            Device("Speakers", Session(10, active: true)),
            new DeviceProbe("LG TV (NVIDIA High Definition Audio)", 2500, "DirectoryNotFoundException 0x80070003", new List<SessionInfo>()),
        };

        var lines = Diagnostics.DescribeDevices("Playback devices and their audio sessions:", probes).ToList();

        Assert.Equal("Playback devices and their audio sessions:", lines[0]);
        Assert.Contains("  Speakers: 3 ms, 1 session", lines);
        Assert.Contains("    chrome.exe (pid 10) active 80%", lines);
        Assert.Contains("  LG TV (NVIDIA High Definition Audio): 2500 ms, FAILED DirectoryNotFoundException 0x80070003", lines);
    }

    [Fact]
    public void No_active_device_is_said_plainly()
    {
        var lines = Diagnostics.DescribeDevices("Recording devices and their audio sessions:", Array.Empty<DeviceProbe>()).ToList();

        Assert.Equal(new[] { "Recording devices and their audio sessions:", "  (no active device)" }, lines);
    }
}
