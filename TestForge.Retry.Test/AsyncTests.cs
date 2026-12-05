using NUnit.Framework;
using RestSharp;
using System;

namespace TestForge.Retry.Tests
{
    [TestFixture]
    public class AsyncTests
    {
        private RestClient client;

        [SetUp]
        public void Setup()
        {
            client = new RestClient("https://petstore.swagger.io/v2");
        }

        [Test]
        public void TimeoutTest()
        {
            var request = new RestRequest("pet/0", Method.Get);

            Assert.ThrowsAsync<TimeoutException>(async () => await RetryPolicy.Initialize().ExecuteAsync(async () =>
            {
                var response = await client.ExecuteAsync(request);

                if (response.StatusCode != System.Net.HttpStatusCode.NotFound)
                {
                    return response;
                }
                else return null;
            }));
        }
    }
}
