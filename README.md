# TestForge.Retry

A lightweight retry and polling library for synchronous and asynchronous operations.

TestForge.Retry repeatedly evaluates a condition until it succeeds, times out, or is cancelled. It includes configurable polling intervals, ignored exception types, custom timeout exceptions, cancellation support, and a strongly typed API.

## Installation

```shell
dotnet add package TestForge.Retry
```

```csharp
using TestForge.Retry;
```

## Features

- Poll synchronous boolean conditions.
- Execute synchronous and asynchronous operations until they produce a successful result.
- Configure timeout and polling interval.
- Ignore selected exception types during retries.
- Cancel asynchronous waits with `CancellationToken`.
- Throw a custom exception type when the timeout expires.
- Use strongly typed `RetryPolicy<TResult>` operations.

## Usage

### Wait for an asynchronous result

```csharp
var pet = await RetryPolicy.Create()
    .WithTimeout(TimeSpan.FromSeconds(10))
    .WithIgnoredExceptionTypes(typeof(HttpRequestException))
    .ExecuteAsync(async () =>
        await client.GetPetAsync(petId));
```

### Wait for a synchronous condition

```csharp
bool ready = RetryPolicy.Create()
    .WithTimeout(TimeSpan.FromSeconds(5))
    .WithPollingInterval(TimeSpan.FromMilliseconds(200))
    .Success(() => SomeCheck());
```

### Use the strongly typed API

```csharp
var result = RetryPolicy.For<MyResult>()
    .WithTimeout(TimeSpan.FromSeconds(8))
    .WithPollingInterval(TimeSpan.FromMilliseconds(100))
    .Execute(() => client.GetResult());
```

### Use a success predicate with a typed result

```csharp
var result = RetryPolicy.For<int>()
    .WithTimeout(TimeSpan.FromSeconds(8))
    .WithPollingInterval(TimeSpan.FromMilliseconds(100))
    .Success(
        () => client.GetAttemptCount(),
        count => count >= 3);
```

### Use a custom timeout exception

```csharp
var result = RetryPolicy.Create()
    .WithTimeout(TimeSpan.FromSeconds(2))
    .ThrowOnTimeout<InvalidOperationException>()
    .Execute(() => GetOptionalResult());
```

### Cancel an asynchronous wait

```csharp
using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(3));

await RetryPolicy.Create()
    .WithPollingInterval(TimeSpan.FromMilliseconds(100))
    .ExecuteAsync(
        async () => await SomeAsyncOperation(),
        cancellation.Token);
```

## Timeout behavior

- Timeout and polling intervals are configured through the fluent API.
- Exception types listed with `WithIgnoredExceptionTypes` are ignored during retries; repeated types are de-duplicated.
- Exceptions not listed are propagated immediately.
- When a custom timeout exception is configured, the original `TimeoutException` is preserved as the inner exception when the selected exception type supports `(string, Exception)` construction.

## Contributing

Contributions are welcome. Before opening a pull request:

1. Make focused changes.
2. Add or update tests for behavior changes.
3. Run `dotnet test`.

## License

MIT. See [LICENSE](LICENSE).

## Repository

[https://github.com/taja01/TestForge.Retry](https://github.com/taja01/TestForge.Retry)
