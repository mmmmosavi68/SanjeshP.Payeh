using Microsoft.Extensions.Configuration;
using SanjeshP.Payeh.Common;

namespace SanjeshP.Payeh.Services.Exams;

/// <summary>
/// پیاده‌سازی موقت (Stub) استعلام پرداخت تحصیل‌کرده خارج.
///
/// TODO: متد <see cref="CheckPaymentAsync"/> را با فراخوانی درگاه پرداخت جایگزین کنید.
/// تا آن زمان نتیجه از تنظیمات زیر خوانده می‌شود (پیش‌فرض: پرداخت انجام نشده):
///   "ForeignEducationPayment": { "StubIsPaid": false }
/// برای تست می‌توانید مقدار StubIsPaid را در appsettings.Development.json برابر true قرار دهید.
/// </summary>
public sealed class ForeignEducationPaymentService : IForeignEducationPaymentService, IScopedDependency
{
    private readonly IConfiguration _configuration;

    public ForeignEducationPaymentService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<ForeignEducationPaymentCheckResult> CheckPaymentAsync(
        ForeignEducationPaymentCheckRequest request,
        CancellationToken cancellationToken)
    {
        // ─────────────────────────────────────────────────────────────
        // TODO: اتصال به درگاه پرداخت
        //   ورودی: request.ExamId / request.NationalCode / request.GraduationYear
        //   خروجی: new ForeignEducationPaymentCheckResult(isPaid, reference, message)
        // ─────────────────────────────────────────────────────────────

        var stubIsPaid = _configuration.GetValue<bool>("ForeignEducationPayment:StubIsPaid");

        var result = stubIsPaid
            ? new ForeignEducationPaymentCheckResult(true, "STUB-" + Guid.NewGuid().ToString("N")[..10], "پرداخت (آزمایشی) تأیید شد.")
            : new ForeignEducationPaymentCheckResult(false, null, "پرداخت مربوط به داوطلبان تحصیل‌کرده خارج یافت نشد.");

        return Task.FromResult(result);
    }
}
