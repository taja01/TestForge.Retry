using NUnit.Framework;
using System;
using System.Threading.Tasks;

namespace TestForge.Retry.Tests
{
    [TestFixture]
    public class AsyncTests
    {
        [Test]
        public void TimeoutTest()
        {
            Assert.ThrowsAsync<TimeoutException>(async () =>
                await RetryPolicy.Create()
                    .WithTimeout(TimeSpan.FromMilliseconds(50))
                    .WithPollingInterval(TimeSpan.FromMilliseconds(10))
                    .ExecuteAsync<object>(async () =>
                    {
                        await Task.Yield();
                        return null;
                    }));
        }
    }
}
