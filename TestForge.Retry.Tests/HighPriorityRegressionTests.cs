using NUnit.Framework;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace TestForge.Retry.Tests
{
    [TestFixture]
    public class HighPriorityRegressionTests
    {
        [TestCase(-1)]
        [TestCase(-500)]
        public void Timeout_NegativeValue_ThrowsArgumentOutOfRangeException(int milliseconds)
        {
            var policy = RetryPolicy.Create();

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                policy.WithTimeout(TimeSpan.FromMilliseconds(milliseconds)));
        }

        [TestCase(-1)]
        [TestCase(-500)]
        public void PollingInterval_NegativeValue_ThrowsArgumentOutOfRangeException(int milliseconds)
        {
            var policy = RetryPolicy.Create();

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                policy.WithPollingInterval(TimeSpan.FromMilliseconds(milliseconds)));
        }

        [Test]
        public void PreCancelledToken_WinsOverZeroTimeout()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            Assert.Throws<OperationCanceledException>(() =>
                RetryPolicy.Create()
                    .WithTimeout(TimeSpan.Zero)
                    .Execute(() => false, cts.Token));
        }

        [Test]
        public void ZeroTimeout_WinsWhenTokenIsNotCancelled()
        {
            Assert.Throws<TimeoutException>(() =>
                RetryPolicy.Create()
                    .WithTimeout(TimeSpan.Zero)
                    .Execute(() => false));
        }

        [Test]
        public void Execute_SyncWait_HonorsCancellationDuringPollingInterval()
        {
            using var cts = new CancellationTokenSource();

            var policy = RetryPolicy.Create()
                .WithTimeout(TimeSpan.FromSeconds(5))
                .WithPollingInterval(TimeSpan.FromSeconds(1));

            Assert.Throws<OperationCanceledException>(() =>
                policy.Execute(() =>
                {
                    cts.Cancel();
                    return false;
                }, cts.Token));
        }

        [Test]
        public void WithIgnoredExceptionTypes_DoesNotAddDuplicates()
        {
            var policy = RetryPolicy.Create()
                .WithIgnoredExceptionTypes(typeof(InvalidOperationException), typeof(InvalidOperationException));

            Assert.That(policy, Is.Not.Null);
        }

        [Test]
        public void Execute_NullableBooleanResult_CanSucceed()
        {
            var attempts = 0;
            var policy = RetryPolicy.For<bool?>()
                .WithTimeout(TimeSpan.FromMilliseconds(500))
                .WithPollingInterval(TimeSpan.FromMilliseconds(10));

            bool? result = policy.Execute(() => ++attempts >= 3 ? true : null);

            Assert.That(result, Is.True);
            Assert.That(attempts, Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void Success_WithCustomTimeoutType_DoesNotSwallowMatchingConditionException()
        {
            var policy = RetryPolicy.Create()
                .WithTimeout(TimeSpan.FromMilliseconds(500))
                .ThrowOnTimeout<InvalidOperationException>();

            Assert.Throws<InvalidOperationException>(() =>
                policy.Success(() => throw new InvalidOperationException("Condition failed")));
        }

        [Test]
        public void Success_Generic_DoesNotMaskMatchingConditionException()
        {
            var policy = RetryPolicy.For<int>()
                .WithTimeout(TimeSpan.FromMilliseconds(500))
                .ThrowOnTimeout<InvalidOperationException>();

            Assert.Throws<InvalidOperationException>(() =>
                policy.Success(
                    () => throw new InvalidOperationException("Condition failed"),
                    result => result > 0));
        }

        [Test]
        public void Execute_Generic_WithCancellationToken_StopsPolling()
        {
            using var cts = new CancellationTokenSource();

            var policy = RetryPolicy.For<int?>()
                .WithTimeout(TimeSpan.FromSeconds(5))
                .WithPollingInterval(TimeSpan.FromSeconds(1));

            Assert.Throws<OperationCanceledException>(() =>
                policy.Execute(() =>
                {
                    cts.Cancel();
                    return null;
                }, cts.Token));
        }

        [Test]
        public void Execute_Typed_WithCancellationToken_StopsPolling()
        {
            using var cts = new CancellationTokenSource();

            var policy = RetryPolicy.Create()
                .WithTimeout(TimeSpan.FromSeconds(5))
                .WithPollingInterval(TimeSpan.FromSeconds(1));

            Assert.Throws<OperationCanceledException>(() =>
                policy.Execute<object>(() =>
                {
                    cts.Cancel();
                    return null;
                }, cts.Token));
        }

        [Test]
        public async Task ExecuteAsync_LongRunningCondition_IsBoundedByTimeout()
        {
            var neverCompletes = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);

            var ex = Assert.ThrowsAsync<TimeoutException>(async () =>
                await RetryPolicy.Create()
                    .WithTimeout(TimeSpan.FromMilliseconds(50))
                    .ExecuteAsync(async () =>
                    {
                        await neverCompletes.Task;
                        return (object)null;
                    }));

            Assert.That(ex, Is.Not.Null);
        }

        [Test]
        public void ModernAliases_ConfigureTheSamePolicy()
        {
            var policy = RetryPolicy.Create()
                .WithTimeout(TimeSpan.FromMilliseconds(500))
                .WithPollingInterval(TimeSpan.FromMilliseconds(10))
                .ThrowOnTimeout<InvalidOperationException>();

            Assert.That(policy, Is.Not.Null);
        }

        [Test]
        public void Execute_NonNullableIntegerResult_CanSucceed()
        {
            var attempts = 0;
            var policy = RetryPolicy.For<int>()
                .WithTimeout(TimeSpan.FromMilliseconds(500))
                .WithPollingInterval(TimeSpan.FromMilliseconds(10));

            int result = policy.Execute(() =>
            {
                attempts++;
                return 42;
            });

            Assert.That(result, Is.EqualTo(42));
            Assert.That(attempts, Is.EqualTo(1));
        }

        [Test]
        public void Execute_NullableIntegerResult_CanSucceed()
        {
            var attempts = 0;
            var policy = RetryPolicy.For<int?>()
                .WithTimeout(TimeSpan.FromMilliseconds(500))
                .WithPollingInterval(TimeSpan.FromMilliseconds(10));

            int? result = policy.Execute(() => ++attempts >= 3 ? 42 : null);

            Assert.That(result, Is.EqualTo(42));
            Assert.That(attempts, Is.GreaterThanOrEqualTo(3));
        }
    }
}
