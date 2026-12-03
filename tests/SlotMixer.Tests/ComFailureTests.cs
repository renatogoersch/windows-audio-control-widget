using System.IO;
using System.Runtime.InteropServices;
using SlotMixer.Audio;
using Xunit;

namespace SlotMixer.Tests;

public class ComFailureTests
{
    [Fact]
    public void A_missing_endpoint_counts_as_a_device_that_is_not_there()
    {
        // 0x80070003 (ERROR_PATH_NOT_FOUND) is what Activate returns for a microphone that is not ready at sign-in;
        // .NET raises it as a DirectoryNotFoundException, not as a COMException. It took the widget's start-up down.
        var exception = Marshal.GetExceptionForHR(unchecked((int)0x80070003));

        Assert.IsType<DirectoryNotFoundException>(exception);
        Assert.True(ComFailure.Is(exception!));
    }

    [Theory]
    [InlineData(0x80004005)] // E_FAIL
    [InlineData(0x80070002)] // ERROR_FILE_NOT_FOUND
    [InlineData(0x80070005)] // E_ACCESSDENIED
    [InlineData(0x80070057)] // E_INVALIDARG
    [InlineData(0x80004002)] // E_NOINTERFACE
    [InlineData(0x80070490)] // E_NOTFOUND
    public void Failing_audio_hresults_are_all_recognised(uint hresult)
    {
        var exception = Marshal.GetExceptionForHR(unchecked((int)hresult));

        Assert.NotNull(exception);
        Assert.True(ComFailure.Is(exception!), $"0x{hresult:X8} came out as {exception!.GetType().Name}");
    }

    [Fact]
    public void Bugs_in_the_program_are_not_swallowed()
    {
        Assert.False(ComFailure.Is(new InvalidOperationException()));
        Assert.False(ComFailure.Is(new NullReferenceException()));
        Assert.False(ComFailure.Is(new OutOfMemoryException()));
    }
}
