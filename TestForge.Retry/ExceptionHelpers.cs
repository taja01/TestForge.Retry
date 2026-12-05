using System;
using System.Reflection;

namespace TestForge.Retry
{
    /// <summary>
    /// Internal helpers for creating and detecting timeout-related exceptions
    /// used by RetryPolicy implementations.
    /// </summary>
    internal static class ExceptionHelpers
    {
        private static readonly Type DefaultException = typeof(TimeoutException);

        /// <summary>
        /// Returns true when <paramref name="ex"/> is a <see cref="TimeoutException"/>
        /// or is assignable to the configured exception type.
        /// </summary>
        internal static bool IsTimeoutOrConfiguredTimeoutException(Exception ex, Type configuredExceptionType)
        {
            if (ex is TimeoutException) return true;
            if (configuredExceptionType != DefaultException)
            {
                return configuredExceptionType.IsAssignableFrom(ex.GetType());
            }
            return false;
        }

        /// <summary>
        /// Throws the configured exception type (preserving inner exception when possible)
        /// or rethrows a <see cref="TimeoutException"/> when the default is configured.
        /// </summary>
        internal static void ThrowConfiguredOrDefault(Type configuredExceptionType, TimeoutException timeoutEx, string? overrideMessage = null)
        {
            var message = overrideMessage ?? timeoutEx.Message;

            if (configuredExceptionType != DefaultException)
            {
                Exception created;

                var constructor = configuredExceptionType.GetConstructor(
                    BindingFlags.Instance | BindingFlags.Public,
                    binder: null,
                    [typeof(string), typeof(Exception)],
                    modifiers: null);

                if (constructor != null)
                {
                    try
                    {
                        created = (Exception)constructor.Invoke([message, timeoutEx]);
                        throw created;
                    }
                    catch (TargetInvocationException exception)
                    {
                        throw new InvalidOperationException(
                            $"Failed to create exception of type {configuredExceptionType.FullName}",
                            exception.InnerException ?? exception);
                    }
                }

                constructor = configuredExceptionType.GetConstructor(
                    BindingFlags.Instance | BindingFlags.Public,
                    binder: null,
                    [typeof(string)],
                    modifiers: null);

                if (constructor != null)
                {
                    try
                    {
                        created = (Exception)constructor.Invoke([message]);
                        throw created;
                    }
                    catch (TargetInvocationException exception)
                    {
                        throw new InvalidOperationException(
                            $"Failed to create exception of type {configuredExceptionType.FullName}",
                            exception.InnerException ?? exception);
                    }
                }

                constructor = configuredExceptionType.GetConstructor(
                    BindingFlags.Instance | BindingFlags.Public,
                    binder: null,
                    Type.EmptyTypes,
                    modifiers: null);

                if (constructor != null)
                {
                    try
                    {
                        created = (Exception)constructor.Invoke([]);
                        throw created;
                    }
                    catch (TargetInvocationException exception)
                    {
                        throw new InvalidOperationException(
                            $"Failed to create exception of type {configuredExceptionType.FullName}",
                            exception.InnerException ?? exception);
                    }
                }

                throw new InvalidOperationException($"Failed to create exception of type {configuredExceptionType.FullName}", timeoutEx);
            }
            else
            {
                throw new TimeoutException(message, timeoutEx);
            }
        }
    }
}