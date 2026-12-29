namespace Orchestra.Contracts.Clock;

public interface IClockAware
{
    IClock Clock { get; set; }
}