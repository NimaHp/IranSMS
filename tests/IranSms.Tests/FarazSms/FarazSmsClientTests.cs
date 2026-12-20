using FluentAssertions;
using IranSms.Providers.FarazSms;
using Xunit;

namespace IranSms.Tests.FarazSms
{
    public class FarazSmsClientTests
    {
        private const string ApiKey = "test-api-key";
        private static readonly string[] TwoRecipients = { "09120000000", "09120000001" };
        private static readonly string[] EmptyRecipients = Array.Empty<string>();

        private static FarazSmsClient CreateClient(FakeFarazSmsTransport transport)
            => new FarazSmsClient(transport, ApiKey);

        [Fact]
        public void Constructor_Throws_WhenApiKeyNull()
        {
            FarazSmsClient? client = null;
            Action act = () => client = new FarazSmsClient(null!);
            act.Should().Throw<ArgumentNullException>();
            client.Should().BeNull();
        }

        [Fact]
        public void Constructor_Throws_WhenApiKeyEmpty()
        {
            FarazSmsClient? client = null;
            Action act = () => client = new FarazSmsClient("");
            act.Should().Throw<ArgumentException>();
            client.Should().BeNull();
        }

        [Fact]
        public async Task SendAsync_PostsSimplePayload()
        {
            var transport = new FakeFarazSmsTransport { ResponseBody = FakeFarazSmsTransport.SuccessSend(987) };
            var client = CreateClient(transport);

            var result = await client.SendAsync("09120000000", "hello", "90008361", TestContext.Current.CancellationToken);

            result.MessageId.Should().Be("987");
            transport.LastPath.Should().Be("ws/v1/sms/simple");
            transport.LastJson!.Should().Contain("\"text\":\"hello\"");
            transport.LastJson.Should().Contain("\"recipients\":[\"09120000000\"]");
            transport.LastJson.Should().Contain("\"line_number\":\"90008361\"");
            transport.LastJson.Should().Contain("\"number_format\":\"english\"");
        }

        [Fact]
        public async Task SendAsync_Throws_WhenSenderLineNull()
        {
            var client = CreateClient(new FakeFarazSmsTransport());
            Func<Task> act = async () => await client.SendAsync("09120000000", "hi", null, TestContext.Current.CancellationToken);
            await act.Should().ThrowAsync<ArgumentException>();
        }

        [Fact]
        public async Task SendBulkAsync_SendsRecipientsArray()
        {
            var transport = new FakeFarazSmsTransport { ResponseBody = FakeFarazSmsTransport.SuccessSend(86522023) };
            var client = CreateClient(transport);

            var result = await client.SendBulkAsync(TwoRecipients, "bulk", "90008361", TestContext.Current.CancellationToken);

            result.MessageId.Should().Be("86522023");
            transport.LastPath.Should().Be("ws/v1/sms/simple");
            transport.LastJson!.Should().Contain("\"recipients\":[\"09120000000\",\"09120000001\"]");
        }

        [Fact]
        public async Task SendBulkAsync_Throws_WhenEmpty()
        {
            var client = CreateClient(new FakeFarazSmsTransport());
            Func<Task> act = async () => await client.SendBulkAsync(EmptyRecipients, "x", "90008361", TestContext.Current.CancellationToken);
            await act.Should().ThrowAsync<ArgumentException>();
        }

        [Fact]
        public async Task SendBulkAsync_Throws_WhenRecipientsNull()
        {
            var client = CreateClient(new FakeFarazSmsTransport());
            Func<Task> act = async () => await client.SendBulkAsync(null!, "x", "90008361", TestContext.Current.CancellationToken);
            await act.Should().ThrowAsync<ArgumentNullException>();
        }

        [Fact]
        public async Task Otp_SendsPatternPayload()
        {
            var transport = new FakeFarazSmsTransport { ResponseBody = FakeFarazSmsTransport.SuccessSend(42) };
            var client = CreateClient(transport);

            var result = await client.SendOtpAsync(
                "09120000000",
                new OtpTemplateRequest("PATTERN_CODE") { SenderLine = "90008361" }
                    .SetParameter("var1", "12345")
                    .SetParameter("var2", "Ali"),
                TestContext.Current.CancellationToken);

            result.MessageId.Should().Be("42");
            transport.LastPath.Should().Be("ws/v1/sms/pattern");
            transport.LastJson!.Should().Contain("\"code\":\"PATTERN_CODE\"");
            transport.LastJson.Should().Contain("\"recipient\":\"09120000000\"");
            transport.LastJson.Should().Contain("\"var1\":\"12345\"");
            transport.LastJson.Should().Contain("\"var2\":\"Ali\"");
            transport.LastJson.Should().Contain("\"line_number\":\"90008361\"");
            transport.LastJson.Should().Contain("\"number_format\":\"english\"");
        }

        [Fact]
        public async Task Otp_RejectsCodeRequest()
        {
            var client = CreateClient(new FakeFarazSmsTransport());
            Func<Task> act = async () => await client.SendOtpAsync("09120000000", new OtpCodeRequest("123"), TestContext.Current.CancellationToken);
            await act.Should().ThrowAsync<ArgumentException>();
        }

        [Fact]
        public async Task Otp_Throws_WhenSenderLineMissing()
        {
            var client = CreateClient(new FakeFarazSmsTransport());
            Func<Task> act = async () => await client.SendOtpAsync(
                "09120000000",
                new OtpTemplateRequest("PATTERN_CODE").SetParameter("var1", "12345"),
                TestContext.Current.CancellationToken);
            await act.Should().ThrowAsync<ArgumentException>();
        }

        [Fact]
        public async Task Otp_Throws_WhenSendDateSet()
        {
            var client = CreateClient(new FakeFarazSmsTransport());
            Func<Task> act = async () => await client.SendOtpAsync(
                "09120000000",
                new OtpTemplateRequest("PATTERN_CODE") { SenderLine = "90008361", SendDate = DateTimeOffset.UtcNow },
                TestContext.Current.CancellationToken);
            await act.Should().ThrowAsync<NotSupportedException>();
        }

        [Fact]
        public async Task GetMessageStatusAsync_UsesItemStatus()
        {
            var transport = new FakeFarazSmsTransport
            {
                ItemsResponse = "{\"status\":\"success\",\"data\":{\"data\":[{\"status\":\"delivered\",\"recipient\":\"09120000000\",\"text\":\"hi\"}]}}",
            };
            var client = CreateClient(transport);

            var result = await client.GetMessageStatusAsync(
                new MessageIdentifier("99", MessageIdentifierType.ProviderMessageId),
                TestContext.Current.CancellationToken);

            result.State.Should().Be(MessageDeliveryState.Delivered);
            result.RawStatus.Should().Be("delivered");
            result.Recipient.Should().Be("09120000000");
            result.MessageText.Should().Be("hi");
            transport.LastPath.Should().Be("ws/v1/send_request/99/items");
        }

        [Fact]
        public async Task GetMessageStatusAsync_FallsBackToSendRequest()
        {
            var transport = new FakeFarazSmsTransport
            {
                ItemsResponse = "{\"status\":\"success\",\"data\":{\"data\":[]}}",
                DetailsResponse = "{\"status\":\"success\",\"data\":{\"id\":99,\"status\":\"in-queue\"}}",
            };
            var client = CreateClient(transport);

            var result = await client.GetMessageStatusAsync(
                new MessageIdentifier("99", MessageIdentifierType.ProviderMessageId),
                TestContext.Current.CancellationToken);

            result.State.Should().Be(MessageDeliveryState.Queued);
            result.RawStatus.Should().Be("in-queue");
            transport.LastPath.Should().Be("ws/v1/send_request/99");
        }

        [Fact]
        public async Task GetMessageStatusAsync_ClientReference_Throws()
        {
            var client = CreateClient(new FakeFarazSmsTransport());
            Func<Task> act = async () => await client.GetMessageStatusAsync(
                new MessageIdentifier("abc", MessageIdentifierType.ClientReferenceId),
                TestContext.Current.CancellationToken);
            await act.Should().ThrowAsync<ArgumentException>();
        }

        [Theory]
        [InlineData("in-queue", MessageDeliveryState.Queued)]
        [InlineData("sent", MessageDeliveryState.SentToOperator)]
        [InlineData("delivered", MessageDeliveryState.Delivered)]
        [InlineData("delivery-failure", MessageDeliveryState.Undelivered)]
        [InlineData("send-failure", MessageDeliveryState.Failed)]
        [InlineData("cancelled", MessageDeliveryState.Cancelled)]
        [InlineData("blacklist", MessageDeliveryState.Blocked)]
        [InlineData("delivery-undetermined", MessageDeliveryState.Unknown)]
        public async Task StatusMapping_VariousValues(string raw, MessageDeliveryState expected)
        {
            var transport = new FakeFarazSmsTransport
            {
                ItemsResponse = "{\"status\":\"success\",\"data\":[{\"status\":\"" + raw + "\"}]}",
            };
            var client = CreateClient(transport);

            var result = await client.GetMessageStatusAsync(
                new MessageIdentifier("1", MessageIdentifierType.ProviderMessageId),
                TestContext.Current.CancellationToken);

            result.State.Should().Be(expected);
        }

        [Fact]
        public async Task ApiError_Throws_WithoutLeakingBodyInMessage()
        {
            var transport = new FakeFarazSmsTransport
            {
                ResponseBody = "{\"status\":\"error\",\"data\":null,\"message\":\"secret-provider-response\"}",
            };
            var client = CreateClient(transport);

            Func<Task> act = async () => await client.SendAsync("09120000000", "hi", "90008361", TestContext.Current.CancellationToken);
            var ex = (await act.Should().ThrowAsync<IranSmsException>()).Which;
            ex.ProviderName.Should().Be("FarazSms");
            ex.Kind.Should().Be(SmsErrorKind.ProviderRejected);
            ex.Operation.Should().Be("ws/v1/sms/simple");
            ex.Message.Should().NotContain("secret-provider-response");
            ex.RawResponseBody.Should().Contain("secret-provider-response");
        }

        [Fact]
        public async Task GetBalanceAsync_ParsesBalanceAmount()
        {
            var transport = new FakeFarazSmsTransport
            {
                ResponseBody = "{\"status\":\"success\",\"message\":null,\"data\":{\"balanceAmount\":5000,\"balanceCount\":25,\"details\":[]}}",
            };
            var client = CreateClient(transport);

            var result = await client.GetBalanceAsync(TestContext.Current.CancellationToken);

            result.Credit.Should().Be(5000m);
            transport.LastPath.Should().Be("ws/v1/account/balance");
        }

        [Fact]
        public async Task GetBalanceAsync_ApiError_Throws()
        {
            var transport = new FakeFarazSmsTransport { ResponseBody = "{\"status\":\"error\",\"message\":\"err\",\"data\":null}" };
            var client = CreateClient(transport);

            Func<Task> act = async () => await client.GetBalanceAsync(TestContext.Current.CancellationToken);
            await act.Should().ThrowAsync<IranSmsException>();
        }

        [Fact]
        public async Task GetSenderLinesAsync_ParsesLineNumbers()
        {
            var transport = new FakeFarazSmsTransport
            {
                ResponseBody = "{\"status\":\"success\",\"data\":[{\"line_number\":\"90008361\"},{\"line_number\":\"50002178584000\"}]}",
            };
            var client = CreateClient(transport);

            var lines = await client.GetSenderLinesAsync(TestContext.Current.CancellationToken);

            lines.Should().Equal("90008361", "50002178584000");
            transport.LastPath.Should().Be("ws/v1/lines/accessible");
        }

        [Fact]
        public async Task GetSenderLinesAsync_Empty_WhenEmptyArray()
        {
            var transport = new FakeFarazSmsTransport { ResponseBody = "{\"status\":\"success\",\"data\":[]}" };
            var client = CreateClient(transport);

            var lines = await client.GetSenderLinesAsync(TestContext.Current.CancellationToken);

            lines.Should().BeEmpty();
        }

        [Fact]
        public async Task SendAsync_Throws_WhenMessageIdMissing()
        {
            var transport = new FakeFarazSmsTransport { ResponseBody = "{\"status\":\"success\",\"data\":{}}" };
            var client = CreateClient(transport);

            Func<Task> act = async () => await client.SendAsync("09120000000", "hi", "90008361", TestContext.Current.CancellationToken);

            var ex = (await act.Should().ThrowAsync<IranSmsException>()).Which;
            ex.Kind.Should().Be(SmsErrorKind.MalformedResponse);
        }

        [Fact]
        public async Task SendAsync_RejectsMalformedRoot()
        {
            var transport = new FakeFarazSmsTransport { ResponseBody = "[]" };
            var client = CreateClient(transport);

            Func<Task> act = async () => await client.SendAsync("09120000000", "hi", "90008361", TestContext.Current.CancellationToken);

            await act.Should().ThrowAsync<IranSmsException>();
        }

        [Fact]
        public async Task SendAsync_RejectsInvalidInput()
        {
            var client = CreateClient(new FakeFarazSmsTransport());

            Func<Task> recipient = async () => await client.SendAsync(" ", "hi", "90008361", TestContext.Current.CancellationToken);
            Func<Task> message = async () => await client.SendAsync("09120000000", " ", "90008361", TestContext.Current.CancellationToken);

            await recipient.Should().ThrowAsync<ArgumentException>();
            await message.Should().ThrowAsync<ArgumentException>();
        }

        [Fact]
        public void Capabilities_AreCorrect()
        {
            var client = CreateClient(new FakeFarazSmsTransport());
            client.Capabilities.Should().Be(
                SmsCapabilities.Send | SmsCapabilities.BulkSend | SmsCapabilities.OtpSend | SmsCapabilities.OtpTemplateSend | SmsCapabilities.DeliveryStatus | SmsCapabilities.AccountInfo | SmsCapabilities.LineManagement);
            client.ProviderName.Should().Be("FarazSms");
        }
    }
}
