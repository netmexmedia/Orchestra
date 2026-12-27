using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Orchestra.Bridge.EntityFrameworkCore.Profiling;

public sealed class OrchestraDbCommandInterceptor(IDbQueryLogger logger) : DbCommandInterceptor
{
    public override DbDataReader ReaderExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result)
    {
        LogCommand(command, eventData.Duration.TotalMilliseconds, isError: false, errorMessage: null);
        return base.ReaderExecuted(command, eventData, result);
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        LogCommand(command, eventData.Duration.TotalMilliseconds, isError: false, errorMessage: null);
        return base.ReaderExecutedAsync(command, eventData, result, cancellationToken);
    }

    public override int NonQueryExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        int result)
    {
        LogCommand(command, eventData.Duration.TotalMilliseconds, isError: false, errorMessage: null);
        return base.NonQueryExecuted(command, eventData, result);
    }

    public override ValueTask<int> NonQueryExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        LogCommand(command, eventData.Duration.TotalMilliseconds, isError: false, errorMessage: null);
        return base.NonQueryExecutedAsync(command, eventData, result, cancellationToken);
    }

    public override object? ScalarExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        object? result)
    {
        LogCommand(command, eventData.Duration.TotalMilliseconds, isError: false, errorMessage: null);
        return base.ScalarExecuted(command, eventData, result);
    }

    public override ValueTask<object?> ScalarExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        object? result,
        CancellationToken cancellationToken = default)
    {
        LogCommand(command, eventData.Duration.TotalMilliseconds, isError: false, errorMessage: null);
        return base.ScalarExecutedAsync(command, eventData, result, cancellationToken);
    }

    public override void CommandFailed(
        DbCommand command,
        CommandErrorEventData eventData)
    {
        LogCommand(command, eventData.Duration.TotalMilliseconds, isError: true, errorMessage: eventData.Exception.Message);
        base.CommandFailed(command, eventData);
    }

    public override Task CommandFailedAsync(
        DbCommand command,
        CommandErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        LogCommand(command, eventData.Duration.TotalMilliseconds, isError: true, errorMessage: eventData.Exception.Message);
        return base.CommandFailedAsync(command, eventData, cancellationToken);
    }

    private void LogCommand(DbCommand command, double durationMs, bool isError, string? errorMessage)
    {
        var parameters = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (DbParameter param in command.Parameters)
        {
            parameters[param.ParameterName] = param.Value == DBNull.Value ? null : param.Value;
        }

        logger.Record(new DbQueryRecord(
            command.CommandText,
            parameters,
            durationMs,
            isError,
            errorMessage,
            DateTimeOffset.UtcNow));
    }
}
