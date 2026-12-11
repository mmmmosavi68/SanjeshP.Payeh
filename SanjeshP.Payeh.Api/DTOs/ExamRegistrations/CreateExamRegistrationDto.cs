using System.ComponentModel.DataAnnotations;

namespace SanjeshP.Payeh.Api.DTOs.ExamRegistrations;

public sealed class CreateExamRegistrationDto
{
    [Required(ErrorMessage = "انتخاب آزمون الزامی است")]
    public Guid ExamId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "دانشگاه محل تحصیل معتبر نیست")]
    public int UniversityId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "دانشگاه محل آزمون معتبر نیست")]
    public int ExamVenueUniversityId { get; set; }

    [Required(ErrorMessage = "انتخاب ظرفیت الزامی است")]
    public Guid UniversityExamCapacityId { get; set; }

    public Guid? UniversityExamGuestCapacityId { get; set; }

    [Required(ErrorMessage = "نام داوطلب الزامی است")]
    [MaxLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "نام خانوادگی داوطلب الزامی است")]
    [MaxLength(50)]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? FatherName { get; set; }

    [Required(ErrorMessage = "کد ملی الزامی است")]
    [MaxLength(20)]
    public string NationalCode { get; set; } = string.Empty;

    public int? GenderId { get; set; }
    public int? GenderPrimaryCode { get; set; }
    public int? GenderSubCode { get; set; }

    [MaxLength(20)]
    public string? BirthCertificateNumber { get; set; }

    public DateTime? BirthDate { get; set; }

    [MaxLength(30)]
    public string? StudentNumber { get; set; }

    public int? EntryYear { get; set; }

    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [MaxLength(20)]
    public string? EmergencyPhoneNumber { get; set; }

    /// <summary>تبعه خارج (دانشجوی بین‌الملل)</summary>
    public bool IsForeignNational { get; set; }

    /// <summary>زبان آزمون (فقط برای اتباع خارج). از لیست languages در options انتخاب می‌شود.</summary>
    public int? ExamLanguageId { get; set; }
    public int? ExamLanguagePrimaryCode { get; set; }
    public int? ExamLanguageSubCode { get; set; }

    /// <summary>سهمیه پذیرش در آزمون سراسری</summary>
    public int? AdmissionQuotaId { get; set; }
    public int? AdmissionQuotaPrimaryCode { get; set; }
    public int? AdmissionQuotaSubCode { get; set; }

    [Range(0, 50, ErrorMessage = "تعداد مردودی معتبر نیست")]
    public int? FailedCount { get; set; }

    /// <summary>تحصیل‌کرده خارج</summary>
    public bool IsEducatedAbroad { get; set; }

    /// <summary>سال فارغ‌التحصیلی؛ در صورت تحصیل‌کرده خارج بودن الزامی است</summary>
    public int? ForeignGraduationYear { get; set; }

    [Range(0, 20, ErrorMessage = "معدل کل باید بین ۰ تا ۲۰ باشد")]
    public decimal? TotalGpa { get; set; }

    [Range(0, 20, ErrorMessage = "معدل دروس موثر باید بین ۰ تا ۲۰ باشد")]
    public decimal? EffectiveGpa { get; set; }

    /// <summary>صرفاً متقاضی ۲.۵ درصد برتر</summary>
    public bool IsTopTwoPointFivePercentApplicant { get; set; }

    public List<ExamRegistrationCustomFieldValueDto> CustomFieldValues { get; set; } = [];
}

public sealed class ExamRegistrationCustomFieldValueDto
{
    [Required]
    public Guid ExamCustomFieldId { get; set; }

    [MaxLength(4000)]
    public string? Value { get; set; }
}
