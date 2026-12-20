using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IranSms.Providers.FarazSms.Json
{
    /// <summary>Simple-send request body (POST <c>/ws/v1/sms/simple</c>).</summary>
    internal sealed class FarazSmsSimpleSendRequest
    {
        /// <summary>The message text (text).</summary>
        [JsonPropertyName("text")]
        public string? Text { get; set; }

        /// <summary>Recipient mobile numbers (recipients).</summary>
        [JsonPropertyName("recipients")]
        public string[]? Recipients { get; set; }

        /// <summary>The sender line (line_number).</summary>
        [JsonPropertyName("line_number")]
        public string? LineNumber { get; set; }

        /// <summary>Digit format: english or persian (number_format).</summary>
        [JsonPropertyName("number_format")]
        public string? NumberFormat { get; set; }
    }

    /// <summary>Pattern/OTP request body (POST <c>/ws/v1/sms/pattern</c>).</summary>
    internal sealed class FarazSmsPatternSendRequest
    {
        /// <summary>The panel pattern code (code).</summary>
        [JsonPropertyName("code")]
        public string? Code { get; set; }

        /// <summary>Recipient mobile number (recipient).</summary>
        [JsonPropertyName("recipient")]
        public string? Recipient { get; set; }

        /// <summary>Pattern attribute replacements (attributes).</summary>
        [JsonPropertyName("attributes")]
        public Dictionary<string, string>? Attributes { get; set; }

        /// <summary>The sender line (line_number).</summary>
        [JsonPropertyName("line_number")]
        public string? LineNumber { get; set; }

        /// <summary>Digit format: english or persian (number_format).</summary>
        [JsonPropertyName("number_format")]
        public string? NumberFormat { get; set; }
    }

    /// <summary>
    /// Parsed FarazSMS envelope: <c>{ "status": "success"|"error", "data": ..., "message": ... }</c>.
    /// </summary>
    internal sealed class FarazSmsEnvelope
    {
        /// <summary>Gets or sets the API status string (<c>success</c> or <c>error</c>).</summary>
        public string? Status { get; set; }

        /// <summary>Gets or sets the human-readable status message.</summary>
        public string? Message { get; set; }

        /// <summary>Gets or sets the raw <c>data</c> payload.</summary>
        public JsonElement? Data { get; set; }

        /// <summary>Gets a value indicating whether the envelope reports success.</summary>
        public bool IsSuccess => string.Equals(Status, "success", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>JSON helpers for FarazSMS payloads (snake_case keys).</summary>
    internal static class FarazSmsJson
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };

        /// <summary>Serializes a request payload to JSON.</summary>
        public static string Serialize<T>(T payload)
            => JsonSerializer.Serialize(payload, Options);

        /// <summary>Parses a FarazSMS response envelope, or returns null when the body is not an object.</summary>
        public static FarazSmsEnvelope? Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;

            try
            {
                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                    return null;

                var envelope = new FarazSmsEnvelope();
                if (root.TryGetProperty("status", out var status) && status.ValueKind == JsonValueKind.String)
                    envelope.Status = status.GetString();
                if (root.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
                    envelope.Message = message.GetString();
                if (root.TryGetProperty("data", out var data) && data.ValueKind != JsonValueKind.Null && data.ValueKind != JsonValueKind.Undefined)
                    envelope.Data = data.Clone();
                return envelope;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>Reads a send-request id from the <c>data</c> payload.</summary>
        public static string? GetSendRequestId(JsonElement? data)
        {
            if (data is null)
                return null;

            var element = data.Value;
            if (element.ValueKind == JsonValueKind.Number && element.TryGetInt64(out var numericId) && numericId > 0)
                return numericId.ToString(CultureInfo.InvariantCulture);
            if (element.ValueKind == JsonValueKind.String)
            {
                var text = element.GetString();
                return string.IsNullOrWhiteSpace(text) ? null : text;
            }

            if (element.ValueKind != JsonValueKind.Object)
                return null;

            if (TryGetId(element, "id", out var id) || TryGetId(element, "send_request_id", out id))
                return id;
            return null;
        }

        /// <summary>Reads <c>balanceAmount</c> from the account-balance payload.</summary>
        public static decimal? GetBalanceAmount(JsonElement? data)
        {
            if (data is null || data.Value.ValueKind != JsonValueKind.Object)
                return null;
            if (!data.Value.TryGetProperty("balanceAmount", out var amount))
                return null;
            return ExtractDecimal(amount);
        }

        /// <summary>Collects sender line numbers from the accessible-lines payload.</summary>
        public static IReadOnlyList<string> GetSenderLines(JsonElement? data)
        {
            var lines = new List<string>();
            CollectLines(data, lines);
            return lines;
        }

        /// <summary>
        /// Reads the first delivery status (and optional recipient / text) from a
        /// send-request or send-request-items payload.
        /// </summary>
        public static bool TryGetDelivery(
            JsonElement? data,
            out string? status,
            out string? recipient,
            out string? messageText)
        {
            status = null;
            recipient = null;
            messageText = null;
            if (data is null)
                return false;

            var item = FindFirstItem(data.Value);
            if (item is null)
                return false;

            var element = item.Value;
            status = ReadString(element, "status") ?? ReadString(element, "delivery_status");
            recipient = ReadString(element, "recipient")
                ?? ReadString(element, "mobile")
                ?? ReadString(element, "phone")
                ?? ReadString(element, "number");
            messageText = ReadString(element, "text") ?? ReadString(element, "message");
            return status != null || recipient != null || messageText != null;
        }

        internal static decimal? ExtractDecimal(JsonElement el)
        {
            if (el.ValueKind == JsonValueKind.Number && el.TryGetDecimal(out var d))
                return d;
            if (el.ValueKind == JsonValueKind.String && decimal.TryParse(el.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var p))
                return p;
            return null;
        }

        private static bool TryGetId(JsonElement element, string name, out string? id)
        {
            id = null;
            if (!element.TryGetProperty(name, out var value))
                return false;
            if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var numeric) && numeric > 0)
            {
                id = numeric.ToString(CultureInfo.InvariantCulture);
                return true;
            }

            if (value.ValueKind == JsonValueKind.String)
            {
                var text = value.GetString();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    id = text;
                    return true;
                }
            }

            return false;
        }

        private static void CollectLines(JsonElement? data, List<string> lines)
        {
            if (data is null)
                return;

            var element = data.Value;
            if (element.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in element.EnumerateArray())
                    AddLine(item, lines);
                return;
            }

            if (element.ValueKind != JsonValueKind.Object)
                return;

            if (element.TryGetProperty("data", out var nested))
                CollectLines(nested, lines);
            if (element.TryGetProperty("items", out var items))
                CollectLines(items, lines);
            if (element.TryGetProperty("lines", out var nestedLines))
                CollectLines(nestedLines, lines);

            AddLine(element, lines);
        }

        private static void AddLine(JsonElement item, List<string> lines)
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                var text = item.GetString();
                if (!string.IsNullOrWhiteSpace(text) && !lines.Contains(text!))
                    lines.Add(text!);
                return;
            }

            if (item.ValueKind == JsonValueKind.Number && item.TryGetInt64(out var numeric))
            {
                var text = numeric.ToString(CultureInfo.InvariantCulture);
                if (!lines.Contains(text))
                    lines.Add(text);
                return;
            }

            if (item.ValueKind != JsonValueKind.Object)
                return;

            var line = ReadString(item, "line_number")
                ?? ReadString(item, "lineNumber")
                ?? ReadString(item, "number")
                ?? ReadString(item, "line");
            if (!string.IsNullOrWhiteSpace(line) && !lines.Contains(line!))
                lines.Add(line!);
        }

        private static JsonElement? FindFirstItem(JsonElement data)
        {
            if (data.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in data.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.Object)
                        return item;
                }

                return null;
            }

            if (data.ValueKind != JsonValueKind.Object)
                return null;

            if (data.TryGetProperty("data", out var nested))
            {
                var found = FindFirstItem(nested);
                if (found != null)
                    return found;
            }

            if (data.TryGetProperty("items", out var items))
            {
                var found = FindFirstItem(items);
                if (found != null)
                    return found;
            }

            if (data.TryGetProperty("status", out _))
                return data;

            return null;
        }

        private static string? ReadString(JsonElement element, string name)
        {
            if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out var value))
                return null;
            if (value.ValueKind == JsonValueKind.String)
                return value.GetString();
            if (value.ValueKind == JsonValueKind.Number)
                return value.GetRawText();
            return null;
        }
    }
}
