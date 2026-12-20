
namespace IranSms
{
    /// <summary>
    /// Capabilities a provider can support, as a power-of-two flags enum.
    /// Check support WITHOUT <c>Enum.HasFlag</c> (it boxes on netstandard2.0):
    /// <code>(client.Capabilities &amp; SmsCapabilities.Send) == SmsCapabilities.Send</code>
    /// </summary>
    [Flags]
    public enum SmsCapabilities : long
    {
        /// <summary>No capabilities (fallback / unknown provider).</summary>
        None = 0,

        /// <summary>Single SMS send (one text to one destination).</summary>
        Send = 1 << 0,

        /// <summary>Bulk send — one text to many destinations in a single call.</summary>
        BulkSend = 1 << 1,

        /// <summary>Heterogeneous send — distinct text per destination.</summary>
        HeterogeneousSend = 1 << 2,

        /// <summary>Scheduled (future-dated) send.</summary>
        ScheduledSend = 1 << 3,

        /// <summary>OTP / template-based verification send.</summary>
        OtpSend = 1 << 4,

        /// <summary>Query delivery status of previously sent messages.</summary>
        DeliveryStatus = 1 << 5,

        /// <summary>Enumerate sent-message history / reports.</summary>
        MessageHistory = 1 << 6,

        /// <summary>Receive (inbox) of incoming messages.</summary>
        Receive = 1 << 7,

        /// <summary>Account info / credit queries.</summary>
        AccountInfo = 1 << 8,

        /// <summary>Sender line enumeration.</summary>
        SenderLines = 1 << 9,

        /// <summary>Compatibility alias for sender line enumeration.</summary>
        LineManagement = SenderLines,

        /// <summary>Template CRUD (create/read/update/delete OTP patterns).</summary>
        TemplateManagement = 1 << 10,

        /// <summary>Flash (pop-up) message support.</summary>
        FlashMessage = 1 << 11,

        /// <summary>Voice message support.</summary>
        VoiceMessage = 1 << 12,

        /// <summary>Read-only inspection of OTP template parameters (e.g. Ghasedak GetOtpTemplateParameters).</summary>
        OtpTemplateInspection = 1 << 13,

        /// <summary>
        /// Accepts a client-supplied reference on send (e.g. Kavenegar <c>localid</c>,
        /// Ghasedak <c>clientReferenceId</c>). Only providers advertising this flag forward
        /// the reference; for others it is meaningless and must not be relied on.
        /// </summary>
        ClientReference = 1 << 14,

        /// <summary>
        /// Delivery status of a sent message can be queried by its client reference
        /// (e.g. Kavenegar <c>sms/statuslocalmessageid</c>). Provider-specific retention
        /// windows apply — Kavenegar only reports the last 12 hours this way.
        /// </summary>
        ClientReferenceLookup = 1 << 15,

        /// <summary>
        /// OTP sends accept <see cref="OtpTemplateRequest"/> — a provider-registered pattern
        /// filled with parameters (Kavenegar, Ghasedak, SMS.ir, FarazSMS). Check this flag before
        /// building a template request.
        /// </summary>
        OtpTemplateSend = 1 << 16,

        /// <summary>
        /// OTP sends accept <see cref="OtpCodeRequest"/> — the provider owns the text and
        /// injects the code (Melipayamak). Check this flag before building a code request.
        /// </summary>
        OtpCodeSend = 1 << 17,
    }
}
