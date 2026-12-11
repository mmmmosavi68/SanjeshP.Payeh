
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SanjeshP.Payeh.Entities.Exam;

public class ExamRegistrationConfiguration
    : IEntityTypeConfiguration<ExamRegistration>
{
    public void Configure(EntityTypeBuilder<ExamRegistration> builder)
    {
        builder.ToTable("ExamRegistrations");

        builder.HasOne(x => x.Exam)
            .WithMany(x => x.Registrations)
            .HasForeignKey(x => x.ExamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.University)
            .WithMany()
            .HasForeignKey(x => x.UniversityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ExamVenueUniversity)
            .WithMany()
            .HasForeignKey(x => x.ExamVenueUniversityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.UniversityExamCapacity)
            .WithMany()
            .HasForeignKey(x => x.UniversityExamCapacityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.UniversityExamGuestCapacity)
            .WithMany()
            .HasForeignKey(x => x.UniversityExamGuestCapacityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Gender)
            .WithMany()
            .HasForeignKey(x => x.GenderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ExamLanguage)
            .WithMany()
            .HasForeignKey(x => x.ExamLanguageId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.AdmissionQuota)
            .WithMany()
            .HasForeignKey(x => x.AdmissionQuotaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.TotalGpa).HasPrecision(5, 2);
        builder.Property(x => x.EffectiveGpa).HasPrecision(5, 2);

        builder.HasIndex(x => x.ExamLanguageId);
        builder.HasIndex(x => x.AdmissionQuotaId);

        // یکتایی کد ملی در هر آزمون برای ثبت‌نام‌های حذف‌نشده
        builder.HasIndex(x => new { x.ExamId, x.NationalCode })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        // یکتایی شماره همراه در هر آزمون
        // شماره‌های خالی در این محدودیت لحاظ نمی‌شوند.
        builder.HasIndex(x => new { x.ExamId, x.PhoneNumber })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [PhoneNumber] IS NOT NULL");

        builder.HasIndex(x => x.UniversityId);
        builder.HasIndex(x => x.ExamVenueUniversityId);
        builder.HasIndex(x => x.UniversityExamCapacityId);
        builder.HasIndex(x => x.UniversityExamGuestCapacityId);
    }
}
