using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.Scheduler;
using Orchestra.Component.Scheduler.Exception;
using TaskScheduler = Orchestra.Component.Scheduler.TaskScheduler;

namespace Orchestra.Bundle.MessengerBundle.DependencyInjection.Compiler;

public sealed class RegisterScheduledTasksPass : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        if (!builder.Has(typeof(TaskScheduler)))
            return;

        var scheduler = builder.Get<TaskScheduler>();

        foreach (var (definition, tag) in builder.FindTaggedServiceIds(MessengerTags.PeriodicTask))
        {
            var msgType = definition.ImplementationType;
            if (msgType.IsAbstract || msgType.GetConstructor(Type.EmptyTypes) is null)
            {
                throw InvalidScheduledTaskException.CannotInstantiate(msgType);
            }

            var seconds = tag.GetAttribute(MessengerTags.TaskAttributes.Interval, MessengerTags.TaskAttributes.DefaultIntervalSeconds);
            var desc = tag.GetAttribute(MessengerTags.TaskAttributes.Description, string.Empty);

            scheduler.AddTask(new RecurringTask(
                name: msgType.Name,
                interval: TimeSpan.FromSeconds(seconds),
                messageFactory: () => Activator.CreateInstance(msgType)!,
                description: desc));
        }
    }
}