
using SanjeshP.Payeh.Entities.Common;
using SanjeshP.Payeh.Entities.Menu;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SanjeshP.Payeh.Entities.Exam
{
    public class ExamRegistration : BaseEntity
    {
        [Required(ErrorMessage = "شناسه آزمون الزامی است")]
        [Display(Name = "آزمون")]
        public Guid ExamId { get; set; }

        [ForeignKey(nameof(ExamId))]
        [Display(Name = "آزمون")]
        public virtual Exam Exam { get; set; } = null!;

        [Required(ErrorMessage = "دانشگاه داوطلب الزامی است")]
        [Display(Name = "دانشگاه محل تحصیل")]
        public int UniversityId { get; set; }

        [ForeignKey(nameof(UniversityId))]
        [Display(Name = "دانشگاه محل تحصیل")]
        public virtual University.University University { get; set; } = null!;

        [Required(ErrorMessage = "دانشگاه محل آزمون الزامی است")]
        [Display(Name = "دانشگاه محل آزمون")]
        public int ExamVenueUniversityId { get; set; }

        [ForeignKey(nameof(ExamVenueUniversityId))]
        [Display(Name = "دانشگاه محل آزمون")]
        public virtual University.University ExamVenueUniversity { get; set; } = null!;

        [Required(ErrorMessage = "شناسه تخصیص ظرفیت الزامی است")]
        [Display(Name = "تخصیص ظرفیت")]
        public Guid UniversityExamCapacityId { get; set; }

        [ForeignKey(nameof(UniversityExamCapacityId))]
        [Display(Name = "تخصیص ظرفیت")]
        public virtual UniversityExamCapacity UniversityExamCapacity { get; set; } = null!;

        [Display(Name = "ظرفیت دانشگاه مهمان")]
        public Guid? UniversityExamGuestCapacityId { get; set; }

        [ForeignKey(nameof(UniversityExamGuestCapacityId))]
        [Display(Name = "ظرفیت دانشگاه مهمان")]
        public virtual UniversityExamGuestCapacity? UniversityExamGuestCapacity { get; set; }

        [Required(ErrorMessage = "نام الزامی است")]
        [MaxLength(50, ErrorMessage = "نام نباید بیش از 50 کاراکتر باشد")]
        [Display(Name = "نام")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "نام خانوادگی الزامی است")]
        [MaxLength(50, ErrorMessage = "نام خانوادگی نباید بیش از 50 کاراکتر باشد")]
        [Display(Name = "نام خانوادگی")]
        public string LastName { get; set; } = string.Empty;

        [MaxLength(50, ErrorMessage = "نام پدر نباید بیش از 50 کاراکتر باشد")]
        [Display(Name = "نام پدر")]
        public string? FatherName { get; set; }

        // برای اتباع ایرانی کد ملی ۱۰ رقمی و برای اتباع خارجی شماره گذرنامه (حداکثر ۲۰ کاراکتر)
        [Required(ErrorMessage = "کد ملی / شماره گذرنامه الزامی است")]
        [MaxLength(20, ErrorMessage = "کد ملی / شماره گذرنامه نباید بیش از 20 کاراکتر باشد")]
        [Display(Name = "کد ملی / شماره گذرنامه")]
        public string NationalCode { get; set; } = string.Empty;

        [Display(Name = "جنسیت")]
        public int? GenderId { get; set; }

        [ForeignKey(nameof(GenderId))]
        [Display(Name = "جنسیت")]
        public virtual Code? Gender { get; set; }

        [MaxLength(20, ErrorMessage = "شماره شناسنامه نباید بیش از 20 کاراکتر باشد")]
        [Display(Name = "شماره شناسنامه")]
        public string? BirthCertificateNumber { get; set; }

        [Display(Name = "تاریخ تولد")]
        public DateTime? BirthDate { get; set; }

        [MaxLength(30, ErrorMessage = "شماره دانشجویی نباید بیش از 30 کاراکتر باشد")]
        [Display(Name = "شماره دانشجویی")]
        public string? StudentNumber { get; set; }

        [Display(Name = "سال ورود")]
        public int? EntryYear { get; set; }

        [MaxLength(20, ErrorMessage = "شماره تلفن نباید بیش از 20 کاراکتر باشد")]
        [Display(Name = "شماره تلفن")]
        public string? PhoneNumber { get; set; }

        [MaxLength(20, ErrorMessage = "شماره تلفن ضروری نباید بیش از 20 کاراکتر باشد")]
        [Display(Name = "تلفن ضروری")]
        public string? EmergencyPhoneNumber { get; set; }

        // ───────────── اطلاعات تکمیلی داوطلب ─────────────

        [Display(Name = "تبعه خارج (دانشجوی بین‌الملل)")]
        public bool IsForeignNational { get; set; }

        [Display(Name = "زبان آزمون")]
        public int? ExamLanguageId { get; set; }

        [ForeignKey(nameof(ExamLanguageId))]
        [Display(Name = "زبان آزمون")]
        public virtual Code? ExamLanguage { get; set; }

        [Display(Name = "سهمیه پذیرش در آزمون سراسری")]
        public int? AdmissionQuotaId { get; set; }

        [ForeignKey(nameof(AdmissionQuotaId))]
        [Display(Name = "سهمیه پذیرش در آزمون سراسری")]
        public virtual Code? AdmissionQuota { get; set; }

        [Range(0, 50, ErrorMessage = "تعداد مردودی معتبر نیست")]
        [Display(Name = "تعداد مردودی")]
        public int? FailedCount { get; set; }

        [Display(Name = "تحصیل‌کرده خارج")]
        public bool IsEducatedAbroad { get; set; }

        [Display(Name = "سال فارغ‌التحصیلی (تحصیل‌کرده خارج)")]
        public int? ForeignGraduationYear { get; set; }

        [Display(Name = "پرداخت تحصیل‌کرده خارج تأیید شده است")]
        public bool IsForeignEducationPaid { get; set; }

        [MaxLength(100)]
        [Display(Name = "شناسه پیگیری پرداخت تحصیل‌کرده خارج")]
        public string? ForeignEducationPaymentReference { get; set; }

        [Display(Name = "زمان آخرین استعلام پرداخت")]
        public DateTime? ForeignEducationPaymentCheckedAt { get; set; }

        [Display(Name = "معدل کل")]
        public decimal? TotalGpa { get; set; }

        [Display(Name = "معدل دروس موثر")]
        public decimal? EffectiveGpa { get; set; }

        [Display(Name = "صرفاً متقاضی ۲.۵ درصد برتر")]
        public bool IsTopTwoPointFivePercentApplicant { get; set; }

        [Display(Name = "مقادیر فیلدهای اختصاصی")]
        public virtual ICollection<ExamRegistrationCustomFieldValue> CustomFieldValues { get; set; }
            = new List<ExamRegistrationCustomFieldValue>();
    }
}
