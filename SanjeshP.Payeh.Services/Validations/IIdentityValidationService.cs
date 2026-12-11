
namespace SanjeshP.Payeh.Services.Validations;

public interface IIdentityValidationService
{
    Task<string> ValidateUserNationalCodeAsync(string? nationalCode, int? excludeProfileId, CancellationToken cancellationToken);

    Task<string?> ValidateUserMobileNumberAsync(string? mobileNumber, Guid? excludeUserId, CancellationToken cancellationToken);

    /// <param name="isForeignNational">برای اتباع خارج به‌جای کد ملی ایرانی، شماره گذرنامه اعتبارسنجی می‌شود</param>
    Task<string> ValidateExamRegistrationNationalCodeAsync(Guid examId, string? nationalCode, Guid? excludeRegistrationId, CancellationToken cancellationToken, bool isForeignNational = false);

    Task<string?> ValidateExamRegistrationMobileNumberAsync(Guid examId, string? mobileNumber, Guid? excludeRegistrationId, CancellationToken cancellationToken);
}
