using IranSms.Providers.FarazSms;

namespace IranSms.Tests.FarazSms
{
    /// <summary>
    /// Scripted in-memory transport for FarazSMS tests — returns canned bodies,
    /// records the last request, or throws on demand.
    /// </summary>
    internal sealed class FakeFarazSmsTransport : IFarazSmsTransport
    {
        public string? ResponseBody { get; set; }
        public string? ItemsResponse { get; set; }
        public string? DetailsResponse { get; set; }
        public Exception? ExceptionToThrow { get; set; }
        public string? LastPath { get; private set; }
        public string? LastJson { get; private set; }
        public int CallCount { get; private set; }

        public Task<string> PostJsonAsync(
            string path,
            string jsonBody,
            CancellationToken cancellationToken)
        {
            CallCount++;
            LastPath = path;
            LastJson = jsonBody;

            if (ExceptionToThrow != null)
                throw ExceptionToThrow;

            return Task.FromResult(ResponseBody ?? SuccessSend(407328));
        }

        public Task<string> GetAsync(string path, CancellationToken cancellationToken)
        {
            CallCount++;
            LastPath = path;
            LastJson = null;

            if (ExceptionToThrow != null)
                throw ExceptionToThrow;

            if (path.EndsWith("/items", StringComparison.Ordinal) && ItemsResponse != null)
                return Task.FromResult(ItemsResponse);
            if (path.StartsWith("ws/v1/send_request/", StringComparison.Ordinal) && DetailsResponse != null)
                return Task.FromResult(DetailsResponse);

            return Task.FromResult(ResponseBody ?? "{\"status\":\"success\",\"message\":\"\",\"data\":{}}");
        }

        internal static string SuccessSend(long id)
            => $"{{\"status\":\"success\",\"message\":\"\",\"data\":{{\"id\":{id},\"type\":\"simple\",\"status\":\"in-queue\"}}}}";
    }
}
