using NUnit.Framework;
using System;
using System.Threading.Tasks;

namespace TestForge.Retry.Tests
{
    [TestFixture]
    public class RetryPolicyBehaviorTests
    {
        public class TestTimeoutException : Exception
        {
            public TestTimeoutException() { }
            public TestTimeoutException(string message) : base(message) { }
            public TestTimeoutException(string message, Exception inner) : base(message, inner) { }
        }

        [Test]
        public void Success_WithCustomThrow_ReturnsFalse()
        {
            var result = RetryPolicy.Create()
                .WithTimeout(TimeSpan.FromSeconds(1))
                .ThrowOnTimeout<TestTimeoutException>()
                .Success(() => false);

            Assert.That(result, Is.False);
        }

        [Test]
        public void Execute_CustomException_PreservesInnerException()
        {
            try
            {
                RetryPolicy.Create()
                    .WithTimeout(TimeSpan.FromSeconds(1))
                    .ThrowOnTimeout<TestTimeoutException>()
                    .Execute<object>(() => null);

                Assert.Fail("Expected TestTimeoutException was not thrown.");
            }
            catch (TestTimeoutException ex)
            {
                Assert.That(ex.InnerException, Is.Not.Null, "Fixed behavior: inner exception should be preserved.");
                Assert.That(ex.InnerException, Is.TypeOf<TimeoutException>());
            }
        }

        [Test]
        public async Task ExecuteAsync_CustomException_PreservesInnerException()
        {
            try
            {
                await RetryPolicy.Create()
                    .WithTimeout(TimeSpan.FromSeconds(1))
                    .ThrowOnTimeout<TestTimeoutException>()
                    .ExecuteAsync<object>(async () =>
                    {
                        var neverCompletes = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
                        await neverCompletes.Task;
                        return null;
                    });

                Assert.Fail("Expected TestTimeoutException was not thrown.");
            }
            catch (TestTimeoutException ex)
            {
                Assert.That(ex.InnerException, Is.Not.Null, "Fixed behavior (async): inner exception should be preserved.");
                Assert.That(ex.InnerException, Is.TypeOf<TimeoutException>());
            }
        }
    }
}
