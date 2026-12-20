namespace IranSms.Providers.FarazSms
{
    /// <summary>
    /// Contract for the FarazSMS HTTP transport, so tests can inject scripted
    /// responses without a real network call.
    /// </summary>
    internal interface IFarazSmsTransport
    {
        /// <summary>Posts JSON to the given path (relative to the API base URL) with the API key header.</summary>
        /// <param name="path">The endpoint path, e.g. <c>ws/v1/sms/simple</c>.</param>
        /// <param name="jsonBody">The JSON payload (snake_case).</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The raw response body.</returns>
        Task<string> PostJsonAsync(string path, string jsonBody, CancellationToken cancellationToken);

        /// <summary>Issues a GET for the given path (relative to the API base URL) with the API key header.</summary>
        /// <param name="path">The endpoint path, e.g. <c>ws/v1/account/balance</c>.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The raw response body.</returns>
        Task<string> GetAsync(string path, CancellationToken cancellationToken);
    }
}
