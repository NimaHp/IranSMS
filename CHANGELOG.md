# تغییرات (Changelog)

**فارسی** | [English](CHANGELOG.en.md)

این سند از [Keep a Changelog](https://keepachangelog.com/fa/1.1.0/) و سیستم نسخه‌گذاری [SemVer](https://semver.org/lang/fa/) پیروی می‌کند.

## [Unreleased]

* افزودن provider فراز اس‌ام‌اس (`IranSms.Providers.FarazSms` / `FarazSmsClient`): ارسال تکی و انبوه با `POST /ws/v1/sms/simple`، ارسال الگویی/OTP با `POST /ws/v1/sms/pattern`، وضعیت تحویل با `GET /ws/v1/send_request/{id}` و `/items`، موجودی با `GET /ws/v1/account/balance` و خطوط با `GET /ws/v1/lines/accessible`. احراز هویت با هدر حساس به حروف `Api-Key` انجام می‌شود. `senderLine` الزامی است و OTP فقط `OtpTemplateRequest` را می‌پذیرد.
* ارتقای `System.Text.Json` به `10.0.16` تا restore/build زیر NuGet audit بدون خطا بماند.
* تعداد تست‌ها به ۴۵۲ رسید.
* پرچم‌های شکل OTP: افزودن `SmsCapabilities.OtpTemplateSend` و `OtpCodeSend` تا مصرف‌کننده پیش از ساخت درخواست بداند provider کدام شکل را می‌پذیرد — Kavenegar/Ghasedak/SMS.ir فقط `OtpTemplateSend`، ملی‌پیامک فقط `OtpCodeSend` و `Mock` هر دو. افزودن `OtpShapeCapabilityTests` برای تثبیت این ماتریس.
* تصحیح نگاشت وضعیت تحویل بر اساس جداول رسمی providerها: در SMS.ir کد `4` («نرسیده به مخابرات») دیگر `Undelivered` نیست و `Failed` شد، کد `0` که مستند نشده بود حذف شد و به `Unknown` افتاد؛ در Melipayamak کد `16` («نرسیده به مخابرات») به `Failed` و کد `300` («فیلتر شده») به `Blocked` تغییر کرد و کد `200` («ارسال شده») اضافه شد.
* مستندسازی ماتریس کامل وضعیت delivery هر provider در `IranSms.Core/README.md` به‌همراه توضیح دو تفاوتی که عمداً در enum نرمال فشرده شده‌اند (کد ۱۳ کاوه‌نگار و کدهای ۰/۸/۲۰۰ ملی‌پیامک) و کدهای مجوزی که فقط `Unknown` می‌شوند.
* افزودن `DeliveryStateMatrixTests` برای پوشش کامل کدهای رسمی هر چهار provider.
* **تغییر breaking:** `OtpRequest` دیگر union type نیست و abstract شد؛ به `OtpTemplateRequest` (provider-based: Kavenegar، Ghasedak، SMS.ir) و `OtpCodeRequest` (code-based: Melipayamak) تفکیک شد. `SenderLine`، `SendDate` و `ClientReferenceId` روی کلاس پایه ماندند. مهاجرت: `new OtpRequest { TemplateId = "x", Code = "1" }` → `new OtpTemplateRequest("x").SetParameter("token", "1")` برای Kavenegar، `.SetParameter("param1", "1")` برای Ghasedak و `.SetParameter("Code", "1")` برای SMS.ir؛ و `new OtpRequest { Code = "1" }` → `new OtpCodeRequest("1")` برای Melipayamak.
* تغییر breaking در اعتبارسنجی OTP: ارسال شکل نادرست (مثلاً `OtpCodeRequest` برای Kavenegar) حالا `ArgumentException` با پیام صریح provider می‌دهد.
* افزودن `src/IranSms.Core/CompatibilitySuppressions.xml` + `ApiCompatSuppressionFile` تا دروازهٔ package validation تغییرات breaking عمدی را بشناسد ولی سایر شکست‌های ناخواسته را همچنان بگیرد.
* خطاهای نرمال‌شده: افزودن `SmsErrorKind` و `SmsErrorKindExtensions.IsTransient` و `IranSmsException.Kind`/`Operation`/`IsTransient` به‌همراه factoryهای `ProviderRejected`، `RateLimited` و `MalformedResponse`.
* طبقه‌بندی خطا در providerها: هر ۴ transport و ۴ کلاینت اکنون روی همهٔ خطاها `Kind` و `Operation` می‌گذارند؛ نگاشت کدهای HTTP با `SmsErrorKindExtensions.FromHttpStatus` (۴۰۱/۴۰۳ → `Unauthorized`، ۴۰۲ → `InsufficientBalance`، ۴۰۸/۵۰۴ → `Timeout`، ۴۲۹ → `RateLimited`، ۵xx → `ProviderUnavailable` که transient است) و پاسخ‌های نامفهوم با `MalformedResponse` گزارش می‌شوند.
* اعتبارسنجی یکدست: افزودن `SmsValidation` با `EnsureRecipient`، `NormalizeRecipient` (ترنسلیتریشن ارقام فارسی/عربی)، `EnsureMessage`، `EnsureSenderLine` و `EnsureClientReferenceId`.
* اتصال `SmsValidation` به هر ۵ کلاینت (Kavenegar، Ghasedak، SMS.ir، Melipayamak و Mock): شماره‌ها قبل از ارسال یکسان نرمال می‌شوند (ارقام فارسی/عربی به ASCII، حذف فاصله/خط تیره/پرانتز)، پیام blank و sender line فقط‌فاصله رد می‌شود و sender line trim می‌شود؛ در Mock مقدار `OtpSendResult.ClientReferenceId` برگردانده می‌شود.
* نتیجهٔ هر گیرنده در ارسال گروهی: افزودن `SmsSendItemResult` و `SmsBulkSendResult` با شمارش موفق/ناموفق و تشخیص `IsPartialFailure`، `AllSucceeded` و `AllFailed`.
* دسته‌بندی وضعیت تحویل: افزودن `MessageDeliveryStateExtensions` با `IsFinal`، `IsSuccessful`، `IsFailure` و `IsPending`.
* ارجاع سمت کلاینت: افزودن `OtpRequest.ClientReferenceId`، `OtpSendResult.ClientReferenceId` و factoryهای `MessageIdentifier.ForProviderMessageId`/`ForClientReferenceId`.
* پرچم‌های قابلیت ارجاع: افزودن `SmsCapabilities.ClientReference` و `ClientReferenceLookup` و اینترفیس `ISmsClientReferenceSender` با `SendWithReferenceAsync`. بر اساس مستندات رسمی: Kavenegar (`localid` عددی، دنبال‌کردن وضعیت با `sms/statuslocalmessageid` و پنجرهٔ ۱۲ ساعت)، Ghasedak (`clientReferenceId` رشته‌ای بدون امکان پیگیری وضعیت)، SMS.ir و Melipayamak بدون این فیلد. `Mock` هر دو پرچم را برای تست آفلاین دارد.
* مستندسازی رفتار این قابلیت‌ها در `IranSms.Core/README.md`؛ همهٔ تغییها additive و بدون شکستن API عمومی.
* تعداد تست‌ها به ۲۷۳ رسید؛ build، تست net8/net10 و formatter با موفقیت اجرا شدند.

## 0.2.0-beta.2 — 2026-09-24

* اصلاح پاسخ‌های رسمی providerها در Ghasedak، Melipayamak، SMS.ir و Kavenegar و افزودن validation برای partial failure و ورودی‌های نامعتبر.
* سخت‌سازی transportها با timeout و redirect کنترل‌شده، محدودیت اندازهٔ پاسخ، حذف raw body از پیام exception و تست‌های transport.
* محافظت از نمونهٔ ASP.NET Core با API key، rate limit و exception handling عمومی؛ افزودن قابلیت `SenderLines` با حفظ alias سازگاری.
* فعال‌سازی `packages.lock.json`، `RepositoryCommit`، SourceLink و انتشار packageها در GitHub Packages از طریق `release.yml`.
* تعداد تست‌ها به ۲۲۲ رسید؛ build، تست net8/net10، formatter و package validation با موفقیت اجرا شدند.

## 0.2.0-beta.1 — 2026-09-09

* افزوده شد — اطلاعات حساب (`ISmsAccountInfo`): `GetBalanceAsync` و `GetSenderLinesAsync` با `AccountBalanceResult` برای کاوه‌نگار، قاصدک، SMS.ir و ملی‌پیامک + Mock، مطابق مستندات رسمی هر سرویس؛ فعال با پرچم‌های `SmsCapabilities.AccountInfo` و `LineManagement`.
* نمونه‌ها: نمایش `AccountInfo` در هر ۳ نمونه — `Basic` (کنسول، `ISmsAccountInfo` + `GetBalance`/`GetSenderLines`)، `AspNetCore` (`GET /account/balance` و `/account/lines`) و `MultiProvider` (dispatch قابلیت `AccountInfo`).

## 0.1.0-beta.2 — 2026-09-07

* رفع باگ Mock README: اصلاح نمونه‌کد `SentMessages`/`msg.Text` به `Messages`/`MessageText`
* سخت‌سازی `GhasedakEnvelope.Deserialize`: بدنه JSON معیوب اکنون `IranSmsException` می‌دهد (نه `JsonException` خام) و `StatusCode` به‌صورت رشته هم خوانده می‌شود
* اعتبارسنجی کاوه‌نگار: افزودن `null/whitespace` guard برای `SendAsync`/`SendBulkAsync`/`SendOtpAsync` (همسان قاصدک/SMS.ir)
* چرخه عمر `HttpClient`: هر ۴ Transport و کلاینت (`Kavenegar/Ghasedak/SmsIr/Melipayamak`) اکنون `IDisposable` با مالکیت `_ownsHttp` — وقتی `HttpClient` بیرونی ندادی، `Dispose()` آن را آزاد می‌کند
* سقف bulk در Mock: اعمال `MaxBulkRecipients=200` برای parity با کاوه‌نگار
* سخت‌گیری `OtpRequest.SendDate`: هر ۵ کلاینت (۴ واقعی + Mock) در صورت مقداردهی `SendDate`، `NotSupportedException` صریح پرتاب می‌کنند (فعلاً هیچ Provider زمان‌بندی را اجرا نمی‌کند)
* بهینه‌سازی کوچک: حذف `System.Linq` از Kavenegar bulk و کش ضمنی `JsonSerializerOptions` در SmsIr
* CI/CD: افزودن `concurrency`، کش `NuGet` و `dotnet format --verify-no-changes` به `build.yml`؛ اصلاح `sed` شکننده `release.yml` و `embedded PDB` در `Directory.Build.props`

## 0.1.0-beta.1 — 2026-08-22

نخستین نسخه بتا — یکپارچه‌سازی سامانه‌های پیامکی ایران با رابط ISmsClient:

  * هسته: تعریف قراردادهای اصلی (ISmsClient، ISmsBulkSender، ISmsOtpSender و ISmsDeliveryReporter)، پرچم‌های قابلیت (SmsCapabilities) و مدیریت استثناها (IranSmsException)

  * ارائه‌دهندگان: پشتیبانی کامل از کاوه‌نگار، قاصدک، SMS.ir، ملی‌پیامک و کلاینت Mock (همگی با پشتیبانی از Send، BulkSend، OtpSend و DeliveryStatus)

  * تزریق وابستگی (DI): ارائه پکیج مستقل IranSms.DependencyInjection با قابلیت ثبت هوشمند بر اساس ویژگی‌ها و مدیریت مستقیم کلاینت توسط مصرف‌کننده از طریق AddIranSms

  * پروژه‌های نمونه: نمونه Basic (کنسول بدون DI)، نمونه AspNetCore (به‌صورت Minimal API) و نمونه MultiProvider (مسیریابی پویا بر اساس قابلیت‌ها)

  * تست‌ها: دارای ۱۵۰ تست واحد همراه با پیاده‌سازی FakeTransport اختصاصی برای هر ارائه‌دهنده
