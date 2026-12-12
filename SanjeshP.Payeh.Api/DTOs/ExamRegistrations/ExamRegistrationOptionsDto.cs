using System.ComponentModel.DataAnnotations;

namespace SanjeshP.Payeh.Api.DTOs.ExamRegistrations;

public sealed class ExamRegistrationOptionsDto
{
    public List<ExamRegistrationCapacityOptionDto> Capacities { get; set; } = [];
    public List<ExamRegistrationCustomFieldDto> CustomFields { get; set; } = [];

    /// <summary>زبان‌های فعال آزمون (برای اتباع خارج)</summary>
    public List<ExamRegistrationCodeOptionDto> ExamLanguages { get; set; } = [];

    /// <summary>سهمیه‌های پذیرش در آزمون سراسری</summary>
    public List<ExamRegistrationCodeOptionDto> AdmissionQuotas { get; set; } = [];
}

public sealed class ExamRegistrationCodeOptionDto
{
    public int Id { get; set; }
    public int? PrimaryCode { get; set; }
    public int? SubCode { get; set; }
    public string Title { get; set; } = string.Empty;
}

public sealed class ForeignEducationPaymentCheckRequestDto
{
    [Required]
    public Guid ExamId { get; set; }

    [Required]
    [MaxLength(20)]
    public string NationalCode { get; set; } = string.Empty;

    [Range(1, 3000, ErrorMessage = "سال فارغ‌التحصیلی معتبر نیست")]
    public int GraduationYear { get; set; }
}

public sealed class ForeignEducationPaymentCheckResultDto
{
    public bool IsPaid { get; set; }
    public string? Reference { get; set; }
    public string? Message { get; set; }
}

public sealed class ExamRegistrationCapacityOptionDto
{
    public Guid UniversityExamCapacityId { get; set; }

    public int ExamVenueUniversityId { get; set; }
    public string ExamVenueUniversityTitle { get; set; } = string.Empty;

    public int? AllocatedCapacity { get; set; }
    public int? OwnCapacity { get; set; }

    public bool IsOwnUniversity { get; set; }

    public Guid? UniversityExamGuestCapacityId { get; set; }
    public int? GuestCapacity { get; set; }

    /// <summary>
    /// ظرفیت باقی‌مانده برای دانشگاه داوطلب در این محل آزمون
    /// </summary>
    public int? RemainingCapacity { get; set; }

}

public sealed class ExamRegistrationCustomFieldDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int FieldTypeId { get; set; }
    public int? FieldTypePrimaryCode { get; set; }
    public int? FieldTypeSubCode { get; set; }
    public bool IsRequired { get; set; }
    public string? OptionsJson { get; set; }
    public string? ValidationJson { get; set; }
    public int DisplayOrder { get; set; }
}