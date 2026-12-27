# Orchestra.Component.Clock

Provides `IClock` implementations (`SystemClock` and `MockClock`) for timezone-aware production timekeeping and deterministic time travel in unit tests.

## Dependencies
- `Orchestra.Contracts.Clock`

## Basic Usage

```csharp
// Production clock (UTC or named timezone)
IClock clock = new SystemClock("Europe/Amsterdam");
var now = clock.Now;

// Test clock with instant time advancement
var mock = new MockClock(DateTimeOffset.Parse("2026-12-27T00:00:00Z"));
mock.Advance(TimeSpan.FromMinutes(30));
await mock.SleepAsync(TimeSpan.FromHours(1));
```

## Key Features & Extension Points
* `SystemClock`: Wraps `DateTimeOffset.UtcNow` with optional `TimeZoneInfo` or IANA/Windows timezone ID conversion.
* `MockClock`: Mutable test clock supporting `Advance(...)`, `SetTime(...)`, and non-blocking `SleepAsync(...)`.

## Exceptions (`IClockException`)

| Exception                  | When Thrown                                                                               |
|----------------------------|-------------------------------------------------------------------------------------------|
| `InvalidTimeZoneException` | `SystemClock(string timeZoneId)` is constructed with an unrecognized timezone identifier. |
