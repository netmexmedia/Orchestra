namespace Orchestra.Component.Process.Exception;

public class ProcessSignaledException : RuntimeException
{
    public Process Process { get; }
    public int Signal => Process.TermSignal;

    public ProcessSignaledException(Process process)
        : base($"The process has been signaled with signal \"{process.TermSignal}\".")
    {
        Process = process;
    }
}