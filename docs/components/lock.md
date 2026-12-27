# Orchestra.Component.Lock

Provides mutual-exclusion resource locks (`InMemoryLockFactory`) with TTL expiration and owner-token safety.

## Dependencies
- `Orchestra.Contracts.Lock`

## Basic Usage

```csharp
var lockFactory = new InMemoryLockFactory();
await using var resourceLock = lockFactory.CreateLock("order:checkout:100", TimeSpan.FromSeconds(15));

if (await resourceLock.AcquireAsync())
{
    // Critical section protected from concurrent workers
}
```

## Key Features & Extension Points
* Owner-Token Isolation: Each acquired lock tracks a unique owner token so late releases of expired locks cannot accidentally release another worker's active lock.
* `TimeProvider` Support: Accepts a custom `TimeProvider` for deterministic TTL testing.
* Custom Lock Stores: Implement `ILockFactory` and `ILock` from `Orchestra.Contracts.Lock`.

## Exceptions (`ILockException`)

| Exception                 | When Thrown                                                                    |
|---------------------------|--------------------------------------------------------------------------------|
| `LockConflictedException` | A resource lock cannot be acquired because another owner holds an active lock. |
| `LockExpiredException`    | A lock's TTL elapsed before its critical section completed.                    |
