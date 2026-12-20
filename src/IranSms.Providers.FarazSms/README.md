# IranSms.Providers.FarazSms

[FarazSMS](https://farazsms.com) provider for [IranSMS](https://github.com/NimaHp/IranSMS).

## Installation

```
dotnet add package IranSms.Providers.FarazSms
```

Requires `IranSms.Core`.

## Usage

```csharp
using IranSms.Providers.FarazSms;

var client = new FarazSmsClient(Environment.GetEnvironmentVariable("FARAZSMS_API_KEY")!);

// Single send — senderLine (line_number) is required
var result = await client.SendAsync("09121234567", "Hello from IranSMS!", senderLine: "90008361");

// Bulk — one text to many recipients
var bulk = await client.SendBulkAsync(new[] { "09121234567", "09351111111" }, "Hello!", "90008361");

// OTP / pattern — TemplateId is the panel pattern code; SenderLine is required
var otp = await client.SendOtpAsync(
    "09121234567",
    new OtpTemplateRequest("PATTERN_CODE") { SenderLine = "90008361" }.SetParameter("var1", "48291"));

// Delivery status — MessageId is the send-request id
var status = await client.GetMessageStatusAsync(
    new MessageIdentifier(result.MessageId, MessageIdentifierType.ProviderMessageId));

// Account info — balance (Toman) + accessible sender lines
var balance = await client.GetBalanceAsync();
var lines = await client.GetSenderLinesAsync();
```

For DI, see `IranSms.DependencyInjection`:

```csharp
services.AddIranSms(new FarazSmsClient(apiKey));
```

## License

MIT License — see the repository [LICENSE](https://github.com/NimaHp/IranSMS/blob/main/LICENSE).
