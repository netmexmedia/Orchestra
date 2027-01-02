using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Orchestra.Component.Process.Exception;
using SysProcess = System.Diagnostics.Process;

namespace Orchestra.Component.Process;

public class Process : IDisposable
{
    public const int Err = 1;
    public const int Out = 2;

    private static readonly Dictionary<int, string> ExitCodes = new()
    {
        [0] = "OK",
        [1] = "General error",
        [2] = "Misuse of shell builtins",
        [126] = "Invoked command cannot execute",
        [127] = "Command not found",
        [128] = "Invalid exit argument",
        [129] = "Hangup",
        [130] = "Interrupt",
        [131] = "Quit and dump core",
        [132] = "Illegal instruction",
        [133] = "Trace/breakpoint trap",
        [134] = "Process aborted",
        [135] = "Bus error: \"access to undefined portion of memory object\"",
        [136] = "Floating point exception: \"erroneous arithmetic operation\"",
        [137] = "Kill (terminate immediately)",
        [138] = "User-defined 1",
        [139] = "Segmentation violation",
        [140] = "User-defined 2",
        [141] = "Write to pipe with no one reading",
        [142] = "Signal raised by alarm",
        [143] = "Termination (request to terminate)",
        [145] = "Child process terminated, stopped (or continued*)",
        [146] = "Continue if stopped",
        [147] = "Stop executing temporarily",
        [148] = "Terminal stop signal",
        [149] = "Background process attempting to read from tty (\"in\")",
        [150] = "Background process attempting to write to tty (\"out\")",
        [151] = "Urgent data available on socket",
        [152] = "CPU time limit exceeded",
        [153] = "File size limit exceeded",
        [154] = "Signal raised by timer counting virtual time: \"virtual timer expired\"",
        [155] = "Profiling timer expired",
        [157] = "Pollable event",
        [159] = "Bad syscall",
    };

    private readonly Lock _lock = new();
    private readonly List<string>? _commandArguments;
    private readonly string? _rawShellCommand;
    private readonly bool _isShellCommand;
    private readonly StringBuilder _stdoutBuffer = new();
    private readonly StringBuilder _stderrBuffer = new();
    private readonly Dictionary<string, string?> _env = new(
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    private SysProcess? _process;
    private Task? _stdoutPumpTask;
    private Task? _stderrPumpTask;
    private Task? _stdinPumpTask;
    private CancellationTokenSource? _lifecycleCts;
    private Action<ProcessOutputType, string>? _callback;

    private string _workingDirectory;
    private object? _input;
    private double? _timeout = 60.0;
    private double? _idleTimeout;
    private bool _inheritEnv = true;
    private bool _outputDisabled;
    private bool _tty;
    private bool _pty;
    private bool _disposed;

    private int _incrementalOutOffset;
    private int _incrementalErrOffset;
    private int? _exitCode;
    private int? _fallbackStatus;
    private int _latestSignal;
    private long _startTimeTicks;
    private long _lastOutputTimeTicks;
    private ProcessStatus _status = ProcessStatus.Ready;

    /// <summary>
    /// Creates a process from an explicit argument list (bypasses shell interpretation).
    /// </summary>
    public Process(
        IEnumerable<string> command,
        string? cwd = null,
        IDictionary<string, string?>? env = null,
        object? input = null,
        double? timeout = 60.0)
    {
        ArgumentNullException.ThrowIfNull(command);

        _commandArguments = command.ToList();
        if (_commandArguments.Count == 0)
        {
            throw new InvalidArgumentException("Command argument list cannot be empty.", nameof(command));
        }

        _isShellCommand = false;
        _workingDirectory = cwd ?? Directory.GetCurrentDirectory();

        if (env is not null)
        {
            SetEnv(env);
        }

        SetInput(input);
        SetTimeout(timeout);
    }

    private Process(
        string shellCommand,
        string? cwd,
        IDictionary<string, string?>? env,
        object? input,
        double? timeout)
    {
        if (string.IsNullOrWhiteSpace(shellCommand))
        {
            throw new InvalidArgumentException("Shell command cannot be null or empty.", nameof(shellCommand));
        }

        _rawShellCommand = shellCommand;
        _isShellCommand = true;
        _workingDirectory = cwd ?? Directory.GetCurrentDirectory();

        if (env is not null)
        {
            SetEnv(env);
        }

        SetInput(input);
        SetTimeout(timeout);
    }

    /// <summary>
    /// Creates a process executed through the platform shell (cmd.exe /c on Windows, /bin/sh -c on Unix).
    /// </summary>
    public static Process FromShellCommandline(
        string command,
        string? cwd = null,
        IDictionary<string, string?>? env = null,
        object? input = null,
        double? timeout = 60.0)
    {
        return new Process(command, cwd, env, input, timeout);
    }

    public string CommandLine => _isShellCommand
        ? _rawShellCommand!
        : string.Join(' ', _commandArguments!.Select(ProcessUtils.EscapeArgument));

    public ProcessStatus Status => _status;
    public bool IsStarted => _status != ProcessStatus.Ready;
    public bool IsRunning => _status == ProcessStatus.Started && _process is { HasExited: false };
    public bool IsTerminated => _status == ProcessStatus.Terminated;
    public int? Pid => _status == ProcessStatus.Started ? _process?.Id : null;
    public int? ExitCode => _exitCode ?? _fallbackStatus;
    public string ExitCodeText => ExitCode is { } code && ExitCodes.TryGetValue(code, out var text) ? text : "Unknown error";
    public bool IsSuccessful => ExitCode == 0;
    public bool HasBeenSignaled => _latestSignal > 0;
    public int TermSignal => _latestSignal;
    public bool IsOutputDisabled => _outputDisabled;
    public double? Timeout => _timeout;
    public double? IdleTimeout => _idleTimeout;
    public string WorkingDirectory => _workingDirectory;
    public IReadOnlyDictionary<string, string?> Env => _env;
    public bool InheritEnvironmentVariables => _inheritEnv;
    public object? Input => _input;
    public bool IsTty => _tty;
    public bool IsPty => _pty;

    public Process SetWorkingDirectory(string cwd)
    {
        EnsureNotRunning("set working directory");
        ArgumentException.ThrowIfNullOrWhiteSpace(cwd);
        _workingDirectory = cwd;
        return this;
    }

    public Process SetEnv(IDictionary<string, string?> env)
    {
        ArgumentNullException.ThrowIfNull(env);
        _env.Clear();
        foreach (var (key, value) in env)
        {
            _env[key] = value;
        }
        return this;
    }

    public Process SetInheritEnvironmentVariables(bool inheritEnv = true)
    {
        EnsureNotRunning("configure environment inheritance");
        _inheritEnv = inheritEnv;
        return this;
    }

    public Process SetInput(object? input)
    {
        EnsureNotRunning("set input");
        _input = ProcessUtils.ValidateInput(nameof(SetInput), input);
        return this;
    }

    public Process SetTimeout(double? timeout)
    {
        _timeout = ValidateTimeout(timeout);
        return this;
    }

    public Process SetIdleTimeout(double? timeout)
    {
        if (timeout is not null && _outputDisabled)
        {
            throw new LogicException("Idle timeout cannot be set while the output is disabled.");
        }

        _idleTimeout = ValidateTimeout(timeout);
        return this;
    }

    public Process DisableOutput()
    {
        EnsureNotRunning("disable output");
        if (_idleTimeout is not null)
        {
            throw new LogicException("Output cannot be disabled while an idle timeout is set.");
        }

        _outputDisabled = true;
        return this;
    }

    public Process EnableOutput()
    {
        EnsureNotRunning("enable output");
        _outputDisabled = false;
        return this;
    }

    public Process SetTty(bool tty = true)
    {
        EnsureNotRunning("set TTY mode");
        _tty = tty;
        return this;
    }

    public Process SetPty(bool pty = true)
    {
        EnsureNotRunning("set PTY mode");
        _pty = pty;
        return this;
    }

    /// <summary>
    /// Runs the process synchronously and returns the exit code.
    /// </summary>
    public int Run(Action<ProcessOutputType, string>? callback = null, IDictionary<string, string?>? env = null)
    {
        Start(callback, env);
        return Wait();
    }

    /// <summary>
    /// Runs the process asynchronously and returns the exit code.
    /// </summary>
    public async Task<int> RunAsync(
        Action<ProcessOutputType, string>? callback = null,
        IDictionary<string, string?>? env = null,
        CancellationToken cancellationToken = default)
    {
        Start(callback, env);
        return await WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Runs the process synchronously and throws <see cref="ProcessFailedException"/> if exit code != 0.
    /// </summary>
    public Process MustRun(Action<ProcessOutputType, string>? callback = null, IDictionary<string, string?>? env = null)
    {
        if (Run(callback, env) != 0)
        {
            throw new ProcessFailedException(this);
        }

        return this;
    }

    /// <summary>
    /// Runs the process asynchronously and throws <see cref="ProcessFailedException"/> if exit code != 0.
    /// </summary>
    public async Task<Process> MustRunAsync(
        Action<ProcessOutputType, string>? callback = null,
        IDictionary<string, string?>? env = null,
        CancellationToken cancellationToken = default)
    {
        if (await RunAsync(callback, env, cancellationToken).ConfigureAwait(false) != 0)
        {
            throw new ProcessFailedException(this);
        }

        return this;
    }

    /// <summary>
    /// Starts the process asynchronously without waiting for completion.
    /// </summary>
    public void Start(Action<ProcessOutputType, string>? callback = null, IDictionary<string, string?>? env = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        lock (_lock)
        {
            if (_status == ProcessStatus.Started && _process is { HasExited: false })
            {
                throw new RuntimeException("Process is already running.");
            }

            if (env is not null)
            {
                foreach (var (key, value) in env)
                {
                    _env[key] = value;
                }
            }

            if (!Directory.Exists(_workingDirectory))
            {
                throw new RuntimeException($"The provided cwd \"{_workingDirectory}\" does not exist.");
            }

            ResetStateForStart();
            _callback = callback;

            var startInfo = BuildStartInfo();
            var proc = new SysProcess { StartInfo = startInfo, EnableRaisingEvents = true };

            try
            {
                if (!proc.Start())
                {
                    throw new ProcessStartFailedException($"Unable to launch command \"{CommandLine}\".");
                }
            }
            catch (ProcessStartFailedException)
            {
                proc.Dispose();
                throw;
            }
            catch (System.Exception ex)
            {
                proc.Dispose();
                throw new ProcessStartFailedException($"Unable to launch command \"{CommandLine}\": {ex.Message}", ex);
            }

            _process = proc;
            _status = ProcessStatus.Started;
            _startTimeTicks = Stopwatch.GetTimestamp();
            _lastOutputTimeTicks = _startTimeTicks;
            _lifecycleCts = new CancellationTokenSource();

            var token = _lifecycleCts.Token;

            if (!_outputDisabled && !_tty)
            {
                _stdoutPumpTask = PumpStreamAsync(proc.StandardOutput, ProcessOutputType.Out, token);
                _stderrPumpTask = PumpStreamAsync(proc.StandardError, ProcessOutputType.Err, token);
            }

            if (!_tty)
            {
                _stdinPumpTask = PumpStdinAsync(proc.StandardInput, token);
            }
        }
    }

    /// <summary>
    /// Blocks until the process exits, enforcing general and idle timeouts.
    /// </summary>
    public int Wait(Action<ProcessOutputType, string>? callback = null)
    {
        EnsureStarted();

        if (callback is not null)
        {
            lock (_lock)
            {
                _callback = callback;
            }
        }

        var proc = _process!;
        while (!proc.HasExited)
        {
            CheckTimeout();
            proc.WaitForExit(15);
        }

        FinalizeProcessAsync(CancellationToken.None).GetAwaiter().GetResult();
        return ExitCode ?? 1;
    }

    /// <summary>
    /// Asynchronously waits until the process exits, enforcing general and idle timeouts.
    /// </summary>
    public async Task<int> WaitAsync(CancellationToken cancellationToken = default)
    {
        EnsureStarted();

        var proc = _process!;
        while (!proc.HasExited)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CheckTimeout();

            using var pollCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            pollCts.CancelAfter(15);
            try
            {
                await proc.WaitForExitAsync(pollCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // Poll tick expired; loop to check timeout
            }
        }

        await FinalizeProcessAsync(cancellationToken).ConfigureAwait(false);
        return ExitCode ?? 1;
    }

    /// <summary>
    /// Checks whether the process has exceeded its general or idle timeout, stopping it if so.
    /// </summary>
    public void CheckTimeout()
    {
        if (_status != ProcessStatus.Started || _process is null)
        {
            return;
        }

        var now = Stopwatch.GetTimestamp();

        if (_timeout is { } timeout)
        {
            var elapsed = Stopwatch.GetElapsedTime(_startTimeTicks, now).TotalSeconds;
            if (elapsed > timeout)
            {
                Stop(0);
                throw new ProcessTimedOutException(this, ProcessTimeoutType.General);
            }
        }

        if (_idleTimeout is { } idleTimeout)
        {
            var lastTicks = Interlocked.Read(ref _lastOutputTimeTicks);
            var idleElapsed = Stopwatch.GetElapsedTime(lastTicks, now).TotalSeconds;
            if (idleElapsed > idleTimeout)
            {
                Stop(0);
                throw new ProcessTimedOutException(this, ProcessTimeoutType.Idle);
            }
        }
    }

    /// <summary>
    /// Stops the process gracefully (up to <paramref name="timeout"/> seconds) before forcefully killing the process tree.
    /// </summary>
    public int? Stop(double timeout = 10.0, int? signal = null)
    {
        if (_status != ProcessStatus.Started || _process is null)
        {
            return ExitCode;
        }

        var proc = _process;
        var sig = signal ?? 15;

        try
        {
            if (!proc.HasExited)
            {
                if (timeout > 0)
                {
                    if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                    {
                        TrySendPosixSignal(proc.Id, sig);
                    }

                    if (!proc.WaitForExit((int)Math.Ceiling(timeout * 1000)))
                    {
                        proc.Kill(entireProcessTree: true);
                        _latestSignal = 9;
                    }
                    else
                    {
                        _latestSignal = sig;
                    }
                }
                else
                {
                    proc.Kill(entireProcessTree: true);
                    _latestSignal = sig;
                }

                proc.WaitForExit(1000);
            }
        }
        catch (InvalidOperationException)
        {
            // Process already exited
        }

        _fallbackStatus = 128 + _latestSignal;
        FinalizeProcessAsync(CancellationToken.None).GetAwaiter().GetResult();
        return ExitCode;
    }

    /// <summary>
    /// Sends a POSIX signal to the running process (throws on Windows).
    /// </summary>
    public Process Signal(int signal)
    {
        EnsureStarted();

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            throw new LogicException("POSIX signals are not supported on Windows.");
        }

        if (_process is { HasExited: false } proc)
        {
            if (!TrySendPosixSignal(proc.Id, signal))
            {
                throw new RuntimeException($"Error while sending signal \"{signal}\" to process {proc.Id}.");
            }

            _latestSignal = signal;
        }

        return this;
    }

    public string GetOutput()
    {
        EnsureOutputEnabled();
        EnsureStarted();

        lock (_lock)
        {
            return _stdoutBuffer.ToString();
        }
    }

    public string GetErrorOutput()
    {
        EnsureOutputEnabled();
        EnsureStarted();

        lock (_lock)
        {
            return _stderrBuffer.ToString();
        }
    }

    public string GetIncrementalOutput()
    {
        EnsureOutputEnabled();
        EnsureStarted();

        lock (_lock)
        {
            if (_incrementalOutOffset >= _stdoutBuffer.Length)
            {
                return string.Empty;
            }

            var chunk = _stdoutBuffer.ToString(_incrementalOutOffset, _stdoutBuffer.Length - _incrementalOutOffset);
            _incrementalOutOffset = _stdoutBuffer.Length;
            return chunk;
        }
    }

    public string GetIncrementalErrorOutput()
    {
        EnsureOutputEnabled();
        EnsureStarted();

        lock (_lock)
        {
            if (_incrementalErrOffset >= _stderrBuffer.Length)
            {
                return string.Empty;
            }

            var chunk = _stderrBuffer.ToString(_incrementalErrOffset, _stderrBuffer.Length - _incrementalErrOffset);
            _incrementalErrOffset = _stderrBuffer.Length;
            return chunk;
        }
    }

    public Process ClearOutput()
    {
        lock (_lock)
        {
            _stdoutBuffer.Clear();
            _incrementalOutOffset = 0;
        }

        return this;
    }

    public Process ClearErrorOutput()
    {
        lock (_lock)
        {
            _stderrBuffer.Clear();
            _incrementalErrOffset = 0;
        }

        return this;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (_status == ProcessStatus.Started && _process is { HasExited: false })
        {
            Stop(0);
        }

        _lifecycleCts?.Cancel();
        _lifecycleCts?.Dispose();
        _process?.Dispose();
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    private ProcessStartInfo BuildStartInfo()
    {
        var startInfo = new ProcessStartInfo
        {
            WorkingDirectory = _workingDirectory,
            UseShellExecute = false,
            CreateNoWindow = !_tty,
            RedirectStandardInput = !_tty,
            RedirectStandardOutput = !_tty,
            RedirectStandardError = !_tty,
        };

        if (!_tty)
        {
            startInfo.StandardOutputEncoding = Encoding.UTF8;
            startInfo.StandardErrorEncoding = Encoding.UTF8;
        }

        if (_isShellCommand)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                startInfo.FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe";
                startInfo.ArgumentList.Add("/d");
                startInfo.ArgumentList.Add("/s");
                startInfo.ArgumentList.Add("/c");
                startInfo.ArgumentList.Add(_rawShellCommand!);
            }
            else
            {
                startInfo.FileName = "/bin/sh";
                startInfo.ArgumentList.Add("-c");
                startInfo.ArgumentList.Add(_rawShellCommand!);
            }
        }
        else
        {
            startInfo.FileName = _commandArguments![0];
            for (var i = 1; i < _commandArguments.Count; i++)
            {
                startInfo.ArgumentList.Add(_commandArguments[i]);
            }
        }

        if (!_inheritEnv)
        {
            startInfo.Environment.Clear();
        }

        foreach (var (key, value) in _env)
        {
            if (value is null)
            {
                startInfo.Environment.Remove(key);
            }
            else
            {
                startInfo.Environment[key] = value;
            }
        }

        return startInfo;
    }

    private async Task PumpStreamAsync(StreamReader reader, ProcessOutputType type, CancellationToken cancellationToken)
    {
        var buffer = new char[4096];
        try
        {
            while (true)
            {
                var read = await reader.ReadAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
                if (read == 0)
                {
                    break;
                }

                Interlocked.Exchange(ref _lastOutputTimeTicks, Stopwatch.GetTimestamp());
                var chunk = new string(buffer, 0, read);

                Action<ProcessOutputType, string>? cb;
                lock (_lock)
                {
                    if (!_outputDisabled)
                    {
                        if (type == ProcessOutputType.Out)
                        {
                            _stdoutBuffer.Append(chunk);
                        }
                        else
                        {
                            _stderrBuffer.Append(chunk);
                        }
                    }

                    cb = _callback;
                }

                cb?.Invoke(type, chunk);
            }
        }
        catch (OperationCanceledException)
        {
            // Cancelled during teardown
        }
        catch (IOException)
        {
            // Pipe closed
        }
    }

    private async Task PumpStdinAsync(StreamWriter writer, CancellationToken cancellationToken)
    {
        try
        {
            switch (_input)
            {
                case null:
                    break;

                case string text:
                    await writer.WriteAsync(text.AsMemory(), cancellationToken).ConfigureAwait(false);
                    await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
                    break;

                case byte[] bytes:
                    await writer.BaseStream.WriteAsync(bytes.AsMemory(), cancellationToken).ConfigureAwait(false);
                    await writer.BaseStream.FlushAsync(cancellationToken).ConfigureAwait(false);
                    break;

                case Stream stream:
                    await stream.CopyToAsync(writer.BaseStream, cancellationToken).ConfigureAwait(false);
                    await writer.BaseStream.FlushAsync(cancellationToken).ConfigureAwait(false);
                    break;

                case InputStream inputStream:
                    await foreach (var chunk in inputStream.WithCancellation(cancellationToken).ConfigureAwait(false))
                    {
                        await writer.BaseStream.WriteAsync(chunk, cancellationToken).ConfigureAwait(false);
                        await writer.BaseStream.FlushAsync(cancellationToken).ConfigureAwait(false);
                    }
                    break;
            }
        }
        catch (OperationCanceledException)
        {
            // Cancelled during teardown
        }
        catch (IOException)
        {
            // Child process closed stdin early
        }
        finally
        {
            try
            {
                writer.Close();
            }
            catch
            {
                // Ignore close failures on already exited processes
            }
        }
    }

    private async Task FinalizeProcessAsync(CancellationToken cancellationToken)
    {
        if (_status == ProcessStatus.Terminated)
        {
            return;
        }

        if (_stdoutPumpTask is not null)
        {
            await _stdoutPumpTask.WaitAsync(cancellationToken).ConfigureAwait(false);
        }

        if (_stderrPumpTask is not null)
        {
            await _stderrPumpTask.WaitAsync(cancellationToken).ConfigureAwait(false);
        }

        if (_lifecycleCts is not null)
        {
            await _lifecycleCts.CancelAsync().ConfigureAwait(false);
        }

        if (_stdinPumpTask is not null)
        {
            try
            {
                await _stdinPumpTask.ConfigureAwait(false);
            }
            catch
            {
                // Ignore stdin cancellation
            }
        }

        if (_process is not null)
        {
            try
            {
                _exitCode = _process.ExitCode;
            }
            catch (InvalidOperationException)
            {
                _exitCode ??= _fallbackStatus;
            }
        }

        _status = ProcessStatus.Terminated;
    }

    private void ResetStateForStart()
    {
        _stdoutBuffer.Clear();
        _stderrBuffer.Clear();
        _incrementalOutOffset = 0;
        _incrementalErrOffset = 0;
        _exitCode = null;
        _fallbackStatus = null;
        _latestSignal = 0;
        _process?.Dispose();
        _process = null;
        _lifecycleCts?.Dispose();
        _lifecycleCts = null;
    }

    private void EnsureNotRunning(string action)
    {
        if (_status == ProcessStatus.Started && _process is { HasExited: false })
        {
            throw new LogicException($"Cannot {action} while the process is running.");
        }
    }

    private void EnsureStarted()
    {
        if (_status == ProcessStatus.Ready)
        {
            throw new LogicException("Process must be started before calling this method.");
        }
    }

    private void EnsureOutputEnabled()
    {
        if (_outputDisabled)
        {
            throw new LogicException("Output has been disabled.");
        }
    }

    private static double? ValidateTimeout(double? timeout)
    {
        if (timeout is not { } value)
        {
            return null;
        }

        if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
        {
            throw new InvalidArgumentException("The timeout value must be a valid positive number or null.", nameof(timeout));
        }

        return value;
    }

    [DllImport("libc", SetLastError = true, EntryPoint = "kill")]
    private static extern int PosixKill(int pid, int sig);

    private static bool TrySendPosixSignal(int pid, int signal)
    {
        try
        {
            return PosixKill(pid, signal) == 0;
        }
        catch
        {
            return false;
        }
    }
}
