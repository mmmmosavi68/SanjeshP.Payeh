
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SanjeshP.Payeh.Common;
using SanjeshP.Payeh.Common.Exceptions;
using SanjeshP.Payeh.Common.Utilities;
using SanjeshP.Payeh.Data;
using SanjeshP.Payeh.Entities.Exam;
using SanjeshP.Payeh.Entities.Menu;
using SanjeshP.Payeh.Entities.University;
using SanjeshP.Payeh.Services.Validations;

namespace SanjeshP.Payeh.Services.Exams;

public sealed class ExamRegistrationService : IExamRegistrationService, IScopedDependency
{
    private readonly IUnitOfWork _uow;
    private readonly IIdentityValidationService _identityValidation;
    private readonly IForeignEducationPaymentService _foreignEducationPayment;

    /// <summary>PrimaryCode گروه «زبان دفترچه آزمون» در جدول Codes</summary>
    public const int ExamLanguagePrimaryCode = 42;

    /// <summary>PrimaryCode گروه «سهمیه پذیرش در آزمون سراسری» در جدول Codes</summary>
    public const int AdmissionQuotaPrimaryCode = 45;

    public ExamRegistrationService(
        IUnitOfWork uow,
        IIdentityValidationService identityValidation,
        IForeignEducationPaymentService foreignEducationPayment)
    {
        _uow = uow;
        _identityValidation = identityValidation;
        _foreignEducationPayment = foreignEducationPayment;
    }

    public async Task<List<University>> GetAccessibleUniversitiesAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
            throw new BadRequestException(ApiMessages.ExamRegistration.M001);

        return await _uow.Repository<SanjeshP.Payeh.Entities.User.UserUniversity>().Entities
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.IsActive)
            .Select(x => x.University)
            .Where(x => x.IsActive)
            .OrderBy(x => x.Title)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Exam>> GetAvailableExamsAsync(int universityId, Guid userId, CancellationToken cancellationToken)
    {
        if (universityId <= 0)
            throw new BadRequestException(ApiMessages.ExamRegistration.M002);

        await EnsureUniversityAccessAsync(
            userId,
            universityId,
            cancellationToken);

        var now = DateTime.UtcNow;

        return await _uow.Repository<Exam>().Entities
            .AsNoTracking()
            .Where(x =>
                x.IsActive &&
                ((x.RegistrationStartDate <= now && x.RegistrationEndDate >= now) ||
                 (x.EditStartDate != null && x.EditEndDate != null &&
                  x.EditStartDate <= now && x.EditEndDate >= now)) &&
                x.UniversityExamCapacities.Any(c =>
                    c.IsActive &&
                    c.University.IsActive &&
                    (
                        c.UniversityId == universityId ||
                        c.GuestCapacities.Any(g =>
                            g.IsActive &&
                            g.GuestUniversityId == universityId)
                    )))
            .OrderByDescending(x => x.RegistrationStartDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<ExamRegistration> CreateAsync(ExamRegistration registration, IReadOnlyCollection<ExamRegistrationCustomFieldValue> customFieldValues, Guid createdBy, CancellationToken cancellationToken)
    {
        if (createdBy == Guid.Empty)
            throw new BadRequestException(ApiMessages.ExamRegistration.M003);

        await EnsureUniversityAccessAsync(
            createdBy,
            registration.UniversityId,
            cancellationToken);

        if (registration.ExamId == Guid.Empty)
            throw new BadRequestException(ApiMessages.ExamRegistration.M004);

        if (string.IsNullOrWhiteSpace(registration.FirstName))
            throw new BadRequestException(ApiMessages.ExamRegistration.M005);

        if (string.IsNullOrWhiteSpace(registration.LastName))
            throw new BadRequestException(ApiMessages.ExamRegistration.M006);

        var exam = await _uow.Repository<Exam>().Entities
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == registration.ExamId, cancellationToken);

        if (exam is null)
            throw new NotFoundException(ApiMessages.ExamRegistration.M007);

        if (!exam.IsActive)
            throw new BadRequestException(ApiMessages.ExamRegistration.M008);

        var now = DateTime.UtcNow;

        if (now < exam.RegistrationStartDate || now > exam.RegistrationEndDate)
            throw new BadRequestException(ApiMessages.ExamRegistration.M009);

        var candidateUniversity = await _uow.Repository<University>().Entities
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == registration.UniversityId && x.IsActive,
                cancellationToken);

        if (candidateUniversity is null)
            throw new BadRequestException(ApiMessages.ExamRegistration.M010);

        var venueUniversity = await _uow.Repository<University>().Entities
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == registration.ExamVenueUniversityId && x.IsActive,
                cancellationToken);

        if (venueUniversity is null)
            throw new BadRequestException(ApiMessages.ExamRegistration.M011);

        var capacity = await _uow.Repository<UniversityExamCapacity>().Entities
            .Include(x => x.GuestCapacities)
            .FirstOrDefaultAsync(
                x => x.Id == registration.UniversityExamCapacityId &&
                     x.ExamId == registration.ExamId &&
                     x.UniversityId == registration.ExamVenueUniversityId &&
                     x.IsActive,
                cancellationToken);

        if (capacity is null)
            throw new BadRequestException(ApiMessages.ExamRegistration.M012);

        registration.NationalCode = await _identityValidation
            .ValidateExamRegistrationNationalCodeAsync(
                registration.ExamId,
                registration.NationalCode,
                null,
                cancellationToken,
                registration.IsForeignNational);

        registration.PhoneNumber = await _identityValidation
            .ValidateExamRegistrationMobileNumberAsync(
                registration.ExamId,
                registration.PhoneNumber,
                null,
                cancellationToken);

        registration.FirstName = registration.FirstName.Trim();
        registration.LastName = registration.LastName.Trim();
        registration.FatherName = NullIfWhiteSpace(registration.FatherName);
        registration.BirthCertificateNumber = NullIfWhiteSpace(registration.BirthCertificateNumber);
        registration.StudentNumber = NullIfWhiteSpace(registration.StudentNumber);
        registration.EmergencyPhoneNumber = NullIfWhiteSpace(registration.EmergencyPhoneNumber);

        var isOwnUniversity = registration.UniversityId == capacity.UniversityId;

        UniversityExamGuestCapacity? guestCapacity = null;

        if (isOwnUniversity)
        {
            if (registration.UniversityExamGuestCapacityId.HasValue)
                throw new BadRequestException(ApiMessages.ExamRegistration.M013);

            if (capacity.OwnCapacity.HasValue)
            {
                var ownCount = await _uow.Repository<ExamRegistration>().Entities
     .CountAsync(
         x => x.UniversityExamCapacityId == capacity.Id &&
              x.UniversityId == capacity.UniversityId &&
              x.IsActive &&
              !x.IsDeleted,
         cancellationToken);

                if (ownCount >= capacity.OwnCapacity.Value)
                    throw new BadRequestException(ApiMessages.ExamRegistration.M014);
            }
        }
        else
        {
            if (!registration.UniversityExamGuestCapacityId.HasValue)
                throw new BadRequestException(ApiMessages.ExamRegistration.M015);

            guestCapacity = capacity.GuestCapacities.FirstOrDefault(
                x => x.Id == registration.UniversityExamGuestCapacityId.Value &&
                     x.GuestUniversityId == registration.UniversityId &&
                     x.IsActive);

            if (guestCapacity is null)
                throw new BadRequestException(ApiMessages.ExamRegistration.M016);
            var guestCount = await _uow.Repository<ExamRegistration>().Entities
                .CountAsync(
                    x => x.UniversityExamGuestCapacityId == guestCapacity.Id &&
                         x.IsActive &&
                         !x.IsDeleted,
                    cancellationToken);

            if (guestCount >= guestCapacity.Capacity)
                throw new BadRequestException(ApiMessages.ExamRegistration.M017);
        }

        if (capacity.AllocatedCapacity.HasValue)
        {
            var totalCount = await _uow.Repository<ExamRegistration>().Entities
     .CountAsync(
         x => x.UniversityExamCapacityId == capacity.Id &&
              x.IsActive &&
              !x.IsDeleted,
         cancellationToken);

            if (totalCount >= capacity.AllocatedCapacity.Value)
                throw new BadRequestException(ApiMessages.ExamRegistration.M018);
        }

        var values = await ValidateCustomFieldsAsync(
            registration.ExamId,
            customFieldValues,
            cancellationToken);

        await NormalizeAndValidateExtraFieldsAsync(registration, null, cancellationToken);

        registration.Id = Guid.NewGuid();
        registration.CreatedBy = createdBy;
        registration.CreatedDate = DateTime.UtcNow;
        registration.UpdatedDate = null;
        registration.IsActive = true;
        registration.IsDeleted = false;
        registration.CustomFieldValues = values;

        foreach (var item in values)
        {
            item.Id = Guid.NewGuid();
            item.RegistrationId = registration.Id;
            item.CreatedBy = createdBy;
            item.CreatedDate = DateTime.UtcNow;
            item.UpdatedDate = null;
            item.IsActive = true;
            item.IsDeleted = false;
        }

        _uow.Repository<ExamRegistration>().Entities.Add(registration);

        try
        {
            await _uow.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            throw new AppException(
                ApiResultStatusCode.Conflict,
                "کد ملی یا شماره همراه قبلاً در این آزمون ثبت شده است.");
        }

        return await GetByIdAsync(registration.Id, createdBy, cancellationToken);
    }

    public async Task<ExamRegistration> UpdateAsync(Guid id, ExamRegistration updatedRegistration, IReadOnlyCollection<ExamRegistrationCustomFieldValue> customFieldValues, Guid updatedBy, CancellationToken cancellationToken)
    {
        if (updatedBy == Guid.Empty)
            throw new BadRequestException(ApiMessages.ExamRegistration.M019);

        var item = await _uow.Repository<ExamRegistration>().Entities
           .Include(x => x.CustomFieldValues)
           .FirstOrDefaultAsync(
               x => x.Id == id &&
                    x.IsActive &&
                    !x.IsDeleted,
               cancellationToken);
        if (item is null)
            throw new NotFoundException(ApiMessages.ExamRegistration.M020);

        await EnsureUniversityAccessAsync(
            updatedBy,
            item.UniversityId,
            cancellationToken);

        if (updatedRegistration.UniversityId != item.UniversityId)
            throw new BadRequestException(ApiMessages.ExamRegistration.M021);

        var exam = await _uow.Repository<Exam>().Entities
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == item.ExamId, cancellationToken);

        if (exam is null)
            throw new NotFoundException(ApiMessages.ExamRegistration.M007);

        var now = DateTime.UtcNow;

        if (!exam.EditStartDate.HasValue ||
            !exam.EditEndDate.HasValue ||
            now < exam.EditStartDate.Value ||
            now > exam.EditEndDate.Value)
            throw new BadRequestException(ApiMessages.ExamRegistration.M022);

        if (string.IsNullOrWhiteSpace(updatedRegistration.FirstName))
            throw new BadRequestException(ApiMessages.ExamRegistration.M005);

        if (string.IsNullOrWhiteSpace(updatedRegistration.LastName))
            throw new BadRequestException(ApiMessages.ExamRegistration.M006);

        var venueUniversity = await _uow.Repository<University>().Entities
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == updatedRegistration.ExamVenueUniversityId &&
                     x.IsActive,
                cancellationToken);

        if (venueUniversity is null)
            throw new BadRequestException(ApiMessages.ExamRegistration.M011);

        var capacity = await _uow.Repository<UniversityExamCapacity>().Entities
            .Include(x => x.GuestCapacities)
            .FirstOrDefaultAsync(
                x => x.Id == updatedRegistration.UniversityExamCapacityId &&
                     x.ExamId == item.ExamId &&
                     x.UniversityId == updatedRegistration.ExamVenueUniversityId &&
                     x.IsActive,
                cancellationToken);

        if (capacity is null)
            throw new BadRequestException(ApiMessages.ExamRegistration.M012);

        var nationalCode = await _identityValidation
            .ValidateExamRegistrationNationalCodeAsync(
                item.ExamId,
                updatedRegistration.NationalCode,
                id,
                cancellationToken,
                updatedRegistration.IsForeignNational);

        var phoneNumber = await _identityValidation
            .ValidateExamRegistrationMobileNumberAsync(
                item.ExamId,
                updatedRegistration.PhoneNumber,
                id,
                cancellationToken);

        var isOwnUniversity = item.UniversityId == capacity.UniversityId;

        UniversityExamGuestCapacity? guestCapacity = null;

        if (isOwnUniversity)
        {
            if (updatedRegistration.UniversityExamGuestCapacityId.HasValue)
                throw new BadRequestException(ApiMessages.ExamRegistration.M013);

            if (capacity.OwnCapacity.HasValue)
            {
                var ownCount = await _uow.Repository<ExamRegistration>().Entities
    .CountAsync(
        x => x.UniversityExamCapacityId == capacity.Id &&
             x.UniversityId == capacity.UniversityId &&
             x.IsActive &&
             !x.IsDeleted &&
             x.Id != id,
        cancellationToken);

                if (ownCount >= capacity.OwnCapacity.Value)
                    throw new BadRequestException(ApiMessages.ExamRegistration.M014);
            }
        }
        else
        {
            if (!updatedRegistration.UniversityExamGuestCapacityId.HasValue)
                throw new BadRequestException(ApiMessages.ExamRegistration.M015);

            guestCapacity = capacity.GuestCapacities.FirstOrDefault(
                x => x.Id == updatedRegistration.UniversityExamGuestCapacityId.Value &&
                     x.GuestUniversityId == item.UniversityId &&
                     x.IsActive);

            if (guestCapacity is null)
                throw new BadRequestException(ApiMessages.ExamRegistration.M016);

            var guestCount = await _uow.Repository<ExamRegistration>().Entities
              .CountAsync(
                  x => x.UniversityExamGuestCapacityId == guestCapacity.Id &&
                       x.IsActive &&
                       !x.IsDeleted &&
                       x.Id != id,
                  cancellationToken);

            if (guestCount >= guestCapacity.Capacity)
                throw new BadRequestException(ApiMessages.ExamRegistration.M017);
        }

        if (capacity.AllocatedCapacity.HasValue)
        {
            var totalCount = await _uow.Repository<ExamRegistration>().Entities
            .CountAsync(
                x => x.UniversityExamCapacityId == capacity.Id &&
                     x.IsActive &&
                     !x.IsDeleted &&
                     x.Id != id,
                cancellationToken);
            if (totalCount >= capacity.AllocatedCapacity.Value)
                throw new BadRequestException(ApiMessages.ExamRegistration.M018);
        }

        var values = await ValidateCustomFieldsAsync(
            item.ExamId,
            customFieldValues,
            cancellationToken);

        updatedRegistration.NationalCode = nationalCode;
        await NormalizeAndValidateExtraFieldsAsync(updatedRegistration, item, cancellationToken);

        item.ExamVenueUniversityId = updatedRegistration.ExamVenueUniversityId;
        item.UniversityExamCapacityId = updatedRegistration.UniversityExamCapacityId;
        item.UniversityExamGuestCapacityId = updatedRegistration.UniversityExamGuestCapacityId;
        item.FirstName = updatedRegistration.FirstName.Trim();
        item.LastName = updatedRegistration.LastName.Trim();
        item.FatherName = NullIfWhiteSpace(updatedRegistration.FatherName);
        item.NationalCode = nationalCode;
        item.GenderId = updatedRegistration.GenderId;
        item.BirthCertificateNumber = NullIfWhiteSpace(updatedRegistration.BirthCertificateNumber);
        item.BirthDate = updatedRegistration.BirthDate;
        item.StudentNumber = NullIfWhiteSpace(updatedRegistration.StudentNumber);
        item.EntryYear = updatedRegistration.EntryYear;
        item.PhoneNumber = phoneNumber;
        item.EmergencyPhoneNumber = NullIfWhiteSpace(updatedRegistration.EmergencyPhoneNumber);
        item.IsForeignNational = updatedRegistration.IsForeignNational;
        item.ExamLanguageId = updatedRegistration.ExamLanguageId;
        item.AdmissionQuotaId = updatedRegistration.AdmissionQuotaId;
        item.FailedCount = updatedRegistration.FailedCount;
        item.IsEducatedAbroad = updatedRegistration.IsEducatedAbroad;
        item.ForeignGraduationYear = updatedRegistration.ForeignGraduationYear;
        item.IsForeignEducationPaid = updatedRegistration.IsForeignEducationPaid;
        item.ForeignEducationPaymentReference = updatedRegistration.ForeignEducationPaymentReference;
        item.ForeignEducationPaymentCheckedAt = updatedRegistration.ForeignEducationPaymentCheckedAt;
        item.TotalGpa = updatedRegistration.TotalGpa;
        item.EffectiveGpa = updatedRegistration.EffectiveGpa;
        item.IsTopTwoPointFivePercentApplicant = updatedRegistration.IsTopTwoPointFivePercentApplicant;
        item.UpdatedDate = DateTime.UtcNow;

        foreach (var oldValue in item.CustomFieldValues.Where(x => !x.IsDeleted))
        {
            oldValue.IsDeleted = true;
            oldValue.IsActive = false;
            oldValue.UpdatedDate = DateTime.UtcNow;
        }

        foreach (var value in values)
        {
            value.Id = Guid.NewGuid();
            value.RegistrationId = item.Id;
            value.CreatedBy = updatedBy;
            value.CreatedDate = DateTime.UtcNow;
            value.UpdatedDate = null;
            value.IsActive = true;
            value.IsDeleted = false;

            item.CustomFieldValues.Add(value);
        }

        try
        {
            await _uow.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            throw new AppException(
                ApiResultStatusCode.Conflict,
                "کد ملی یا شماره همراه قبلاً در این آزمون ثبت شده است.");
        }

        return await GetByIdAsync(item.Id, updatedBy, cancellationToken);
    }

    public async Task<ExamRegistration> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var item = await _uow.Repository<ExamRegistration>().Entities
            .AsNoTracking()
            .Include(x => x.CustomFieldValues)
                .ThenInclude(x => x.ExamCustomField)
            .Include(x => x.University)
            .Include(x => x.ExamVenueUniversity)
            .Include(x => x.Gender)
            .Include(x => x.ExamLanguage)
            .Include(x => x.AdmissionQuota)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (item is null)
            throw new NotFoundException(ApiMessages.ExamRegistration.M020);

        await EnsureUniversityAccessAsync(
            userId,
            item.UniversityId,
            cancellationToken);

        return item;
    }

    public async Task<List<ExamRegistration>> GetByExamAsync(Guid examId, int universityId, Guid userId, CancellationToken cancellationToken)
    {
        if (examId == Guid.Empty)
            throw new BadRequestException(ApiMessages.ExamRegistration.M023);

        await EnsureUniversityAccessAsync(
            userId,
            universityId,
            cancellationToken);

        var examExists = await _uow.Repository<Exam>().Entities
            .AnyAsync(x => x.Id == examId, cancellationToken);

        if (!examExists)
            throw new NotFoundException(ApiMessages.ExamRegistration.M007);

        return await _uow.Repository<ExamRegistration>().Entities
            .AsNoTracking()
            .Where(x =>
                x.ExamId == examId &&
                x.UniversityId == universityId)
            .Include(x => x.University)
            .Include(x => x.ExamVenueUniversity)
            .Include(x => x.Gender)
            .Include(x => x.ExamLanguage)
            .Include(x => x.AdmissionQuota)
            .Include(x => x.CustomFieldValues)
                .ThenInclude(x => x.ExamCustomField)
            .OrderByDescending(x => x.CreatedDate)
            .ToListAsync(cancellationToken);
    }

    public async Task SoftDeleteAsync(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var item = await _uow.Repository<ExamRegistration>().Entities
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (item is null)
            throw new NotFoundException(ApiMessages.ExamRegistration.M020);

        await EnsureUniversityAccessAsync(
            userId,
            item.UniversityId,
            cancellationToken);

        item.IsDeleted = true;
        item.IsActive = false;
        item.UpdatedDate = DateTime.UtcNow;

        await _uow.SaveChangesAsync(cancellationToken);
    }

    private async Task<List<ExamRegistrationCustomFieldValue>> ValidateCustomFieldsAsync(Guid examId, IReadOnlyCollection<ExamRegistrationCustomFieldValue> submittedValues, CancellationToken cancellationToken)
    {
        var values = submittedValues?.ToList() ?? [];

        if (values.Any(x => x.ExamCustomFieldId == Guid.Empty))
            throw new BadRequestException(ApiMessages.ExamRegistration.M024);

        if (values.Select(x => x.ExamCustomFieldId).Distinct().Count() != values.Count)
            throw new BadRequestException(ApiMessages.ExamRegistration.M025);

        var fields = await _uow.Repository<ExamCustomField>().Entities
            .AsNoTracking()
            .Where(x => x.ExamId == examId && x.IsActive)
            .ToListAsync(cancellationToken);

        var fieldsById = fields.ToDictionary(x => x.Id);

        foreach (var value in values)
        {
            if (!fieldsById.ContainsKey(value.ExamCustomFieldId))
                throw new BadRequestException(ApiMessages.ExamRegistration.M026);

            if (value.Value?.Length > 4000)
                throw new BadRequestException(ApiMessages.ExamRegistration.M027);

            value.Value = NullIfWhiteSpace(value.Value);
        }

        foreach (var field in fields.Where(x => x.IsRequired))
        {
            var submitted = values.FirstOrDefault(x => x.ExamCustomFieldId == field.Id);

            if (submitted is null || string.IsNullOrWhiteSpace(submitted.Value))
                throw new BadRequestException($"تکمیل فیلد «{field.Label}» الزامی است.");
        }

        foreach (var value in values.Where(x => !string.IsNullOrWhiteSpace(x.Value)))
        {
            var field = fieldsById[value.ExamCustomFieldId];

            if (string.IsNullOrWhiteSpace(field.OptionsJson))
                continue;

            try
            {
                using var document = JsonDocument.Parse(field.OptionsJson);

                if (document.RootElement.ValueKind != JsonValueKind.Array)
                    continue;

                var options = document.RootElement.EnumerateArray()
                    .Where(x => x.ValueKind == JsonValueKind.String)
                    .Select(x => x.GetString())
                    .Where(x => x is not null)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                if (options.Count > 0 && !options.Contains(value.Value))
                    throw new BadRequestException($"مقدار انتخاب‌شده برای فیلد «{field.Label}» معتبر نیست.");
            }
            catch (JsonException)
            {
                // ساختارهای JSON دیگر تفسیر نمی‌شوند.
            }
        }

        return values;
    }

    private async Task EnsureUniversityAccessAsync(Guid userId, int universityId, CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
            throw new BadRequestException(ApiMessages.ExamRegistration.M001);

        var hasAccess = await _uow.Repository<SanjeshP.Payeh.Entities.User.UserUniversity>().Entities
            .AnyAsync(
                x => x.UserId == userId &&
                     x.UniversityId == universityId &&
                     x.IsActive,
                cancellationToken);

        if (!hasAccess)
            throw new AppException(
                ApiResultStatusCode.Forbidden,
                "شما به این دانشگاه دسترسی ندارید.");
    }

    // ───────────────────────── فیلدهای تکمیلی داوطلب ─────────────────────────

    /// <summary>
    /// اعتبارسنجی و نرمال‌سازی: تبعه خارج/زبان آزمون، سهمیه، معدل‌ها، تحصیل‌کرده خارج و استعلام پرداخت.
    /// <paramref name="existing"/> هنگام ویرایش، رکورد فعلی است (برای جلوگیری از استعلام تکراری).
    /// </summary>
    private async Task NormalizeAndValidateExtraFieldsAsync(
        ExamRegistration registration,
        ExamRegistration? existing,
        CancellationToken cancellationToken)
    {
        var examId = existing?.ExamId ?? registration.ExamId;

        // ── تبعه خارج و زبان آزمون ──
        if (registration.IsForeignNational)
        {
            if (!registration.ExamLanguageId.HasValue)
                throw new BadRequestException("برای اتباع خارج، انتخاب زبان آزمون الزامی است.");

            var languages = await GetExamLanguagesAsync(examId, cancellationToken);

            if (!languages.Any(x => x.Id == registration.ExamLanguageId.Value))
                throw new BadRequestException("زبان انتخاب‌شده جزو زبان‌های فعال این آزمون نیست.");
        }
        else
        {
            registration.ExamLanguageId = null;
        }

        // ── سهمیه ──
        if (registration.AdmissionQuotaId.HasValue)
        {
            var quotaExists = await _uow.Repository<Code>().Entities
                .AsNoTracking()
                .AnyAsync(
                    x => x.Id == registration.AdmissionQuotaId.Value &&
                         x.PrimaryCode == AdmissionQuotaPrimaryCode &&
                         x.SubCode > 0 &&
                         x.IsActive,
                    cancellationToken);

            if (!quotaExists)
                throw new BadRequestException("سهمیه انتخاب‌شده معتبر نیست.");
        }

        // ── تعداد مردودی و معدل‌ها ──
        if (registration.FailedCount is < 0 or > 50)
            throw new BadRequestException("تعداد مردودی معتبر نیست.");

        registration.TotalGpa = NormalizeGpa(registration.TotalGpa, "معدل کل");
        registration.EffectiveGpa = NormalizeGpa(registration.EffectiveGpa, "معدل دروس موثر");

        // ── تحصیل‌کرده خارج + استعلام پرداخت ──
        if (!registration.IsEducatedAbroad)
        {
            registration.ForeignGraduationYear = null;
            registration.IsForeignEducationPaid = false;
            registration.ForeignEducationPaymentReference = null;
            registration.ForeignEducationPaymentCheckedAt = null;
            return;
        }

        var year = registration.ForeignGraduationYear;

        if (!year.HasValue)
            throw new BadRequestException("برای داوطلب تحصیل‌کرده خارج، سال فارغ‌التحصیلی الزامی است.");

        // سال شمسی (۱۳۰۰ تا ۱۵۰۰) یا میلادی (۱۹۵۰ تا ۲۱۰۰)
        var validYear = (year.Value >= 1300 && year.Value <= 1500) ||
                        (year.Value >= 1950 && year.Value <= 2100);

        if (!validYear)
            throw new BadRequestException("سال فارغ‌التحصیلی معتبر نیست.");

        var alreadyVerified =
            existing is not null &&
            existing.IsEducatedAbroad &&
            existing.IsForeignEducationPaid &&
            existing.ForeignGraduationYear == year &&
            string.Equals(existing.NationalCode, registration.NationalCode, StringComparison.OrdinalIgnoreCase);

        if (alreadyVerified)
        {
            registration.IsForeignEducationPaid = true;
            registration.ForeignEducationPaymentReference = existing!.ForeignEducationPaymentReference;
            registration.ForeignEducationPaymentCheckedAt = existing.ForeignEducationPaymentCheckedAt;
            return;
        }

        var payment = await CheckForeignEducationPaymentAsync(
            examId,
            registration.NationalCode,
            year.Value,
            cancellationToken);

        if (!payment.IsPaid)
            throw new BadRequestException(
                string.IsNullOrWhiteSpace(payment.Message)
                    ? "پرداخت مربوط به داوطلبان تحصیل‌کرده خارج انجام نشده است."
                    : payment.Message!);

        registration.IsForeignEducationPaid = true;
        registration.ForeignEducationPaymentReference = NullIfWhiteSpace(payment.Reference);
        registration.ForeignEducationPaymentCheckedAt = DateTime.UtcNow;
    }

    public Task<ForeignEducationPaymentCheckResult> CheckForeignEducationPaymentAsync(
        Guid examId,
        string nationalCode,
        int graduationYear,
        CancellationToken cancellationToken)
    {
        return _foreignEducationPayment.CheckPaymentAsync(
            new ForeignEducationPaymentCheckRequest(examId, nationalCode.Trim(), graduationYear),
            cancellationToken);
    }

    private static decimal? NormalizeGpa(decimal? value, string title)
    {
        if (!value.HasValue)
            return null;

        if (value.Value < 0 || value.Value > 20)
            throw new BadRequestException($"{title} باید بین ۰ تا ۲۰ باشد.");

        return Math.Round(value.Value, 2);
    }

    /// <summary>
    /// زبان‌های فعال آزمون: کدهای گروه «زبان دفترچه آزمون» که عنوانشان در عنوان
    /// «زبان‌های قابل ارائه آزمون» (ExamType) تعریف آزمون آمده باشد.
    /// مثال: «فارسی و انگلیسی» ⇒ [فارسی، انگلیسی]. اگر هیچ تطابقی نبود، همه زبان‌های فعال برگردانده می‌شود.
    /// </summary>
    public async Task<List<Code>> GetExamLanguagesAsync(Guid examId, CancellationToken cancellationToken)
    {
        var examTypeTitle = await _uow.Repository<Exam>().Entities
            .AsNoTracking()
            .Where(x => x.Id == examId)
            .Select(x => x.ExamType != null ? x.ExamType.Title : null)
            .FirstOrDefaultAsync(cancellationToken);

        var all = await _uow.Repository<Code>().Entities
            .AsNoTracking()
            .Where(x => x.PrimaryCode == ExamLanguagePrimaryCode && x.SubCode > 0 && x.IsActive)
            .OrderBy(x => x.SubCode)
            .ToListAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(examTypeTitle))
            return all;

        var normalizedExamType = NormalizeTitle(examTypeTitle);

        var matched = all
            .Where(x => normalizedExamType.Contains(NormalizeTitle(x.Title), StringComparison.Ordinal))
            .ToList();

        return matched.Count > 0 ? matched : all;
    }

    public async Task<List<Code>> GetAdmissionQuotasAsync(CancellationToken cancellationToken)
    {
        return await _uow.Repository<Code>().Entities
            .AsNoTracking()
            .Where(x => x.PrimaryCode == AdmissionQuotaPrimaryCode && x.SubCode > 0 && x.IsActive)
            .OrderBy(x => x.SubCode)
            .ToListAsync(cancellationToken);
    }

    private static string NormalizeTitle(string value) =>
        value.Replace('ي', 'ی')
             .Replace('ك', 'ک')
             .Replace("\u200c", string.Empty)
             .Replace(" ", string.Empty)
             .Trim()
             .ToLowerInvariant();

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException sqlException &&
                (sqlException.Number == 2601 || sqlException.Number == 2627))
                return true;
        }

        return false;
    }

    public async Task<(
    List<UniversityExamCapacity> Capacities,
    List<ExamCustomField> CustomFields,
    Dictionary<Guid, int?> RemainingCapacities)>
GetRegistrationOptionsAsync(
    Guid examId,
    int universityId,
    Guid userId,
    Guid? registrationId,
    CancellationToken cancellationToken)
    {
        if (examId == Guid.Empty)
            throw new BadRequestException(ApiMessages.ExamRegistration.M028);

        if (universityId <= 0)
            throw new BadRequestException(ApiMessages.ExamRegistration.M002);

        await EnsureUniversityAccessAsync(
            userId,
            universityId,
            cancellationToken);

        var now = DateTime.UtcNow;

        // بررسی بازه زمانی متناسب با نوع عملیات
        var examExists = await _uow.Repository<Exam>().Entities
            .AnyAsync(x =>
                x.Id == examId &&
                x.IsActive &&
                (
                    registrationId.HasValue
                        ? x.EditStartDate != null &&
                          x.EditEndDate != null &&
                          x.EditStartDate <= now &&
                          x.EditEndDate >= now
                        : x.RegistrationStartDate <= now &&
                          x.RegistrationEndDate >= now
                ),
                cancellationToken);

        if (!examExists)
            throw new BadRequestException(ApiMessages.ExamRegistration.M029);

        // در حالت ویرایش، ثبت‌نام باید متعلق به همین آزمون و دانشگاه باشد.
        if (registrationId.HasValue)
        {
            var registrationExists =
                await _uow.Repository<ExamRegistration>().Entities
                    .AnyAsync(x =>
                        x.Id == registrationId.Value &&
                        x.ExamId == examId &&
                        x.UniversityId == universityId &&
                        x.IsActive &&
                        !x.IsDeleted,
                        cancellationToken);

            if (!registrationExists)
                throw new NotFoundException(ApiMessages.ExamRegistration.M020);
        }

        // دریافت ظرفیت‌های دانشگاه اصلی و ظرفیت‌های مهمان مربوط به دانشگاه داوطلب
        var capacities = await _uow.Repository<UniversityExamCapacity>().Entities
            .AsNoTracking()
            .Where(x =>
                x.ExamId == examId &&
                x.IsActive &&
                x.University.IsActive &&
                (
                    x.UniversityId == universityId ||
                    x.GuestCapacities.Any(g =>
                        g.IsActive &&
                        g.GuestUniversityId == universityId &&
                        g.GuestUniversity.IsActive)
                ))
            .Include(x => x.University)
            .Include(x => x.GuestCapacities
                .Where(g =>
                    g.IsActive &&
                    g.GuestUniversityId == universityId &&
                    g.GuestUniversity.IsActive))
                .ThenInclude(g => g.GuestUniversity)
            .OrderBy(x => x.University.Title)
            .ToListAsync(cancellationToken);

        // شناسه ظرفیت‌ها برای استفاده در Query شمارش ثبت‌نام‌ها
        var capacityIds = capacities
            .Select(x => x.Id)
            .ToList();

        // دریافت تعداد ثبت‌نام‌های معتبر هر ظرفیت
        // ثبت‌نام فعلی در حالت ویرایش از شمارش حذف می‌شود.
        var registrationCounts = await _uow.Repository<ExamRegistration>().Entities
            .AsNoTracking()
            .Where(x =>
                x.ExamId == examId &&
                capacityIds.Contains(x.UniversityExamCapacityId) &&
                x.IsActive &&
                !x.IsDeleted &&
                (!registrationId.HasValue || x.Id != registrationId.Value))
            .GroupBy(x => new
            {
                x.UniversityExamCapacityId,
                x.UniversityId,
                x.UniversityExamGuestCapacityId
            })
            .Select(g => new
            {
                g.Key.UniversityExamCapacityId,
                g.Key.UniversityId,
                g.Key.UniversityExamGuestCapacityId,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        // محاسبه ظرفیت باقی‌مانده برای دانشگاه داوطلب
        var remainingCapacities = capacities.ToDictionary(
            capacity => capacity.Id,
            capacity =>
            {
                var isOwnUniversity =
                    capacity.UniversityId == universityId;

                // ظرفیت اختصاصی دانشگاه اصلی یا دانشگاه مهمان
                var guestCapacity = isOwnUniversity
                    ? null
                    : capacity.GuestCapacities.FirstOrDefault();

                var capacityLimit = isOwnUniversity
                    ? capacity.OwnCapacity
                    : guestCapacity?.Capacity;

                // تعداد ثبت‌نام‌های دانشگاه در ظرفیت اختصاصی خودش
                var registeredCount = isOwnUniversity
                    ? registrationCounts
                        .Where(x =>
                            x.UniversityExamCapacityId == capacity.Id &&
                            x.UniversityId == universityId)
                        .Sum(x => x.Count)
                    : registrationCounts
                        .Where(x =>
                            x.UniversityExamCapacityId == capacity.Id &&
                            x.UniversityExamGuestCapacityId == guestCapacity!.Id)
                        .Sum(x => x.Count);

                // ظرفیت باقی‌مانده اختصاصی دانشگاه
                int? ownRemaining = capacityLimit.HasValue
                    ? Math.Max(0, capacityLimit.Value - registeredCount)
                    : null;

                // تعداد کل ثبت‌نام‌های معتبر در محل آزمون
                var totalRegisteredCount = registrationCounts
                    .Where(x =>
                        x.UniversityExamCapacityId == capacity.Id)
                    .Sum(x => x.Count);

                // ظرفیت باقی‌مانده کل محل آزمون
                int? totalRemaining = capacity.AllocatedCapacity.HasValue
                    ? Math.Max(
                        0,
                        capacity.AllocatedCapacity.Value - totalRegisteredCount)
                    : null;

                // اگر هر دو ظرفیت تعریف شده باشند، مقدار کمتر ملاک است.
                // اگر فقط یکی تعریف شده باشد، همان ملاک خواهد بود.
                // اگر هیچ‌کدام تعریف نشده باشند، مقدار null برمی‌گردد.
                if (ownRemaining.HasValue && totalRemaining.HasValue)
                    return (int?)Math.Min(
                        ownRemaining.Value,
                        totalRemaining.Value);

                return ownRemaining ?? totalRemaining;
            });

        // دریافت فیلدهای اختصاصی فرم ثبت‌نام
        var customFields = await _uow.Repository<ExamCustomField>().Entities
            .AsNoTracking()
            .Where(x =>
                x.ExamId == examId &&
                x.IsActive)
            .OrderBy(x => x.DisplayOrder)
            .ToListAsync(cancellationToken);

        return (
            capacities,
            customFields,
            remainingCapacities);
    }


}
