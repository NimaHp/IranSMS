namespace IranSms.Providers.FarazSms
{
    /// <summary>
    /// Maps FarazSMS send-request and per-recipient status values to the normalized
    /// <see cref="MessageDeliveryState"/>.
    /// </summary>
    internal static class FarazSmsStatusMapper
    {
        /// <summary>
        /// Converts a raw FarazSMS status string to a delivery state, following the official
        /// send-request and send-request-item tables. Undocumented values and <c>null</c>
        /// map to <see cref="MessageDeliveryState.Unknown"/>.
        /// </summary>
        /// <param name="status">The raw status value.</param>
        /// <returns>The normalized delivery state.</returns>
        public static MessageDeliveryState ToDeliveryState(string? status)
        {
            if (string.IsNullOrWhiteSpace(status))
                return MessageDeliveryState.Unknown;

            switch (status!.Trim().ToLowerInvariant())
            {
                case "init":
                case "pending-approval":
                case "in-queue":
                case "not-started":
                    return MessageDeliveryState.Queued;
                case "sent":
                    return MessageDeliveryState.SentToOperator;
                case "delivered":
                    return MessageDeliveryState.Delivered;
                case "delivery-failure":
                    return MessageDeliveryState.Undelivered;
                case "send-failure":
                case "system-error":
                case "rejected":
                case "insufficient-balance":
                    return MessageDeliveryState.Failed;
                case "cancelled":
                    return MessageDeliveryState.Cancelled;
                case "blacklist":
                    return MessageDeliveryState.Blocked;
                default:
                    return MessageDeliveryState.Unknown;
            }
        }
    }
}
