namespace Orchestra.Contracts.Scheduler;

public interface IScheduleProvider
{
    ISchedule GetSchedule();
}