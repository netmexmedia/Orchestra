using Microsoft.Extensions.Hosting;
using Orchestra.Component.Messenger;
using Orchestra.Component.Scheduler;
using TaskScheduler = Orchestra.Component.Scheduler.TaskScheduler;

namespace Orchestra.Bridge.Kestrel;

public class MessengerBackgroundWorker(MessageBus bus, TaskScheduler? scheduler = null) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumerTask = ConsumeMessagesAsync(stoppingToken);
        var schedulerTask = RunSchedulerLoopAsync(stoppingToken);

        await Task.WhenAll(consumerTask, schedulerTask);
    }

    private async Task ConsumeMessagesAsync(CancellationToken stoppingToken)
    {
        try
        {
            await bus.ConsumeAsync(cancellationToken: stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task RunSchedulerLoopAsync(CancellationToken stoppingToken)
    {
        if (scheduler is null) return;

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await scheduler.RunDueTasksAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}