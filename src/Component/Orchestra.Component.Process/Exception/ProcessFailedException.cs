namespace Orchestra.Component.Process.Exception;

public class ProcessFailedException : RuntimeException
{
    public Process Process { get; }

    public ProcessFailedException(Process process)
        : base(BuildMessage(process))
    {
        Process = process;
    }

    private static string BuildMessage(Process process)
    {
        if (process.IsSuccessful)
        {
            throw new InvalidArgumentException("Expected a failed process, but the given process was successful.");
        }

        var error = $"The command \"{process.CommandLine}\" failed.\n\n" +
                    $"Exit Code: {process.ExitCode}({process.ExitCodeText})\n\n" +
                    $"Working directory: {process.WorkingDirectory}";

        if (!process.IsOutputDisabled)
        {
            error += $"\n\nOutput:\n================\n{process.GetOutput()}" +
                     $"\n\nError Output:\n================\n{process.GetErrorOutput()}";
        }

        return error;
    }
}