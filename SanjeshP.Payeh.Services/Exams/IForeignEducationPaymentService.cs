namespace SanjeshP.Payeh.Services.Exams;

/// <summary>ورودی استعلام پرداخت داوطلبِ «تحصیل‌کرده خارج»</summary>
public sealed record ForeignEducationPaymentCheckRequest(
    Guid ExamId,
    string NationalCode,
    int GraduationYear);

/// <summary>نتیجه استعلام پرداخت</summary>
/// <param name="IsPaid">آیا پرداخت انجام شده و معتبر است؟</param>
/// <param name="Reference">شناسه پیگیری / کد تراکنش (در صورت وجود)</param>
/// <param name="Message">پیام قابل نمایش به کاربر (به‌ویژه در حالت ناموفق)</param>
public sealed record ForeignEducationPaymentCheckResult(
    bool IsPaid,
    string? Reference = null,
    string? Message = null);

/// <summary>
/// استعلام پرداخت داوطلبان تحصیل‌کرده خارج.
/// پیاده‌سازی واقعی (اتصال به درگاه پرداخت) باید در <see cref="ForeignEducationPaymentService"/> نوشته شود.
/// </summary>
public interface IForeignEducationPaymentService
{
    Task<ForeignEducationPaymentCheckResult> CheckPaymentAsync(
        ForeignEducationPaymentCheckRequest request,
        CancellationToken cancellationToken);
}
