using System;
using System.Threading;
using System.Threading.Tasks;

namespace TestForge.Retry
{
    /// <summary>
    /// Fluent helper that wraps a <see cref="DefaultWait{T}"/> to provide retry/wait policies
    /// for synchronous and asynchronous operations.
    /// </summary>
    public partial class RetryPolicy
    {
        private readonly DefaultWait<bool> wait;
        private static readonly Type DefaultException = typeof(TimeoutException);
        private Type exceptionType = DefaultException;

        /// <summary>
        /// Create a typed retry policy for <typeparamref name="TResult"/>.
        /// </summary>
        public static RetryPolicy<TResult> For<TResult>() => new();

        /// <summary>
        /// Initializes a new instance of <see cref="RetryPolicy"/> with a default timeout.
        /// </summary>
        public RetryPolicy()
        {
            this.wait = new DefaultWait<bool>(true) { Timeout = TimeSpan.FromSeconds(5) };
        }


        /// <summary>
        /// Creates a new retry policy.
        /// </summary>
        public static RetryPolicy Create() => new();

        /// <summary>
        /// Configures the timeout for this policy.
        /// </summary>
        /// <param name="timeout">Maximum duration of the retry operation.</param>
        /// <returns>The same policy instance for chaining.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="timeout"/> is negative.</exception>
        public RetryPolicy WithTimeout(TimeSpan timeout)
        {
            if (timeout < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(timeout), "Timeout must be non-negative.");
            }

            this.wait.Timeout = timeout;
            return this;
        }

        /// <summary>
        /// Configures the interval between condition evaluations.
        /// </summary>
        /// <param name="pollingInterval">Time to wait between retries.</param>
        /// <returns>The same policy instance for chaining.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="pollingInterval"/> is negative.</exception>
        public RetryPolicy WithPollingInterval(TimeSpan pollingInterval)
        {
            if (pollingInterval < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(pollingInterval), "Polling interval must be non-negative.");
            }

            this.wait.PollingInterval = pollingInterval;
            return this;
        }

        /// <summary>
        /// Configures the exception type thrown when the timeout expires.
        /// </summary>
        /// <typeparam name="T">Exception type derived from <see cref="Exception"/>.</typeparam>
        /// <returns>The same policy instance for chaining.</returns>
        public RetryPolicy ThrowOnTimeout<T>() where T : Exception
        {
            this.exceptionType = typeof(T);
            return this;
        }

        /// <summary>
        /// Configures exception types that should be ignored while retrying.
        /// </summary>
        /// <param name="exceptionTypes">Exception types that allow retrying to continue.</param>
        /// <returns>The same policy instance for chaining.</returns>
        public RetryPolicy WithIgnoredExceptionTypes(params Type[] exceptionTypes)
        {
            this.wait.IgnoreExceptionTypes(exceptionTypes);
            return this;
        }

        /// <summary>
        /// Sets a message appended to timeout exception messages.
        /// </summary>
        /// <param name="message">Message appended to timeout exception messages.</param>
        /// <returns>The same <see cref="RetryPolicy"/> instance for chaining.</returns>
        public RetryPolicy Message(string message)
        {
            this.wait.Message = message;
            return this;
        }

        /// <summary>
        /// Evaluate the boolean <paramref name="condition"/> until it returns true or the timeout elapses.
        /// </summary>
        /// <param name="condition">Condition to evaluate repeatedly.</param>
        /// <returns>True if the condition became true; false if timeout occurred.</returns>
        public bool Success(Func<bool> condition)
        {
            try
            {
                this.Execute(condition);
                return true;
            }
            catch (Exception ex)
            {
                if (this.wait.TimedOut && ExceptionHelpers.IsTimeoutOrConfiguredTimeoutException(ex, this.exceptionType))
                {
                    return false;
                }

                throw;
            }
        }

        /// <summary>
        /// Evaluate the boolean <paramref name="condition"/> until it returns true or the timeout elapses,
        /// supporting cancellation via <paramref name="token"/>.
        /// </summary>
        /// <param name="condition">Condition to evaluate repeatedly.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True if the condition became true; false if timeout occurred.</returns>
        public bool Success(Func<bool> condition, CancellationToken token)
        {
            try
            {
                this.Execute(condition, token);
                return true;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                if (this.wait.TimedOut && ExceptionHelpers.IsTimeoutOrConfiguredTimeoutException(ex, this.exceptionType))
                {
                    return false;
                }

                throw;
            }
        }

        /// <summary>
        /// Execute the boolean <paramref name="condition"/> until it returns true or timeout.
        /// If a custom exception type was configured via <see cref="ThrowOnTimeout{T}"/>, it will be thrown on timeout.
        /// </summary>
        /// <param name="condition">Condition delegate.</param>
        public void Execute(Func<bool> condition)
        {
            bool Func(bool b) => condition();
            try
            {
                _ = this.wait.Execute(Func);
            }
            catch (TimeoutException e)
            {
                ExceptionHelpers.ThrowConfiguredOrDefault(this.exceptionType, e);
            }
        }

        /// <summary>
        /// Execute the boolean <paramref name="condition"/> until it returns true or timeout, observing <paramref name="token"/>.
        /// </summary>
        /// <param name="condition">Condition delegate.</param>
        /// <param name="token">Cancellation token to cancel wait.</param>
        public void Execute(Func<bool> condition, CancellationToken token)
        {
            bool Func(bool b) => condition();
            try
            {
                _ = this.wait.Execute(Func, token);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (TimeoutException e)
            {
                ExceptionHelpers.ThrowConfiguredOrDefault(this.exceptionType, e);
            }
        }

        /// <summary>
        /// Execute a typed function repeatedly until the <paramref name="success"/> predicate returns true
        /// or timeout occurs. When a timeout occurs the configured exception message will include the last result via <paramref name="message"/>.
        /// </summary>
        /// <typeparam name="T">Type returned by <paramref name="func"/>.</typeparam>
        /// <param name="func">Function to execute on each iteration.</param>
        /// <param name="success">Predicate that determines whether the result is considered successful.</param>
        /// <param name="message">Function to obtain a diagnostic message from the last result.</param>
        public void Execute<T>(Func<T> func, Func<T, bool> success, Func<T, string> message)
        {
            Execute(func, success, message, CancellationToken.None);
        }

        /// <summary>
        /// Execute a typed function with cancellation support.
        /// </summary>
        public void Execute<T>(Func<T> func, Func<T, bool> success, Func<T, string> message, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(func);
            ArgumentNullException.ThrowIfNull(success);
            ArgumentNullException.ThrowIfNull(message);

            T t = default!;
            try
            {
                _ = this.wait.Execute(_ =>
                {
                    t = func();
                    return success(t);
                }, token);
            }
            catch (TimeoutException e)
            {
                ExceptionHelpers.ThrowConfiguredOrDefault(this.exceptionType, e, $"{e.Message} | {message(t)}");
            }
        }

        /// <summary>
        /// Execute a synchronous condition that returns a result object. The call will retry until a non-null
        /// result is returned or the timeout elapses.
        /// </summary>
        /// <typeparam name="TResult">Result type.</typeparam>
        /// <param name="condition">Condition delegate.</param>
        /// <returns>The successful result when condition returns non-null.</returns>
        public TResult Execute<TResult>(Func<TResult> condition)
        {
            return Execute(condition, CancellationToken.None);
        }

        /// <summary>
        /// Execute a typed synchronous condition with cancellation support.
        /// </summary>
        public TResult Execute<TResult>(Func<TResult> condition, CancellationToken token)
        {
            TResult Func(bool b) => condition();
            try
            {
                return this.wait.Execute(Func, token);
            }
            catch (TimeoutException e)
            {
                ExceptionHelpers.ThrowConfiguredOrDefault(this.exceptionType, e);
                throw; // kept for caller clarity; helper always throws
            }
        }

        /// <summary>
        /// Execute an asynchronous condition until it returns a non-null result or timeout elapses.
        /// </summary>
        /// <typeparam name="TResult">Result type.</typeparam>
        /// <param name="condition">Async condition delegate that returns a task.</param>
        /// <returns>A task that resolves to the successful result.</returns>
        public async Task<TResult> ExecuteAsync<TResult>(Func<Task<TResult>> condition)
        {
            try
            {
                return await wait.ExecuteAsync(condition);
            }
            catch (TimeoutException e)
            {
                ExceptionHelpers.ThrowConfiguredOrDefault(this.exceptionType, e);
                throw;
            }
        }

        /// <summary>
        /// Execute an asynchronous condition until it returns a non-null result or timeout elapses,
        /// supporting cancellation via <paramref name="token"/>.
        /// </summary>
        /// <typeparam name="TResult">Result type.</typeparam>
        /// <param name="condition">Async condition delegate that returns a task.</param>
        /// <param name="token">Cancellation token to cancel the wait.</param>
        /// <returns>A task that resolves to the successful result.</returns>
        public async Task<TResult> ExecuteAsync<TResult>(Func<Task<TResult>> condition, CancellationToken token)
        {
            try
            {
                return await wait.ExecuteAsync(condition, token).ConfigureAwait(false);
            }
            catch (TimeoutException e)
            {
                ExceptionHelpers.ThrowConfiguredOrDefault(this.exceptionType, e);
                throw;
            }
        }
    }
}