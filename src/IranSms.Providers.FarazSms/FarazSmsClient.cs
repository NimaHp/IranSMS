using IranSms.Providers.FarazSms.Json;

namespace IranSms.Providers.FarazSms
{
    /// <summary>
    /// FarazSMS provider client (REST API v1).
    /// Authenticates with an Api-Key header on every request.
    /// Supports single/bulk send, OTP (pattern), delivery status, balance and sender lines.
    /// Implements <see cref="IDisposable"/> to release the internal HttpClient when caller did not supply one.
    /// </summary>
    public sealed class FarazSmsClient : ISmsClient, ISmsBulkSender, ISmsOtpSender, ISmsDeliveryReporter, ISmsAccountInfo, IDisposable
    {
        private const string NumberFormat = "english";

        // Official FarazSMS REST endpoint paths (relative to https://api.iranpayamak.com).
        private const string SendSimplePath = "ws/v1/sms/simple";
        private const string SendPatternPath = "ws/v1/sms/pattern";
        private const string BalancePath = "ws/v1/account/balance";
        private const string LinesPath = "ws/v1/lines/accessible";
        private const string SendRequestPrefix = "ws/v1/send_request/";

        private readonly IFarazSmsTransport _transport;

        /// <summary>
        /// Initializes a new instance of the <see cref="FarazSmsClient"/> class.
        /// </summary>
        /// <param name="apiKey">The FarazSMS Api-Key (panel web-service key).</param>
        /// <param name="httpClient">Optional pre-configured <see cref="HttpClient"/>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="apiKey"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="apiKey"/> is empty.</exception>
        public FarazSmsClient(string apiKey, HttpClient? httpClient = null)
            : this(new FarazSmsHttpTransport(apiKey, httpClient), apiKey)
        {
        }

        internal FarazSmsClient(IFarazSmsTransport transport, string apiKey)
        {
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            if (apiKey is null)
                throw new ArgumentNullException(nameof(apiKey));
            if (apiKey.Length == 0)
                throw new ArgumentException("API key cannot be empty.", nameof(apiKey));
        }

        /// <inheritdoc />
        public string ProviderName => "FarazSms";

        /// <inheritdoc />
        public SmsCapabilities Capabilities =>
            SmsCapabilities.Send
            | SmsCapabilities.BulkSend
            | SmsCapabilities.OtpSend
            | SmsCapabilities.OtpTemplateSend
            | SmsCapabilities.DeliveryStatus
            | SmsCapabilities.AccountInfo
            | SmsCapabilities.SenderLines;

        /// <inheritdoc />
        public async Task<SmsSendResult> SendAsync(
            string recipient,
            string message,
            string? senderLine = null,
            CancellationToken cancellationToken = default)
        {
            var text = SmsValidation.EnsureMessage(message);
            var line = RequireSenderLine(senderLine, nameof(senderLine));
            var mobile = RequireRecipient(recipient, nameof(recipient));

            return await SendSimpleAsync(new[] { mobile }, text, line, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<SmsSendResult> SendBulkAsync(
            IEnumerable<string> recipients,
            string message,
            string? senderLine = null,
            CancellationToken cancellationToken = default)
        {
            if (recipients is null)
                throw new ArgumentNullException(nameof(recipients));
            var text = SmsValidation.EnsureMessage(message);
            var line = RequireSenderLine(senderLine, nameof(senderLine));

            var list = MaterializeRecipients(recipients);
            if (list.Count == 0)
                throw new ArgumentException("At least one recipient is required.", nameof(recipients));

            var normalizedRecipients = new string[list.Count];
            for (var i = 0; i < list.Count; i++)
                normalizedRecipients[i] = RequireRecipient(list[i], nameof(recipients));

            return await SendSimpleAsync(normalizedRecipients, text, line, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<OtpSendResult> SendOtpAsync(
            string recipient,
            OtpRequest request,
            CancellationToken cancellationToken = default)
        {
            var mobile = RequireRecipient(recipient, nameof(recipient));
            if (request is null)
                throw new ArgumentNullException(nameof(request));
            if (request.SendDate.HasValue)
                throw new NotSupportedException($"{ProviderName} does not honour OtpRequest.SendDate — schedule delivery in your application instead.");
            SmsValidation.EnsureClientReferenceId(request.ClientReferenceId, nameof(request));
            if (request is not OtpTemplateRequest template)
                throw new ArgumentException(
                    "FarazSMS OTP is pattern-based — pass an OtpTemplateRequest with the pattern code and its attributes.",
                    nameof(request));

            var line = RequireSenderLine(request.SenderLine, nameof(request));
            var attributes = new Dictionary<string, string>(StringComparer.Ordinal);
            if (template.Parameters is { Count: > 0 })
            {
                foreach (var pair in template.Parameters)
                {
                    if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value is null)
                        throw new ArgumentException("FarazSMS OTP attributes must have a non-empty name and a non-null value.", nameof(request));
                    attributes[pair.Key] = pair.Value;
                }
            }

            var payload = new FarazSmsPatternSendRequest
            {
                Code = template.TemplateId,
                Recipient = mobile,
                Attributes = attributes,
                LineNumber = line,
                NumberFormat = NumberFormat,
            };

            var json = FarazSmsJson.Serialize(payload);
            var body = await _transport.PostJsonAsync(SendPatternPath, json, cancellationToken).ConfigureAwait(false);
            var messageId = ParseSendId(body, SendPatternPath);
            return new OtpSendResult(messageId);
        }

        /// <inheritdoc />
        public async Task<MessageStatusResult> GetMessageStatusAsync(
            MessageIdentifier message,
            CancellationToken cancellationToken = default)
        {
            if (message.Value is null)
                throw new ArgumentNullException(nameof(message));
            if (message.Type != MessageIdentifierType.ProviderMessageId)
                throw new ArgumentException("FarazSMS delivery status supports provider message ids only.", nameof(message));

            var sendRequestId = message.Value.Trim();
            if (sendRequestId.Length == 0)
                throw new ArgumentException("FarazSMS message id cannot be empty.", nameof(message));

            var itemsPath = $"{SendRequestPrefix}{Uri.EscapeDataString(sendRequestId)}/items";
            var itemsBody = await _transport.GetAsync(itemsPath, cancellationToken).ConfigureAwait(false);
            var itemsEnvelope = EnsureSuccess(itemsBody, itemsPath);
            if (FarazSmsJson.TryGetDelivery(itemsEnvelope.Data, out var itemStatus, out var recipient, out var messageText)
                && !string.IsNullOrWhiteSpace(itemStatus))
            {
                return new MessageStatusResult(FarazSmsStatusMapper.ToDeliveryState(itemStatus), message)
                {
                    RawStatus = itemStatus,
                    Recipient = recipient,
                    MessageText = messageText,
                };
            }

            var detailsPath = $"{SendRequestPrefix}{Uri.EscapeDataString(sendRequestId)}";
            var detailsBody = await _transport.GetAsync(detailsPath, cancellationToken).ConfigureAwait(false);
            var detailsEnvelope = EnsureSuccess(detailsBody, detailsPath);
            if (!FarazSmsJson.TryGetDelivery(detailsEnvelope.Data, out var requestStatus, out recipient, out messageText)
                || string.IsNullOrWhiteSpace(requestStatus))
            {
                return new MessageStatusResult(MessageDeliveryState.Unknown, message)
                {
                    RawStatus = "no-data",
                    Recipient = recipient,
                    MessageText = messageText,
                };
            }

            return new MessageStatusResult(FarazSmsStatusMapper.ToDeliveryState(requestStatus), message)
            {
                RawStatus = requestStatus,
                Recipient = recipient,
                MessageText = messageText,
            };
        }

        /// <inheritdoc />
        public async Task<AccountBalanceResult> GetBalanceAsync(CancellationToken cancellationToken = default)
        {
            var body = await _transport.GetAsync(BalancePath, cancellationToken).ConfigureAwait(false);
            var envelope = EnsureSuccess(body, BalancePath);
            var credit = FarazSmsJson.GetBalanceAmount(envelope.Data);
            if (credit is null)
                throw IranSmsException.MalformedResponse(
                    "FarazSMS returned an invalid credit response.",
                    providerName: ProviderName,
                    rawResponseBody: body,
                    operation: BalancePath);

            return new AccountBalanceResult(credit.Value);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<string>> GetSenderLinesAsync(CancellationToken cancellationToken = default)
        {
            var body = await _transport.GetAsync(LinesPath, cancellationToken).ConfigureAwait(false);
            var envelope = EnsureSuccess(body, LinesPath);
            return FarazSmsJson.GetSenderLines(envelope.Data);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            (_transport as IDisposable)?.Dispose();
        }

        private async Task<SmsSendResult> SendSimpleAsync(
            string[] recipients,
            string text,
            string line,
            CancellationToken cancellationToken)
        {
            var request = new FarazSmsSimpleSendRequest
            {
                Text = text,
                Recipients = recipients,
                LineNumber = line,
                NumberFormat = NumberFormat,
            };

            var json = FarazSmsJson.Serialize(request);
            var body = await _transport.PostJsonAsync(SendSimplePath, json, cancellationToken).ConfigureAwait(false);
            var messageId = ParseSendId(body, SendSimplePath);
            return new SmsSendResult(messageId);
        }

        private string ParseSendId(string body, string operation)
        {
            var envelope = EnsureSuccess(body, operation);
            var messageId = FarazSmsJson.GetSendRequestId(envelope.Data);
            if (string.IsNullOrWhiteSpace(messageId))
                throw IranSmsException.MalformedResponse(
                    "FarazSMS did not return a valid send-request id.",
                    providerName: ProviderName,
                    rawResponseBody: body,
                    operation: operation);

            return messageId!;
        }

        private FarazSmsEnvelope EnsureSuccess(string body, string operation)
        {
            var envelope = FarazSmsJson.Deserialize(body);
            if (envelope is null)
            {
                throw IranSmsException.MalformedResponse(
                    "FarazSMS returned an unparseable envelope.",
                    providerName: ProviderName,
                    rawResponseBody: body,
                    operation: operation);
            }

            if (!envelope.IsSuccess)
            {
                var error = IranSmsException.ProviderRejected(
                    "FarazSMS API error.",
                    providerStatusCode: null,
                    ProviderName,
                    operation);
                error.RawResponseBody = body;
                throw error;
            }

            return envelope;
        }

        private static List<string> MaterializeRecipients(IEnumerable<string> recipients)
        {
            if (recipients is IReadOnlyList<string> existing)
            {
                var copy = new List<string>(existing.Count);
                for (var i = 0; i < existing.Count; i++)
                    copy.Add(existing[i]);
                return copy;
            }

            var list = new List<string>();
            foreach (var recipient in recipients)
                list.Add(recipient);
            return list;
        }

        private static string RequireRecipient(string recipient, string parameterName)
            => SmsValidation.EnsureRecipient(recipient, parameterName);

        private static string RequireSenderLine(string? senderLine, string parameterName)
        {
            var line = SmsValidation.EnsureSenderLine(senderLine, parameterName);
            if (line is null)
                throw new ArgumentException("FarazSMS requires a sender line (line_number) for send.", parameterName);

            return line;
        }
    }
}
