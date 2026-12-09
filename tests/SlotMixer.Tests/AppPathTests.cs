using Xunit;

namespace SlotMixer.Tests;

public class AppPathTests
{
    [Fact]
    public void An_app_that_moved_to_a_new_versioned_folder_is_followed()
    {
        var configured = @"C:\Users\x\AppData\Local\Discord\app-1.0.9271\Discord.exe";
        var live = @"C:\Users\x\AppData\Local\Discord\app-1.0.9300\Discord.exe";

        Assert.Equal(live, Apps.AdoptedPath(configured, live));
    }

    [Fact]
    public void Chromes_temporary_name_during_an_update_is_not_remembered()
    {
        // While Chrome updates, the process that is still running is chrome.exe renamed to old_chrome.exe in a Temp
        // folder. Remembering that path left the slot looking for "old_chrome" and showing Chrome as closed.
        var configured = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
        var live = @"C:\Program Files\Google\Chrome\Temp\37624_960957137\old_chrome.exe";

        Assert.Null(Apps.AdoptedPath(configured, live));
    }

    [Theory]
    [InlineData(@"C:\Program Files\Google\Chrome\Application\chrome.exe", @"c:\program files\google\chrome\application\CHROME.EXE")]
    [InlineData(@"C:\Program Files\Google\Chrome\Application\chrome.exe", null)]
    public void The_same_path_or_none_changes_nothing(string configured, string? live) =>
        Assert.Null(Apps.AdoptedPath(configured, live));

    [Theory]
    [InlineData(@"C:\Program Files\Google\Chrome\Temp\37624_960957137\old_chrome.exe", "chrome.exe")]
    [InlineData(@"C:\Program Files (x86)\Microsoft\Edge\Temp\1\old_msedge.exe", "msedge.exe")]
    [InlineData(@"C:\x\OLD_Brave.EXE", "Brave.EXE")]
    public void The_temporary_name_of_an_update_gives_the_real_one(string path, string expected) =>
        Assert.Equal(expected, Apps.NameBeforeUpdate(path));

    [Theory]
    [InlineData(@"C:\Program Files\Google\Chrome\Application\chrome.exe")]
    [InlineData(@"C:\x\old_.exe")]
    [InlineData(@"C:\x\old_")]
    [InlineData(@"C:\x\bold_chrome.exe")]
    public void Any_other_name_is_left_alone(string path) =>
        Assert.Null(Apps.NameBeforeUpdate(path));
}
