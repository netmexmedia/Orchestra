namespace Orchestra.Component.Process.Exception;

public enum ProcessTimeoutType
{
    General = 1,
    Idle = 2
}

public class ProcessTimedOutException : RuntimeException
{
    public Process Process { get; }
    public ProcessTimeoutType TimeoutType { get; }

    public ProcessTimedOutException(Process process, ProcessTimeoutType timeoutType)
        : base($"The process \"{process.CommandLine}\" exceeded the timeout of {(timeoutType == ProcessTimeoutType.General ? process.Timeout : process.IdleTimeout)} seconds.")
    {
        Process = process;
        TimeoutType = timeoutType;
    }

    public bool IsGeneralTimeout => TimeoutType == ProcessTimeoutType.General;
    public bool IsIdleTimeout => TimeoutType == ProcessTimeoutType.Idle;
}