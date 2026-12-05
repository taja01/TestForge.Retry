using NUnit.Framework;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace TestForge.Retry.Tests
{
    [TestFixture]
    public class RetryPolicyCancellationTests
    {
        [Test]
        public void ExecuteAsync_ImmediateCancellation_ThrowsOperationCanceledException()
        {
            var cts = new CancellationTokenSource();
            cts.Cancel(); // cancel before starting

            var policy = RetryPolicy.Create()
                .WithTimeout(TimeSpan.FromSeconds(5))
                .WithPollingInterval(TimeSpan.FromMilliseconds(100));

            // Condition returns quickly (null) so DefaultWait will check the token between iterations.
            Assert.ThrowsAsync<OperationCanceledException>(async () =>
            {
                await policy.ExecuteAsync<object>(async () =>
                {
                    await Task.Yield();
                    return null;
                }, cts.Token);
            });
        }

        [Test]
        public async Task ExecuteAsync_DelayedCancellation_ThrowsOperationCanceledException()
        {
            using var cts = new CancellationTokenSource();

            var policy = RetryPolicy.Create()
                .WithTimeout(TimeSpan.FromSeconds(10))
                .WithPollingInterval(TimeSpan.FromMilliseconds(100));

            try
            {
                await policy.ExecuteAsync<object>(async () =>
                {
                    await Task.Yield();
                    cts.Cancel();
                    return null;
                }, cts.Token);

                Assert.Fail("Expected OperationCanceledException was not thrown.");
            }
            catch (OperationCanceledException)
            {
                Assert.Pass();
            }
        }
    }
}