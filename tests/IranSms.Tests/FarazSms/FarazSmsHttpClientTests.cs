using System.Net;
using System.Text;
using FluentAssertions;
using IranSms.Providers.FarazSms;
using Xunit;

namespace IranSms.Tests.FarazSms
{
    /// <summary>
    /// End-to-end FarazSMS client tests against a mocked <see cref="HttpMessageHandler"/>.
    /// </summary>
    public class FarazSmsHttpClientTests
    {
        [Fact]
        public async Task SendAsync_Succeeds_AndSendsDocumentedHeadersAndBody()
        {
            var handler = new ScriptedHandler(HttpStatusCode.Created, FakeFarazSmsTransport.SuccessSend(407328));
            using var httpClient = new HttpClient(handler);
            using var client = new FarazSmsClient("test-api-key", httpClient);

            var result = await client.SendAsync("09120000000", "hello", "90008361", TestContext.Current.CancellationToken);

            result.MessageId.Should().Be("407328");
            handler.LastRequest!.Method.Should().Be(HttpMethod.Post);
            handler.LastRequest.RequestUri!.AbsoluteUri.Should().Be("https://api.iranpayamak.com/ws/v1/sms/simple");
            handler.LastRequest.Headers.GetValues("Api-Key").Should().ContainSingle("test-api-key");
            handler.LastRequest.Headers.Accept.Should().Contain(h => h.MediaType == "application/json");
            handler.LastRequest.Content!.Headers.ContentType!.MediaType.Should().Be("application/json");
            handler.LastBody.Should().Contain("\"text\":\"hello\"");
            handler.LastBody.Should().Contain("\"recipients\":[\"09120000000\"]");
            handler.LastBody.Should().Contain("\"line_number\":\"90008361\"");
            handler.LastBody.Should().Contain("\"number_format\":\"english\"");
        }

        [Fact]
        public async Task SendAsync_HttpError_ThrowsClassifiedException()
        {
            var handler = new ScriptedHandler(HttpStatusCode.Unauthorized, "{\"status\":\"error\",\"data\":null,\"message\":\"Unauthorized\"}");
            using var httpClient = new HttpClient(handler);
            using var client = new FarazSmsClient("bad-key", httpClient);

            Func<Task> act = async () => await client.SendAsync("09120000000", "hello", "90008361", TestContext.Current.CancellationToken);
            var ex = (await act.Should().ThrowAsync<IranSmsException>()).Which;

            ex.ProviderName.Should().Be("FarazSms");
            ex.ProviderStatusCode.Should().Be(401);
            ex.Kind.Should().Be(SmsErrorKind.Unauthorized);
            ex.Operation.Should().Be("ws/v1/sms/simple");
            ex.Message.Should().NotContain("Unauthorized");
        }

        [Fact]
        public async Task SendAsync_ProviderErrorEnvelope_Throws()
        {
            var handler = new ScriptedHandler(HttpStatusCode.OK, "{\"status\":\"error\",\"data\":null,\"message\":\"invalid line\"}");
            using var httpClient = new HttpClient(handler);
            using var client = new FarazSmsClient("test-api-key", httpClient);

            Func<Task> act = async () => await client.SendAsync("09120000000", "hello", "90008361", TestContext.Current.CancellationToken);
            var ex = (await act.Should().ThrowAsync<IranSmsException>()).Which;

            ex.Kind.Should().Be(SmsErrorKind.ProviderRejected);
            ex.RawResponseBody.Should().Contain("invalid line");
        }

        [Fact]
        public async Task SendOtpAsync_PostsPatternEndpoint()
        {
            var handler = new ScriptedHandler(HttpStatusCode.Created, FakeFarazSmsTransport.SuccessSend(88));
            using var httpClient = new HttpClient(handler);
            using var client = new FarazSmsClient("test-api-key", httpClient);

            var result = await client.SendOtpAsync(
                "09120000000",
                new OtpTemplateRequest("SJ3FgPrE0C") { SenderLine = "50002178584000" }
                    .SetParameter("var1", "1")
                    .SetParameter("var2", "2"),
                TestContext.Current.CancellationToken);

            result.MessageId.Should().Be("88");
            handler.LastRequest!.RequestUri!.AbsoluteUri.Should().Be("https://api.iranpayamak.com/ws/v1/sms/pattern");
            handler.LastBody.Should().Contain("\"code\":\"SJ3FgPrE0C\"");
            handler.LastBody.Should().Contain("\"recipient\":\"09120000000\"");
            handler.LastBody.Should().Contain("\"var1\":\"1\"");
            handler.LastBody.Should().Contain("\"var2\":\"2\"");
            handler.LastBody.Should().Contain("\"line_number\":\"50002178584000\"");
            handler.LastBody.Should().Contain("\"number_format\":\"english\"");
        }

        [Fact]
        public async Task SendOtpAsync_ErrorResponse_Throws()
        {
            var handler = new ScriptedHandler(HttpStatusCode.UnprocessableEntity, "{\"status\":\"error\",\"data\":null,\"message\":\"pattern missing\"}");
            using var httpClient = new HttpClient(handler);
            using var client = new FarazSmsClient("test-api-key", httpClient);

            Func<Task> act = async () => await client.SendOtpAsync(
                "09120000000",
                new OtpTemplateRequest("MISSING") { SenderLine = "90008361" }.SetParameter("var1", "1"),
                TestContext.Current.CancellationToken);
            var ex = (await act.Should().ThrowAsync<IranSmsException>()).Which;

            ex.ProviderStatusCode.Should().Be(422);
            ex.Kind.Should().Be(SmsErrorKind.ProviderRejected);
            ex.Operation.Should().Be("ws/v1/sms/pattern");
        }

        [Fact]
        public async Task GetBalanceAsync_Succeeds()
        {
            var handler = new ScriptedHandler(
                HttpStatusCode.OK,
                "{\"status\":\"success\",\"message\":null,\"data\":{\"balanceAmount\":5000,\"balanceCount\":25,\"details\":[]}}");
            using var httpClient = new HttpClient(handler);
            using var client = new FarazSmsClient("test-api-key", httpClient);

            var result = await client.GetBalanceAsync(TestContext.Current.CancellationToken);

            result.Credit.Should().Be(5000m);
            handler.LastRequest!.Method.Should().Be(HttpMethod.Get);
            handler.LastRequest.RequestUri!.AbsoluteUri.Should().Be("https://api.iranpayamak.com/ws/v1/account/balance");
            handler.LastRequest.Headers.GetValues("Api-Key").Should().ContainSingle("test-api-key");
        }

        private sealed class ScriptedHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode _statusCode;
            private readonly string _body;

            public ScriptedHandler(HttpStatusCode statusCode, string body)
            {
                _statusCode = statusCode;
                _body = body;
            }

            public HttpRequestMessage? LastRequest { get; private set; }

            public string? LastBody { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                LastRequest = request;
                if (request.Content != null)
                    LastBody = await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                return new HttpResponseMessage(_statusCode)
                {
                    Content = new StringContent(_body, Encoding.UTF8, "application/json"),
                };
            }
        }
    }
}
