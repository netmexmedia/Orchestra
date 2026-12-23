using Orchestra.Component.DependencyInjection;
using Orchestra.Component.Scheduler;
using TaskScheduler = Orchestra.Component.Scheduler.TaskScheduler;

namespace Orchestra.Bundle.FrameworkBundle.DependencyInjection;

public class RegisterScheduledTasksPass : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        if (!builder.Has(typeof(TaskScheduler)))
            return;

        var scheduler = builder.Get<TaskScheduler>();

        foreach (var (definition, tag) in builder.FindTaggedServiceIds("scheduler.periodic_task"))
        {
            var seconds = tag.Attributes.TryGetValue("interval", out var s) && s is int sec ? sec : 60;
            var desc = tag.Attributes.TryGetValue("description", out var d) && d is string str ? str : string.Empty;
            var msgType = definition.ImplementationType;

            scheduler.AddTask(new RecurringTask(
                name: msgType.Name,
                interval: TimeSpan.FromSeconds(seconds),
                messageFactory: () => Activator.CreateInstance(msgType)!,
                description: desc));
        }
    }
}