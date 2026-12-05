using System;
using System.Threading;
using System.Threading.Tasks;

namespace TestForge.Retry
{
    /// <summary>
    /// Typed fluent retry/wait helper for operations that return <typeparamref name="TResult"/>.
    /// Mirrors the non-generic <see cref="RetryPolicy"/> API but returns a typed result.
    /// </summary>
    public class RetryPolicy<TResult>
    {
        private readonly DefaultWait<bool> wait;
        private static readonly Type DefaultException = typeof(TimeoutException);
        private Type exceptionType = DefaultException;

        /// <summary>
        /// Initializes a new instance of <see cref="RetryPolicy{TResult}"/> with a default timeout.
        /// </summary>
        public RetryPolicy()
        {
            this.wait = new DefaultWait<bool>(true) { Timeout = TimeSpan.FromSeconds(5) };
        }

        /// <summary>
        /// Configures exception types that should be ignored while retrying.
        /// </summary>
        public RetryPolicy<TResult> WithIgnoredExceptionTypes(params Type[] exceptionTypes)
        {
            this.wait.IgnoreExceptionTypes(exceptionTypes);
            return this;
        }

        /// <summary>
        /// Configures the timeout for this policy.
        /// </summary>
        /// <param name="timeout">Maximum duration of the retry operation.</param>
        /// <returns>The same policy instance for chaining.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="timeout"/> is negative.</exception>
        public RetryPolicy<TResult> WithTimeout(TimeSpan timeout)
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
        public RetryPolicy<TResult> WithPollingInterval(TimeSpan pollingInterval)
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
        /// <typeparam name="TException">Exception type derived from <see cref="Exception"/>.</typeparam>
        /// <returns>The same policy instance for chaining.</returns>
        public RetryPolicy<TResult> ThrowOnTimeout<TException>() where TException : Exception
        {
            this.exceptionType = typeof(TException);
            return this;
        }

        /// <summary>
        /// Sets a message appended to timeout exception messages.
        /// </summary>
        /// <param name="message">Message appended to timeout exception messages.</param>
        /// <returns>The same policy instance for chaining.</returns>
        public RetryPolicy<TResult> Message(string message)
        {
            this.wait.Message = message;
            return this;
        }

        /// <summary>
        /// Execute a synchronous condition that returns <typeparamref name="TResult"/>.
        /// Retries until a non-null result is returned or timeout elapses.
        /// </summary>
        public TResult Execute(Func<TResult> condition)
        {
            return Execute(condition, CancellationToken.None);
        }

        /// <summary>
        /// Execute a synchronous condition with cancellation support.
        /// </summary>
        public TResult Execute(Func<TResult> condition, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(condition);

            TResult Func(bool _) => condition();

            try
            {
                return this.wait.Execute(Func, token);
            }
            catch (TimeoutException e)
            {
                ExceptionHelpers.ThrowConfiguredOrDefault(this.exceptionType, e);
                throw;
            }
        }

        /// <summary>
        /// Execute an asynchronous condition that returns <typeparamref name="TResult"/>.
        /// Retries until a non-null result is returned or timeout elapses.
        /// </summary>
        public async Task<TResult> ExecuteAsync(Func<Task<TResult>> condition)
        {
            ArgumentNullException.ThrowIfNull(condition);

            try
            {
                return await this.wait.ExecuteAsync(condition).ConfigureAwait(false);
            }
            catch (TimeoutException e)
            {
                ExceptionHelpers.ThrowConfiguredOrDefault(this.exceptionType, e);
                throw;
            }
        }

        /// <summary>
        /// Execute an asynchronous condition that returns <typeparamref name="TResult"/>, observing cancellation.
        /// </summary>
        public async Task<TResult> ExecuteAsync(Func<Task<TResult>> condition, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(condition);

            try
            {
                return await this.wait.ExecuteAsync(condition, token).ConfigureAwait(false);
            }
            catch (TimeoutException e)
            {
                ExceptionHelpers.ThrowConfiguredOrDefault(this.exceptionType, e);
                throw;
            }
        }

        /// <summary>
        /// Evaluate <paramref name="condition"/> repeatedly and apply <paramref name="success"/> to the result until success returns true
        /// or timeout elapses.
        /// </summary>
        public bool Success(Func<TResult> condition, Func<TResult, bool> success)
        {
            return Success(condition, success, CancellationToken.None);
        }

        /// <summary>
        /// Evaluate a generic condition with cancellation support.
        /// </summary>
        public bool Success(Func<TResult> condition, Func<TResult, bool> success, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(condition);
            ArgumentNullException.ThrowIfNull(success);

            try
            {
                _ = this.wait.Execute(_ =>
                {
                    var result = condition();
                    return success(result);
                }, token);

                return true;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (TimeoutException)
            {
                if (this.wait.TimedOut)
                {
                    return false;
                }

                throw;
            }
        }
    }
}