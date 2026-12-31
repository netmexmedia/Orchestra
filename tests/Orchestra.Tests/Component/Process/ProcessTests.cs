using System.Runtime.InteropServices;
using System.Text;
using Orchestra.Component.Process;
using Orchestra.Component.Process.Exception;
using Xunit;
using ProcessComponent = Orchestra.Component.Process.Process;

namespace Orchestra.Tests.Component.Process;

public sealed class ProcessTests
{
    private static ProcessComponent CreateEchoProcess(string text)
    {
        return RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? ProcessComponent.FromShellCommandline($"echo {text}")
            : new ProcessComponent(["/bin/echo", text]);
    }

    private static ProcessComponent CreateSleepProcess(int seconds)
    {
        return RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? ProcessComponent.FromShellCommandline($"ping -n {seconds + 1} 127.0.0.1 > nul")
            : new ProcessComponent(["/bin/sleep", seconds.ToString()]);
    }

    private static ProcessComponent CreateExitProcess(int code)
    {
        return RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? ProcessComponent.FromShellCommandline($"exit /b {code}")
            : ProcessComponent.FromShellCommandline($"exit {code}");
    }

    [Fact]
    public void Run_CapturesStdoutAndExitCode()
    {
        using var process = CreateEchoProcess("hello-orchestra");

        Assert.Equal(ProcessStatus.Ready, process.Status);
        var exitCode = process.Run();

        Assert.Equal(0, exitCode);
        Assert.True(process.IsSuccessful);
        Assert.True(process.IsTerminated);
        Assert.Equal("OK", process.ExitCodeText);
        Assert.Contains("hello-orchestra", process.GetOutput(), StringComparison.Ordinal);
        Assert.Equal(string.Empty, process.GetErrorOutput());
    }

    [Fact]
    public async Task RunAsync_CapturesStdoutAndCallbackChunks()
    {
        var chunks = new List<(ProcessOutputType Type, string Data)>();
        using var process = CreateEchoProcess("async-output");

        var exitCode = await process.RunAsync((type, data) =>
        {
            lock (chunks)
            {
                chunks.Add((type, data));
            }
        });

        Assert.Equal(0, exitCode);
        Assert.Contains(chunks, c => c.Type == ProcessOutputType.Out && c.Data.Contains("async-output", StringComparison.Ordinal));
    }

    [Fact]
    public void MustRun_ThrowsProcessFailedException_OnNonZeroExit()
    {
        using var process = CreateExitProcess(3);

        var ex = Assert.Throws<ProcessFailedException>(() => process.MustRun());
        Assert.Same(process, ex.Process);
        Assert.Equal(3, process.ExitCode);
        Assert.False(process.IsSuccessful);
    }

    [Fact]
    public async Task MustRunAsync_ThrowsProcessFailedException_OnNonZeroExit()
    {
        using var process = CreateExitProcess(2);

        var ex = await Assert.ThrowsAsync<ProcessFailedException>(() => process.MustRunAsync());
        Assert.Equal(2, ex.Process.ExitCode);
        Assert.Equal("Misuse of shell builtins", process.ExitCodeText);
    }

    [Fact]
    public void CapturesStderrSeparatelyFromStdout()
    {
        using var process = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? ProcessComponent.FromShellCommandline("echo out-msg && echo err-msg 1>&2")
            : ProcessComponent.FromShellCommandline("echo out-msg && echo err-msg >&2");

        process.Run();

        Assert.Contains("out-msg", process.GetOutput(), StringComparison.Ordinal);
        Assert.DoesNotContain("err-msg", process.GetOutput(), StringComparison.Ordinal);
        Assert.Contains("err-msg", process.GetErrorOutput(), StringComparison.Ordinal);
    }

    [Fact]
    public void IncrementalOutput_ReturnsOnlyUnreadDataAndClearResetsBuffers()
    {
        using var process = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? ProcessComponent.FromShellCommandline("echo first && echo second")
            : ProcessComponent.FromShellCommandline("echo first && echo second");

        process.Run();

        var firstRead = process.GetIncrementalOutput();
        Assert.Contains("first", firstRead, StringComparison.Ordinal);
        Assert.Contains("second", firstRead, StringComparison.Ordinal);
        Assert.Equal(string.Empty, process.GetIncrementalOutput());

        process.ClearOutput();
        Assert.Equal(string.Empty, process.GetOutput());
    }

    [Fact]
    public async Task InputStringAndStream_PipesToStandardInput()
    {
        using var process = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? ProcessComponent.FromShellCommandline("findstr .*")
            : new ProcessComponent(["/bin/cat"]);

        process.SetInput("line-one\nline-two\n");
        await process.RunAsync();

        var output = process.GetOutput();
        Assert.Contains("line-one", output, StringComparison.Ordinal);
        Assert.Contains("line-two", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InputStream_AllowsIncrementalWritesAndOnEmptyCallback()
    {
        var inputStream = new InputStream();
        var emptyTriggered = false;

        inputStream.OnEmpty(stream =>
        {
            if (!emptyTriggered)
            {
                emptyTriggered = true;
                stream.Write("dynamic-chunk\n");
                stream.Close();
            }
        });

        using var process = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? ProcessComponent.FromShellCommandline("findstr .*")
            : new ProcessComponent(["/bin/cat"]);

        process.SetInput(inputStream);
        inputStream.Write("initial-chunk\n");

        await process.RunAsync();

        var output = process.GetOutput();
        Assert.True(emptyTriggered);
        Assert.Contains("initial-chunk", output, StringComparison.Ordinal);
        Assert.Contains("dynamic-chunk", output, StringComparison.Ordinal);
    }

    [Fact]
    public void EnvironmentVariables_ArePassedAndUnsetWhenNull()
    {
        Environment.SetEnvironmentVariable("ORCHESTRA_REMOVE_ME", "should-be-removed");
        try
        {
            using var process = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? ProcessComponent.FromShellCommandline("echo %ORCHESTRA_TEST_VAR%-%ORCHESTRA_REMOVE_ME%")
                : ProcessComponent.FromShellCommandline("printf '%s-%s' \"$ORCHESTRA_TEST_VAR\" \"$ORCHESTRA_REMOVE_ME\"");

            process.SetEnv(new Dictionary<string, string?>
            {
                ["ORCHESTRA_TEST_VAR"] = "custom_value",
                ["ORCHESTRA_REMOVE_ME"] = null
            });

            process.Run();

            Assert.Contains("custom_value-", process.GetOutput(), StringComparison.Ordinal);
            Assert.DoesNotContain("should-be-removed", process.GetOutput(), StringComparison.Ordinal);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ORCHESTRA_REMOVE_ME", null);
        }
    }

    [Fact]
    public void WorkingDirectory_IsRespectedAndMissingDirectoryThrows()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "orchestra_proc_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            using var process = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? ProcessComponent.FromShellCommandline("cd", cwd: tempDir)
                : new ProcessComponent(["/bin/pwd"], cwd: tempDir);

            process.Run();
            Assert.Contains(Path.GetFileName(tempDir), process.GetOutput(), StringComparison.OrdinalIgnoreCase);

            using var invalidCwdProcess = CreateEchoProcess("test");
            invalidCwdProcess.SetWorkingDirectory(Path.Combine(tempDir, "does-not-exist"));
            Assert.Throws<RuntimeException>(() => invalidCwdProcess.Start());
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void GeneralTimeout_ThrowsProcessTimedOutExceptionAndTerminates()
    {
        using var process = CreateSleepProcess(10);
        process.SetTimeout(0.15);

        var ex = Assert.Throws<ProcessTimedOutException>(() => process.Run());
        Assert.True(ex.IsGeneralTimeout);
        Assert.False(ex.IsIdleTimeout);
        Assert.True(process.IsTerminated);
    }

    [Fact]
    public async Task IdleTimeout_ThrowsProcessTimedOutExceptionWhenSilent()
    {
        using var process = CreateSleepProcess(10);
        process.SetTimeout(10.0);
        process.SetIdleTimeout(0.15);

        var ex = await Assert.ThrowsAsync<ProcessTimedOutException>(() => process.RunAsync());
        Assert.True(ex.IsIdleTimeout);
        Assert.False(ex.IsGeneralTimeout);
    }

    [Fact]
    public void DisableOutput_PreventsReadingOutputAndGuardsIdleTimeout()
    {
        using var process = CreateEchoProcess("hidden");
        process.DisableOutput();

        Assert.Throws<LogicException>(() => process.SetIdleTimeout(1.0));

        process.Run();
        Assert.Throws<LogicException>(() => process.GetOutput());
        Assert.Throws<LogicException>(() => process.GetErrorOutput());
        Assert.Throws<LogicException>(() => process.GetIncrementalOutput());
    }

    [Fact]
    public void ProcessUtils_EscapeArgumentAndValidateInput()
    {
        var escaped = ProcessUtils.EscapeArgument("hello world");
        Assert.StartsWith(RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "\"" : "'", escaped);

        Assert.Equal("42", ProcessUtils.ValidateInput("test", 42));
        Assert.Throws<InvalidArgumentException>(() => ProcessUtils.ValidateInput("test", new object()));
    }

    [Fact]
    public void ExecutableFinder_FindsSystemBinaryAndReturnsDefaultWhenMissing()
    {
        var finder = new ExecutableFinder();
        var binaryName = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "cmd" : "sh";

        var found = finder.Find(binaryName);
        Assert.NotNull(found);
        Assert.True(File.Exists(found));

        var fallback = finder.Find("nonexistent_binary_xyz_987", "fallback-value");
        Assert.Equal("fallback-value", fallback);
    }

    [Fact]
    public void InvalidArgumentsAndStateTransitions_ThrowExpectedExceptions()
    {
        Assert.Throws<InvalidArgumentException>(() => new ProcessComponent([]));
        Assert.Throws<InvalidArgumentException>(() => ProcessComponent.FromShellCommandline("   "));

        using var process = CreateEchoProcess("state");
        Assert.Throws<InvalidArgumentException>(() => process.SetTimeout(-1));
        Assert.Throws<LogicException>(() => process.GetOutput());
        Assert.Throws<LogicException>(() => process.Wait());
    }
}
