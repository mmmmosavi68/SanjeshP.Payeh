
using SanjeshP.Payeh.Entities.Exam;
using SanjeshP.Payeh.Entities.Menu;
using SanjeshP.Payeh.Entities.University;

namespace SanjeshP.Payeh.Services.Exams;

public interface IExamRegistrationService
{
    Task<List<University>> GetAccessibleUniversitiesAsync(Guid userId, CancellationToken cancellationToken);

    Task<List<Exam>> GetAvailableExamsAsync(int universityId, Guid userId, CancellationToken cancellationToken);

    Task<ExamRegistration> CreateAsync(ExamRegistration registration, IReadOnlyCollection<ExamRegistrationCustomFieldValue> customFieldValues, Guid createdBy, CancellationToken cancellationToken);

    Task<ExamRegistration> UpdateAsync(Guid id, ExamRegistration updatedRegistration, IReadOnlyCollection<ExamRegistrationCustomFieldValue> customFieldValues, Guid updatedBy, CancellationToken cancellationToken);

    Task<ExamRegistration> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);

    Task<List<ExamRegistration>> GetByExamAsync(Guid examId, int universityId, Guid userId, CancellationToken cancellationToken);

    Task SoftDeleteAsync(Guid id, Guid userId, CancellationToken cancellationToken);

    Task<(
        List<UniversityExamCapacity> Capacities,
        List<ExamCustomField> CustomFields,
        Dictionary<Guid, int?> RemainingCapacities)>
    GetRegistrationOptionsAsync(
        Guid examId,
        int universityId,
        Guid userId,
        Guid? registrationId,
        CancellationToken cancellationToken);

    /// <summary>زبان‌های فعال آزمون (متناسب با «زبان‌های قابل ارائه آزمون» در تعریف آزمون)</summary>
    Task<List<Code>> GetExamLanguagesAsync(Guid examId, CancellationToken cancellationToken);

    /// <summary>سهمیه‌های پذیرش در آزمون سراسری</summary>
    Task<List<Code>> GetAdmissionQuotasAsync(CancellationToken cancellationToken);

    /// <summary>استعلام پرداخت داوطلب تحصیل‌کرده خارج (منطق درگاه در ForeignEducationPaymentService)</summary>
    Task<ForeignEducationPaymentCheckResult> CheckForeignEducationPaymentAsync(Guid examId, string nationalCode, int graduationYear, CancellationToken cancellationToken);
}
